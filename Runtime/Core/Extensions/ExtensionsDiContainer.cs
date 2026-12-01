using System;
using EgorLin.DIsolated.Core.Data.Types;

namespace EgorLin.DIsolated.Core.Extensions
{
	public static class ExtensionsDiContainer
	{
		public static void Bind<TConcrete>(this DiContainer container, TypeBinding typeBinding)
		{
			container.BindDescriptor(typeBinding == TypeBinding.Singleton
				? CachedDescriptor<TConcrete, TConcrete>.Value
				: TransientDescriptor<TConcrete, TConcrete>.Value);
		}

		public static void Bind<TConcrete, TContract>(this DiContainer container, TypeBinding typeBinding)
			where TConcrete : TContract
		{
			container.BindDescriptor(typeBinding == TypeBinding.Singleton
				? CachedDescriptor<TContract, TConcrete>.Value
				: TransientDescriptor<TContract, TConcrete>.Value);
		}

		public static void Bind<TConcrete, TContract1, TContract2>(this DiContainer container, TypeBinding typeBinding)
			where TConcrete : TContract1, TContract2
		{
			if (typeBinding == TypeBinding.Singleton)
			{
				container.BindDescriptors(
					CachedDescriptor<TContract1, TConcrete>.Value,
					CachedDescriptor<TContract2, TConcrete>.Value);
			}
			else
			{
				container.BindDescriptors(
					TransientDescriptor<TContract1, TConcrete>.Value,
					TransientDescriptor<TContract2, TConcrete>.Value);
			}
		}

		public static void Bind<TConcrete, TContract1, TContract2, TContract3>(
			this DiContainer container,
			TypeBinding typeBinding)
			where TConcrete : TContract1, TContract2, TContract3
		{
			if (typeBinding == TypeBinding.Singleton)
			{
				container.BindDescriptors(
					CachedDescriptor<TContract1, TConcrete>.Value,
					CachedDescriptor<TContract2, TConcrete>.Value,
					CachedDescriptor<TContract3, TConcrete>.Value);
			}
			else
			{
				container.BindDescriptors(
					TransientDescriptor<TContract1, TConcrete>.Value,
					TransientDescriptor<TContract2, TConcrete>.Value,
					TransientDescriptor<TContract3, TConcrete>.Value);
			}
		}

		public static void Bind<TConcrete, TContract1, TContract2, TContract3, TContract4>(
			this DiContainer container,
			TypeBinding typeBinding)
			where TConcrete : TContract1, TContract2, TContract3, TContract4
		{
			if (typeBinding == TypeBinding.Singleton)
			{
				container.BindDescriptors(
					CachedDescriptor<TContract1, TConcrete>.Value,
					CachedDescriptor<TContract2, TConcrete>.Value,
					CachedDescriptor<TContract3, TConcrete>.Value,
					CachedDescriptor<TContract4, TConcrete>.Value);
			}
			else
			{
				container.BindDescriptors(
					TransientDescriptor<TContract1, TConcrete>.Value,
					TransientDescriptor<TContract2, TConcrete>.Value,
					TransientDescriptor<TContract3, TConcrete>.Value,
					TransientDescriptor<TContract4, TConcrete>.Value);
			}
		}

		public static void BindSingleton(this DiContainer container, Type typeConcrete)
		{
			container.Bind(TypeBinding.Singleton, typeConcrete);
		}

		public static void BindSingleton(this DiContainer container, Type typeConcrete, Type typeContract)
		{
			container.Bind(TypeBinding.Singleton, typeConcrete, typeContract);
		}

		public static void BindSingleton(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2)
		{
			container.Bind(TypeBinding.Singleton, typeConcrete, typeContract1, typeContract2);
		}

		public static void BindSingleton(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3)
		{
			container.Bind(TypeBinding.Singleton, typeConcrete, typeContract1, typeContract2, typeContract3);
		}

		public static void BindSingleton(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3,
			Type typeContract4)
		{
			container.Bind(
				TypeBinding.Singleton,
				typeConcrete,
				typeContract1,
				typeContract2,
				typeContract3,
				typeContract4);
		}

		public static void BindSingleton(this DiContainer container, Type typeConcrete, params Type[] typeContracts)
		{
			container.Bind(TypeBinding.Singleton, typeConcrete, typeContracts);
		}

		public static void BindSingleton<TConcrete>(this DiContainer container)
		{
			container.BindDescriptor(CachedDescriptor<TConcrete, TConcrete>.Value);
		}

		public static void BindSingleton<TConcrete, TContract>(this DiContainer container)
			where TConcrete : TContract
		{
			container.BindDescriptor(CachedDescriptor<TContract, TConcrete>.Value);
		}

		public static void BindSingleton<TConcrete, TContract1, TContract2>(this DiContainer container)
			where TConcrete : TContract1, TContract2
		{
			container.BindDescriptors(
				CachedDescriptor<TContract1, TConcrete>.Value,
				CachedDescriptor<TContract2, TConcrete>.Value);
		}

		public static void BindSingleton<TConcrete, TContract1, TContract2, TContract3>(this DiContainer container)
			where TConcrete : TContract1, TContract2, TContract3
		{
			container.BindDescriptors(
				CachedDescriptor<TContract1, TConcrete>.Value,
				CachedDescriptor<TContract2, TConcrete>.Value,
				CachedDescriptor<TContract3, TConcrete>.Value);
		}

		public static void BindSingleton<TConcrete, TContract1, TContract2, TContract3, TContract4>(
			this DiContainer container)
			where TConcrete : TContract1, TContract2, TContract3, TContract4
		{
			container.BindDescriptors(
				CachedDescriptor<TContract1, TConcrete>.Value,
				CachedDescriptor<TContract2, TConcrete>.Value,
				CachedDescriptor<TContract3, TConcrete>.Value,
				CachedDescriptor<TContract4, TConcrete>.Value);
		}

		public static void BindTransient(this DiContainer container, Type typeConcrete)
		{
			container.Bind(TypeBinding.Transient, typeConcrete);
		}

		public static void BindTransient(this DiContainer container, Type typeConcrete, Type typeContract)
		{
			container.Bind(TypeBinding.Transient, typeConcrete, typeContract);
		}

		public static void BindTransient(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2)
		{
			container.Bind(TypeBinding.Transient, typeConcrete, typeContract1, typeContract2);
		}

		public static void BindTransient(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3)
		{
			container.Bind(TypeBinding.Transient, typeConcrete, typeContract1, typeContract2, typeContract3);
		}

		public static void BindTransient(
			this DiContainer container,
			Type typeConcrete,
			Type typeContract1,
			Type typeContract2,
			Type typeContract3,
			Type typeContract4)
		{
			container.Bind(
				TypeBinding.Transient,
				typeConcrete,
				typeContract1,
				typeContract2,
				typeContract3,
				typeContract4);
		}

		public static void BindTransient(this DiContainer container, Type typeConcrete, params Type[] typeContracts)
		{
			container.Bind(TypeBinding.Transient, typeConcrete, typeContracts);
		}

		public static void BindTransient<TConcrete>(this DiContainer container)
		{
			container.BindDescriptor(TransientDescriptor<TConcrete, TConcrete>.Value);
		}

		public static void BindTransient<TConcrete, TContract>(this DiContainer container)
			where TConcrete : TContract
		{
			container.BindDescriptor(TransientDescriptor<TContract, TConcrete>.Value);
		}

		public static void BindTransient<TConcrete, TContract1, TContract2>(this DiContainer container)
			where TConcrete : TContract1, TContract2
		{
			container.BindDescriptors(
				TransientDescriptor<TContract1, TConcrete>.Value,
				TransientDescriptor<TContract2, TConcrete>.Value);
		}

		public static void BindTransient<TConcrete, TContract1, TContract2, TContract3>(this DiContainer container)
			where TConcrete : TContract1, TContract2, TContract3
		{
			container.BindDescriptors(
				TransientDescriptor<TContract1, TConcrete>.Value,
				TransientDescriptor<TContract2, TConcrete>.Value,
				TransientDescriptor<TContract3, TConcrete>.Value);
		}

		public static void BindTransient<TConcrete, TContract1, TContract2, TContract3, TContract4>(
			this DiContainer container)
			where TConcrete : TContract1, TContract2, TContract3, TContract4
		{
			container.BindDescriptors(
				TransientDescriptor<TContract1, TConcrete>.Value,
				TransientDescriptor<TContract2, TConcrete>.Value,
				TransientDescriptor<TContract3, TConcrete>.Value,
				TransientDescriptor<TContract4, TConcrete>.Value);
		}
	}
}
