using UnityEngine;

namespace ObjectPool
{
    public interface IObjectPool<T>
    {
        public int ActiveCount { get; }
        public int InactiveCount { get; }

        public T Rent();
        public void Return(T obj);
        public void Prewarm(int count);
        public void Clear();
    }
}

