#if UNITY_EDITOR
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Injectors.Factories;
using EgorLin.DIsolated.Injectors.Providers;
using UnityEditor;

namespace EgorLin.DIsolated.LifeCycle.Runners
{
	[InitializeOnLoad]
	public static class RunnerLifeCycleEditorMode
	{
		static RunnerLifeCycleEditorMode()
		{
			RunnerLifeCycleDiContainer.RegisterPlayerLoop();
			EditorApplication.playModeStateChanged += OnPlayModeChanged;
		}

		private static void OnPlayModeChanged(PlayModeStateChange state)
		{
			if (state == PlayModeStateChange.ExitingPlayMode)
			{
				RunnerLifeCycleDiContainer.ClearAll();
				ProviderInfoConstructorInjection.Clear();
				ExtensionsEnumerable.Clear();
				FactoryConstructorDependencies.Clear();
				BindingDescriptorCache.Reset();
				CodeGenDiagnostics.Clear();
				ResolutionCycleGuard.Reset();
			}
		}
	}
}
#endif
