using System;
using System.Collections.Generic;
using EgorLin.DIsolated.CodeGen;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Injectors.Data.Info;
using EgorLin.DIsolated.Injectors.Exceptions;
using EgorLin.DIsolated.Injectors.Providers;
using EgorLin.DIsolated.Pools;

namespace EgorLin.DIsolated.Injectors.Factories
{
	public class FactoryConstructorDependencies
	{
		[ThreadStatic]
		private static SizeSpecificArrayPool<object> _arrayPool;
		internal static SizeSpecificArrayPool<object> ArrayPool => _arrayPool ??= new SizeSpecificArrayPool<object>(maxLength: 16);

		private static readonly Dictionary<IntPtr, Func<DiContainer, object>> FactoryCache =
			new Dictionary<IntPtr, Func<DiContainer, object>>();

		private static readonly Dictionary<IntPtr, Func<DiContainer, object>> ReflectionFactoryCache =
			new Dictionary<IntPtr, Func<DiContainer, object>>();

		internal static int CacheGeneration { get; private set; } = 1;

		public static object Create(DiContainer container, Type concrete)
		{
			if (!GeneratedConstructorDiscovery.Enabled)
			{
				return GetReflectionFactory(concrete)(container);
			}

			return GetFactory(concrete)(container);
		}

		internal static Func<DiContainer, object> GetFactory(Type concrete)
		{
			var id = concrete.TypeHandle.Value;

			if (FactoryCache.TryGetValue(id, out var factory))
			{
				return factory;
			}

			if (GeneratedConstructorDiscovery.TryGet(concrete, out var generated))
			{
				factory = generated.WrappedFactory;
			}
			else
			{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
				CodeGenDiagnostics.RecordReflectionFallback(concrete);
#endif
				factory = GetReflectionFactory(concrete);
			}

			FactoryCache[id] = factory;
			return factory;
		}

		internal static Func<DiContainer, object> GetReflectionFactory(Type concrete)
		{
			var id = concrete.TypeHandle.Value;

			if (ReflectionFactoryCache.TryGetValue(id, out var factory))
			{
				return factory;
			}

			var info = ProviderInfoConstructorInjection.Get(concrete);
			factory = container => CreateReflection(container, concrete, info);
			ReflectionFactoryCache[id] = factory;
			return factory;
		}

		internal static void InvalidateGeneratedFactories()
		{
			FactoryCache.Clear();
			CacheGeneration++;
		}

		internal static void Clear()
		{
			FactoryCache.Clear();
			ReflectionFactoryCache.Clear();
			CacheGeneration++;
		}

		private static object CreateReflection(
			DiContainer container,
			Type concrete,
			InfoConstructorInjection info)
		{
			var parametersConstructor = info.ListInfoConstructorParameter;
			var lengthParametersConstructor = parametersConstructor.Length;

			var arguments = ArrayPool.Rent(lengthParametersConstructor);

			try
			{
				for (var i = 0; i < lengthParametersConstructor; i++)
				{
					var parameter = parametersConstructor[i];

					if (!container.TryResolve(parameter.ParameterType, out var argument))
					{
						if (parameter.HasDefaultValue)
						{
							argument = parameter.DefaultValue;
						}
						else
						{
							throw new ExceptionUnknownContract(parameter.ParameterType);
						}
					}

					arguments[i] = argument;
				}

				return info.BuilderConstructor.Build(arguments);
			}
			catch (ExceptionCircularDependency)
			{
				throw;
			}
			catch (Exception exception)
			{
				throw new ExceptionConstructorInjector(concrete, exception, parametersConstructor);
			}
			finally
			{
				ArrayPool.Return(arguments);
			}
		}
	}
}
