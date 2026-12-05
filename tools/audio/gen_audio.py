# -*- coding: utf-8 -*-
"""
AKIM - butun sesler ve muzik, sifirdan SENTEZ (ucretli/hazir ses yok).

Oyunda ses bankasi bastan beri bostu: hicbir ses calmiyordu. Bu betik her
SfxId icin kisa bir efekt (cogu icin 2-3 varyasyon: tekrar hissini kirar) ve
iki dongulu muzik parcasi uretir:

  music_game.wav  - 112 BPM synthwave: kick + hat + clap, nabiz gibi bas,
                    kick'e gore "pompalanan" pad, 16'lik arp. Am-F-C-G.
  music_menu.wav  -  84 BPM ortam: yumusak pad, yavas arp, davul yok.

Donguler kusursuz: notalar dairesel tampona yazilir, son kuyruk basa sarilir.
Ciktilar: Assets/_Project/Audio/Generated/*.wav (16 bit mono 44.1 kHz)

Calistir: python tools/audio/gen_audio.py
"""
import os
import wave
import numpy as np
from scipy.signal import butter, lfilter

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio", "Generated")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(42)


# ----------------------------------------------------------------- temel
def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def env_ad(n, attack, decay_pow=1.0):
    """Hizli atak, ussel sonus."""
    a = max(1, int(SR * attack))
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a)
    tail = np.linspace(1, 0, n - a) ** decay_pow if n > a else np.array([])
    e[a:] = tail
    return e


def exp_env(n, tau):
    return np.exp(-np.arange(n) / (SR * tau))


def sweep(f0, f1, dur, curve=1.0):
    t = t_axis(dur)
    k = (t / dur) ** curve
    f = f0 + (f1 - f0) * k
    return np.cumsum(f) / SR * 2 * np.pi


def sine(phase):
    return np.sin(phase)


def saw(phase):
    return 2 * ((phase / (2 * np.pi)) % 1.0) - 1


def square(phase, duty=0.5):
    return np.where((phase / (2 * np.pi)) % 1.0 < duty, 1.0, -1.0)


def noise(n):
    return rng.uniform(-1, 1, n)


def lp(x, cutoff, order=2):
    b, a = butter(order, min(cutoff, SR * 0.45) / (SR / 2), "low")
    return lfilter(b, a, x)


def hp(x, cutoff, order=2):
    b, a = butter(order, cutoff / (SR / 2), "high")
    return lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = butter(order, [lo / (SR / 2), min(hi, SR * 0.45) / (SR / 2)], "band")
    return lfilter(b, a, x)


def norm(x, peak=0.9):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def fade_edges(x, ms=4):
    n = int(SR * ms / 1000)
    if len(x) > 2 * n:
        x[:n] *= np.linspace(0, 1, n)
        x[-n:] *= np.linspace(1, 0, n)
    return x


def room(x, size=0.22, mix=0.14):
    """Kisa oda yankisi: kuru efektler 'bosluktan' gelir gibi duruyordu."""
    n = int(SR * size)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * size * 0.3))
    ir = lp(ir, 4500)
    ir[: int(SR * 0.008)] = 0
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    wet = np.convolve(x, ir)
    dry = np.pad(x, (0, len(wet) - len(x)))
    return dry + wet * mix


def write(name, x, peak=0.9, loop=False, reverb=0.0):
    x = np.asarray(x, dtype=float)
    if reverb > 0:
        x = room(x, mix=reverb)
    x = norm(x, peak)
    if not loop:
        x = fade_edges(x)   # donguler sonmez: dairesel tampon zaten kusursuz baglar
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def jit(v, amt):
    return v * (1 + rng.uniform(-amt, amt))


# ----------------------------------------------------------------- efektler
def tri(phase):
    """Ucgen dalga: kare/testereden yumusak, sinusten dolgun. 'Pew' tonu icin ideal."""
    x = (phase / (2 * np.pi)) % 1.0
    return 4 * np.abs(x - 0.5) - 1


def exp_sweep(f0, f1, dur, k=6.0):
    """Ussel perde dususu: lazer 'pew'u dogrusal dususten cok daha temiz duyulur."""
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t * k / dur)
    return np.cumsum(f) / SR * 2 * np.pi


def sfx_bolt(var):
    """
    TABANCA - oyunda en sik duyulan ses, o yuzden YUMUSAK olmali.
    Eskisi kare dalga + sert tikti: ucuz 8-bit, kulagi tirmaliyordu.
    Simdi uc katman:
      ton    : ucgen+sinus, 2400 -> 520 Hz ussel dusus ("pew"), 6 kHz alcak geciren
      hava   : 2-7 kHz bant gurultu, cok kisa (namludan cikis hissi)
      darbe  : 170 -> 80 Hz sinus, govdeye "tok" bir alt katman
    """
    d = 0.16
    n = int(SR * d)
    f0 = jit(2300, 0.08) * (1 + 0.06 * var)
    ph = exp_sweep(f0, jit(520, 0.06), d, 7.0)
    tone = 0.65 * tri(ph) + 0.35 * sine(ph)
    tone = lp(tone, 6000) * env_ad(n, 0.002, 1.0) * exp_env(n, 0.05)
    air = bp(noise(n), 2000, 7000) * exp_env(n, 0.007) * 0.35
    body = sine(exp_sweep(170, 80, d, 5.0)) * exp_env(n, 0.028) * 0.45
    return tone + air + body


def sfx_beam(var):
    """Fener: vizir degil, isiyan bir 'parilti' - yumusak atakli sinus kumesi + titresim."""
    d = 0.22
    n = int(SR * d)
    t = np.arange(n) / SR
    f = jit(440, 0.04)
    x = (sine(2 * np.pi * f * t) + 0.5 * sine(2 * np.pi * f * 1.5 * t) +
         0.3 * sine(2 * np.pi * f * 2.003 * t) + 0.15 * tri(2 * np.pi * f * 4 * t))
    x *= 1 + 0.35 * np.sin(2 * np.pi * 24 * t)          # isik titresimi
    shimmer = bp(noise(n), 4000, 9000) * 0.12
    env = env_ad(n, 0.02, 1.4)
    return lp(x + shimmer, 5500) * env


def sfx_nova(var):
    """Nabiz dalgasi: derin 'vuumm' + asagi suzulen hava + ust parilti."""
    d = 0.6
    n = int(SR * d)
    t = np.arange(n) / SR
    boom = sine(exp_sweep(140, 38, d, 4.0)) * exp_env(n, 0.2)
    nz = noise(n)
    whoosh = np.zeros(n)
    seg = 1024
    for i in range(0, n, seg):
        c = 3500 * np.exp(-i / (SR * 0.15)) + 300
        whoosh[i:i + seg] = lp(nz[max(0, i - 128):i + seg], c)[-len(nz[i:i + seg]):]
    whoosh *= exp_env(n, 0.16) * 0.6
    sparkle = (sine(2 * np.pi * 1320 * t) + 0.5 * sine(2 * np.pi * 1980 * t)) * exp_env(n, 0.09) * 0.18
    return np.tanh((boom * 1.1 + whoosh + sparkle) * 1.3)


def sfx_chain(var):
    """Zincir yildirim: elektrik citirtisi + FM'li inen 'zzap', sert degil parlak."""
    d = 0.26
    n = int(SR * d)
    t = np.arange(n) / SR
    mod = sine(2 * np.pi * jit(90, 0.2) * t) * 4.0
    carrier = sine(exp_sweep(jit(1600, 0.1), 420, d, 5.0) + mod)
    zap = lp(carrier, 5000) * exp_env(n, 0.07) * 0.55
    pops = (rng.random(n) < 0.012).astype(float)
    crackle = bp(np.convolve(pops, np.exp(-np.arange(60) / 8.0))[:n] * noise(n), 2500, 9000)
    crackle *= exp_env(n, 0.09) * 1.4
    return zap + crackle


def sfx_mine_drop(var):
    d = 0.09
    n = int(SR * d)
    return sine(sweep(jit(700, 0.1), 500, d)) * exp_env(n, 0.02) + hp(noise(n), 4000) * exp_env(n, 0.004) * 0.4


def sfx_explode(var):
    d = 0.7
    n = int(SR * d)
    body = lp(noise(n), 900) * exp_env(n, 0.22)
    thump = sine(sweep(110, 35, d, 0.35)) * exp_env(n, 0.25) * 1.2
    crack = hp(noise(n), 2500) * exp_env(n, 0.03) * 0.6
    return body + thump + crack


def sfx_implode(var):
    d = 0.6
    n = int(SR * d)
    x = sine(sweep(80, 900, d, 2.0)) * np.linspace(0.2, 1, n) ** 2
    whoosh = bp(noise(n), 400, 3000) * np.linspace(0, 1, n) ** 3 * 0.5
    y = x + whoosh
    y[-int(SR * 0.04):] *= np.linspace(1, 0, int(SR * 0.04))
    return y


def sfx_hit(var):
    d = 0.06
    n = int(SR * d)
    return bp(noise(n), jit(1200, 0.2), 5000) * exp_env(n, 0.012) + sine(sweep(400, 180, d)) * exp_env(n, 0.015) * 0.5


def sfx_crit(var):
    d = 0.16
    n = int(SR * d)
    ping = sine(2 * np.pi * jit(1900, 0.05) * t_axis(d)) * exp_env(n, 0.05)
    hit = sfx_hit(var)
    return ping + np.pad(hit, (0, n - len(hit)))


def sfx_enemy_death(var):
    d = 0.22
    n = int(SR * d)
    pop = sine(sweep(jit(520, 0.15), 90, d, 0.5)) * exp_env(n, 0.06)
    crunch = bp(noise(n), 500, 4000) * exp_env(n, 0.04) * 0.7
    return pop + crunch


def sfx_elite_death(var):
    boom = sfx_explode(var)
    pop = sfx_enemy_death(var)
    return boom * 0.8 + np.pad(pop, (0, len(boom) - len(pop)))


def sfx_enemy_shoot(var):
    """Dusman atisi: oyuncununkinden AYRI duyulmali - asagidan yukari 'blop' (asitli, kalin)."""
    d = 0.22
    n = int(SR * d)
    ph = exp_sweep(jit(180, 0.1), 420, d, -2.5)          # yukselen perde
    blob = (0.7 * sine(ph) + 0.3 * tri(ph)) * env_ad(n, 0.004, 1.2)
    wobble = 1 + 0.25 * np.sin(2 * np.pi * 30 * np.arange(n) / SR)
    hiss = bp(noise(n), 900, 3000) * exp_env(n, 0.025) * 0.25
    return lp(blob * wobble, 2800) + hiss


def sfx_player_hurt(var):
    d = 0.28
    n = int(SR * d)
    thud = sine(sweep(220, 70, d, 0.5)) * exp_env(n, 0.09)
    grit = np.tanh(lp(noise(n), 1800) * 3) * exp_env(n, 0.06) * 0.6
    return thud + grit


def sfx_player_death(var):
    d = 1.4
    n = int(SR * d)
    fall = saw(sweep(440, 40, d, 0.6)) * exp_env(n, 0.5)
    boom = sfx_explode(var)
    return lp(fall, 1800) + np.pad(boom, (0, n - len(boom))) * 0.8


def chime(freqs, d=0.5, tau=0.18, gap=0.0):
    n = int(SR * d)
    out = np.zeros(n)
    for i, f in enumerate(freqs):
        start = int(SR * gap * i)
        m = n - start
        t = np.arange(m) / SR
        tone = (sine(2 * np.pi * f * t) + 0.3 * sine(2 * np.pi * f * 2 * t) + 0.12 * sine(2 * np.pi * f * 3 * t))
        out[start:] += tone * exp_env(m, tau)
    return out


def sfx_heal(var):
    return chime([523, 659, 784], 0.6, 0.2, 0.06)


def sfx_shield_block(var):
    return chime([jit(1400, 0.05), 2100], 0.3, 0.07)


def sfx_shield_break(var):
    d = 0.5
    n = int(SR * d)
    glass = hp(noise(n), 3000) * exp_env(n, 0.12) * (1 + (rng.random(n) < 0.02) * 4)
    return glass * 0.6 + chime([1700, 2300, 3100], d, 0.1, 0.02) * 0.5


def sfx_pickup_xp(var):
    f = jit(1320, 0.04)
    return chime([f, f * 1.5], 0.12, 0.035, 0.03)


def sfx_pickup_gold(var):
    return chime([1975, 2637], 0.28, 0.08, 0.06)


def sfx_level_up(var):
    return chime([523, 659, 784, 1047], 0.9, 0.25, 0.07)


def sfx_card(var):
    d = 0.05
    n = int(SR * d)
    return sine(sweep(1800, 1200, d)) * exp_env(n, 0.012) + hp(noise(n), 5000) * exp_env(n, 0.003) * 0.3


def sfx_chest(var):
    base = chime([784, 988, 1175, 1568, 1976], 1.0, 0.25, 0.05)
    n = len(base)
    sparkle = hp(noise(n), 6000) * (rng.random(n) < 0.01) * exp_env(n, 0.4) * 3
    return base + sparkle


def sfx_resonance(var):
    n = int(SR * 1.0)
    t = t_axis(1.0)
    pad = sum(saw(2 * np.pi * f * t) + saw(2 * np.pi * f * 1.005 * t) for f in (220, 277, 330, 440))
    return lp(pad, 2500) * env_ad(n, 0.12, 1.5) * 0.5 + chime([880, 1109, 1319], 1.0, 0.3, 0.05)


def sfx_evolution(var):
    d = 1.4
    n = int(SR * d)
    riser = lp(saw(sweep(110, 880, d, 1.4)), 3000) * np.linspace(0.2, 1, n) ** 2
    riser[int(n * 0.65):] *= np.linspace(1, 0, n - int(n * 0.65))
    hit = np.zeros(n)
    k = int(n * 0.6)
    hit[k:] = chime([523, 784, 1047, 1568], (n - k) / SR, 0.35)[:n - k]
    return riser * 0.6 + hit


def sfx_relic(var):
    return chime([392, 587, 784], 0.8, 0.3, 0.09)


def sfx_boss_spawn(var):
    d = 1.8
    n = int(SR * d)
    t = t_axis(d)
    horn = saw(2 * np.pi * 55 * t) + saw(2 * np.pi * 55.4 * t) + saw(2 * np.pi * 82.5 * t) * 0.6
    horn = lp(horn, 1100) * env_ad(len(t), 0.35, 1.2)
    rumble = lp(noise(n), 200) * env_ad(n, 0.2, 1.0) * 1.5
    return horn + rumble


def sfx_boss_attack(var):
    d = 0.45
    n = int(SR * d)
    return bp(noise(n), 300, 2500) * env_ad(n, 0.08, 1.4) + sine(sweep(200, 60, d)) * exp_env(n, 0.15) * 0.7


def sfx_boss_enrage(var):
    d = 1.0
    n = int(SR * d)
    t = t_axis(d)
    growl = np.tanh(saw(2 * np.pi * 70 * t * (1 + 0.05 * np.sin(2 * np.pi * 9 * t))) * 3)
    return lp(growl, 1200) * env_ad(n, 0.1, 1.2)


def sfx_boss_death(var):
    d = 2.0
    n = int(SR * d)
    big = lp(noise(n), 700) * exp_env(n, 0.6) + sine(sweep(90, 25, d, 0.4)) * exp_env(n, 0.7) * 1.3
    bell = chime([523, 659, 784, 1047], 1.2, 0.4, 0.08)
    off = int(SR * 0.6)
    tail = np.zeros(n)
    tail[off:off + len(bell)] = bell[:n - off]
    return big + tail * 0.6


def sfx_ui_tap(var):
    d = 0.06
    n = int(SR * d)
    return sine(2 * np.pi * jit(1100, 0.03) * t_axis(d)) * exp_env(n, 0.015) * 0.8


def sfx_ui_back(var):
    d = 0.08
    n = int(SR * d)
    return sine(sweep(900, 600, d)) * exp_env(n, 0.02) * 0.8


def sfx_combo_tick(var):
    # motor perdesini kombo arttikca yukseltir; burada tek, temiz bir 'tik'
    d = 0.09
    n = int(SR * d)
    t = np.arange(n) / SR
    return (sine(2 * np.pi * 1760 * t) + 0.4 * sine(2 * np.pi * 2640 * t)) * exp_env(n, 0.03)


def sfx_combo_reward(var):
    d = 1.1
    n = int(SR * d)
    whoosh = bp(noise(n), 300, 6000) * np.sin(np.pi * np.clip(np.arange(n) / (SR * 0.5), 0, 1)) ** 2
    whoosh[int(SR * 0.5):] *= exp_env(n - int(SR * 0.5), 0.12)
    ring = np.zeros(n)
    k = int(SR * 0.35)
    ring[k:] = chime([880, 1109, 1319, 1760], (n - k) / SR, 0.3, 0.04)[:n - k]
    return whoosh * 0.5 + ring


def sfx_heartbeat(var):
    d = 0.7
    n = int(SR * d)
    out = np.zeros(n)
    for off, g in ((0.0, 1.0), (0.18, 0.7)):
        s0 = int(SR * off)
        m = int(SR * 0.16)
        out[s0:s0 + m] += sine(sweep(70, 40, 0.16)) [:m] * exp_env(m, 0.05) * g
    return lp(out, 300)


def sfx_warp(var):
    d = 0.32
    n = int(SR * d)
    sh = sine(sweep(jit(1800, 0.1), 600, d, 0.5)) * np.linspace(0, 1, n) ** 2
    sh[-int(SR * 0.05):] *= np.linspace(1, 0, int(SR * 0.05))
    return sh * 0.6 + bp(noise(n), 2000, 7000) * np.linspace(0, 1, n) * 0.2


SFX = {
    # ad: (uretici, varyasyon, tepe)
    "ShootBolt": (sfx_bolt, 4, 0.5),
    "ShootBeam": (sfx_beam, 3, 0.4),
    "ShootNova": (sfx_nova, 2, 0.8),
    "ShootChain": (sfx_chain, 3, 0.55),
    "MineDrop": (sfx_mine_drop, 2, 0.5),
    "MineExplode": (sfx_explode, 3, 0.85),
    "SingularityImplode": (sfx_implode, 1, 0.8),
    "HitEnemy": (sfx_hit, 3, 0.45),
    "HitCritical": (sfx_crit, 2, 0.6),
    "EnemyDeath": (sfx_enemy_death, 4, 0.55),
    "EliteDeath": (sfx_elite_death, 2, 0.85),
    "EnemyShoot": (sfx_enemy_shoot, 3, 0.45),
    "PlayerHurt": (sfx_player_hurt, 2, 0.85),
    "PlayerDeath": (sfx_player_death, 1, 0.9),
    "PlayerHeal": (sfx_heal, 1, 0.6),
    "ShieldBlock": (sfx_shield_block, 2, 0.6),
    "ShieldBreak": (sfx_shield_break, 1, 0.7),
    "PickupXp": (sfx_pickup_xp, 3, 0.35),
    "PickupGold": (sfx_pickup_gold, 2, 0.5),
    "LevelUp": (sfx_level_up, 1, 0.7),
    "CardSelect": (sfx_card, 1, 0.5),
    "ChestOpen": (sfx_chest, 1, 0.7),
    "ResonanceUnlock": (sfx_resonance, 1, 0.7),
    "Evolution": (sfx_evolution, 1, 0.8),
    "RelicTaken": (sfx_relic, 1, 0.7),
    "BossSpawn": (sfx_boss_spawn, 1, 0.9),
    "BossAttack": (sfx_boss_attack, 2, 0.75),
    "BossEnrage": (sfx_boss_enrage, 1, 0.85),
    "BossDeath": (sfx_boss_death, 1, 0.95),
    "ComboTick": (sfx_combo_tick, 1, 0.45),
    "ComboReward": (sfx_combo_reward, 1, 0.8),
    "LowHealthBeat": (sfx_heartbeat, 1, 0.8),
    "EnemyWarp": (sfx_warp, 2, 0.35),
    "UiTap": (sfx_ui_tap, 1, 0.5),
    "UiBack": (sfx_ui_back, 1, 0.5),
}


# ----------------------------------------------------------------- muzik
NOTE = {"A": 57, "B": 59, "C": 60, "D": 62, "E": 64, "F": 65, "G": 67}


def midi(m):
    return 440.0 * 2 ** ((m - 69) / 12)


CHORDS = [  # Am - F - C - G   (kok, ucluler)
    (45, [57, 60, 64]),
    (41, [57, 60, 65]),
    (48, [55, 60, 64]),
    (43, [55, 59, 62]),
]


class Loop:
    def __init__(self, bpm, bars):
        self.beat = 60.0 / bpm
        self.n = int(round(SR * self.beat * 4 * bars))
        self.buf = np.zeros(self.n)

    def add(self, start_sec, x, gain=1.0):
        s = int(round(start_sec * SR)) % self.n
        idx = (np.arange(len(x)) + s) % self.n
        np.add.at(self.buf, idx, x * gain)


def pluck(f, d, bright=3000):
    n = int(SR * d)
    t = t_axis(d)
    x = saw(2 * np.pi * f * t) * 0.6 + square(2 * np.pi * f * t, 0.25) * 0.4
    return lp(x, bright) * exp_env(n, d * 0.35)


def kick():
    d = 0.35
    n = int(SR * d)
    return sine(sweep(130, 42, d, 0.25)) * exp_env(n, 0.12) + hp(noise(n), 4000) * exp_env(n, 0.003) * 0.3


def hat(open_=False):
    d = 0.18 if open_ else 0.05
    n = int(SR * d)
    return hp(noise(n), 7000) * exp_env(n, 0.05 if open_ else 0.012)


def clap():
    d = 0.25
    n = int(SR * d)
    e = np.zeros(n)
    for k in (0, 0.012, 0.024):
        s = int(SR * k)
        e[s:] += exp_env(n - s, 0.01 if k < 0.02 else 0.08)
    return bp(noise(n), 900, 5000) * e


def pad_chord(notes, d, cutoff=1800):
    n = int(SR * d)
    t = t_axis(d)
    x = np.zeros(n)
    for m in notes:
        f = midi(m)
        for det in (-0.006, 0.0, 0.007):
            x += saw(2 * np.pi * f * (1 + det) * t + rng.uniform(0, 6.28))
    x = lp(x, cutoff, 2)
    a = int(SR * min(0.4, d * 0.3))
    env = np.ones(n)
    env[:a] = np.linspace(0, 1, a)
    r = int(SR * 0.3)
    env[-r:] *= np.linspace(1, 0, r)
    return x * env / (len(notes) * 3)


def bass_note(f, d):
    n = int(SR * d)
    t = t_axis(d)
    x = saw(2 * np.pi * f * t) + 0.5 * square(2 * np.pi * f * 0.5 * t)
    return lp(x, 700) * env_ad(n, 0.005, 0.6)


def music_game():
    bpm, bars = 112, 16
    L = Loop(bpm, bars)
    b = L.beat
    pads = Loop(bpm, bars)

    for bar in range(bars):
        root, triad = CHORDS[(bar // 2) % 4]
        t0 = bar * 4 * b
        # davul
        for beat in range(4):
            L.add(t0 + beat * b, kick(), 0.9)
            L.add(t0 + beat * b + b / 2, hat(), 0.18)
            if beat in (1, 3):
                L.add(t0 + beat * b, clap(), 0.35)
        if bar % 4 == 3:
            L.add(t0 + 3.5 * b, hat(True), 0.25)
        # bas: 8'lik nabiz (kok, son vurusta oktav)
        for k in range(8):
            f = midi(root + (12 if k == 7 else 0))
            L.add(t0 + k * b / 2, bass_note(f, b / 2 * 0.95), 0.42)
        # pad (her 2 olcude bir akor)
        if bar % 2 == 0:
            pads.add(t0, pad_chord(triad + [triad[0] + 12], 8 * b, 1500 if bar < 8 else 2400), 0.55)
        # arp: ikinci yarida tam, ilk yarida seyrek
        pattern = [0, 1, 2, 3, 2, 1, 2, 3]
        notes = triad + [triad[0] + 12]
        for k in range(16):
            if bar < 8 and k % 2 == 1:
                continue
            m = notes[pattern[k % 8]] + 12
            p = pluck(midi(m), b / 4 * 1.8, 2600 if bar < 8 else 4200)
            L.add(t0 + k * b / 4, p, 0.16)
            L.add(t0 + k * b / 4 + b * 0.75, p, 0.06)   # gecikme yankisi

    # kick'e gore pompalama (sidechain hissi)
    beat_n = int(SR * b)
    pump = np.ones(L.n)
    shape = 0.35 + 0.65 * (1 - np.exp(-np.arange(beat_n) / (SR * 0.11)))
    for s in range(0, L.n, beat_n):
        e = min(L.n, s + beat_n)
        pump[s:e] = shape[:e - s]
    mix = L.buf + pads.buf * pump
    mix = np.tanh(mix * 1.1) * 0.9
    return mix


def music_menu():
    bpm, bars = 84, 8
    L = Loop(bpm, bars)
    b = L.beat
    for bar in range(bars):
        root, triad = CHORDS[bar % 4]
        t0 = bar * 4 * b
        L.add(t0, pad_chord(triad + [triad[0] - 12], 4 * b + 0.6, 1100), 0.7)
        L.add(t0, bass_note(midi(root), 4 * b) * exp_env(int(SR * 4 * b), 1.6), 0.25)
        notes = triad + [triad[0] + 12]
        for k in range(8):
            if (k + bar) % 3 == 2:
                continue
            m = notes[[0, 2, 1, 3, 2, 0, 3, 1][k]] + 12
            p = pluck(midi(m), b * 1.4, 2000)
            L.add(t0 + k * b / 2, p, 0.12)
            L.add(t0 + k * b / 2 + b * 1.5, p, 0.05)
    # cok hafif "nefes" sesi
    air = lp(noise(L.n), 500) * 0.04
    return np.tanh((L.buf + air) * 1.2) * 0.85


if __name__ == "__main__":
    count = 0
    dry = {"UiTap", "UiBack", "ComboTick", "PickupXp", "LowHealthBeat"}
    for name, (fn, variations, peak) in SFX.items():
        for v in range(variations):
            write(f"sfx_{name}_{v}", fn(v), peak, reverb=0.0 if name in dry else 0.16)
            count += 1
    print(f"{count} efekt -> {OUT}  (muzik: python tools/audio/gen_music.py)")
