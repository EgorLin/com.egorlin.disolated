using System;
using System.Linq;
using EgorLin.DIsolated.Collections;
using EgorLin.DIsolated.Core;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace EgorLin.DIsolated.LifeCycle.Runners
{
	public static class RunnerLifeCycleDiContainer
	{
		private static readonly FastList<DiContainer> _containersNew = new();
		private static readonly FastList<DiContainer> _containersRemove = new();
		private static readonly FastList<NodeDiContainer> _infoLifeCycles = new();
		private static readonly FastList<NodeDiContainer> _tickableNodes = new();
		private static readonly FastList<NodeDiContainer> _lateTickableNodes = new();

		private struct LateTickSystem
		{
		}

		public static void RegisterPlayerLoop()
		{
			var currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();

			UpdateLoop(ref currentPlayerLoop);

			PlayerLoop.SetPlayerLoop(currentPlayerLoop);
		}

		public static void AddContainer(DiContainer diContainer)
		{
			_containersNew.Add(diContainer);
		}

		public static void RemoveContainer(DiContainer diContainer)
		{
			_containersRemove.Add(diContainer);
		}

		public static void ClearAll()
		{
			_containersNew.Clear();
			_containersRemove.Clear();
			_infoLifeCycles.Clear();
			_tickableNodes.Clear();
			_lateTickableNodes.Clear();
		}

		private static bool ContainsSystem(PlayerLoopSystem[] systems, Type type)
		{
			if (systems == null)
			{
				return false;
			}

			for (int i = 0; i < systems.Length; i++)
			{
				if (systems[i].type == type)
				{
					return true;
				}
			}

			return false;
		}

		private static void UpdateLoop(ref PlayerLoopSystem currentPlayerLoop)
		{
			var registeredUpdate = false;
			var registeredLateUpdate = false;

			for (int i = 0; i < currentPlayerLoop.subSystemList.Length; i++)
			{
				var subSystem = currentPlayerLoop.subSystemList[i];

				if (subSystem.type == typeof(Update))
				{
					if (!ContainsSystem(subSystem.subSystemList, typeof(RunnerLifeCycleDiContainer)))
					{
						var list = subSystem.subSystemList.ToList();
						list.Add(new PlayerLoopSystem
						{
							type = typeof(RunnerLifeCycleDiContainer),
							updateDelegate = Update
						});
						subSystem.subSystemList = list.ToArray();
						currentPlayerLoop.subSystemList[i] = subSystem;
					}

					registeredUpdate = true;
				}
				else if (subSystem.type == typeof(PreLateUpdate))
				{
					if (!ContainsSystem(subSystem.subSystemList, typeof(LateTickSystem)))
					{
						var list = subSystem.subSystemList.ToList();
						list.Add(new PlayerLoopSystem
						{
							type = typeof(LateTickSystem),
							updateDelegate = LateUpdate
						});
						subSystem.subSystemList = list.ToArray();
						currentPlayerLoop.subSystemList[i] = subSystem;
					}

					registeredLateUpdate = true;
				}

				if (registeredUpdate && registeredLateUpdate)
				{
					return;
				}
			}
		}

		private static void Update()
		{
			SetupContainers();

			RunTickables();

			RemoveContainers();
		}

		private static void LateUpdate()
		{
			RunLateTickables();
		}

		private static void SetupContainers()
		{
			foreach (var newContainer in _containersNew)
			{
				RunBootstraps(newContainer);
				AddInfo(newContainer);
			}

			_containersNew.Clear();
		}

		private static void RemoveContainers()
		{
			foreach (var diContainer in _containersRemove)
			{
				NodeDiContainer itemToRemove = null;

				foreach (var infoLifeCycleDi in _infoLifeCycles)
				{
					if (infoLifeCycleDi.DiContainer == diContainer)
					{
						itemToRemove = infoLifeCycleDi;
						break;
					}
				}

				if (itemToRemove == null)
				{
					diContainer.ClearFromRunner();
					continue;
				}

				for (int index = itemToRemove.Disposables.Length - 1; index >= 0; index--)
				{
					itemToRemove.Disposables[index].Dispose();
				}

				itemToRemove.DiContainer.ClearFromRunner();

				_infoLifeCycles.Remove(itemToRemove);

				if (itemToRemove.Tickables.Length > 0)
				{
					_tickableNodes.Remove(itemToRemove);
				}

				if (itemToRemove.LateTickables.Length > 0)
				{
					_lateTickableNodes.Remove(itemToRemove);
				}
			}

			_containersRemove.Clear();
		}

		private static void AddInfo(DiContainer newContainer)
		{
			var hasTickables = newContainer.TryResolveArray<ITickable>(out var tickables) && tickables.Length > 0;
			var hasLateTickables = newContainer.TryResolveArray<ILateTickable>(out var lateTickables) && lateTickables.Length > 0;
			var hasDisposables = newContainer.TryResolveArray<IDisposable>(out var disposables) && disposables.Length > 0;

			if (!hasTickables && !hasLateTickables && !hasDisposables)
			{
				return;
			}

			var infoLifeCycleDi = new NodeDiContainer
			{
				DiContainer = newContainer,
				Tickables = hasTickables ? tickables : Array.Empty<ITickable>(),
				LateTickables = hasLateTickables ? lateTickables : Array.Empty<ILateTickable>(),
				Disposables = hasDisposables ? disposables : Array.Empty<IDisposable>()
			};

			_infoLifeCycles.Add(infoLifeCycleDi);

			if (hasTickables)
			{
				_tickableNodes.Add(infoLifeCycleDi);
			}

			if (hasLateTickables)
			{
				_lateTickableNodes.Add(infoLifeCycleDi);
			}
		}

		private static void RunBootstraps(DiContainer newContainer)
		{
			if (newContainer.TryResolveArray<IBootstrap>(out var bootstraps))
			{
				for (int i = 0; i < bootstraps.Length; i++)
				{
					bootstraps[i].Boot();
				}
			}
		}

		private static void RunTickables()
		{
			foreach (var info in _tickableNodes)
			{
				var tickables = info.Tickables;

				for (int j = 0; j < tickables.Length; j++)
				{
					tickables[j].Tick();
				}
			}
		}

		private static void RunLateTickables()
		{
			foreach (var info in _lateTickableNodes)
			{
				var lateTickables = info.LateTickables;

				for (int j = 0; j < lateTickables.Length; j++)
				{
					lateTickables[j].LateTick();
				}
			}
		}

		private class NodeDiContainer
		{
			public DiContainer DiContainer;
			public ITickable[] Tickables;
			public ILateTickable[] LateTickables;
			public IDisposable[] Disposables;
		}
	}
}
