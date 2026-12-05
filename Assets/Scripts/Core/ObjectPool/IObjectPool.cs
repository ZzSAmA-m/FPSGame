namespace ObjectPool
{
    public interface IObjectPool<T>
    {
        int ActiveCount { get; }
        int InactiveCount { get; }
        int TotalCount { get; }

        T Rent(out PoolLease<T> lease);
        bool Return(PoolLease<T> lease);
        void Prewarm(int count);
        void Clear();
    }
}
