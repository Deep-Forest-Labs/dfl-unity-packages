#nullable enable
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DeepForestLabs.DependencyInjection
{
    /// <summary>
    /// A lookup that finds nothing stops at the main container, also when the static root is unset, as it is while the
    /// main scope cancels. Before the fix each of these recursed until the stack overflowed.
    /// </summary>
    [TestFixture]
    public sealed class ContainerRootWalkTests
    {
        private interface IMissing
        {
        }

        private CancellationTokenSource _cts = default!;
        private GameObject _root = default!;
        private Container _main = default!;
        private Container _child = default!;

        [SetUp]
        public void SetUp()
        {
            _cts = new CancellationTokenSource();
            _root = new GameObject("RootWalk");
            // Built without CreateMain, so nothing sets the static root for this chain.
            _main = new Container("Main", _root, _cts.Token);
            _child = new Container("Child", _main);
        }

        [TearDown]
        public void TearDown()
        {
            _cts.Cancel();
            _cts.Dispose();
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void TryGet_Missing_IsFalse()
        {
            Assert.IsFalse(_child.TryGet(out IMissing? _));
            Assert.IsFalse(_main.TryGet(out IMissing? _));
        }

        [Test]
        public void TryGet_Missing_AfterCancel_IsFalse()
        {
            _cts.Cancel();
            Assert.IsFalse(_child.TryGet(out IMissing? _));
        }

        [Test]
        public void Get_Missing_Throws() => Assert.Throws<DiException>(() => _child.Get<IMissing>());

        [UnityTest]
        public IEnumerator Create_Missing_Throws() => UniTask.ToCoroutine(async () =>
        {
            DiException? thrown = null;
            try
            {
                await _child.Create<IMissing>(CancellationToken.None);
            }
            catch (DiException e)
            {
                thrown = e;
            }

            Assert.IsNotNull(thrown);
        });

        [Test]
        public void Get_FromTheMainContainer_StillResolves() =>
            Assert.AreSame(_root, _child.Get<GameObject>());
    }
}
#nullable disable
