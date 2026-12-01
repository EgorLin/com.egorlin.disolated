using System;

namespace EgorLin.DIsolated.CodeGen
{
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
	public sealed class GenerateClosedGenericAttribute : Attribute
	{
		public Type OpenGenericType { get; }

		public GenerateClosedGenericAttribute(Type openGenericType)
		{
			OpenGenericType = openGenericType;
		}
	}
}
