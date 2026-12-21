#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace DeepForestLabs.DependencyInjection
{
    [TestFixture]
    public sealed class GameObjectManagerPrewarmTests
    {
        private const int FrameLimit = 600;

        private sealed class PrefabRef : GameObjectAssetRef
        {
            public PrefabRef() : base(AssetRefMode.Resources, "Test/Prewarm", string.Empty)
            {
            }
        }

        private CancellationTokenSource _cts = default!;
        private GameObject _root = default!;
        private GameObject _prefab = default!;
        private Container _container = default!;
        private GameObjectManager _manager = default!;

        [SetUp]
        public void SetUp()
        {
            _cts = new CancellationTokenSource();
            _root = new GameObject("PrewarmRoot");
            _prefab = new GameObject("PrewarmPrefab");
            _container = new Container("Prewarm", _root, _cts.Token);
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();
            _cts.Cancel();
            _cts.Dispose();
            UnityEngine.Object.DestroyImmediate(_prefab);
            UnityEngine.Object.DestroyImmediate(_root);
        }

        [TestCase(5, 0, 0, 0, 5)]
        [TestCase(5, 2, 1, 0, 2)]
        [TestCase(5, 5, 0, 0, 0)]
        [TestCase(5, 0, 7, 0, 0)]
        [TestCase(5, 0, 0, 3, 3)]
        [TestCase(5, 3, 0, 3, 0)]
        [TestCase(5, 1, 3, 3, 1)]
        [TestCase(0, 0, 0, 0, 0)]
        public void PrewarmShortfall_CountsPooledAndCheckedOut(
            int count, int pooled, int checkedOut, int maxPool, int expected)
        {
            Create(GameObjectManagerOptions.OnDemand);
            Assert.AreEqual(expected, GameObjectManager.PrewarmShortfall(count, pooled, checkedOut, maxPool));
        }

        // The steps are driven by hand: an unfocused Editor barely advances Time.frameCount in edit mode, so waiting
        // on UniTask.NextFrame here would time out.
        [Test]
        public void PrewarmStep_CreatesOneInactiveInstance_UntilTheCountIsMet()
        {
            Create(GameObjectManagerOptions.OnDemand);
            for (int made = 1; made <= 3; made++)
            {
                Assert.IsTrue(_manager.PrewarmStep(3));
                Assert.AreEqual(made, Pooled.Count);
            }

            Assert.IsFalse(_manager.PrewarmStep(3));
            Assert.AreEqual(3, Pooled.Count);
            foreach (GameObject instance in Pooled)
            {
                Assert.IsFalse(instance.activeSelf);
                Assert.AreSame(_root.transform, instance.transform.parent);
            }
        }

        [Test]
        public void Prewarm_CreatesOnlyOneInstanceOnTheCallingFrame()
        {
            Create(GameObjectManagerOptions.OnDemand);
            UniTask task = _manager.Prewarm(3, _cts.Token);
            Assert.AreEqual(1, Pooled.Count);
            Assert.AreEqual(UniTaskStatus.Pending, task.Status);
        }

        [Test]
        public void Prewarm_CountsCheckedOut_AndCheckoutReusesThePool()
        {
            Create(GameObjectManagerOptions.OnDemand);
            using var checkout = new CancellationTokenSource();
            GameObject first = _manager.Checkout(checkout.Token).GetAwaiter().GetResult();

            Assert.IsTrue(_manager.PrewarmStep(2));
            Assert.IsFalse(_manager.PrewarmStep(2), "One is checked out, so one more makes two");
            Assert.AreEqual(1, Pooled.Count);

            GameObject warmed = Pooled.Peek();
            GameObject second = _manager.Checkout(checkout.Token).GetAwaiter().GetResult();
            Assert.AreSame(warmed, second);
            Assert.AreNotSame(first, second);
            Assert.IsTrue(second.activeSelf);
            Assert.AreEqual(0, Pooled.Count);

            checkout.Cancel();
            Assert.AreEqual(2, Pooled.Count);
            UniTask again = _manager.Prewarm(2, _cts.Token);
            Assert.IsTrue(again.Status.IsCompletedSuccessfully(), "Already warm: nothing to wait for");
            Assert.AreEqual(2, Pooled.Count);
        }

        [UnityTest]
        public IEnumerator Prewarm_StopsWhenTheTokenIsCancelled()
        {
            Create(GameObjectManagerOptions.OnDemand);
            using var warm = new CancellationTokenSource();
            UniTask task = _manager.Prewarm(50, warm.Token);
            warm.Cancel();
            yield return Complete(task);

            Assert.AreEqual(UniTaskStatus.Canceled, task.Status);
            Assert.Less(Pooled.Count, 50);
        }

        [Test]
        public void Prewarm_WithUseCreate_MakesNoInstances()
        {
            Create(GameObjectManagerOptions.LegacyInstancePool);
            Assert.IsTrue(_manager.Prewarm(3, _cts.Token).Status.IsCompletedSuccessfully());
            Assert.AreEqual(0, Pooled.Count);
        }

        private void Create(GameObjectManagerOptions options)
        {
            _manager = new GameObjectManager(_container, new PrefabRef(), options);
            _manager.Push(_cts.Token);
            // Stands in for a finished load, so the tests need no Resources asset.
            Field("_prefab").SetValue(_manager, _prefab);
        }

        private Queue<GameObject> Pooled => (Queue<GameObject>)Field("_pooled").GetValue(_manager);

        private static FieldInfo Field(string name) =>
            typeof(GameObjectManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(nameof(GameObjectManager), name);

        private static IEnumerator Complete(UniTask task)
        {
            for (int i = 0; i < FrameLimit && !task.Status.IsCompleted(); i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }

            Assert.IsTrue(task.Status.IsCompleted(), "Prewarm did not finish");
        }
    }
}
#nullable disable
