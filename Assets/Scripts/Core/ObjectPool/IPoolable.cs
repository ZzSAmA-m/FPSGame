namespace ObjectPool
{
    public interface IPoolable
    {
        /// <summary>实例在停用状态下创建，首次 Awake 可能尚未执行。</summary>
        void OnPoolCreate();

        /// <summary>借出的位姿已经设置，此时实例尚未启用。</summary>
        void OnPoolRent();

        /// <summary>借用结束且实例已停用，可以清理本次借用的状态。</summary>
        void OnPoolReturn();

        /// <summary>对象池即将销毁此实例，可以释放对象池回调申请的资源。</summary>
        void OnPoolDestroy();
    }
}
