using System;

namespace EgorLin.DIsolated.Core
{
	internal static class BindingDescriptorCache
	{
		private const int InitialCapacity = 128;
		private const int LoadNumerator = 3;
		private const int LoadDenominator = 4;

		private static BindingDescriptor[] _table = new BindingDescriptor[InitialCapacity];
		private static int _count;

		internal static BindingDescriptor Get(Type contract, Type concrete, BindingKind kind)
		{
			var contractId = contract.TypeHandle.Value;
			var concreteId = concrete.TypeHandle.Value;
			var table = _table;
			var mask = table.Length - 1;
			var index = Hash(contractId, concreteId, kind) & mask;

			while (true)
			{
				var descriptor = table[index];

				if (descriptor == null)
				{
					break;
				}

				if (descriptor.ContractId == contractId &&
				    descriptor.Concrete == concrete &&
				    descriptor.Kind == kind)
				{
					return descriptor;
				}

				index = (index + 1) & mask;
			}

			if ((_count + 1) * LoadDenominator > table.Length * LoadNumerator)
			{
				table = Resize(table);
				mask = table.Length - 1;
				index = Hash(contractId, concreteId, kind) & mask;

				while (table[index] != null)
				{
					index = (index + 1) & mask;
				}
			}

			var created = new BindingDescriptor(contract, concrete, contractId, kind);
			table[index] = created;
			_count++;

			return created;
		}

		internal static void Reset()
		{
			_table = new BindingDescriptor[InitialCapacity];
			_count = 0;
		}

		internal static int Count => _count;

		private static BindingDescriptor[] Resize(BindingDescriptor[] oldTable)
		{
			var table = new BindingDescriptor[oldTable.Length * 2];
			var mask = table.Length - 1;

			for (var i = 0; i < oldTable.Length; i++)
			{
				var descriptor = oldTable[i];

				if (descriptor == null)
				{
					continue;
				}

				var index = Hash(
					descriptor.ContractId,
					descriptor.Concrete.TypeHandle.Value,
					descriptor.Kind) & mask;

				while (table[index] != null)
				{
					index = (index + 1) & mask;
				}

				table[index] = descriptor;
			}

			_table = table;
			return table;
		}

		private static int Hash(IntPtr contractId, IntPtr concreteId, BindingKind kind)
		{
			unchecked
			{
				var hash = (int)(long)contractId;
				hash = (hash * 397) ^ (int)(long)concreteId;
				hash = (hash * 397) ^ (int)kind;
				hash ^= hash >> 16;
				return hash;
			}
		}
	}
}
