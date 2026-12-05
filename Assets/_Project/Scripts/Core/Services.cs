using System;
using System.Collections.Generic;

namespace Akim.Core
{
    /// <summary>
    /// Basit servis kaydi. Amaci: Update icinde FindObjectOfType / GetComponent cagrilarini
    /// tamamen ortadan kaldirmak. Sistemler Awake'te kendini kaydeder, kullanicilar Start'ta
    /// bir kez cozer ve referansi saklar.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> Map = new Dictionary<Type, object>(16);

        public static void Register<T>(T service) where T : class
        {
            Map[typeof(T)] = service;
        }

        public static void Unregister<T>() where T : class
        {
            Map.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            return Map.TryGetValue(typeof(T), out var obj) ? (T)obj : null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Map.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }
            service = null;
            return false;
        }

        /// <summary>Sahne degisiminde cagrilir; bayat referans birakmaz.</summary>
        public static void Clear()
        {
            Map.Clear();
        }
    }
}
