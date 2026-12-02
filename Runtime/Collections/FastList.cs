using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace EgorLin.DIsolated.Collections
{
	internal sealed class FastList<T>
	{
		private T[] _data;
		private int _length;
		private readonly EqualityComparer<T> _comparer = EqualityComparer<T>.Default;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public FastList(int capacity = 4)
		{
			if (capacity < 1)
			{
				capacity = 4;
			}

			_data = new T[capacity];
			_length = 0;
		}

		public int Count
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => _length;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void Add(T value)
		{
			if (_length == _data.Length)
			{
				Array.Resize(ref _data, _data.Length * 2);
			}

			_data[_length++] = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool Remove(T value)
		{
			for (var i = 0; i < _length; i++)
			{
				if (!_comparer.Equals(value, _data[i]))
				{
					continue;
				}

				_length--;
				if (i < _length)
				{
					Array.Copy(_data, i + 1, _data, i, _length - i);
				}

				_data[_length] = default;
				return true;
			}

			return false;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void Clear()
		{
			if (_length <= 0)
			{
				return;
			}

			Array.Clear(_data, 0, _length);
			_length = 0;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Enumerator GetEnumerator()
		{
			return new Enumerator(_data, _length);
		}

		public struct Enumerator
		{
			private readonly T[] _data;
			private readonly int _length;
			private int _index;
			private T _current;

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			internal Enumerator(T[] data, int length)
			{
				_data = data;
				_length = length;
				_index = 0;
				_current = default;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public bool MoveNext()
			{
				if (_index >= _length)
				{
					return false;
				}

				_current = _data[_index++];
				return true;
			}

			public T Current
			{
				[MethodImpl(MethodImplOptions.AggressiveInlining)]
				get => _current;
			}
		}
	}
}
