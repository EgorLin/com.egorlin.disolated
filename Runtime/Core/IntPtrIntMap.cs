using System;
using System.Runtime.CompilerServices;

namespace EgorLin.DIsolated.Core
{
	internal struct IntPtrIntMap
	{
		private IntPtr[] _keys;
		private int[] _values;
		private int _mask;
		private int _shift;
		private int _count;

		internal int Count => _count;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private int BucketIndex(IntPtr key)
		{
			return (int)(((ulong)(long)key * 11400714819323198485UL) >> _shift);
		}

		internal void EnsureCapacity(int required)
		{
			if (required <= 0)
			{
				return;
			}

			var cap = _keys == null ? 4 : _keys.Length;

			if (_keys != null && required * 4 <= cap * 3)
			{
				return;
			}

			while (required * 4 > cap * 3)
			{
				cap <<= 1;
			}

			AllocateOrRehash(cap);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal bool TryGetValue(IntPtr key, out int value)
		{
			if (_count == 0)
			{
				value = 0;
				return false;
			}

			var keys = _keys;
			var mask = _mask;
			var index = BucketIndex(key);

			while (true)
			{
				var k = keys[index];

				if (k == key)
				{
					value = _values[index];
					return true;
				}

				if (k == IntPtr.Zero)
				{
					value = 0;
					return false;
				}

				index = (index + 1) & mask;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal bool ContainsKey(IntPtr key)
		{
			if (_count == 0)
			{
				return false;
			}

			var keys = _keys;
			var mask = _mask;
			var index = BucketIndex(key);

			while (true)
			{
				var k = keys[index];

				if (k == key)
				{
					return true;
				}

				if (k == IntPtr.Zero)
				{
					return false;
				}

				index = (index + 1) & mask;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal bool SetOrAdd(IntPtr key, int value, out int previous)
		{
			if (_keys == null || (_count + 1) * 4 > _keys.Length * 3)
			{
				Grow();
			}

			var keys = _keys;
			var mask = _mask;
			var index = BucketIndex(key);

			while (true)
			{
				var k = keys[index];

				if (k == key)
				{
					previous = _values[index];
					_values[index] = value;
					return false;
				}

				if (k == IntPtr.Zero)
				{
					keys[index] = key;
					_values[index] = value;
					_count++;
					previous = 0;
					return true;
				}

				index = (index + 1) & mask;
			}
		}

		internal void Clear()
		{
			if (_keys != null && _count > 0)
			{
				Array.Clear(_keys, 0, _keys.Length);
				_count = 0;
			}
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private void Grow()
		{
			var newCap = _keys == null ? 4 : _keys.Length << 1;
			AllocateOrRehash(newCap);
		}

		private void AllocateOrRehash(int cap)
		{
			var oldKeys = _keys;
			var oldValues = _values;

			var newKeys = new IntPtr[cap];
			var newValues = new int[cap];
			var mask = cap - 1;
			var shift = 64 - Log2(cap);

			if (oldKeys != null && _count > 0)
			{
				for (var i = 0; i < oldKeys.Length; i++)
				{
					var k = oldKeys[i];

					if (k == IntPtr.Zero)
					{
						continue;
					}

					var idx = (int)(((ulong)(long)k * 11400714819323198485UL) >> shift);

					while (newKeys[idx] != IntPtr.Zero)
					{
						idx = (idx + 1) & mask;
					}

					newKeys[idx] = k;
					newValues[idx] = oldValues[i];
				}
			}

			_keys = newKeys;
			_values = newValues;
			_mask = mask;
			_shift = shift;
		}

		private static int Log2(int powerOfTwo)
		{
			var log = 0;
			var v = powerOfTwo;

			while ((v >>= 1) != 0)
			{
				log++;
			}

			return log;
		}
	}
}
