using System.Collections.Generic;
using UnityEngine;

namespace Akim.Pooling
{
    /// <summary>
    /// Havuzdan cikan her ornege eklenir; hangi havuza ait oldugunu bilir.
    /// Boylece Despawn(gameObject) tek argumanla calisir.
    /// </summary>
    public class PooledObject : MonoBehaviour
    {
        [System.NonSerialized] public ObjectPool Pool;
        [System.NonSerialized] public IPoolable[] Listeners;
    }
}
