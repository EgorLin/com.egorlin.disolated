using System;
using System.Collections.Generic;
using EgorLin.DIsolated.Injectors.Exceptions;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace EgorLin.DIsolated.Core
{
	internal static class ResolutionCycleGuard
	{
		[ThreadStatic]
		private static Type[] _stack;

		[ThreadStatic]
		private static int _depth;

		internal static void Push(Type concrete)
		{
			if (_stack == null)
			{
				_stack = new Type[16];
			}
			else
			{
				for (var i = 0; i < _depth; i++)
				{
					if (_stack[i] == concrete)
					{
						var length = _depth - i + 1;
						var cycle = new Type[length];
						Array.Copy(_stack, i, cycle, 0, _depth - i);
						cycle[length - 1] = concrete;
						throw new ExceptionCircularDependency(cycle);
					}
				}

				if (_depth == _stack.Length)
				{
					Array.Resize(ref _stack, _stack.Length * 2);
				}
			}

			_stack[_depth++] = concrete;
		}

		internal static void Pop()
		{
			if (_depth > 0)
			{
				_stack[--_depth] = null;
			}
		}

		internal static void Reset()
		{
			if (_stack != null && _depth > 0)
			{
				Array.Clear(_stack, 0, _depth);
				_depth = 0;
			}
		}
	}
}
#endif

namespace EgorLin.DIsolated.CodeGen
{
	public static class CodeGenDiagnostics
	{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
		private static readonly HashSet<Type> FallbackTypes = new HashSet<Type>();
#endif

		public static bool LogReflectionFallbacks { get; set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
		public static IReadOnlyCollection<Type> ReflectionFallbackTypes => FallbackTypes;

		public static void Clear()
		{
			FallbackTypes.Clear();
		}

		internal static void RecordReflectionFallback(Type concrete)
		{
			if (FallbackTypes.Add(concrete) && LogReflectionFallbacks)
			{
				UnityEngine.Debug.LogWarning(
					$"[DIsolated] Reflection fallback for {concrete.FullName}. Add [GenerateConstructor], GeneratedConstructors.Require<T>(), or [GenerateClosedGeneric].");
			}
		}
#else
		public static IReadOnlyCollection<Type> ReflectionFallbackTypes => Array.Empty<Type>();

		public static void Clear()
		{
		}
#endif
	}
}
