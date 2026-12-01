using System;
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Installers;
using EgorLin.DIsolated.LifeCycle;

namespace EgorLin.DIsolated.Tests.Fixtures
{
    public sealed class TestInstaller : Installer<TestInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<A, IA>();
        }
    }

    public sealed class TestInstallerWithDep : Installer<TestInstallerWithDep, TestDependency>
    {
        public TestDependency Dependency { get; private set; }

        public override void Pass(TestDependency dependency) => Dependency = dependency;

        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindInstance(Dependency, typeof(TestDependency));
        }
    }

    public sealed class TestIsolatedInstaller : InstallerIsolated<TestIsolatedInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<Bar, IBar>();
            diContainer.BindSingleton<TestBootstrap, IBootstrap>();
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
            diContainer.BindSingleton<Foo, IFoo>();
        }
    }

    public sealed class OuterFlowInstaller : InstallerIsolated<OuterFlowInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<OuterService, IOuterService>();
            MidGameplayInstaller.Install(diContainer);
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
            diContainer.BindSingleton<Foo, IFoo>();
            var resolvedFromParent = diContainer.Resolve<IOuterService>();
            diContainer.BindInstance(new ParentResolvedBox(resolvedFromParent));
            LeafCheatsInstaller.Install(diContainer);
        }
    }

    public sealed class MidGameplayInstaller : InstallerIsolated<MidGameplayInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<MidService, IMidService>();
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
            TestInstaller.Install(diContainer);
        }
    }

    public sealed class LeafCheatsInstaller : InstallerIsolated<LeafCheatsInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<LeafService, ILeafService>();
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
            diContainer.BindSingleton<Bar, IBar>();
        }
    }

    public sealed class MultiContractLifecycleInstaller : InstallerIsolated<MultiContractLifecycleInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<MultiContractLifecycleService, IBar, ITickable, IDisposable>();
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
        }
    }

    public sealed class AutoDiscoveredInstaller : Installer<AutoDiscoveredInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<A, IA>();
        }
    }

    public sealed class AutoDiscoveredIsolatedInstaller : InstallerIsolated<AutoDiscoveredIsolatedInstaller>
    {
        public override void InstallBindings(DiContainer diContainer)
        {
            diContainer.BindSingleton<B, IB>();
        }

        public override void InstallIsolated(DiContainer diContainer)
        {
        }
    }

    public static class ClosedGenericBindExtensions
    {
        [GenerateClosedGeneric(typeof(GenericItem<>))]
        public static void BindGenericItem<T>(this DiContainer container)
        {
            container.BindSingleton(typeof(GenericItem<>).MakeGenericType(typeof(T)));
        }
    }
}
