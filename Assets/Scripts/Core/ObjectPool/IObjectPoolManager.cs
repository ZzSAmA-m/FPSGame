using UnityEngine;

namespace ObjectPool
{
    public interface IObjectPoolManager<T> where T : Object
    {
        CMP Rent<CMP>(T prefab, out PoolLease<T> lease, Vector3? position = null, Quaternion? rotation = null, Transform parent = null)
            where CMP : Component;

        T Rent(T prefab, out PoolLease<T> lease, Vector3? position = null, Quaternion? rotation = null, Transform parent = null);
        bool Return(PoolLease<T> lease);
        void Prewarm(T prefab, int count);
        void Clear(T prefab);
    }
}
