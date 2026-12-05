using System.Collections.Generic;
using UnityEngine;

namespace Akim.Pooling
{
    /// <summary>Tek bir prefab icin buyuyebilen havuz. Instantiate/Destroy oyun sirasinda yapilmaz.</summary>
    public class ObjectPool
    {
        readonly GameObject prefab;
        readonly Transform parent;
        readonly Stack<GameObject> idle;
        int createdCount;

        public int CreatedCount => createdCount;
        public int IdleCount => idle.Count;

        public ObjectPool(GameObject prefab, Transform parent, int prewarm)
        {
            this.prefab = prefab;
            this.parent = parent;
            idle = new Stack<GameObject>(Mathf.Max(8, prewarm));
            for (int i = 0; i < prewarm; i++)
            {
                var go = CreateNew();
                go.SetActive(false);
                idle.Push(go);
            }
        }

        GameObject CreateNew()
        {
            var go = Object.Instantiate(prefab, parent);
            go.name = prefab.name;
            var po = go.GetComponent<PooledObject>();
            if (po == null) po = go.AddComponent<PooledObject>();
            po.Pool = this;
            po.Listeners = go.GetComponentsInChildren<IPoolable>(true);
            createdCount++;
            return go;
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            var go = idle.Count > 0 ? idle.Pop() : CreateNew();
            var t = go.transform;
            t.SetPositionAndRotation(position, rotation);
            go.SetActive(true);

            var po = go.GetComponent<PooledObject>();
            if (po != null && po.Listeners != null)
            {
                for (int i = 0; i < po.Listeners.Length; i++) po.Listeners[i].OnSpawned();
            }
            return go;
        }

        public void Despawn(GameObject go)
        {
            if (go == null || !go.activeSelf) return;

            var po = go.GetComponent<PooledObject>();
            if (po != null && po.Listeners != null)
            {
                for (int i = 0; i < po.Listeners.Length; i++) po.Listeners[i].OnDespawned();
            }

            go.SetActive(false);
            go.transform.SetParent(parent, false);
            idle.Push(go);
        }
    }
}
