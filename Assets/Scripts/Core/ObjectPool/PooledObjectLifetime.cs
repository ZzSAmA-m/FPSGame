using UnityEngine;

namespace ObjectPool
{
    [AddComponentMenu("")]
    internal sealed class PooledObjectLifetime : MonoBehaviour
    {
        private GameObjectPool _pool;
        private GameObject _instance;

        internal void Initialize(GameObjectPool pool, GameObject instance)
        {
            _pool = pool;
            _instance = instance;
        }

        private void OnDestroy()
        {
            _pool?.ForgetDestroyed(_instance);
        }
    }
}
