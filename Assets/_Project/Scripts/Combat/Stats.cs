using UnityEngine;

namespace Akim.Combat
{
    public enum Stat
    {
        Damage = 0,
        FireRate,       // atis hizi carpani (yuksek = daha sik ates)
        MoveSpeed,
        MaxHealth,
        Armor,          // duz hasar azaltma
        PickupRadius,
        CritChance,     // 0..1
        CritDamage,     // carpan, taban 1.5
        Area,           // alan etkisi boyutu
        ProjectileCount,
        ProjectileSpeed,
        Pierce,
        Regen,          // saniyede can
        GoldGain,
        XpGain,
        Count
    }

    /// <summary>
    /// Katmanli istatistik blogu:  deger = (taban + duz eklemeler) * (1 + carpan toplami)
    /// Yukseltme kartlari buraya yazar, silahlar buradan okur. Her kare yeniden hesaplanmaz;
    /// sadece bir sey degisince cache tazelenir.
    /// </summary>
    public class StatBlock
    {
        const int N = (int)Stat.Count;

        readonly float[] baseValues = new float[N];
        readonly float[] flatBonus = new float[N];
        readonly float[] multBonus = new float[N];
        readonly float[] cache = new float[N];
        bool dirty = true;

        public StatBlock()
        {
            // makul tabanlar
            baseValues[(int)Stat.Damage] = 1f;
            baseValues[(int)Stat.FireRate] = 1f;
            baseValues[(int)Stat.MoveSpeed] = 5f;
            baseValues[(int)Stat.MaxHealth] = 100f;
            baseValues[(int)Stat.Armor] = 0f;
            baseValues[(int)Stat.PickupRadius] = 1.6f;
            baseValues[(int)Stat.CritChance] = 0.05f;
            baseValues[(int)Stat.CritDamage] = 1.5f;
            baseValues[(int)Stat.Area] = 1f;
            baseValues[(int)Stat.ProjectileCount] = 0f;
            baseValues[(int)Stat.ProjectileSpeed] = 1f;
            baseValues[(int)Stat.Pierce] = 0f;
            baseValues[(int)Stat.Regen] = 0f;
            baseValues[(int)Stat.GoldGain] = 1f;
            baseValues[(int)Stat.XpGain] = 1f;
        }

        public void SetBase(Stat s, float value)
        {
            baseValues[(int)s] = value;
            dirty = true;
        }

        public void AddFlat(Stat s, float value)
        {
            flatBonus[(int)s] += value;
            dirty = true;
        }

        public void AddMult(Stat s, float value)
        {
            multBonus[(int)s] += value;
            dirty = true;
        }

        public float Get(Stat s)
        {
            if (dirty) Recalculate();
            return cache[(int)s];
        }

        public int GetInt(Stat s)
        {
            return Mathf.RoundToInt(Get(s));
        }

        void Recalculate()
        {
            for (int i = 0; i < N; i++)
            {
                cache[i] = (baseValues[i] + flatBonus[i]) * (1f + multBonus[i]);
            }
            // guvenlik sinirlari
            cache[(int)Stat.CritChance] = Mathf.Clamp01(cache[(int)Stat.CritChance]);
            cache[(int)Stat.FireRate] = Mathf.Max(0.1f, cache[(int)Stat.FireRate]);
            cache[(int)Stat.MoveSpeed] = Mathf.Max(0.5f, cache[(int)Stat.MoveSpeed]);
            cache[(int)Stat.Area] = Mathf.Max(0.2f, cache[(int)Stat.Area]);
            dirty = false;
        }

        public void Reset()
        {
            for (int i = 0; i < N; i++)
            {
                flatBonus[i] = 0f;
                multBonus[i] = 0f;
            }
            dirty = true;
        }
    }
}
