using System.Runtime.CompilerServices;
using System.Text;

namespace Core
{
	// TODO[kzh8055] : 정리 필요
	/// <summary>
	/// BitFlag
	/// </summary>
	/// <typeparam name="TEnum"></typeparam>
	/// <typeparam name="TRaw"></typeparam>
	public struct BitFlag<TEnum, TRaw>
		where TEnum : struct, Enum
		where TRaw : unmanaged, IComparable, IConvertible, IFormattable
	{
		private TRaw _rawValue = default;
		public TRaw RawValue => _rawValue;

		// public Func<void, TRaw, TRaw> Changed = null!;
		public Action<TRaw, TRaw> ChangedValue = null!;

		#region Constructor
		public BitFlag(TRaw initial)
		{
			_rawValue = initial;
		}

		public BitFlag(TEnum initial)
		{
			_rawValue = Unsafe.As<TEnum, TRaw>(ref initial);
		}
		#endregion Constructor

		public TEnum Value
		{
			get => Unsafe.As<TRaw, TEnum>(ref _rawValue);
			set
			{
				_SetRawValueInternal(Unsafe.As<TEnum, TRaw>(ref value));
			}
		}
		/// <summary>
		/// <paramref name="flag"/> 가 세팅됐는지 여부
		/// </summary>
		/// <param name="flag"></param>
		/// <returns></returns>
		public bool IsFlagSet(TEnum flag)
		{
			var f = Unsafe.As<TEnum, TRaw>(ref flag);
			return (Convert.ToUInt64(_rawValue) & Convert.ToUInt64(f)) != 0;
		}
		/// <summary>
		/// <paramref name="flag"/>를 <paramref name="value"/>로 세팅 
		/// </summary>
		/// <param name="flag"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		public BitFlag<TEnum, TRaw> SetFlag(TEnum flag, bool value = true)
		{
			if (value)
				return Add(flag);

			return Remove(flag);
		}
		/// <summary>
		/// [<paramref name="begin"/>,<paramref name="end"/>] 범위에 있는 bit 들을 조합해 결과 반환
		/// </summary>
		/// <param name="begin"></param>
		/// <param name="end"></param>
		/// <returns></returns>
		public int GetRangeValue(TEnum begin, TEnum end)
		{
			int b = BitFlagUtils.GetBitPosition(begin);
			int e = BitFlagUtils.GetBitPosition(end);
			if (b > e) (b, e) = (e, b); // swap if needed

			int width = e - b + 1;
			ulong raw = Convert.ToUInt64(_rawValue);

			// * 마스크는 해당 영역의 bit 만 1 로 세팅된다
			// ex) 
			// 0000 0001 <- 1
			// 0010 0000 <- 1 << 5
			// 0001 1111 <- (1 << 5) - 1
			// 0111 1100 <- ((1 << 5) - 1) << 2
			ulong mask = ((1UL << width) - 1) << b;
			ulong result = (raw & mask) >> b;

			return (int)result;
		}
		/// <summary>
		/// <paramref name="value"/>를 [<paramref name="begin"/>,<paramref name="end"/>] 범위에 세팅
		/// </summary>
		/// <param name="begin"></param>
		/// <param name="end"></param>
		/// <param name="value"></param>
		public void SetRangeValue(TEnum begin, TEnum end, int value)
		{
			int b = BitFlagUtils.GetBitPosition(begin);
			int e = BitFlagUtils.GetBitPosition(end);
			if (b > e) (b, e) = (e, b); // swap if needed

			int width = e - b + 1;
			ulong mask = ((1UL << width) - 1) << b;
			ulong raw = Convert.ToUInt64(_rawValue);
			var settingValue = Convert.ToUInt64(value) << b;
			raw = (raw & ~mask) | settingValue;
			_SetRawValueInternal(Unsafe.As<ulong, TRaw>(ref raw));
		}

		public void Clear() => _rawValue = default;

		public override string ToString() => Value.ToString();


		public BitFlag<TEnum, TRaw> Add(TEnum flag)
		{
			var f = Unsafe.As<TEnum, TRaw>(ref flag);
			_SetRawValueInternal(Or(_rawValue, f));
			return this;
		}

		public BitFlag<TEnum, TRaw> Remove(TEnum flag)
		{
			var f = Unsafe.As<TEnum, TRaw>(ref flag);
			ulong result = Convert.ToUInt64(_rawValue) & ~Convert.ToUInt64(f);
			_SetRawValueInternal(Unsafe.As<ulong, TRaw>(ref result));
			return this;
		}

		public BitFlag<TEnum, TRaw> Toggle(TEnum flag)
		{
			var f = Unsafe.As<TEnum, TRaw>(ref flag);
			_SetRawValueInternal(Xor(_rawValue, f));
			return this;
		}

		public BitFlag<TEnum, TRaw> SetRawValue(TRaw value)
		{
			_SetRawValueInternal(value);
			return this;
		}

		private void _SetRawValueInternal(TRaw value)
		{
			var prevValue = _rawValue;
			_rawValue = value;
			if (!prevValue.Equals(_rawValue))
			{
				ChangedValue?.Invoke(prevValue, _rawValue);
			}
		}

		// /// <summary>
		// /// 해당 flag 의 bit 자릿수 를 반환
		// /// 
		// /// * log2 를 비트 연산으로 처리(뭐가 더 효츌적인지는 모르겄다)
		// /// </summary>
		// /// <param name="flag"></param>
		// /// <returns></returns>
		// /// <exception cref="ArgumentException"></exception>
		// private static int _GetBitPosition(TEnum flag)
		// {
		// 	if (_IsFlagOverlapped(flag))
		// 		throw new ArgumentException($"{flag} is not a single-bit flag.");

		// 	ulong val = Convert.ToUInt64(flag);

		// 	int pos = 0;
		// 	while (val > 1)
		// 	{
		// 		val >>= 1;
		// 		pos++;
		// 	}
		// 	return pos;
		// }
		/// <summary>
		/// 중첩된 Flag 인지 확인
		/// </summary>
		/// <param name="flag"></param>
		/// <returns></returns>
		// private static bool _IsFlagOverlapped(TEnum flag)
		// {
		// 	ulong val = Convert.ToUInt64(flag);
		// 	return val == 0 || (val & (val - 1)) != 0;
		// }

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static TRaw Or(TRaw a, TRaw b)
		{
			ulong ua = Convert.ToUInt64(a);
			ulong ub = Convert.ToUInt64(b);
			ulong r = ua | ub;
			return Unsafe.As<ulong, TRaw>(ref r);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static TRaw And(TRaw a, TRaw b)
		{
			ulong ua = Convert.ToUInt64(a);
			ulong ub = Convert.ToUInt64(b);
			ulong r = ua & ub;
			return Unsafe.As<ulong, TRaw>(ref r);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static TRaw Xor(TRaw a, TRaw b)
		{
			ulong ua = Convert.ToUInt64(a);
			ulong ub = Convert.ToUInt64(b);
			ulong r = ua ^ ub;
			return Unsafe.As<ulong, TRaw>(ref r);
		}
	}

	public static class BitFlagExtension
	{
		public static string ToHexString<TEnum, TRaw>(this BitFlag<TEnum, TRaw> sss)
			where TEnum : struct, Enum
			where TRaw : unmanaged, IComparable, IConvertible, IFormattable
		{
			return BitFlagUtils.ToHexString(sss.RawValue);
		}

		public static string ToBinaryString<TEnum, TRaw>(this BitFlag<TEnum, TRaw> sss)
			where TEnum : struct, Enum
			where TRaw : unmanaged, IComparable, IConvertible, IFormattable
		{
			return BitFlagUtils.ToBinaryString(sss.RawValue);
		}
	}

	public static class BitFlagUtils
	{
		/// <summary>
		/// 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="value"></param>
		/// <returns></returns>
		public static string ToHexString<T>(T value)
		{
			return $"0x{value:X2}";
		}
		/// <summary>
		/// 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="value"></param>
		/// <param name="prefix"></param>
		/// <returns></returns>
		public static string ToBinaryString<T>(T value, bool prefix = true)
		{
			// width 지정 안 하면 TStorage 크기 기준
			int width = Unsafe.SizeOf<T>() * 8;
			StringBuilder builder = new StringBuilder();

			ulong raw = Convert.ToUInt64(value); // TStorage -> ulong 안전 변환

			for (int i = 0; i < width; i++)
			{
				// MSB부터 채움
				char bit = ((raw >> (width - 1 - i)) & 1) != 0 ? '1' : '0';
				builder.Append(bit);
			}

			// 읽기 편하게 4칸 마다 공백 삽입
			for (int i = builder.Length - 1; i > 0; i--)
			{
				if (i % 4 == 0)
					builder.Insert(i, " ");
			}
			if (prefix)
			{
				builder.Insert(0, "0b ");
			}
			return builder.ToString();
		}

		/// <summary>
		/// 중첩된 Flag 인지 확인
		/// </summary>
		/// <param name="flag"></param>
		/// <returns></returns>
		public static bool IsFlagOverlapped<TEnum>(TEnum flag)
		{
			ulong val = Convert.ToUInt64(flag);
			return val == 0 || (val & (val - 1)) != 0;
		}

		public static int GetBitPosition<TEnum>(TEnum flag)
		{
			if (IsFlagOverlapped(flag))
				throw new ArgumentException($"{flag} is not a single-bit flag.");

			ulong val = Convert.ToUInt64(flag);
			int pos = 0;
			while (val > 1)
			{
				val >>= 1;
				pos++;
			}
			return pos;
		}
	}
}