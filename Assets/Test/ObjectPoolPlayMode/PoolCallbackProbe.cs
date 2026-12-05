using System;
using UnityEngine;

namespace ObjectPool.Tests
{
    internal sealed class PoolCallbackProbe : MonoBehaviour, IPoolable
    {
        [SerializeField] internal string Failure;

        internal int AwakeCount { get; private set; }
        internal int EnableCount { get; private set; }
        internal int CreateCount { get; private set; }
        internal Vector3 PositionOnRent { get; private set; }
        internal Vector3 PositionOnEnable { get; private set; }
        internal Quaternion RotationOnEnable { get; private set; }
        internal Vector3 LocalScaleOnEnable { get; private set; }
        internal Transform ParentOnEnable { get; private set; }

        private void Awake()
        {
            AwakeCount++;
        }

        private void OnEnable()
        {
            EnableCount++;
            PositionOnEnable = transform.position;
            RotationOnEnable = transform.rotation;
            LocalScaleOnEnable = transform.localScale;
            ParentOnEnable = transform.parent;
        }

        public void OnPoolCreate()
        {
            CreateCount++;
            CheckFailure(nameof(OnPoolCreate));
        }

        public void OnPoolRent()
        {
            PositionOnRent = transform.position;
            CheckFailure(nameof(OnPoolRent));
        }

        public void OnPoolReturn()
        {
            CheckFailure(nameof(OnPoolReturn));
        }

        public void OnPoolDestroy()
        {
            CheckFailure(nameof(OnPoolDestroy));
        }

        private void CheckFailure(string callback)
        {
            if (Failure == callback)
                throw new InvalidOperationException($"Test failure in {callback}");
        }
    }
}
