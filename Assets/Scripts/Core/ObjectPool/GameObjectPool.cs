using System;
using System.Collections.Generic;
using Core.ZLog;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ObjectPool
{
    public class GameObjectPool : IObjectPool<GameObject>
    {
        private readonly GameObject _prefab;
        private readonly Transform _inactiveNode;
        private readonly Vector3 _defaultLocalPosition;
        private readonly Quaternion _defaultLocalRotation;
        private readonly Vector3 _defaultLocalScale;
        private readonly List<GameObject> _inactiveObjects = new();
        private readonly Dictionary<GameObject, ulong> _activeObjects = new();
        private ulong _nextVersion;
        private bool _hasRentalsInInactiveHierarchy;
        private int _lastDestroyedCheckFrame = -1;

        public Transform SpawnNode { get; }

        public int ActiveCount
        {
            get
            {
                RemoveDestroyedRentals();
                return _activeObjects.Count;
            }
        }

        public int InactiveCount
        {
            get
            {
                _inactiveObjects.RemoveAll(obj => obj == null);
                return _inactiveObjects.Count;
            }
        }

        public int TotalCount => ActiveCount + InactiveCount;

        public GameObjectPool(GameObject prefab, Transform spawnNode)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));

            _prefab = prefab;
            SpawnNode = spawnNode;
            var prefabTransform = prefab.transform;
            _defaultLocalPosition = prefabTransform.localPosition;
            _defaultLocalRotation = prefabTransform.localRotation;
            _defaultLocalScale = prefabTransform.localScale;

            GameObject inactiveRoot = new("Inactive");
            inactiveRoot.SetActive(false);
            inactiveRoot.transform.SetParent(spawnNode, false);
            _inactiveNode = inactiveRoot.transform;
        }

        public void Prewarm(int count)
        {
            if (count < 0)
            {
                ZLog.LogWarning<GameObjectPool>("预热数量不能小于 0。");
                return;
            }

            _inactiveObjects.RemoveAll(obj => obj == null);
            for (int i = 0; i < count; i++)
            {
                var obj = Create();
                if (obj == null) break;

                _inactiveObjects.Add(obj);
            }
        }

        public void Clear()
        {
            RemoveDestroyedRentals();
            if (_inactiveObjects.Count == 0) return;

            // 先移走待清理的实例，销毁回调里可以继续使用对象池。
            var discarded = _inactiveObjects.ToArray();
            _inactiveObjects.Clear();
            foreach (var obj in discarded)
                Discard(obj);
        }

        public GameObject Rent(out PoolLease<GameObject> lease)
        {
            return Rent(out lease, null, null, null);
        }

        internal GameObject Rent(out PoolLease<GameObject> lease, Vector3? position, Quaternion? rotation, Transform parent)
        {
            lease = default;
            var obj = TakeInactive();
            if (obj == null) return null;

            return Activate(obj, position, rotation, parent, out lease);
        }

        internal CMP Rent<CMP>(out PoolLease<GameObject> lease, Vector3? position, Quaternion? rotation, Transform parent)
            where CMP : Component
        {
            lease = default;
            if (_prefab == null) return null;
            if (!_prefab.TryGetComponent<CMP>(out _))
            {
                ZLog.LogWarning<GameObjectPool>($"Prefab {_prefab.name} 的根节点缺少 {typeof(CMP).Name}。");
                return null;
            }

            var obj = TakeInactive();
            if (obj == null) return null;

            if (!obj.TryGetComponent<CMP>(out var component))
            {
                ZLog.LogWarning<GameObjectPool>($"池中实例 {obj.name} 的根节点已缺少 {typeof(CMP).Name}，已销毁。");
                Discard(obj);
                return null;
            }

            if (Activate(obj, position, rotation, parent, out lease) == null)
                return null;

            if (component != null)
                return component;

            _activeObjects.Remove(obj);
            lease = default;
            Discard(obj);
            return null;
        }

        public bool Return(PoolLease<GameObject> lease)
        {
            var obj = lease.Instance;
            if (!ReferenceEquals(lease.Owner, this) ||
                !_activeObjects.TryGetValue(obj, out ulong version) || version != lease.Version)
                return false;

            _activeObjects.Remove(obj);
            if (obj == null) return false;

            try
            {
                obj.SetActive(false);
                GetPoolable(obj).OnPoolReturn();
                if (obj == null) return false;
                if (_inactiveNode != null)
                {
                    obj.SetActive(false);
                    obj.transform.SetParent(_inactiveNode, false);
                    _inactiveObjects.Add(obj);
                    return true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, obj);
            }

            Discard(obj);
            return false;
        }

        internal void ForgetDestroyed(GameObject obj)
        {
            _activeObjects.Remove(obj);
        }

        private GameObject Create()
        {
            if (_prefab == null || _inactiveNode == null) return null;

            GameObject obj = null;
            try
            {
                obj = Object.Instantiate(_prefab, _inactiveNode);
                obj.SetActive(false);
                obj.AddComponent<PooledObjectLifetime>().Initialize(this, obj);
                GetPoolable(obj).OnPoolCreate();
                return obj;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, obj);
                Discard(obj);
                return null;
            }
        }

        private GameObject TakeInactive()
        {
            if (_lastDestroyedCheckFrame != Time.frameCount)
                RemoveDestroyedRentals();

            while (_inactiveObjects.Count > 0)
            {
                int last = _inactiveObjects.Count - 1;
                var obj = _inactiveObjects[last];
                _inactiveObjects.RemoveAt(last);
                if (obj != null) return obj;
            }

            return Create();
        }

        private GameObject Activate(GameObject obj, Vector3? position, Quaternion? rotation, Transform parent,
            out PoolLease<GameObject> lease)
        {
            lease = default;
            try
            {
                obj.SetActive(false);
                Transform instanceTransform = obj.transform;
                instanceTransform.SetParent(parent != null ? parent : SpawnNode, false);
                instanceTransform.SetLocalPositionAndRotation(_defaultLocalPosition, _defaultLocalRotation);
                instanceTransform.localScale = _defaultLocalScale;
                if (position.HasValue) instanceTransform.position = position.Value;
                if (rotation.HasValue) instanceTransform.rotation = rotation.Value;

                GetPoolable(obj).OnPoolRent();
                if (obj == null) return null;
                obj.SetActive(true);
                if (obj == null) return null;

                ulong version = ++_nextVersion;
                _activeObjects.Add(obj, version);
                if (!obj.activeInHierarchy)
                    _hasRentalsInInactiveHierarchy = true;
                lease = new PoolLease<GameObject>(this, obj, version);
                return obj;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, obj);
                Discard(obj);
                return null;
            }
        }

        private void RemoveDestroyedRentals()
        {
            // 从未启用的借出实例可能收不到 OnDestroy，只有这类借出需要补查。
            if (!_hasRentalsInInactiveHierarchy) return;

            _lastDestroyedCheckFrame = Time.frameCount;
            _hasRentalsInInactiveHierarchy = false;
            List<GameObject> destroyed = null;
            foreach (var obj in _activeObjects.Keys)
            {
                if (obj == null)
                    (destroyed ??= new()).Add(obj);
                else if (!obj.activeInHierarchy)
                    _hasRentalsInInactiveHierarchy = true;
            }

            if (destroyed == null) return;
            foreach (var obj in destroyed)
                _activeObjects.Remove(obj);
        }

        private static IPoolable GetPoolable(GameObject obj)
        {
            return obj.GetComponent<IPoolable>() ??
                throw new InvalidOperationException($"实例 {obj.name} 的根节点缺少 IPoolable。");
        }

        private static void Discard(GameObject obj)
        {
            if (obj == null) return;

            try
            {
                obj.SetActive(false);
                obj.GetComponent<IPoolable>()?.OnPoolDestroy();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, obj);
            }
            finally
            {
                if (obj != null) Object.Destroy(obj);
            }
        }
    }
}
