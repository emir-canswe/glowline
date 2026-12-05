using System.Collections.Generic;
using UnityEngine;

namespace Akim.Combat
{
    /// <summary>
    /// Uzamsal hash grid. Yuzlerce dusman varken "en yakini bul" ve "yaricap icindekiler"
    /// sorgularini O(n) tarama yerine sadece komsu hucrelere bakarak cozer.
    ///
    /// Her FixedUpdate'te bastan kurulur (Rebuild): hareket takibi icin defter tutmaya gerek
    /// kalmaz, 400 kayit icin yeniden kurma maliyeti ihmal edilebilir ve hata yapmaz.
    /// </summary>
    public class SpatialHashGrid<T> where T : class
    {
        struct Entry
        {
            public T Item;
            public Vector2 Position;
        }

        readonly float cellSize;
        readonly float invCellSize;
        readonly Dictionary<long, List<Entry>> buckets;
        readonly Stack<List<Entry>> listPool = new Stack<List<Entry>>(64);
        readonly List<long> usedKeys = new List<long>(256);

        public SpatialHashGrid(float cellSize = 3f)
        {
            this.cellSize = cellSize;
            invCellSize = 1f / cellSize;
            buckets = new Dictionary<long, List<Entry>>(256);
        }

        static long Key(int x, int y)
        {
            // iki int'i tek long'a paketle
            return ((long)x << 32) ^ (uint)y;
        }

        int CellOf(float v) => Mathf.FloorToInt(v * invCellSize);

        public void Clear()
        {
            for (int i = 0; i < usedKeys.Count; i++)
            {
                if (buckets.TryGetValue(usedKeys[i], out var list))
                {
                    list.Clear();
                    listPool.Push(list);
                }
            }
            buckets.Clear();
            usedKeys.Clear();
        }

        public void Insert(T item, Vector2 position)
        {
            long k = Key(CellOf(position.x), CellOf(position.y));
            if (!buckets.TryGetValue(k, out var list))
            {
                list = listPool.Count > 0 ? listPool.Pop() : new List<Entry>(8);
                buckets[k] = list;
                usedKeys.Add(k);
            }
            list.Add(new Entry { Item = item, Position = position });
        }

        /// <summary>Yaricap icindekileri results'a ekler. results cagiran tarafindan temizlenir.</summary>
        public void Query(Vector2 center, float radius, List<T> results)
        {
            int minX = CellOf(center.x - radius);
            int maxX = CellOf(center.x + radius);
            int minY = CellOf(center.y - radius);
            int maxY = CellOf(center.y + radius);
            float sqr = radius * radius;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (!buckets.TryGetValue(Key(x, y), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if ((list[i].Position - center).sqrMagnitude <= sqr)
                            results.Add(list[i].Item);
                    }
                }
            }
        }

        /// <summary>
        /// En yakin ogeyi bulur. Halka halka disa dogru tarar; bir halkada bulunca
        /// bir sonraki halkayi da kontrol edip durur (kose durumlari icin).
        /// </summary>
        public T FindNearest(Vector2 center, float maxRadius, out float distance)
        {
            T best = null;
            float bestSqr = maxRadius * maxRadius;
            distance = 0f;

            int cx = CellOf(center.x);
            int cy = CellOf(center.y);
            int maxRing = Mathf.CeilToInt(maxRadius * invCellSize);

            for (int ring = 0; ring <= maxRing; ring++)
            {
                bool found = false;

                for (int x = cx - ring; x <= cx + ring; x++)
                {
                    for (int y = cy - ring; y <= cy + ring; y++)
                    {
                        // sadece halkanin kenarini tara, ici onceki turlarda bakildi
                        bool onEdge = ring == 0 ||
                                      x == cx - ring || x == cx + ring ||
                                      y == cy - ring || y == cy + ring;
                        if (!onEdge) continue;
                        if (!buckets.TryGetValue(Key(x, y), out var list)) continue;

                        for (int i = 0; i < list.Count; i++)
                        {
                            float sqr = (list[i].Position - center).sqrMagnitude;
                            if (sqr < bestSqr)
                            {
                                bestSqr = sqr;
                                best = list[i].Item;
                                found = true;
                            }
                        }
                    }
                }

                // bulduktan sonra bir halka daha bak, sonra bitir
                if (found && ring > 0) break;
                if (found && ring == 0) maxRing = Mathf.Min(maxRing, 1);
            }

            if (best != null) distance = Mathf.Sqrt(bestSqr);
            return best;
        }
    }
}
