namespace Akim.Pooling
{

    /// <summary>Pool'dan cikan / pool'a donen nesnelerin haberdar olmasi icin.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }
}
