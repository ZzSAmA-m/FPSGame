using System.Collections.Generic;
using Core.Utility;
using Core.ZLog;
using UnityEngine;

namespace ObjectPool
{
    public sealed class ObjectPoolManager : Singleton<ObjectPoolManager>, IObjectPoolManager<GameObject>
    {
        private readonly Dictionary<GameObject, GameObjectPool> _pools = new();
        [SerializeField] private List<GameObject> _prefabs = new();

        public IReadOnlyList<GameObject> Prefabs => _prefabs;

        private void Awake()
        {
            OnInit();
        }

        internal void OnInit()
        {
            if (_prefabs == null) return;

            for (int i = 0; i < _prefabs.Count; i++)
            {
                GameObject prefab = _prefabs[i];
                if (prefab == null)
                {
                    ZLog.LogWarning<ObjectPoolManager>($"对象池配置第 {i + 1} 项未指定 Prefab，已跳过。");
                    continue;
                }

                if (_pools.ContainsKey(prefab))
                {
                    ZLog.LogWarning<ObjectPoolManager>($"Prefab {prefab.name} 已注册，跳过重复配置。");
                    continue;
                }

                if (prefab.GetComponent<IPoolable>() == null)
                {
                    ZLog.LogWarning<ObjectPoolManager>($"Prefab {prefab.name} 的根节点缺少 IPoolable，已跳过。");
                    continue;
                }

                GameObject poolNode = new($"{prefab.name} Pool");
                poolNode.transform.SetParent(transform);
                _pools.Add(prefab, new GameObjectPool(prefab, poolNode.transform));
            }
        }

        /// <summary>借出根节点组件及归还凭证，可指定世界位姿和父节点。</summary>
        public CMP Rent<CMP>(GameObject prefab, out PoolLease<GameObject> lease, Vector3? position = null,
            Quaternion? rotation = null, Transform parent = null) where CMP : Component
        {
            lease = default;
            return TryGetPool(prefab, out var pool) ? pool.Rent<CMP>(out lease, position, rotation, parent) : null;
        }

        /// <summary>借出实例及归还凭证，可指定世界位姿和父节点。</summary>
        public GameObject Rent(GameObject prefab, out PoolLease<GameObject> lease, Vector3? position = null,
            Quaternion? rotation = null, Transform parent = null)
        {
            lease = default;
            return TryGetPool(prefab, out var pool) ? pool.Rent(out lease, position, rotation, parent) : null;
        }

        /// <summary>凭本次借用的凭证归还实例，重复或过期归还返回 false。</summary>
        public bool Return(PoolLease<GameObject> lease)
        {
            return lease.Owner?.Return(lease) ?? false;
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (TryGetPool(prefab, out var pool))
                pool.Prewarm(count);
        }

        public void Clear(GameObject prefab)
        {
            if (TryGetPool(prefab, out var pool))
                pool.Clear();
        }

        private bool TryGetPool(GameObject prefab, out GameObjectPool pool)
        {
            if (prefab != null && _pools.TryGetValue(prefab, out pool))
                return true;

            pool = null;
            if (prefab == null)
                ZLog.LogWarning<ObjectPoolManager>("对象池操作需要有效的 Prefab。");
            else
                ZLog.LogWarning<ObjectPoolManager>($"Prefab {prefab.name} 尚未注册对象池。");
            return false;
        }
    }
}
