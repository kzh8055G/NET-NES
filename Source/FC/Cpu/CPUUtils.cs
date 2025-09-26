namespace FC.CPU
{
	public static class CPUUtils
	{
		/// <summary>
		/// 2byte 중 상위 1byte(0xFF00)이 서로 다른지 여부
		/// </summary>
		/// <param name="baseAddr"></param>
		/// <param name="effectiveAddr"></param>
		/// <returns></returns>
		public static bool HasPageCrossPenalty(ushort baseAddr, ushort effectiveAddr)
		{
			return (baseAddr & 0xFF00) != (effectiveAddr & 0xFF00);
		}

		public static ushort Merge2Byte(byte lowByte, byte highByte)
		{
			return (ushort)((highByte << 8) | lowByte);
		}

		public static (byte low, byte high) Seperate(ushort value)
		{
			byte high = (byte)((value >> 8) & 0xFF);
			byte low = (byte)(value & 0xFF);

			return (low, high);
		}

		// /// <summary>
		// /// 
		// /// </summary>
		// /// <param name="value"></param>
		// /// <returns></returns>
		// public static EStatusFlag CheckZeroNegativeFlag(byte value)
		// {
		// 	EStatusFlag flags = EStatusFlag.None;
		// 	if (value == 0)
		// 		flags |= EStatusFlag.Zero;
		// 	if ((value & 0x80) != 0)
		// 		flags |= EStatusFlag.Negative;

		// 	return flags;
		// }
	}
}