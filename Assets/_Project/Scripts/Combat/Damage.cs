using UnityEngine;

namespace Akim.Combat
{
    public struct DamageInfo
    {
        public float Amount;
        public bool Crit;
        public Vector2 Point;       // vurus noktasi (efekt icin)
        public Vector2 Knockback;   // itme vektoru (0 = itme yok)

        public DamageInfo(float amount, Vector2 point, bool crit = false, Vector2 knockback = default)
        {
            Amount = amount;
            Point = point;
            Crit = crit;
            Knockback = knockback;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Vector2 Position { get; }
        void TakeDamage(in DamageInfo info);
    }

    public static class DamageMath
    {
        /// <summary>Kritik yuvarlamasi yapar ve sonucu DamageInfo olarak dondurur.</summary>
        public static DamageInfo Roll(float baseDamage, StatBlock stats, Vector2 point, Vector2 knockback = default)
        {
            bool crit = Random.value < stats.Get(Stat.CritChance);
            float dmg = baseDamage * stats.Get(Stat.Damage);
            if (crit) dmg *= stats.Get(Stat.CritDamage);
            return new DamageInfo(dmg, point, crit, knockback);
        }
    }
}
