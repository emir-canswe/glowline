# -*- coding: utf-8 -*-
"""
AKIM - STEREO muzik (gen_audio.py'nin yardimcilarini kullanir).

Ilk surum mono, 16 olcu ve yanki'siz idi: 34 sn'de bir ayni dongu kulaga
"tekrar" gibi geliyordu. Bu surum:

  music_game.wav : 112 BPM, 32 olcu (~69 sn), 4 bolum:
                   A groove (davul+bas+pad)  B +arp  C +ana melodi (doruk)
                   D kirilma (davul cekilir, filtreli arp, sona dogru yukselis)
  music_boss.wav : 128 BPM, 16 olcu. Dm-Bb-Gm-A (armonik minor gerilimi),
                   16'lik surukleyen bas, tom'lar, sert lead vuruslari.
  music_menu.wav :  84 BPM, 16 olcu. Pad + yavas arp + yumusak can melodisi.

Hepsi stereo: enstrumanlar sola/saga yerlesir, gecikme yankilari karsi
kanala sicrar, ortak bir "oda" yankisi (sentetik darbe yaniti) eklenir.
Yanki DAIRESEL konvolusyonla uygulanir: dongunun sonundaki kuyruk basa
sarilir, donguye girerken kesilme olmaz.
"""
import numpy as np
import gen_audio as ga
from gen_audio import SR, saw, square, sine, noise, lp, hp, bp, exp_env, env_ad, sweep, t_axis

rng = np.random.default_rng(7)


def midi(m):
    return 440.0 * 2 ** ((m - 69) / 12)


class StereoLoop:
    def __init__(self, bpm, bars):
        self.beat = 60.0 / bpm
        self.n = int(round(SR * self.beat * 4 * bars))
        self.dry = np.zeros((self.n, 2))
        self.send = np.zeros((self.n, 2))   # yankiya giden kanal

    def add(self, start_sec, x, gain=1.0, pan=0.0, rev=0.2):
        """pan -1 sol .. +1 sag (sabit guc). rev: yankiya gonderme orani."""
        a = (pan + 1) * np.pi / 4
        gl, gr = np.cos(a) * gain, np.sin(a) * gain
        s = int(round(start_sec * SR)) % self.n
        idx = (np.arange(len(x)) + s) % self.n
        np.add.at(self.dry[:, 0], idx, x * gl)
        np.add.at(self.dry[:, 1], idx, x * gr)
        if rev > 0:
            np.add.at(self.send[:, 0], idx, x * gl * rev)
            np.add.at(self.send[:, 1], idx, x * gr * rev)

    def render(self, room=1.8, wet=1.0):
        ir_n = int(SR * room)
        out = self.dry.copy()
        for ch in range(2):
            ir = rng.standard_normal(ir_n) * np.exp(-np.arange(ir_n) / (SR * room * 0.28))
            ir = lp(ir, 5200 if ch == 0 else 4800)
            ir[: int(SR * 0.012)] = 0          # erken yansima boslugu
            ir /= np.sqrt((ir ** 2).sum()) + 1e-9
            # dairesel konvolusyon: dongu kuyrugu basa sarilir
            k = np.zeros(self.n)
            k[: min(ir_n, self.n)] = ir[: self.n]
            wetc = np.real(np.fft.ifft(np.fft.fft(self.send[:, ch]) * np.fft.fft(k)))
            out[:, ch] += wetc * wet * 3.0
        return out


# ----------------------------------------------------------------- sesler
def pluck(f, d, bright=3000, shape=0.25):
    n = int(SR * d)
    t = np.arange(n) / SR
    x = saw(2 * np.pi * f * t) * 0.6 + square(2 * np.pi * f * t, shape) * 0.4
    cutoff_env = bright * (0.35 + 0.65 * np.exp(-t / (d * 0.25)))
    # parca parca filtre: basit ama "acilip kapanan" pluck hissi verir
    y = np.zeros(n)
    seg = 512
    for i in range(0, n, seg):
        y[i:i + seg] = lp(x[max(0, i - 64):i + seg], cutoff_env[i])[-len(x[i:i + seg]):]
    return y * np.exp(-t / (d * 0.33))


def lead(f, d, vib=5.5, bright=3800):
    n = int(SR * d)
    t = np.arange(n) / SR
    vibrato = 1 + 0.006 * np.sin(2 * np.pi * vib * t) * np.clip(t / 0.15, 0, 1)
    ph = np.cumsum(2 * np.pi * f * vibrato) / SR
    x = square(ph, 0.42) * 0.5 + saw(ph * 1.003) * 0.5
    return lp(x, bright) * env_ad(n, 0.012, 0.5)


def bell(f, d):
    n = int(SR * d)
    t = np.arange(n) / SR
    x = sine(2 * np.pi * f * t) + 0.35 * sine(2 * np.pi * f * 2.76 * t) * np.exp(-t / 0.3) \
        + 0.15 * sine(2 * np.pi * f * 5.4 * t) * np.exp(-t / 0.12)
    return x * np.exp(-t / (d * 0.4))


def pad(notes, d, cutoff=1800, attack=0.5):
    n = int(SR * d)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for m in notes:
        f = midi(m)
        for det in (-0.007, 0.0, 0.006):
            x += saw(2 * np.pi * f * (1 + det) * t + rng.uniform(0, 6.28))
    x = lp(x, cutoff, 2)
    env = np.ones(n)
    a = int(SR * min(attack, d * 0.4))
    env[:a] = np.linspace(0, 1, a)
    r = int(SR * min(0.6, d * 0.3))
    env[-r:] *= np.linspace(1, 0, r)
    return x * env / (len(notes) * 3)


def bass(f, d, cutoff=750, drive=1.0):
    n = int(SR * d)
    t = np.arange(n) / SR
    x = saw(2 * np.pi * f * t) + 0.6 * square(2 * np.pi * f * 0.5 * t)
    x = np.tanh(x * drive) if drive > 1 else x
    return lp(x, cutoff) * env_ad(n, 0.004, 0.6)


def kick(punch=1.0):
    d = 0.4
    n = int(SR * d)
    body = sine(sweep(150 * punch, 42, d, 0.22)) * exp_env(n, 0.13)
    click = hp(noise(n), 3500) * exp_env(n, 0.003) * 0.35
    return np.tanh((body + click) * 1.4)


def snare():
    d = 0.3
    n = int(SR * d)
    tone = sine(sweep(260, 180, d)) * exp_env(n, 0.05)
    nz = bp(noise(n), 1200, 8000) * exp_env(n, 0.09)
    return tone * 0.6 + nz


def hat(open_=False):
    d = 0.22 if open_ else 0.05
    n = int(SR * d)
    return hp(noise(n), 7500) * exp_env(n, 0.06 if open_ else 0.012)


def tom(f):
    d = 0.35
    n = int(SR * d)
    return sine(sweep(f * 1.4, f, d, 0.3)) * exp_env(n, 0.12) + bp(noise(n), 200, 2000) * exp_env(n, 0.02) * 0.3


def riser(d):
    n = int(SR * d)
    t = np.arange(n) / SR
    nz = noise(n)
    out = np.zeros(n)
    seg = 1024
    for i in range(0, n, seg):
        c = 400 + 7000 * (i / n) ** 2
        out[i:i + seg] = bp(nz[max(0, i - 128):i + seg], c * 0.6, c * 1.4)[-len(nz[i:i + seg]):]
    return out * (t / d) ** 2


def sidechain(n, beat_n, depth=0.62, tau=0.11):
    shape = (1 - depth) + depth * (1 - np.exp(-np.arange(beat_n) / (SR * tau)))
    out = np.ones(n)
    for s in range(0, n, beat_n):
        e = min(n, s + beat_n)
        out[s:e] = shape[:e - s]
    return out


# ----------------------------------------------------------------- parcalar
CH_GAME = [(45, [57, 60, 64]), (41, [57, 60, 65]), (48, [55, 60, 64]), (43, [55, 59, 62])]  # Am F C G
MELODY = [  # (olcu ici 16'lik konum, yari ton kayma, uzunluk 16'lik) - akor tonlarina gore
    [(0, 12, 3), (4, 7, 2), (6, 12, 2), (8, 14, 4), (12, 12, 4)],
    [(0, 12, 3), (4, 9, 2), (6, 12, 2), (8, 16, 6), (14, 14, 2)],
    [(0, 7, 3), (4, 12, 2), (6, 16, 2), (8, 19, 4), (12, 16, 4)],
    [(0, 14, 4), (4, 11, 4), (8, 7, 4), (12, 11, 4)],
]


def music_game():
    L = StereoLoop(112, 32)
    pads = StereoLoop(112, 32)
    b = L.beat
    for bar in range(32):
        sec = bar // 8                      # 0=A 1=B 2=C 3=D
        root, triad = CH_GAME[(bar // 2) % 4]
        t0 = bar * 4 * b
        drums = not (sec == 3 and bar >= 28)
        for beat in range(4):
            if drums and not (sec == 3 and beat % 2 == 1):
                L.add(t0 + beat * b, kick(), 0.85, 0, 0.02)
            if drums:
                L.add(t0 + beat * b + b / 2, hat(), 0.16 if sec < 2 else 0.2, 0.35, 0.05)
                if sec >= 1:
                    L.add(t0 + beat * b + b / 4, hat(), 0.07, -0.35, 0.05)
                    L.add(t0 + beat * b + 3 * b / 4, hat(), 0.07, -0.35, 0.05)
            if drums and beat in (1, 3) and sec != 3:
                L.add(t0 + beat * b, snare(), 0.32, -0.08, 0.25)
        if drums and bar % 4 == 3:
            L.add(t0 + 3.5 * b, hat(True), 0.22, 0.4, 0.2)
        # bas
        cutoff = 650 if sec == 3 else 800 + 300 * (sec == 2)
        for k in range(8):
            m = root + (12 if k in (3, 7) else 0)
            L.add(t0 + k * b / 2, bass(midi(m), b / 2 * 0.92, cutoff), 0.4, 0, 0.0)
        # pad
        if bar % 2 == 0:
            pads.add(t0, pad(triad + [triad[0] + 12], 8 * b, 1300 if sec in (0, 3) else 2300), 0.5, 0, 0.6)
        # arp
        if sec >= 1:
            pattern = [0, 1, 2, 3, 2, 1, 2, 3]
            notes = triad + [triad[0] + 12]
            bright = 1800 + bar % 8 * 300 if sec == 3 else 3600
            for k in range(16):
                m = notes[pattern[k % 8]] + 12
                p = pluck(midi(m), b / 4 * 1.6, bright)
                pan = -0.45 if k % 2 == 0 else 0.45
                L.add(t0 + k * b / 4, p, 0.13, pan, 0.25)
                L.add(t0 + k * b / 4 + b * 0.75, p, 0.05, -pan, 0.3)   # ping-pong gecikme
        # ana melodi (doruk bolumu)
        if sec == 2:
            for pos, semi, ln in MELODY[(bar // 2) % 4] if bar % 2 == 0 else MELODY[(bar // 2) % 4][2:]:
                f = midi(triad[0] + semi)
                x = lead(f, ln * b / 4 * 1.1)
                L.add(t0 + pos * b / 4, x, 0.17, 0.12, 0.45)
                L.add(t0 + pos * b / 4 + b * 1.5, x, 0.06, -0.5, 0.5)
        # kirilmanin sonunda yukselis -> A'ya giris
        if bar == 28:
            L.add(t0, riser(4 * 4 * b), 0.2, 0, 0.3)
    pump = sidechain(L.n, int(SR * b))
    pads.dry *= pump[:, None]
    pads.send *= pump[:, None]
    mix = L.render(1.6, 0.9) + pads.render(2.2, 1.0)
    return np.tanh(mix * 1.15) * 0.9


CH_BOSS = [(38, [50, 53, 57]), (34, [50, 53, 58]), (43, [55, 58, 62]), (45, [52, 57, 61])]  # Dm Bb Gm A


def music_boss():
    L = StereoLoop(128, 16)
    pads = StereoLoop(128, 16)
    b = L.beat
    for bar in range(16):
        root, triad = CH_BOSS[bar % 4]
        t0 = bar * 4 * b
        for beat in range(4):
            L.add(t0 + beat * b, kick(1.15), 0.95, 0, 0.02)
            L.add(t0 + beat * b + b / 2, hat(), 0.18, 0.4, 0.05)
            if beat in (1, 3):
                L.add(t0 + beat * b, snare(), 0.38, 0, 0.3)
        if bar % 4 == 3:
            for k, f in enumerate((180, 150, 120, 95)):
                L.add(t0 + 3 * b + k * b / 4, tom(f), 0.45, -0.5 + k * 0.33, 0.25)
        # 16'lik surukleyen bas, distorsiyonlu
        for k in range(16):
            m = root + (12 if k % 4 == 2 else 0)
            L.add(t0 + k * b / 4, bass(midi(m), b / 4 * 0.85, 900, 2.2), 0.34, 0, 0.0)
        pads.add(t0, pad(triad, 4 * b, 1600, 0.2), 0.42, 0, 0.5)
        # sert lead vuruslari (2. ve 4. olcude)
        if bar % 2 == 1:
            for k, semi in enumerate((12, 15, 19, 17)):
                x = np.tanh(lead(midi(triad[0] + semi), b / 2, 7, 3000) * 2.2)
                L.add(t0 + k * b, x, 0.12, 0.25 if k % 2 else -0.25, 0.4)
    pump = sidechain(L.n, int(SR * b), 0.5)
    pads.dry *= pump[:, None]
    pads.send *= pump[:, None]
    mix = L.render(1.3, 0.8) + pads.render(1.8, 0.9)
    return np.tanh(mix * 1.2) * 0.9


def music_menu():
    L = StereoLoop(84, 16)
    b = L.beat
    for bar in range(16):
        root, triad = CH_GAME[bar % 4]
        t0 = bar * 4 * b
        L.add(t0, pad(triad + [triad[0] - 12], 4 * b + 0.8, 1000, 1.0), 0.65, 0, 0.7)
        L.add(t0, bass(midi(root), 4 * b, 400) * exp_env(int(SR * 4 * b), 1.8), 0.22, 0, 0.1)
        notes = triad + [triad[0] + 12]
        for k in range(8):
            if (k + bar) % 3 == 2:
                continue
            m = notes[[0, 2, 1, 3, 2, 0, 3, 1][k]] + 12
            p = pluck(midi(m), b * 1.3, 1900)
            pan = -0.5 if k % 2 == 0 else 0.5
            L.add(t0 + k * b / 2, p, 0.1, pan, 0.4)
            L.add(t0 + k * b / 2 + b * 1.5, p, 0.04, -pan, 0.5)
        # ikinci yarida yumusak can melodisi
        if bar >= 8:
            for k, semi in enumerate((12, 16, 19, 16) if bar % 2 == 0 else (14, 12, 7)):
                L.add(t0 + k * b * (4 / (4 if bar % 2 == 0 else 3)), bell(midi(triad[0] + semi), b * 1.8), 0.09, 0.2, 0.7)
    air = np.stack([lp(noise(L.n), 500), lp(noise(L.n), 500)], 1) * 0.03
    return np.tanh((L.render(2.4, 0.65) + air) * 1.2) * 0.85


def write_stereo(name, x, peak=0.85):
    import os, wave
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(ga.OUT, name + ".wav"), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


if __name__ == "__main__":
    write_stereo("music_game", music_game(), 0.82)
    write_stereo("music_boss", music_boss(), 0.84)
    write_stereo("music_menu", music_menu(), 0.78)
    print("3 stereo muzik ->", ga.OUT)
