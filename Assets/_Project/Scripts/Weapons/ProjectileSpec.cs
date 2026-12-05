using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Bir merminin dogus tarifi. Uzun parametre listesi yerine tek yapi:
    /// yeni bir ozellik eklemek butun cagri yerlerini bozmuyor.
    /// </summary>
    public struct ProjectileSpec
    {
        public GameObject Prefab;
        public Vector2 Origin;
        public Vector2 Direction;
        public float Speed;
        public float Damage;
        public float Life;
        public float Size;
        public int Pierce;
        public bool Crit;

        /// <summary>true ise oyuncuya hasar verir, dusmana degil. (Tukuruk, boss mermileri)</summary>
        public bool Hostile;

        /// <summary>true ise belirli sure sonra geri doner.</summary>
        public bool Boomerang;
        public float BoomerangOutTime;
        /// <summary>Geri donusteki hasar carpani.</summary>
        public float BoomerangReturnBonus;
        /// <summary>Bumerangin geri donecegi hedef (genelde oyuncu).</summary>
        public Transform ReturnTo;

        public static ProjectileSpec Basic(GameObject prefab, Vector2 origin, Vector2 direction,
                                           float speed, float damage, bool crit,
                                           float life, int pierce, float size)
        {
            return new ProjectileSpec
            {
                Prefab = prefab,
                Origin = origin,
                Direction = direction,
                Speed = speed,
                Damage = damage,
                Crit = crit,
                Life = life,
                Pierce = pierce,
                Size = size
            };
        }
    }
}
