namespace Akim.Audio
{
    /// <summary>
    /// Oyunun ses olaylari. Kod bu kimliklerle konusur, dosya adlariyla degil —
    /// ses dosyasi henuz yokken de butun tetikleme noktalari yerinde durur.
    /// </summary>
    public enum SfxId
    {
        None = 0,

        // silah
        ShootBolt = 10,
        ShootBeam = 11,
        ShootNova = 12,
        ShootChain = 13,
        MineDrop = 14,
        MineExplode = 15,
        SingularityImplode = 16,

        // vurus
        HitEnemy = 30,
        HitCritical = 31,
        EnemyDeath = 32,
        EliteDeath = 33,
        EnemyShoot = 34,
        EnemyWarp = 35,

        // oyuncu
        PlayerHurt = 50,
        PlayerDeath = 51,
        PlayerHeal = 52,
        ShieldBlock = 53,
        ShieldBreak = 54,
        LowHealthBeat = 55,

        // ilerleme
        PickupXp = 70,
        PickupGold = 71,
        LevelUp = 72,
        CardSelect = 73,
        ChestOpen = 74,
        ResonanceUnlock = 75,
        Evolution = 76,
        RelicTaken = 77,
        ComboTick = 78,
        ComboReward = 79,

        // boss
        BossSpawn = 90,
        BossAttack = 91,
        BossEnrage = 92,
        BossDeath = 93,

        // arayuz
        UiTap = 110,
        UiBack = 111
    }
}
