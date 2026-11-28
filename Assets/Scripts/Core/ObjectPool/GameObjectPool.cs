using UnityEngine;

namespace ObjectPool
{
    public class GameObjectPool : IObjectPool<GameObject>
    {
        public int ActiveCount => throw new System.NotImplementedException();

        public int InactiveCount => throw new System.NotImplementedException();

        public void Clear()
        {
            throw new System.NotImplementedException();
        }

        public void Prewarm(int count)
        {
            throw new System.NotImplementedException();
        }

        public GameObject Rent()
        {
            throw new System.NotImplementedException();
        }

        public void Return(GameObject obj)
        {
            throw new System.NotImplementedException();
        }
    }
}
