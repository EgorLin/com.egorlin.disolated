using System;
using System.Collections.Generic;
using System.Linq;
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Installers;
using EgorLin.DIsolated.LifeCycle;
using EgorLin.DIsolated.LifeCycle.Runners;
using EgorLin.DIsolated.Tests.Fixtures;
using NUnit.Framework;

namespace EgorLin.DIsolated.Tests
{
    public class DiContainerFaDStyleTests
    {
        [SetUp]
        public void SetUp()
        {
            RunnerLifeCycleDiContainer.ClearAll();
            GeneratedConstructorDiscovery.Enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            RunnerLifeCycleDiContainer.ClearAll();
            GeneratedConstructorDiscovery.Enabled = true;
        }

        [Test]
        public void NestedInstallerIsolated_ForwardsPublicTransitively_AndHidesPrivate()
        {
            var root = new DiContainer();
            var outerChild = InstallerIsolated<OuterFlowInstaller>.Install(root, true);
            root.Build();

            Assert.IsInstanceOf<OuterService>(root.Resolve<IOuterService>());
            Assert.IsInstanceOf<MidService>(root.Resolve<IMidService>());
            Assert.IsFalse(root.TryResolve<ILeafService>(out _));
            Assert.IsFalse(root.TryResolve<IFoo>(out _));
            Assert.IsFalse(root.TryResolve<ParentResolvedBox>(out _));

            Assert.IsInstanceOf<LeafService>(outerChild.Resolve<ILeafService>());
            Assert.IsFalse(outerChild.TryResolve<IBar>(out _));
            Assert.IsFalse(outerChild.TryResolve<IA>(out _));
            Assert.AreSame(root.Resolve<IOuterService>(), outerChild.Resolve<ParentResolvedBox>().Outer);
        }

        [Test]
        public void MultiContractLifecycle_InInstallerIsolated_SharesSingletonWithLifecycleRunner()
        {
            var root = new DiContainer();
            InstallerIsolated<MultiContractLifecycleInstaller>.Install(root);
            root.Build();

            Assert.IsFalse(root.TryResolve<ITickable>(out _));
            Assert.IsFalse(root.TryResolve<IDisposable>(out _));

            var service = (MultiContractLifecycleService)root.Resolve<IBar>();

            LifecyclePump.Pump();
            LifecyclePump.Pump();

            Assert.AreEqual(2, service.TickCount);
            Assert.AreEqual(0, service.DisposeCount);

            RunnerLifeCycleDiContainer.ClearAll();
        }

        [Test]
        public void InstallerIsolated_ReExportFalse_ReturnsChildHandleWithoutPollutingOuter()
        {
            var root = new DiContainer();
            root.BindSingleton<A, IA>();

            var child = InstallerIsolated<TestIsolatedInstaller>.Install(root, false);

            Assert.IsFalse(root.TryResolve<IBar>(out _));
            Assert.IsInstanceOf<Bar>(child.Resolve<IBar>());
            Assert.IsInstanceOf<Foo>(child.Resolve<IFoo>());
            Assert.IsInstanceOf<A>(child.Resolve<IA>());
        }

        [Test]
        public void Clear_AndRebuild_ResetsSelfDuplicatesAndInvalidatesForwarded()
        {
            var owner = new DiContainer();
            owner.BindSingleton<Bar, IBar>();
            owner.BindSingleton<Foo, IFoo>();

            var outer = new DiContainer();
            owner.CopyBindingsTo(outer, true);
            owner.Build();

            Assert.IsInstanceOf<Bar>(outer.Resolve<IBar>());

            owner.Clear();

            Assert.Throws<InvalidOperationException>(() => outer.Resolve<IBar>());
            Assert.IsTrue(outer.TryResolve<IEnumerable<IBar>>(out var emptyList));
            CollectionAssert.IsEmpty(emptyList);

            owner.BindSingleton<Bar, IBar>();
            owner.Build();

            Assert.IsInstanceOf<Bar>(owner.Resolve<IBar>());
            Assert.AreSame(owner, owner.Resolve<IObjectResolver>());
        }

        [Test]
        public void ManyBindings_AndDuplicatesAcrossRehash_PreserveLastWinsAndEnumerableOrder()
        {
            var container = new DiContainer();
            container.Reserve(8);

            for (var i = 0; i < Markers.All.Length; i++)
            {
                container.BindTransient(typeof(GenericItem<>).MakeGenericType(Markers.All[i]));
            }

            var log = new List<int>();
            for (var i = 0; i < 32; i++)
            {
                container.BindInstance<IItem>(new ItemWithId(i));
            }

            Assert.AreEqual(31, ((ItemWithId)container.Resolve<IItem>()).Id);

            var allItems = container.Resolve<IEnumerable<IItem>>().ToArray();
            Assert.AreEqual(32, allItems.Length);
            for (var i = 0; i < 32; i++)
            {
                Assert.AreEqual(i, ((ItemWithId)allItems[i]).Id);
            }

            for (var i = 0; i < Markers.All.Length; i++)
            {
                var item = container.Resolve(typeof(GenericItem<>).MakeGenericType(Markers.All[i]));
                Assert.IsNotNull(item);
            }

            container.Clear();
            Assert.IsFalse(container.TryResolve<IItem>(out _));

            container.BindInstance<IItem>(new ItemWithId(99));
            Assert.AreEqual(99, ((ItemWithId)container.Resolve<IItem>()).Id);
            GC.KeepAlive(log);
        }

        [Test]
        public void Enumerable_SupportsValueTypes_AndSelfAfterBuild()
        {
            var container = new DiContainer();
            container.BindInstance(new PlainStruct { Value = 1 }, typeof(PlainStruct));
            container.BindInstance(new PlainStruct { Value = 2 }, typeof(PlainStruct));
            container.Build();

            var structs = container.Resolve<IEnumerable<PlainStruct>>().ToArray();
            Assert.AreEqual(2, structs.Length);
            Assert.AreEqual(1, structs[0].Value);
            Assert.AreEqual(2, structs[1].Value);

            var resolvers = container.Resolve<IEnumerable<IObjectResolver>>().ToArray();
            Assert.AreEqual(1, resolvers.Length);
            Assert.AreSame(container, resolvers[0]);
        }

        [Test]
        public void LifecycleFastSkip_AndPostBuildRegistration_WorkCorrectly()
        {
            var nonLifecycle = new DiContainer();
            nonLifecycle.BindSingleton<A, IA>();
            nonLifecycle.Build();
            LifecyclePump.Pump();
            nonLifecycle.Dispose();
            Assert.IsFalse(nonLifecycle.TryResolve<IA>(out _));

            var postBuild = new DiContainer();
            postBuild.Build();
            var tickable = new TestTickable();
            postBuild.BindInstance<ITickable>(tickable);

            LifecyclePump.Pump();
            LifecyclePump.Pump();
            Assert.AreEqual(2, tickable.TickCount);

            postBuild.Dispose();
            LifecyclePump.Pump();
            var ticksAfterDisposal = tickable.TickCount;
            LifecyclePump.Pump();
            LifecyclePump.Pump();
            Assert.AreEqual(ticksAfterDisposal, tickable.TickCount);
        }

        [Test]
        public void CodeGen_AutoDiscoversInstallers_AndClosedGenerics()
        {
            Assert.IsTrue(GeneratedConstructorDiscovery.TryGet(typeof(AutoDiscoveredInstaller), out _));
            Assert.IsTrue(GeneratedConstructorDiscovery.TryGet(typeof(AutoDiscoveredIsolatedInstaller), out _));

            var container = new DiContainer();
            container.BindGenericItem<ClosedGenericMarker>();

            Assert.IsTrue(GeneratedConstructorDiscovery.TryGet(typeof(GenericItem<ClosedGenericMarker>), out _));
            Assert.IsNotNull(container.Resolve<GenericItem<ClosedGenericMarker>>());
        }

        [Test]
        public void CodeGenToggle_SwitchesWarmContainerBetweenGeneratedAndReflection()
        {
            var container = new DiContainer();
            container.BindTransient<B>();
            container.BindSingleton<A, IA>();

            GeneratedConstructorDiscovery.Enabled = true;
            var gen1 = container.Resolve<B>();
            Assert.IsNotNull(gen1.A);

            GeneratedConstructorDiscovery.Enabled = false;
            var ref1 = container.Resolve<B>();
            Assert.IsNotNull(ref1.A);
            Assert.AreNotSame(gen1, ref1);

            GeneratedConstructorDiscovery.Enabled = true;
            var gen2 = container.Resolve<B>();
            Assert.IsNotNull(gen2.A);
        }

        private sealed class ItemWithId : IItem
        {
            public int Id { get; }

            public ItemWithId(int id) => Id = id;
        }
    }
}
