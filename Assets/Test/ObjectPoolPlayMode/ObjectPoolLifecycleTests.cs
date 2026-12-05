using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ObjectPool.Tests
{
    public sealed class ObjectPoolLifecycleTests
    {
        private readonly List<GameObject> _roots = new();

        [UnityTearDown]
        public IEnumerator DestroyRoots()
        {
            foreach (var root in _roots)
            {
                if (root != null)
                    Object.Destroy(root);
            }

            _roots.Clear();
            yield return null;
        }

        [Test]
        public void RegistrationSkipsEmptyDuplicateAndIncompatibleEntries()
        {
            var first = NewPrefab("First");
            var second = NewPrefab("Second");
            var incompatible = NewObject("Incompatible");
            var manager = NewManager(null, first, first, incompatible, second);

            Assert.That(manager.transform.childCount, Is.EqualTo(2));
            Assert.That(manager.Rent(null, out var empty), Is.Null);
            Assert.That(manager.Return(empty), Is.False);
            Assert.That(manager.Rent(incompatible, out _), Is.Null);
            Assert.That(manager.Rent(first, out var firstLease), Is.Not.Null);
            Assert.That(manager.Rent(second, out var secondLease), Is.Not.Null);
            Assert.That(manager.Return(firstLease), Is.True);
            Assert.That(manager.Return(secondLease), Is.True);
        }

        [Test]
        public void TypedRentWithMissingComponentDoesNotCreateOrActivateAnInstance()
        {
            var prefab = NewPrefab();
            var manager = NewManager(prefab);
            Assert.That(manager.Rent<Rigidbody>(prefab, out var failedLease), Is.Null);
            Assert.That(manager.Return(failedLease), Is.False);
            Assert.That(manager.GetComponentsInChildren<PoolCallbackProbe>(true), Is.Empty);

            manager.Prewarm(prefab, 1);
            var existing = manager.GetComponentInChildren<PoolCallbackProbe>(true);
            Assert.That(manager.Rent<Rigidbody>(prefab, out _), Is.Null);
            Assert.That(existing.EnableCount, Is.Zero);
            Assert.That(manager.Rent<PoolCallbackProbe>(prefab, out var lease), Is.SameAs(existing));
            Assert.That(manager.Return(lease), Is.True);
        }

        [Test]
        public void PrewarmDoesNotEnableAndReusedObjectsGetTheirPoseBeforeOnEnable()
        {
            var prefab = NewPrefab();
            prefab.transform.SetPositionAndRotation(new Vector3(1, 2, 3), Quaternion.Euler(20, 0, 0));
            prefab.transform.localScale = new Vector3(2, 3, 4);
            var manager = NewManager(prefab);
            manager.Prewarm(prefab, 1);

            var clone = manager.GetComponentInChildren<PoolCallbackProbe>(true);
            Assert.That(clone.CreateCount, Is.EqualTo(1));
            Assert.That(clone.AwakeCount, Is.Zero);
            Assert.That(clone.EnableCount, Is.Zero);

            var parent = NewObject("Destination").transform;
            parent.position = new Vector3(-1, 1, 0);
            var targetPosition = new Vector3(20, 5, 1);
            var targetRotation = Quaternion.Euler(0, 40, 0);
            Assert.That(manager.Rent<PoolCallbackProbe>(prefab, out var first, targetPosition, targetRotation, parent), Is.SameAs(clone));
            Assert.That(clone.AwakeCount, Is.EqualTo(1));
            Assert.That(clone.EnableCount, Is.EqualTo(1));
            Assert.That(clone.PositionOnRent, Is.EqualTo(targetPosition));
            Assert.That(clone.PositionOnEnable, Is.EqualTo(targetPosition));
            Assert.That(Quaternion.Angle(clone.RotationOnEnable, targetRotation), Is.LessThan(0.01f));
            Assert.That(clone.ParentOnEnable, Is.SameAs(parent));

            clone.transform.localScale = Vector3.one;
            Assert.That(manager.Return(first), Is.True);
            Assert.That(manager.Rent(prefab, out var second), Is.SameAs(clone.gameObject));
            Assert.That(clone.EnableCount, Is.EqualTo(2));
            Assert.That(clone.PositionOnEnable, Is.EqualTo(prefab.transform.position));
            Assert.That(Quaternion.Angle(clone.RotationOnEnable, prefab.transform.rotation), Is.LessThan(0.01f));
            Assert.That(clone.LocalScaleOnEnable, Is.EqualTo(prefab.transform.localScale));
            Assert.That(manager.Return(second), Is.True);
        }

        [Test]
        public void AnOldLeaseCannotReturnAReusedInstanceOrAnInstanceFromAnotherPool()
        {
            var prefab = NewPrefab();
            var pool = new GameObjectPool(prefab, NewObject("Pool").transform);
            var otherPool = new GameObjectPool(prefab, NewObject("Other pool").transform);
            var obj = pool.Rent(out var first);
            Assert.That(pool.Return(first), Is.True);
            Assert.That(pool.Rent(out var second), Is.SameAs(obj));

            Assert.That(pool.Return(first), Is.False);
            Assert.That(otherPool.Return(second), Is.False);
            Assert.That(obj.activeInHierarchy, Is.True);
            Assert.That(pool.ActiveCount, Is.EqualTo(1));
            Assert.That(pool.Return(second), Is.True);
            Assert.That(pool.Return(second), Is.False);
            Assert.That(pool.InactiveCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DestroyedInstancesAreSkippedAndRemovedFromCounts()
        {
            var prefab = NewPrefab();
            var root = NewObject("Pool");
            var pool = new GameObjectPool(prefab, root.transform);
            pool.Prewarm(1);
            var idle = root.GetComponentInChildren<PoolCallbackProbe>(true).gameObject;
            Object.Destroy(idle);
            yield return null;

            var active = pool.Rent(out var lease);
            Assert.That(active, Is.Not.Null.And.Not.SameAs(idle));
            Object.Destroy(active);
            yield return null;
            Assert.That(pool.ActiveCount, Is.Zero);
            Assert.That(pool.Return(lease), Is.False);

            root.SetActive(false);
            var neverEnabled = pool.Rent(out var inactiveHierarchyLease);
            Assert.That(neverEnabled.activeInHierarchy, Is.False);
            Object.Destroy(neverEnabled);
            yield return null;
            Assert.That(pool.ActiveCount, Is.Zero);
            Assert.That(pool.Return(inactiveHierarchyLease), Is.False);

            pool.Prewarm(1);
            var discarded = root.GetComponentInChildren<PoolCallbackProbe>(true).gameObject;
            Object.Destroy(discarded);
            yield return null;
            pool.Clear();
            Assert.That(pool.TotalCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CallbackFailuresDestroyTheInstanceAndKeepThePoolUsable()
        {
            var prefab = NewPrefab();
            var prefabProbe = prefab.GetComponent<PoolCallbackProbe>();
            var root = NewObject("Pool");
            var pool = new GameObjectPool(prefab, root.transform);

            prefabProbe.Failure = nameof(IPoolable.OnPoolCreate);
            ExpectCallbackFailure(prefabProbe.Failure);
            pool.Prewarm(1);
            Assert.That(pool.TotalCount, Is.Zero);

            prefabProbe.Failure = nameof(IPoolable.OnPoolRent);
            ExpectCallbackFailure(prefabProbe.Failure);
            Assert.That(pool.Rent(out var failedLease), Is.Null);
            Assert.That(pool.Return(failedLease), Is.False);

            prefabProbe.Failure = null;
            var active = pool.Rent(out var lease);
            var activeProbe = active.GetComponent<PoolCallbackProbe>();
            activeProbe.Failure = nameof(IPoolable.OnPoolReturn);
            ExpectCallbackFailure(activeProbe.Failure);
            Assert.That(pool.Return(lease), Is.False);
            Assert.That(pool.TotalCount, Is.Zero);
            yield return null;
            Assert.That(root.GetComponentsInChildren<PoolCallbackProbe>(true), Is.Empty);

            pool.Prewarm(2);
            var clones = root.GetComponentsInChildren<PoolCallbackProbe>(true);
            clones[0].Failure = nameof(IPoolable.OnPoolDestroy);
            ExpectCallbackFailure(clones[0].Failure);
            pool.Clear();
            yield return null;
            Assert.That(clones[0] == null && clones[1] == null, Is.True);
            Assert.That(pool.TotalCount, Is.Zero);
            Assert.That(pool.Rent(out var next), Is.Not.Null);
            Assert.That(pool.Return(next), Is.True);
        }

        private static void ExpectCallbackFailure(string callback)
        {
            LogAssert.Expect(LogType.Exception, new Regex($"Test failure in {callback}"));
        }

        private GameObject NewPrefab(string name = "Prefab")
        {
            var obj = NewObject(name);
            obj.AddComponent<PoolCallbackProbe>();
            return obj;
        }

        private GameObject NewObject(string name)
        {
            GameObject obj = new(name);
            _roots.Add(obj);
            return obj;
        }

        private ObjectPoolManager NewManager(params GameObject[] prefabs)
        {
            var root = NewObject("Object pool manager");
            root.SetActive(false);
            var manager = root.AddComponent<ObjectPoolManager>();
            var field = typeof(ObjectPoolManager).GetField("_prefabs", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(manager, new List<GameObject>(prefabs));
            root.SetActive(true);
            return manager;
        }
    }
}
