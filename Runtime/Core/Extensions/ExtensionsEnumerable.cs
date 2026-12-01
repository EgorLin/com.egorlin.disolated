using System.Collections.Generic;

namespace EgorLin.DIsolated.Core.Extensions
{
	internal static class ExtensionsEnumerable
	{
		public static IEnumerable<T> Reversed<T>(this IList<T> items)
		{
			for (var i = items.Count - 1; i >= 0; i--)
			{
				yield return items[i];
			}
		}

		internal static void Clear()
		{
		}
	}
}
