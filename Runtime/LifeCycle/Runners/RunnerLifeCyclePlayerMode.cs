using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Injectors.Factories;
using EgorLin.DIsolated.Injectors.Providers;
using UnityEngine;

namespace EgorLin.DIsolated.LifeCycle.Runners
{
	public static class RunnerLifeCyclePlayerMode
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
		public static void Run()
		{
			RunnerLifeCycleDiContainer.RegisterPlayerLoop();
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics()
		{
			RunnerLifeCycleDiContainer.ClearAll();
			ProviderInfoConstructorInjection.Clear();
			ExtensionsEnumerable.Clear();
			FactoryConstructorDependencies.Clear();
			BindingDescriptorCache.Reset();
			CodeGenDiagnostics.Clear();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			ResolutionCycleGuard.Reset();
#endif
		}
	}
}
