using System;
using System.Collections.Generic;

namespace EgorLin.DIsolated.Core
{
	internal static class TypeMeta<T>
	{
		public static readonly Type Type = typeof(T);

		public static readonly bool IsEnumerable =
			Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(IEnumerable<>);

		public static readonly Type ElementType = IsEnumerable ? Type.GetGenericArguments()[0] : null;

		public static readonly IntPtr ElementId = ElementType != null ? ElementType.TypeHandle.Value : IntPtr.Zero;

		public static readonly IntPtr Id = Type.TypeHandle.Value;
	}

	internal static class TypeId<T>
	{
		public static readonly IntPtr Value = TypeMeta<T>.Id;
	}
}
