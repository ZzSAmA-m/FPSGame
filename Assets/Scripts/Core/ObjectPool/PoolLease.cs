namespace ObjectPool
{
    /// <summary>记录所属对象池和单次借用编号，用于归还这一次借出的实例。</summary>
    public readonly struct PoolLease<T>
    {
        public T Instance { get; }
        internal IObjectPool<T> Owner { get; }
        internal ulong Version { get; }

        internal PoolLease(IObjectPool<T> owner, T instance, ulong version)
        {
            Owner = owner;
            Instance = instance;
            Version = version;
        }
    }
}
