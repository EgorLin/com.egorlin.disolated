using System;
using System.Collections.Generic;
using System.Text;

namespace EgorLin.DIsolated.Injectors.Exceptions
{
	public sealed class ExceptionCircularDependency : Exception
	{
		public IReadOnlyList<Type> Chain { get; }

		public ExceptionCircularDependency(Type[] chain)
			: base(BuildMessage(chain))
		{
			Chain = chain;
		}

		private static string BuildMessage(Type[] chain)
		{
			var sb = new StringBuilder("Circular dependency detected: ");
			for (var i = 0; i < chain.Length; i++)
			{
				if (i > 0)
				{
					sb.Append(" -> ");
				}

				sb.Append(chain[i].Name);
			}

			return sb.ToString();
		}
	}
}
