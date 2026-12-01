using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using EgorLin.DIsolated.Core.Data.Types;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Injectors.Providers;
using EgorLin.DIsolated.LifeCycle;
using EgorLin.DIsolated.LifeCycle.Runners;

namespace EgorLin.DIsolated.Core
{
	public class DiContainer : IObjectResolver, IDisposable
	{
		private const int NoSlot = -1;

		private static readonly IntPtr SelfResolverId = TypeId<IObjectResolver>.Value;
		private static readonly IntPtr SelfContainerId = TypeId<DiContainer>.Value;
		private static readonly IntPtr BootstrapId = TypeId<IBootstrap>.Value;
		private static readonly IntPtr TickableId = TypeId<ITickable>.Value;
		private static readonly IntPtr LateTickableId = TypeId<ILateTickable>.Value;
		private static readonly IntPtr DisposableId = TypeId<IDisposable>.Value;

		private static readonly BindingDescriptor SelfResolverDescriptor =
			new BindingDescriptor(typeof(IObjectResolver), typeof(IObjectResolver), SelfResolverId, BindingKind.Self);

		private static readonly BindingDescriptor SelfContainerDescriptor =
			new BindingDescriptor(typeof(DiContainer), typeof(DiContainer), SelfContainerId, BindingKind.Self);

		private readonly DiContainer _parent;

		private IntPtrIntMap _lookup;

		private BindingDescriptor[] _localDescriptors = Array.Empty<BindingDescriptor>();
		private int[] _localSlots = Array.Empty<int>();
		private int _localCount;

		private ForwardedRef[] _forwarded = Array.Empty<ForwardedRef>();
		private int _forwardedCount;

		private int[] _order;

		private object[] _slots = Array.Empty<object>();
		private int _slotCount;

		private Dictionary<IntPtr, List<int>> _duplicates;

		private int _generation;
		private bool _isBuilt;
		private bool _selfStatesAdded;
		private bool _registeredInLifecycle;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
		private readonly int _ownerThreadId;
		private bool _isDisposed;
		private List<DiContainer> _children;
#endif

		public DiContainer()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			_ownerThreadId = Environment.CurrentManagedThreadId;
#endif
		}

		public DiContainer(int capacity)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			_ownerThreadId = Environment.CurrentManagedThreadId;
#endif
			if (capacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity));
			}

			_lookup.EnsureCapacity(capacity);
			EnsureLocalCapacity(capacity);
		}

		public DiContainer(DiContainer parent)
		{
			_parent = parent;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			_ownerThreadId = Environment.CurrentManagedThreadId;
			if (parent != null)
			{
				parent.TrackChild(this);
			}
#endif
		}

		public DiContainer(DiContainer parent, int capacity)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			_ownerThreadId = Environment.CurrentManagedThreadId;
#endif
			if (capacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity));
			}

			_parent = parent;
			_lookup.EnsureCapacity(capacity);
			EnsureLocalCapacity(capacity);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (parent != null)
			{
				parent.TrackChild(this);
			}
#endif
		}

		public void Reserve(int capacity)
		{
			Reserve(capacity, 0);
		}

		public void Reserve(int capacity, int slotCapacity)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
#endif
			if (capacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity));
			}

			if (slotCapacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(slotCapacity));
			}

			_lookup.EnsureCapacity(capacity);
			EnsureLocalCapacity(capacity);

			if (slotCapacity > 0)
			{
				EnsureSlotCapacity(slotCapacity);
			}
		}

		public void ReserveForwarded(int capacity)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
#endif
			if (capacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity));
			}

			if (capacity == 0)
			{
				return;
			}

			_lookup.EnsureCapacity(capacity);
			EnsureForwardedCapacity(capacity);
		}

		public void Bind(TypeBinding typeBinding, Type typeConcrete)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
#endif
			var kind = GetKind(typeBinding);
			var slot = AllocateSlot(kind, null);

			AddLocalState(
				BindingDescriptorCache.Get(typeConcrete, typeConcrete, kind),
				slot);
		}

		public void Bind(TypeBinding typeBinding, Type typeConcrete, Type typeContract)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
			ValidateBindContract(typeConcrete, typeContract);
#endif
			var kind = GetKind(typeBinding);
			var slot = AllocateSlot(kind, null);

			AddLocalState(
				BindingDescriptorCache.Get(typeContract, typeConcrete, kind),
				slot);
		}

		public void Bind(
			TypeBinding typeBinding,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
			ValidateBindContract(typeConcrete, typeContract1);
			ValidateBindContract(typeConcrete, typeContract2);
#endif
			var kind = GetKind(typeBinding);
			var slot = AllocateSlot(kind, null);

			AddLocalState(BindingDescriptorCache.Get(typeContract1, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract2, typeConcrete, kind), slot);
		}

		public void Bind(
			TypeBinding typeBinding,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
			ValidateBindContract(typeConcrete, typeContract1);
			ValidateBindContract(typeConcrete, typeContract2);
			ValidateBindContract(typeConcrete, typeContract3);
#endif
			var kind = GetKind(typeBinding);
			var slot = AllocateSlot(kind, null);

			AddLocalState(BindingDescriptorCache.Get(typeContract1, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract2, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract3, typeConcrete, kind), slot);
		}

		public void Bind(
			TypeBinding typeBinding,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3,
			Type typeContract4)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
			ValidateBindContract(typeConcrete, typeContract1);
			ValidateBindContract(typeConcrete, typeContract2);
			ValidateBindContract(typeConcrete, typeContract3);
			ValidateBindContract(typeConcrete, typeContract4);
#endif
			var kind = GetKind(typeBinding);
			var slot = AllocateSlot(kind, null);

			AddLocalState(BindingDescriptorCache.Get(typeContract1, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract2, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract3, typeConcrete, kind), slot);
			AddLocalState(BindingDescriptorCache.Get(typeContract4, typeConcrete, kind), slot);
		}

		public void Bind(TypeBinding typeBinding, Type typeConcrete, params Type[] typeContracts)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindConcrete(typeConcrete);
#endif
			var kind = GetKind(typeBinding);

			if (typeContracts.Length == 0)
			{
				var slot = AllocateSlot(kind, null);
				AddLocalState(BindingDescriptorCache.Get(typeConcrete, typeConcrete, kind), slot);
				return;
			}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
			for (var i = 0; i < typeContracts.Length; i++)
			{
				ValidateBindContract(typeConcrete, typeContracts[i]);
			}
#endif
			var sharedSlot = AllocateSlot(kind, null);

			for (var i = 0; i < typeContracts.Length; i++)
			{
				var contract = typeContracts[i];
				AddLocalState(BindingDescriptorCache.Get(contract, typeConcrete, kind), sharedSlot);
			}
		}

		public void BindInstance(object instance, Type instanceType)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			ValidateBindInstance(instance, instanceType);
#endif
			var descriptor = BindingDescriptorCache.Get(instanceType, instanceType, BindingKind.Instance);
			var slot = AllocateSlot(BindingKind.Instance, instance);

			AddLocalState(descriptor, slot);
		}

		public void BindInstance<TContract>(TContract instance) where TContract : class
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			var descriptor = InstanceDescriptor<TContract>.Value;
			var slot = AllocateSlot(BindingKind.Instance, instance);

			AddLocalState(descriptor, slot);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void BindDescriptor(BindingDescriptor descriptor)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			var slot = AllocateSlot(descriptor.Kind, null);
			AddLocalState(descriptor, slot);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void BindDescriptors(BindingDescriptor d1, BindingDescriptor d2)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			var slot = AllocateSlot(d1.Kind, null);
			AddLocalState(d1, slot);
			AddLocalState(d2, slot);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void BindDescriptors(BindingDescriptor d1, BindingDescriptor d2, BindingDescriptor d3)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			var slot = AllocateSlot(d1.Kind, null);
			AddLocalState(d1, slot);
			AddLocalState(d2, slot);
			AddLocalState(d3, slot);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void BindDescriptors(
			BindingDescriptor d1,
			BindingDescriptor d2,
			BindingDescriptor d3,
			BindingDescriptor d4)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			var slot = AllocateSlot(d1.Kind, null);
			AddLocalState(d1, slot);
			AddLocalState(d2, slot);
			AddLocalState(d3, slot);
			AddLocalState(d4, slot);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public T Resolve<T>()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			WarnIfDisposed();
#endif
			if (TypeMeta<T>.IsEnumerable)
			{
				if (TryResolveTypedArray(TypeMeta<T>.ElementType, TypeMeta<T>.ElementId, out var enumerable))
				{
					return (T)enumerable;
				}

				throw new InvalidOperationException($"Type not registered: {TypeMeta<T>.Type}");
			}

			if (TryResolveId(TypeMeta<T>.Id, out var instance))
			{
				return (T)instance;
			}

			throw new InvalidOperationException($"Type not registered: {TypeMeta<T>.Type}");
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public object Resolve(Type type)
		{
			if (TryResolve(type, out var instance))
			{
				return instance;
			}

			throw new InvalidOperationException($"Type not registered: {type}");
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool TryResolve<T>(out T instance) where T : class
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			WarnIfDisposed();
#endif
			if (TypeMeta<T>.IsEnumerable)
			{
				if (TryResolveTypedArray(TypeMeta<T>.ElementType, TypeMeta<T>.ElementId, out var enumerable))
				{
					instance = (T)enumerable;
					return true;
				}

				instance = null;
				return false;
			}

			if (TryResolveId(TypeMeta<T>.Id, out var newInstance))
			{
				instance = (T)newInstance;
				return true;
			}

			instance = null;
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool TryResolve(Type type, out object instance)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			WarnIfDisposed();
#endif
			if (!type.IsGenericType)
			{
				return TryResolveId(type.TypeHandle.Value, out instance);
			}

			if (type.IsEnumerable(out var elementType))
			{
				return TryResolveTypedArray(elementType, elementType.TypeHandle.Value, out instance);
			}

			return TryResolveId(type.TypeHandle.Value, out instance);
		}

		public void Build()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
#endif
			_isBuilt = true;

			if (!_selfStatesAdded)
			{
				AddBuiltSelf(SelfResolverId, SelfResolverDescriptor);
				AddBuiltSelf(SelfContainerId, SelfContainerDescriptor);
				_selfStatesAdded = true;
			}

			if (!_registeredInLifecycle && HasLifecycleBindings())
			{
				_registeredInLifecycle = true;
				RunnerLifeCycleDiContainer.AddContainer(this);
			}
		}

		[Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
		public void Validate()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();

			var errors = new List<string>();
			var containers = new List<DiContainer>();
			var visitedContainers = new HashSet<DiContainer>();
			CollectContainers(this, containers, visitedContainers);

			var path = new List<Type>();
			var onPath = new HashSet<Type>();
			var checkedNodes = new HashSet<(DiContainer Owner, Type Concrete)>();

			for (var c = 0; c < containers.Count; c++)
			{
				var container = containers[c];

				for (var i = 0; i < container._localCount; i++)
				{
					var descriptor = container._localDescriptors[i];
					if (descriptor.Kind != BindingKind.Cached && descriptor.Kind != BindingKind.Transient)
					{
						continue;
					}

					ValidateDependencies(container, descriptor.Concrete, errors);
					CheckStaticCycle(container, descriptor.Concrete, path, onPath, checkedNodes, errors);
				}

				for (var i = 0; i < container._forwardedCount; i++)
				{
					var forwarded = container._forwarded[i];
					if (!IsForwardedAlive(in forwarded))
					{
						continue;
					}

					var descriptor = forwarded.Descriptor;
					if (descriptor.Kind != BindingKind.Cached && descriptor.Kind != BindingKind.Transient)
					{
						continue;
					}

					ValidateDependencies(forwarded.Owner, descriptor.Concrete, errors);
					CheckStaticCycle(forwarded.Owner, descriptor.Concrete, path, onPath, checkedNodes, errors);
				}
			}

			if (errors.Count > 0)
			{
				throw new InvalidOperationException(
					"DIsolated container validation failed:\n- " + string.Join("\n- ", errors));
			}
#endif
		}

		public void Clear()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
			_isDisposed = false;
			if (_parent != null)
			{
				_parent.UntrackChild(this);
			}

			_children?.Clear();
#endif
			ClearInternal();
		}

		internal void ClearFromRunner()
		{
			ClearInternal();
		}

		private void ClearInternal()
		{
			_lookup.Clear();
			_duplicates = null;

			Array.Clear(_localDescriptors, 0, _localCount);
			Array.Clear(_localSlots, 0, _localCount);
			Array.Clear(_forwarded, 0, _forwardedCount);
			Array.Clear(_slots, 0, _slotCount);

			if (_order != null)
			{
				Array.Clear(_order, 0, _localCount + _forwardedCount);
				_order = null;
			}

			_localCount = 0;
			_forwardedCount = 0;
			_slotCount = 0;
			_isBuilt = false;
			_selfStatesAdded = false;
			_registeredInLifecycle = false;
			_generation++;
		}

		public void Dispose()
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			AssertOwnerThread();
#endif
			if (_registeredInLifecycle)
			{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
				_isDisposed = true;
#endif
				RunnerLifeCycleDiContainer.RemoveContainer(this);
			}
			else
			{
				Clear();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
				_isDisposed = true;
#endif
			}
		}

		internal int BindingCount => _lookup.Count;

		internal int LocalStateCount => _localCount;

		internal int ForwardedStateCount => _forwardedCount;

		internal int RegistrationCount => _localCount + _forwardedCount;

		internal IEnumerable<(Type Contract, BindingDescriptor Descriptor)> GetBindings()
		{
			var total = _localCount + _forwardedCount;

			for (var i = 0; i < total; i++)
			{
				var entry = GetOrderedEntry(i);

				if (entry < 0)
				{
					var forwarded = _forwarded[~entry];

					if (!IsForwardedAlive(in forwarded))
					{
						continue;
					}

					yield return (forwarded.Descriptor.Contract, forwarded.Descriptor);
					continue;
				}

				var descriptor = _localDescriptors[entry];
				yield return (descriptor.Contract, descriptor);
			}
		}

		internal void CopyBindingsTo(DiContainer target, bool skipLifecycleTypes)
		{
			var total = _localCount + _forwardedCount;

			if (total == 0)
			{
				return;
			}

			target.EnsureLookupCapacity(target._lookup.Count + total);
			target.EnsureForwardedCapacity(target._forwardedCount + total);

			for (var i = 0; i < total; i++)
			{
				var entry = GetOrderedEntry(i);

				if (entry < 0)
				{
					var forwarded = _forwarded[~entry];

					if (!IsForwardedAlive(in forwarded))
					{
						continue;
					}

					if (skipLifecycleTypes && IsLifecycleId(forwarded.Descriptor.ContractId))
					{
						continue;
					}

					target.AddForwarded(in forwarded);
					continue;
				}

				var descriptor = _localDescriptors[entry];

				if (skipLifecycleTypes && IsLifecycleId(descriptor.ContractId))
				{
					continue;
				}

				target.AddForwarded(new ForwardedRef(
					this,
					descriptor,
					_localSlots[entry],
					_generation));
			}
		}

		internal bool TryResolveArray<TElement>(out TElement[] result)
		{
			var id = TypeMeta<TElement>.Id;

			if (_lookup.TryGetValue(id, out var last))
			{
				if (_duplicates == null || !_duplicates.TryGetValue(id, out var chain))
				{
					result = IsEntryAlive(last)
						? new[] { (TElement)ResolveEntry(last) }
						: Array.Empty<TElement>();

					return true;
				}

				var count = 0;

				for (var i = 0; i < chain.Count; i++)
				{
					if (IsEntryAlive(chain[i]))
					{
						count++;
					}
				}

				var array = new TElement[count];
				var cursor = 0;

				for (var i = 0; i < chain.Count; i++)
				{
					var entry = chain[i];

					if (!IsEntryAlive(entry))
					{
						continue;
					}

					array[cursor++] = (TElement)ResolveEntry(entry);
				}

				result = array;
				return true;
			}

			if (_isBuilt && IsSelfId(id))
			{
				result = new[] { (TElement)(object)this };
				return true;
			}

			result = null;
			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static bool IsSelfId(IntPtr id)
		{
			return id == SelfResolverId || id == SelfContainerId;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static bool IsLifecycleId(IntPtr id)
		{
			return id == BootstrapId ||
			       id == TickableId ||
			       id == LateTickableId ||
			       id == DisposableId;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private bool HasLifecycleBindings()
		{
			return _lookup.ContainsKey(BootstrapId) ||
			       _lookup.ContainsKey(TickableId) ||
			       _lookup.ContainsKey(LateTickableId) ||
			       _lookup.ContainsKey(DisposableId);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static bool IsForwardedAlive(in ForwardedRef reference)
		{
			return reference.Generation == reference.Owner._generation;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static void ThrowIfForwardedOwnerCleared(in ForwardedRef reference)
		{
			if (reference.Generation != reference.Owner._generation)
			{
				throw new InvalidOperationException(
					"binding owner was cleared after the binding was forwarded");
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private object ResolveEntry(int entry)
		{
			if (entry >= 0)
			{
				return ResolveLocal(entry);
			}

			return ResolveForwarded(in _forwarded[~entry]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private object ResolveLocal(int index)
		{
			var descriptor = _localDescriptors[index];

			switch (descriptor.Kind)
			{
				case BindingKind.Transient:
					return Construct(this, descriptor);

				case BindingKind.Cached:
				{
					var slot = _localSlots[index];
					var value = _slots[slot];

					if (value != null)
					{
						return value;
					}

					value = Construct(this, descriptor);
					_slots[slot] = value;

					return value;
				}

				case BindingKind.Instance:
					return _slots[_localSlots[index]];

				default:
					return this;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static object ResolveForwarded(in ForwardedRef reference)
		{
			ThrowIfForwardedOwnerCleared(in reference);

			var owner = reference.Owner;
			var descriptor = reference.Descriptor;
			var slot = reference.Slot;

			switch (descriptor.Kind)
			{
				case BindingKind.Transient:
					return Construct(owner, descriptor);

				case BindingKind.Cached:
				{
					var slots = owner._slots;
					var value = slots[slot];

					if (value != null)
					{
						return value;
					}

					value = Construct(owner, descriptor);
					slots[slot] = value;

					return value;
				}

				case BindingKind.Instance:
					return owner._slots[slot];

				default:
					return owner;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static object Construct(DiContainer container, BindingDescriptor descriptor)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			ResolutionCycleGuard.Push(descriptor.Concrete);
			try
			{
				return descriptor.GetFactory()(container);
			}
			finally
			{
				ResolutionCycleGuard.Pop();
			}
#else
			return descriptor.GetFactory()(container);
#endif
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static BindingKind GetKind(TypeBinding typeBinding)
		{
			switch (typeBinding)
			{
				case TypeBinding.Singleton:
					return BindingKind.Cached;

				case TypeBinding.Transient:
					return BindingKind.Transient;

				default:
					throw new ArgumentOutOfRangeException(nameof(typeBinding), typeBinding, null);
			}
		}

		private static BindingDescriptor GetSelfDescriptor(IntPtr id)
		{
			return id == SelfResolverId ? SelfResolverDescriptor : SelfContainerDescriptor;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private int AllocateSlot(BindingKind kind, object instance)
		{
			if (kind == BindingKind.Transient)
			{
				return NoSlot;
			}

			var slot = _slotCount;

			EnsureSlotCapacity(slot + 1);
			_slots[slot] = instance;
			_slotCount++;

			return slot;
		}

		private void AddLocalState(BindingDescriptor descriptor, int slot)
		{
			var id = descriptor.ContractId;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (descriptor.Kind == BindingKind.Transient && IsLifecycleId(id))
			{
				UnityEngine.Debug.LogWarning(
					$"[DIsolated] Binding lifecycle interface {descriptor.Contract.Name} ({descriptor.Concrete.Name}) as Transient is usually unintended; use BindSingleton instead.");
			}
#endif

			if (_isBuilt && IsSelfId(id) && !_lookup.ContainsKey(id))
			{
				AppendLocal(GetSelfDescriptor(id), NoSlot);
			}

			AppendLocal(descriptor, slot);
		}

		private void AppendLocal(BindingDescriptor descriptor, int slot)
		{
			var index = _localCount;

			EnsureLocalCapacity(index + 1);
			_localDescriptors[index] = descriptor;
			_localSlots[index] = slot;
			_localCount++;

			if (_forwardedCount > 0)
			{
				if (_order == null)
				{
					BuildOrderWithNewLocal(index);
				}
				else
				{
					AppendOrder(index);
				}
			}

			RegisterEntry(descriptor.ContractId, index);
		}

		private void AppendForwarded(in ForwardedRef reference)
		{
			var index = _forwardedCount;

			EnsureForwardedCapacity(index + 1);
			_forwarded[index] = reference;
			_forwardedCount++;

			if (_order != null)
			{
				AppendOrder(~index);
			}

			RegisterEntry(reference.Descriptor.ContractId, ~index);
		}

		internal void AddForwarded(in ForwardedRef reference)
		{
			AppendForwarded(in reference);
		}

		private void AddBuiltSelf(IntPtr id, BindingDescriptor descriptor)
		{
			if (!_lookup.ContainsKey(id))
			{
				return;
			}

			AppendLocal(descriptor, NoSlot);
		}

		private void RegisterEntry(IntPtr id, int entry)
		{
			if (_lookup.SetOrAdd(id, entry, out var previousLast))
			{
				if (_isBuilt && !_registeredInLifecycle && IsLifecycleId(id))
				{
					_registeredInLifecycle = true;
					RunnerLifeCycleDiContainer.AddContainer(this);
				}

				return;
			}

			if (_duplicates == null)
			{
				_duplicates = new Dictionary<IntPtr, List<int>>();
			}

			if (!_duplicates.TryGetValue(id, out var chain))
			{
				chain = new List<int>(2) { previousLast };
				_duplicates.Add(id, chain);
			}

			chain.Add(entry);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private int GetOrderedEntry(int position)
		{
			if (_order != null)
			{
				return _order[position];
			}

			if (position < _localCount)
			{
				return position;
			}

			return ~(position - _localCount);
		}

		private void BuildOrderWithNewLocal(int newLocalIndex)
		{
			var previousLocalCount = _localCount - 1;
			var total = _localCount + _forwardedCount;

			EnsureOrderCapacity(total);

			for (var i = 0; i < previousLocalCount; i++)
			{
				_order[i] = i;
			}

			for (var i = 0; i < _forwardedCount; i++)
			{
				_order[previousLocalCount + i] = ~i;
			}

			_order[total - 1] = newLocalIndex;
		}

		private void AppendOrder(int entry)
		{
			var position = _localCount + _forwardedCount - 1;

			EnsureOrderCapacity(position + 1);
			_order[position] = entry;
		}

		private void EnsureLookupCapacity(int required)
		{
			_lookup.EnsureCapacity(required);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void EnsureLocalCapacity(int required)
		{
			if (_localDescriptors.Length >= required && _localSlots.Length >= required)
			{
				return;
			}

			var size = _localDescriptors.Length == 0 ? 4 : _localDescriptors.Length * 2;

			if (size < required)
			{
				size = required;
			}

			Array.Resize(ref _localDescriptors, size);
			Array.Resize(ref _localSlots, size);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void EnsureForwardedCapacity(int required)
		{
			if (_forwarded.Length >= required)
			{
				return;
			}

			var size = required + 8;
			Array.Resize(ref _forwarded, size);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void EnsureOrderCapacity(int required)
		{
			if (_order != null && _order.Length >= required)
			{
				return;
			}

			var size = required + 8;
			Array.Resize(ref _order, size);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void EnsureSlotCapacity(int required)
		{
			if (_slots.Length >= required)
			{
				return;
			}

			var size = _slots.Length == 0 ? 4 : _slots.Length * 2;

			if (size < required)
			{
				size = required;
			}

			Array.Resize(ref _slots, size);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private bool TryResolveId(IntPtr id, out object instance)
		{
			var container = this;

			while (true)
			{
				if (container._lookup.TryGetValue(id, out var entry))
				{
					instance = container.ResolveEntry(entry);
					return true;
				}

				if (container._isBuilt && IsSelfId(id))
				{
					instance = container;
					return true;
				}

				var parent = container._parent;

				if (parent == null)
				{
					instance = null;
					return false;
				}

				container = parent;
			}
		}

		private bool TryResolveTypedArray(Type elementType, IntPtr elementId, out object instance)
		{
			if (_lookup.TryGetValue(elementId, out var last))
			{
				if (_duplicates == null || !_duplicates.TryGetValue(elementId, out var chain))
				{
					instance = IsEntryAlive(last)
						? CreateTypedArray1(elementType, ResolveEntry(last))
						: Array.CreateInstance(elementType, 0);

					return true;
				}

				var count = 0;

				for (var i = 0; i < chain.Count; i++)
				{
					if (IsEntryAlive(chain[i]))
					{
						count++;
					}
				}

				var array = Array.CreateInstance(elementType, count);
				var cursor = 0;

				if (!elementType.IsValueType)
				{
					var refArray = (object[])array;

					for (var i = 0; i < chain.Count; i++)
					{
						var entry = chain[i];

						if (!IsEntryAlive(entry))
						{
							continue;
						}

						refArray[cursor++] = ResolveEntry(entry);
					}
				}
				else
				{
					for (var i = 0; i < chain.Count; i++)
					{
						var entry = chain[i];

						if (!IsEntryAlive(entry))
						{
							continue;
						}

						array.SetValue(ResolveEntry(entry), cursor++);
					}
				}

				instance = array;
				return true;
			}

			if (_isBuilt && IsSelfId(elementId))
			{
				instance = CreateTypedArray1(elementType, this);
				return true;
			}

			instance = null;
			return false;
		}

		private static Array CreateTypedArray1(Type elementType, object item)
		{
			var array = Array.CreateInstance(elementType, 1);

			if (!elementType.IsValueType)
			{
				((object[])array)[0] = item;
			}
			else
			{
				array.SetValue(item, 0);
			}

			return array;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private bool IsEntryAlive(int entry)
		{
			return entry >= 0 || IsForwardedAlive(in _forwarded[~entry]);
		}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void AssertOwnerThread()
		{
			if (Environment.CurrentManagedThreadId != _ownerThreadId)
			{
				throw new InvalidOperationException(
					$"DiContainer is single-threaded and was created on thread {_ownerThreadId}, but accessed from thread {Environment.CurrentManagedThreadId}.");
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void WarnIfDisposed()
		{
			if (_isDisposed)
			{
				UnityEngine.Debug.LogWarning("[DIsolated] Resolving from a disposed DiContainer.");
			}
		}

		private static void ValidateBindConcrete(Type typeConcrete)
		{
			if (typeConcrete == null)
			{
				throw new ArgumentNullException(nameof(typeConcrete));
			}

			if (typeConcrete.IsInterface || typeConcrete.IsAbstract)
			{
				throw new ArgumentException(
					$"Cannot bind abstract or interface type {typeConcrete.Name} as concrete.",
					nameof(typeConcrete));
			}
		}

		private static void ValidateBindContract(Type typeConcrete, Type typeContract)
		{
			if (typeContract == null)
			{
				throw new ArgumentNullException(nameof(typeContract));
			}

			if (!typeContract.IsAssignableFrom(typeConcrete))
			{
				throw new ArgumentException(
					$"Cannot bind concrete type {typeConcrete.Name} to contract {typeContract.Name} (DIsolated is concrete-first: Bind(concrete, contract)).",
					nameof(typeContract));
			}
		}

		private static void ValidateBindInstance(object instance, Type instanceType)
		{
			if (instanceType == null)
			{
				throw new ArgumentNullException(nameof(instanceType));
			}

			if (instance != null && !instanceType.IsInstanceOfType(instance))
			{
				throw new ArgumentException(
					$"Instance of type {instance.GetType().Name} is not assignable to {instanceType.Name}.",
					nameof(instance));
			}
		}

		private void TrackChild(DiContainer child)
		{
			_children ??= new List<DiContainer>();
			_children.Add(child);
		}

		private void UntrackChild(DiContainer child)
		{
			_children?.Remove(child);
		}

		private static void CollectContainers(
			DiContainer root,
			List<DiContainer> result,
			HashSet<DiContainer> visited)
		{
			if (!visited.Add(root))
			{
				return;
			}

			result.Add(root);

			if (root._children == null)
			{
				return;
			}

			for (var i = 0; i < root._children.Count; i++)
			{
				CollectContainers(root._children[i], result, visited);
			}
		}

		private static void ValidateDependencies(
			DiContainer owner,
			Type concrete,
			List<string> errors)
		{
			var info = ProviderInfoConstructorInjection.Get(concrete);
			var parameters = info.ListInfoConstructorParameter;

			for (var i = 0; i < parameters.Length; i++)
			{
				var parameter = parameters[i];

				if (parameter.HasDefaultValue)
				{
					continue;
				}

				if (!HasBindingForValidation(owner, parameter.ParameterType))
				{
					errors.Add($"Missing contract {parameter.ParameterType.Name} required by {concrete.Name}");
				}
			}
		}

		private static bool HasBindingForValidation(DiContainer owner, Type contract)
		{
			if (contract.IsGenericType && contract.IsEnumerable(out var elementType))
			{
				var elemId = elementType.TypeHandle.Value;
				return owner._lookup.ContainsKey(elemId) || IsSelfId(elemId);
			}

			var id = contract.TypeHandle.Value;
			var current = owner;

			while (current != null)
			{
				if (current._lookup.ContainsKey(id) || IsSelfId(id))
				{
					return true;
				}

				current = current._parent;
			}

			return false;
		}

		private static void CheckStaticCycle(
			DiContainer owner,
			Type concrete,
			List<Type> path,
			HashSet<Type> onPath,
			HashSet<(DiContainer Owner, Type Concrete)> checkedNodes,
			List<string> errors)
		{
			if (!onPath.Add(concrete))
			{
				var start = path.IndexOf(concrete);
				var parts = new List<string>(path.Count - start + 1);
				for (var i = start; i < path.Count; i++)
				{
					parts.Add(path[i].Name);
				}

				parts.Add(concrete.Name);
				errors.Add("Circular dependency: " + string.Join(" -> ", parts));
				return;
			}

			if (!checkedNodes.Add((owner, concrete)))
			{
				onPath.Remove(concrete);
				return;
			}

			path.Add(concrete);

			var info = ProviderInfoConstructorInjection.Get(concrete);
			var parameters = info.ListInfoConstructorParameter;

			for (var i = 0; i < parameters.Length; i++)
			{
				var paramType = parameters[i].ParameterType;

				if (paramType.IsGenericType && paramType.IsEnumerable(out var elementType))
				{
					var elemId = elementType.TypeHandle.Value;
					if (owner._lookup.TryGetValue(elemId, out _))
					{
						if (owner._duplicates != null && owner._duplicates.TryGetValue(elemId, out var chain))
						{
							for (var j = 0; j < chain.Count; j++)
							{
								if (TryGetDescriptorForValidation(owner, chain[j], out var depOwner, out var depDesc) &&
								    (depDesc.Kind == BindingKind.Cached || depDesc.Kind == BindingKind.Transient))
								{
									CheckStaticCycle(depOwner, depDesc.Concrete, path, onPath, checkedNodes, errors);
								}
							}
						}
						else if (owner._lookup.TryGetValue(elemId, out var singleEntry) &&
						         TryGetDescriptorForValidation(owner, singleEntry, out var depOwner, out var depDesc) &&
						         (depDesc.Kind == BindingKind.Cached || depDesc.Kind == BindingKind.Transient))
						{
							CheckStaticCycle(depOwner, depDesc.Concrete, path, onPath, checkedNodes, errors);
						}
					}

					continue;
				}

				if (TryFindDescriptorForValidation(owner, paramType.TypeHandle.Value, out var targetOwner, out var targetDesc) &&
				    (targetDesc.Kind == BindingKind.Cached || targetDesc.Kind == BindingKind.Transient))
				{
					CheckStaticCycle(targetOwner, targetDesc.Concrete, path, onPath, checkedNodes, errors);
				}
			}

			path.RemoveAt(path.Count - 1);
			onPath.Remove(concrete);
		}

		private static bool TryFindDescriptorForValidation(
			DiContainer start,
			IntPtr id,
			out DiContainer owner,
			out BindingDescriptor descriptor)
		{
			var current = start;

			while (current != null)
			{
				if (current._lookup.TryGetValue(id, out var entry))
				{
					return TryGetDescriptorForValidation(current, entry, out owner, out descriptor);
				}

				current = current._parent;
			}

			owner = null;
			descriptor = null;
			return false;
		}

		private static bool TryGetDescriptorForValidation(
			DiContainer container,
			int entry,
			out DiContainer owner,
			out BindingDescriptor descriptor)
		{
			if (entry >= 0)
			{
				owner = container;
				descriptor = container._localDescriptors[entry];
				return true;
			}

			var forwarded = container._forwarded[~entry];
			if (!IsForwardedAlive(in forwarded))
			{
				owner = null;
				descriptor = null;
				return false;
			}

			owner = forwarded.Owner;
			descriptor = forwarded.Descriptor;
			return true;
		}
#endif
	}
}
