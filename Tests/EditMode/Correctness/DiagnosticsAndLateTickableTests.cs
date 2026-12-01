using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Injectors.Exceptions;
using EgorLin.DIsolated.Installers;
using EgorLin.DIsolated.LifeCycle;
using EgorLin.DIsolated.LifeCycle.Runners;
using EgorLin.DIsolated.Tests.Fixtures;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EgorLin.DIsolated.Tests
{
    public class DiagnosticsAndLateTickableTests
    {
        private sealed class MultiContractLateInstaller : InstallerIsolated<MultiContractLateInstaller>
        {
            public override void InstallBindings(DiContainer diContainer)
            {
                diContainer.BindSingleton<MultiContractLateTickableService, IBar, ILateTickable, IDisposable>();
            }

            public override void InstallIsolated(DiContainer diContainer)
            {
            }
        }

        private sealed class BrokenNestedIsolatedInstaller : InstallerIsolated<BrokenNestedIsolatedInstaller>
        {
            public override void InstallBindings(DiContainer diContainer)
            {
                diContainer.BindSingleton<A, IA>();
            }

            public override void InstallIsolated(DiContainer diContainer)
            {
                diContainer.BindSingleton<UnregisteredDepConsumer>();
            }
        }

        [SetUp]
        public void SetUp()
        {
            RunnerLifeCycleDiContainer.ClearAll();
            GeneratedConstructorDiscovery.Enabled = true;
            CodeGenDiagnostics.Clear();
            CodeGenDiagnostics.LogReflectionFallbacks = false;
        }

        [TearDown]
        public void TearDown()
        {
            RunnerLifeCycleDiContainer.ClearAll();
            GeneratedConstructorDiscovery.Enabled = true;
            CodeGenDiagnostics.Clear();
            CodeGenDiagnostics.LogReflectionFallbacks = false;
        }

        [Test]
        public void LateTickable_RunsOnPumpLate_StopsAfterDispose_AndIsSkippedOnReExport()
        {
            var root = new DiContainer();
            InstallerIsolated<MultiContractLateInstaller>.Install(root);
            root.Build();

            Assert.IsFalse(root.TryResolve<ILateTickable>(out _));

            var service = (MultiContractLateTickableService)root.Resolve<IBar>();

            LifecyclePump.Pump();
            LifecyclePump.PumpLate();
            LifecyclePump.PumpLate();

            Assert.AreEqual(2, service.LateTickCount);

            RunnerLifeCycleDiContainer.ClearAll();
            LifecyclePump.PumpLate();
            Assert.AreEqual(2, service.LateTickCount);

            var direct = new DiContainer();
            var late = new TestLateTickable();
            direct.BindInstance<ILateTickable>(late);
            direct.Build();

            LifecyclePump.Pump();
            LifecyclePump.PumpLate();
            Assert.AreEqual(1, late.LateTickCount);

            direct.Dispose();
            LifecyclePump.Pump();
            LifecyclePump.PumpLate();
            Assert.AreEqual(1, late.LateTickCount);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CircularDependency_2Node_ThrowsWithChain(bool generatedEnabled)
        {
            GeneratedConstructorDiscovery.Enabled = generatedEnabled;

            var container = new DiContainer();
            container.BindTransient<CycleA>();
            container.BindTransient<CycleB>();

            var ex = Assert.Throws<ExceptionCircularDependency>(() => container.Resolve<CycleA>());
            CollectionAssert.AreEqual(new[] { typeof(CycleA), typeof(CycleB), typeof(CycleA) }, ex.Chain);
            StringAssert.Contains("CycleA -> CycleB -> CycleA", ex.Message);
        }

        [Test]
        public void CircularDependency_3Node_ThrowsWithChain()
        {
            var container = new DiContainer();
            container.BindSingleton<Cycle3A>();
            container.BindSingleton<Cycle3B>();
            container.BindSingleton<Cycle3C>();

            var ex = Assert.Throws<ExceptionCircularDependency>(() => container.Resolve<Cycle3A>());
            CollectionAssert.AreEqual(
                new[] { typeof(Cycle3A), typeof(Cycle3B), typeof(Cycle3C), typeof(Cycle3A) },
                ex.Chain);
        }

        [Test]
        public void CircularDependency_MultiContractSelfCycle_Throws()
        {
            var container = new DiContainer();
            container.BindSingleton<SelfCycleMulti, IBar, IFoo>();

            var ex = Assert.Throws<ExceptionCircularDependency>(() => container.Resolve<IBar>());
            CollectionAssert.AreEqual(new[] { typeof(SelfCycleMulti), typeof(SelfCycleMulti) }, ex.Chain);
        }

        [Test]
        public void DiamondDependency_DoesNotTriggerCircularDetection()
        {
            var container = new DiContainer();
            container.BindSingleton<A, IA>();
            container.BindTransient<B, IB>();
            container.BindTransient<C, IC>();
            container.BindTransient<D, ID>();

            var d = container.Resolve<ID>();
            Assert.IsNotNull(d);
        }

        [Test]
        public void NonGenericBind_Validation_CatchesSwappedOrInvalidContracts()
        {
            var container = new DiContainer();

            Assert.Throws<ArgumentException>(() => container.BindSingleton(typeof(IA), typeof(A)));
            Assert.Throws<ArgumentException>(() => container.BindSingleton(typeof(A), typeof(IBar)));
            Assert.Throws<ArgumentException>(() => container.BindSingleton(typeof(IA)));
            Assert.Throws<ArgumentException>(() => container.BindInstance(new A(), typeof(IBar)));

            container.BindInstance(null, typeof(IBar));
            Assert.IsNull(container.Resolve<IBar>());
        }

        [Test]
        public void CrossThreadAccess_ThrowsInvalidOperationException()
        {
            var container = new DiContainer();
            container.BindSingleton<A, IA>();
            container.Build();

            var ex = Assert.Throws<AggregateException>(() => Task.Run(() => container.Resolve<IA>()).Wait());
            Assert.IsInstanceOf<InvalidOperationException>(ex.InnerException);
        }

        [Test]
        public void Validate_PassesOnValidGraph_AndCatchesMissingOrCyclicDependencies()
        {
            var valid = new DiContainer();
            valid.BindSingleton<A, IA>();
            valid.BindSingleton<B, IB>();
            valid.Build();
            Assert.DoesNotThrow(() => valid.Validate());

            var missingNested = new DiContainer();
            InstallerIsolated<BrokenNestedIsolatedInstaller>.Install(missingNested);
            missingNested.Build();
            var missingEx = Assert.Throws<InvalidOperationException>(() => missingNested.Validate());
            StringAssert.Contains("UnregisteredDepConsumer", missingEx.Message);
            StringAssert.Contains("INotRegistered", missingEx.Message);

            var cyclic = new DiContainer();
            cyclic.BindSingleton<Cycle3A>();
            cyclic.BindSingleton<Cycle3B>();
            cyclic.BindSingleton<Cycle3C>();
            var cyclicEx = Assert.Throws<InvalidOperationException>(() => cyclic.Validate());
            StringAssert.Contains("Circular dependency", cyclicEx.Message);
            StringAssert.Contains("Cycle3A", cyclicEx.Message);
        }

        [Test]
        public void Warnings_EmittedForTransientLifecycle_AndUseAfterDispose()
        {
            var container = new DiContainer();

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Transient"));
            container.BindTransient<TestTickable, ITickable>();

            container.BindSingleton<A, IA>();
            container.Build();
            container.Dispose();
            LifecyclePump.Pump();

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("disposed"));
            Assert.IsFalse(container.TryResolve<IA>(out _));
        }

        [Test]
        public void CodeGenDiagnostics_RecordsReflectionFallbackTypes()
        {
            var container = new DiContainer();
            container.BindSingleton<A, IA>();
            container.BindTransient(ReflectionOnlyTypes.Service);

            var resolved = container.Resolve(ReflectionOnlyTypes.Service);
            Assert.IsNotNull(resolved);
            CollectionAssert.Contains(CodeGenDiagnostics.ReflectionFallbackTypes.ToArray(), ReflectionOnlyTypes.Service);

            CodeGenDiagnostics.Clear();
            CollectionAssert.IsEmpty(CodeGenDiagnostics.ReflectionFallbackTypes);
        }
    }
}
