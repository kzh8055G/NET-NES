using System.Text;
using Core;

namespace FC.CPU
{
	public enum ECPURegister
	{
		None = 0,

		A,
		X,
		Y,
		Status,

		PC,
		SP,
	}

	public enum EStatusFlag
	{
		None = 0,
		Carry = 1 << 0,
		Zero = 1 << 1,
		Interrupt = 1 << 2,
		DecimalMode = 1 << 3,
		Break = 1 << 4,
		Unused = 1 << 5,
		Overflow = 1 << 6,
		Negative = 1 << 7,
	}

	public class CPURegister
	{
		/// <summary>
		/// Accumulator
		/// </summary>
		public byte A = 0;
		/// <summary>
		/// Index X
		/// </summary>
		public byte X = 0;
		/// <summary>
		/// Index Y
		/// </summary>
		public byte Y = 0;
		/// <summary>
		/// Status
		/// </summary>
		public BitFlag<EStatusFlag, byte> Status;
		/// <summary>
		/// Program Counter
		/// </summary>
		public ushort PC;
		/// <summary>
		/// Stack Pointer
		/// </summary>
		public ushort SP;
	}

	public static class CPURegisterExtension
	{
		/// <summary>
		/// <paramref name="value"/>의 Zero, Negative 비트를 Status 에 세팅
		/// </summary>
		/// <param name="value"></param>
		public static void SetStatusZeroNegative(this CPURegister reg, byte value)
		{
			reg.Status.SetFlag(EStatusFlag.Zero, value == 0);
			reg.Status.SetFlag(EStatusFlag.Negative, (value & 0x80) != 0);
		}
		/// <summary>
		/// helper 
		/// </summary>
		/// <param name="reg"></param>
		/// <param name="flag"></param>
		/// <param name=""></param>
		// public static void SetStatusFlag(this CPURegister reg, EStatusFlag flag, bool value = true)
		// {
		// 	reg.Status.SetFlag(flag, value);
		// }

		public static int GetRegister(this CPURegister reg, ECPURegister regType)
		{
			return regType switch
			{
				ECPURegister.A => reg.A,
				ECPURegister.X => reg.X,
				ECPURegister.Y => reg.Y,
				ECPURegister.Status => reg.Status.RawValue,
				ECPURegister.PC => reg.PC,
				ECPURegister.SP => reg.SP,
				_ => -1,
			};
		}

		public static void SetRegister(this CPURegister reg, ECPURegister regType, int value)
		{
			switch (regType)
			{
				case ECPURegister.A:
					{
						reg.A = (byte)value;
						break;
					}
				case ECPURegister.X:
					{
						reg.X = (byte)value;
						break;
					}
				case ECPURegister.Y:
					{
						reg.Y = (byte)value;
						break;
					}
				case ECPURegister.Status:
					{
						reg.Status.SetRawValue((byte)value);
						break;
					}
				case ECPURegister.PC:
					{
						reg.PC = (ushort)value;
						break;
					}
				case ECPURegister.SP:
					{
						reg.SP = (ushort)value;
						break;
					}
			}
		}

		public static string GetStatusDetailString(this CPURegister reg, string prefix = "")
		{
			var builder = new StringBuilder();
			builder.Append($"{prefix}(Status ");
			var enumerable = Enum.GetValues(typeof(EStatusFlag)).Cast<EStatusFlag>().Where(_ => _ != EStatusFlag.None);
			foreach (var flag in enumerable)
			{
				string name = GetStatusFlagShortName(flag);
				int value = reg.Status.IsFlagSet(flag) ? 1 : 0;
				builder.Append($"[{name}:{value}]");
			}
			builder.Append(")");

			return builder.ToString();
		}

		private static string GetStatusFlagShortName(EStatusFlag flag)
		{
			switch (flag)
			{
				case EStatusFlag.Interrupt: return "I";
				case EStatusFlag.Negative: return "N";
				case EStatusFlag.Carry: return "C";
				case EStatusFlag.Overflow: return "V";
				case EStatusFlag.Unused: return "UNUSED";
				case EStatusFlag.DecimalMode: return "D";
				case EStatusFlag.Break: return "B";
				case EStatusFlag.Zero: return "Z";
			}
			return string.Empty;
		}
	}
}