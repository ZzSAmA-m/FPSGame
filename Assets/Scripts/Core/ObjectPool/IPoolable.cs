using UnityEngine;

namespace ObjectPool
{
    public interface IPoolable
    {
        void OnPoolCreate();
        void OnPoolRent();
        void OnPoolReturn();
        void OnPoolDestroy();
    }
}
