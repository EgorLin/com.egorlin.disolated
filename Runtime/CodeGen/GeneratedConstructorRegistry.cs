using System;
using System.Collections.Generic;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Injectors.Data.Info;
using EgorLin.DIsolated.Injectors.Exceptions;

namespace EgorLin.DIsolated.CodeGen
{
	public sealed class GeneratedConstructorRegistry
	{
		private readonly Dictionary<IntPtr, Entry> _entries = new Dictionary<IntPtr, Entry>();

		public void Register(Type concrete, Func<DiContainer, object> factory)
		{
			Register(concrete, factory, Type.EmptyTypes);
		}

		public void Register(Type concrete, Func<DiContainer, object> factory, params Type[] parameters)
		{
			var parameterTypes = parameters ?? Type.EmptyTypes;
			_entries[concrete.TypeHandle.Value] = new Entry(concrete, factory, parameterTypes);
		}

		internal bool TryGet(Type concrete, out Entry entry)
		{
			return _entries.TryGetValue(concrete.TypeHandle.Value, out entry);
		}

		internal int Count => _entries.Count;

		internal sealed class Entry
		{
			internal readonly Type Concrete;
			internal readonly Func<DiContainer, object> Factory;
			internal readonly Type[] Parameters;
			internal readonly Func<DiContainer, object> WrappedFactory;

			internal Entry(Type concrete, Func<DiContainer, object> factory, Type[] parameters)
			{
				Concrete = concrete;
				Factory = factory;
				Parameters = parameters;
				WrappedFactory = CreateWrappedFactory(concrete, factory, parameters);
			}

			private static Func<DiContainer, object> CreateWrappedFactory(
				Type concrete,
				Func<DiContainer, object> factory,
				Type[] parameters)
			{
				return container =>
				{
					try
					{
						return factory(container);
					}
					catch (ExceptionCircularDependency)
					{
						throw;
					}
					catch (Exception exception)
					{
						throw new ExceptionConstructorInjector(
							concrete,
							exception,
							GetGeneratedParameters(parameters));
					}
				};
			}

			private static InfoConstructorParameter[] GetGeneratedParameters(Type[] parameters)
			{
				if (parameters == null || parameters.Length == 0)
				{
					return Array.Empty<InfoConstructorParameter>();
				}

				var result = new InfoConstructorParameter[parameters.Length];

				for (var i = 0; i < parameters.Length; i++)
				{
					result[i] = new InfoConstructorParameter(parameters[i], false, null);
				}

				return result;
			}
		}
	}
}
