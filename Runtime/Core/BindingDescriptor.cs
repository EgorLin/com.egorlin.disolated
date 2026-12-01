using System;
using System.Runtime.CompilerServices;
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Injectors.Factories;

namespace EgorLin.DIsolated.Core
{
	internal sealed class BindingDescriptor
	{
		internal readonly Type Contract;
		internal readonly Type Concrete;
		internal readonly IntPtr ContractId;
		internal readonly BindingKind Kind;

		private Func<DiContainer, object> _factory;
		private int _factoryGeneration;
		private Func<DiContainer, object> _reflectionFactory;
		private int _reflectionGeneration;

		internal BindingDescriptor(Type contract, Type concrete, IntPtr contractId, BindingKind kind)
		{
			Contract = contract;
			Concrete = concrete;
			ContractId = contractId;
			Kind = kind;
		}

		internal BindingDescriptor(Type contract, Type concrete, BindingKind kind)
			: this(contract, concrete, contract.TypeHandle.Value, kind)
		{
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal Func<DiContainer, object> GetFactory()
		{
			if (!GeneratedConstructorDiscovery.Enabled)
			{
				return GetReflectionFactory();
			}

			var factory = _factory;
			var generation = FactoryConstructorDependencies.CacheGeneration;

			if (factory != null && _factoryGeneration == generation)
			{
				return factory;
			}

			return InitializeFactory(generation);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private Func<DiContainer, object> InitializeFactory(int generation)
		{
			var factory = FactoryConstructorDependencies.GetFactory(Concrete);
			_factory = factory;
			_factoryGeneration = generation;
			return factory;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private Func<DiContainer, object> GetReflectionFactory()
		{
			var generation = FactoryConstructorDependencies.CacheGeneration;
			var factory = _reflectionFactory;

			if (factory != null && _reflectionGeneration == generation)
			{
				return factory;
			}

			factory = FactoryConstructorDependencies.GetReflectionFactory(Concrete);
			_reflectionFactory = factory;
			_reflectionGeneration = generation;
			return factory;
		}
	}

	internal static class CachedDescriptor<TContract, TConcrete>
	{
		internal static readonly BindingDescriptor Value =
			new BindingDescriptor(typeof(TContract), typeof(TConcrete), TypeMeta<TContract>.Id, BindingKind.Cached);
	}

	internal static class TransientDescriptor<TContract, TConcrete>
	{
		internal static readonly BindingDescriptor Value =
			new BindingDescriptor(typeof(TContract), typeof(TConcrete), TypeMeta<TContract>.Id, BindingKind.Transient);
	}

	internal static class InstanceDescriptor<TContract>
	{
		internal static readonly BindingDescriptor Value =
			new BindingDescriptor(typeof(TContract), typeof(TContract), TypeMeta<TContract>.Id, BindingKind.Instance);
	}
}
