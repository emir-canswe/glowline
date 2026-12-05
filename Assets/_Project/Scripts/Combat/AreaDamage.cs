using System.Collections.Generic;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Combat
{
    /// <summary>
    /// Alan hasari uygulayan ortak yardimci. Nova, mayin, tekillik, yanki ve boss
    /// saldirilari ayni mantigi paylasir; her birinde tekrar yazmak hata kaynagi olur.
    ///
    /// buffer disaridan verilir: static bir tampon, hasarin tetikledigi olumler
    /// sirasinda yeniden girilirse bozulur.
    /// </summary>
    public static class AreaDamage
    {
        /// <summary>Yaricap icindeki dusmanlara hasar + merkezden disa itme uygular.</summary>
        public static int Apply(EnemyManager enemies, List<EnemyBase> buffer,
                                Vector2 center, float radius, float damage,
                                StatBlock stats, float knockback = 0f)
        {
            if (enemies == null || buffer == null) return 0;

            buffer.Clear();
            enemies.QueryRadius(center, radius, buffer);

            int hits = 0;
            for (int i = 0; i < buffer.Count; i++)
            {
                var enemy = buffer[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (!Mathx.WithinRange(center, enemy.Position, radius + enemy.Radius)) continue;

                Vector2 push = Vector2.zero;
                if (knockback > 0f)
                {
                    Vector2 delta = enemy.Position - center;
                    push = (delta.sqrMagnitude > 0.0001f ? delta.normalized : Mathx.RandomDirection()) * knockback;
                }

                enemy.TakeDamage(DamageMath.Roll(damage, stats, enemy.Position, push));
                hits++;
            }
            return hits;
        }

        /// <summary>
        /// Bir dogru parcasi boyunca hasar (isin, hat hucumu).
        /// Segmentin cevresindeki dusmanlar taranir, noktaya uzakligi width/2'den kucuk olanlar vurulur.
        /// </summary>
        public static int ApplyLine(EnemyManager enemies, List<EnemyBase> buffer,
                                    Vector2 from, Vector2 to, float width, float damage,
                                    StatBlock stats, System.Func<EnemyBase, bool> filter = null)
        {
            if (enemies == null || buffer == null) return 0;

            Vector2 mid = (from + to) * 0.5f;
            float half = Vector2.Distance(from, to) * 0.5f;

            buffer.Clear();
            enemies.QueryRadius(mid, half + width, buffer);

            float halfWidth = width * 0.5f;
            int hits = 0;

            for (int i = 0; i < buffer.Count; i++)
            {
                var enemy = buffer[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (filter != null && !filter(enemy)) continue;

                float distance = DistanceToSegment(enemy.Position, from, to);
                if (distance > halfWidth + enemy.Radius) continue;

                Vector2 dir = (to - from).normalized;
                enemy.TakeDamage(DamageMath.Roll(damage, stats, enemy.Position, dir * 1.5f));
                hits++;
            }
            return hits;
        }

        public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            if (lengthSqr < 0.000001f) return Vector2.Distance(point, a);

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSqr);
            return Vector2.Distance(point, a + ab * t);
        }
    }
}
