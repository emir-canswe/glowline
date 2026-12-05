using System.Collections.Generic;
using Akim.Core;
using UnityEngine;

namespace Akim.Pooling
{
    /// <summary>
    /// Prefab -> havuz esleme tablosu. Sahnede tek ornek bulunur ve Services'e kaydolur.
    /// Mermi, dusman, kristal, hasar yazisi, partikul: hepsi buradan gelir.
    /// </summary>
    public class PoolRegistry : MonoBehaviour
    {
        readonly Dictionary<GameObject, ObjectPool> pools = new Dictionary<GameObject, ObjectPool>(32);
        readonly Dictionary<GameObject, Transform> roots = new Dictionary<GameObject, Transform>(32);

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<PoolRegistry>() == this) Services.Unregister<PoolRegistry>();
        }

        public void Prewarm(GameObject prefab, int count)
        {
            GetOrCreate(prefab, count);
        }

        ObjectPool GetOrCreate(GameObject prefab, int prewarm = 0)
        {
            if (pools.TryGetValue(prefab, out var pool)) return pool;

            var root = new GameObject("Pool_" + prefab.name).transform;
            root.SetParent(transform, false);
            roots[prefab] = root;

            pool = new ObjectPool(prefab, root, prewarm);
            pools[prefab] = pool;
            return pool;
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            return GetOrCreate(prefab).Spawn(position, rotation);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position)
        {
            return Spawn(prefab, position, Quaternion.identity);
        }

        /// <summary>Hangi havuza ait oldugunu nesnenin kendisi bilir.</summary>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;
            var po = instance.GetComponent<PooledObject>();
            if (po != null && po.Pool != null) po.Pool.Despawn(instance);
            else instance.SetActive(false);
        }

        /// <summary>Kosu bitiminde sahnedeki her seyi havuza geri alir.</summary>
        public void DespawnAll()
        {
            foreach (var kv in roots)
            {
                var root = kv.Value;
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    var child = root.GetChild(i).gameObject;
                    if (child.activeSelf) Despawn(child);
                }
            }
        }
    }
}
