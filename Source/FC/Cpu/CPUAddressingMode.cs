namespace FC.CPU
{
	public struct AddressingModeResult
	{
		public ushort address;
		public int extraCycle;

		public static AddressingModeResult Empty()
		{
			return new AddressingModeResult()
			{
				address = 0,
				extraCycle = 0,
			};
		}
	}

	public interface IAddressingMode
	{
		AddressingModeResult Execute();
	}

	/// <summary>
	/// Addressing Mode
	/// </summary>
	public abstract class BaseAddressingMode : IAddressingMode
	{
		public ICpu Cpu { get; set; } = null!;

		public abstract AddressingModeResult Execute();
	}

	/// <summary>
	/// Immediate
	/// 
	/// opcode 다음 숫자를 실제 값으로 해석
	/// </summary>
	public class Immediate : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			if (Cpu == null)
				throw new NullReferenceException();

			var result = new AddressingModeResult
			{
				address = Cpu.Register.PC++,
				extraCycle = 0,
			};
			return result;
		}
	}
	/// <summary>
	/// ZeroPage
	/// 
	/// opcode 다음 파라미터를 베이스 주소로하고 특정 레지스터(_regType) 의 값을 인덱스로 주소 계산
	/// </summary>
	public class ZeroPage : BaseAddressingMode
	{
		private ECPURegister _regType;
		public ZeroPage(ECPURegister regType = ECPURegister.None)
		{
			_regType = regType;
		}
		public override AddressingModeResult Execute()
		{
			if (Cpu == null)
				throw new NullReferenceException();

			byte addressIndex = 0;

			if (_regType != ECPURegister.None)
				addressIndex = (byte)Cpu.Register.GetRegister(_regType);

			return new AddressingModeResult
			{
				address = (byte)(Cpu.Bus.Read(Cpu.Register.PC++) + addressIndex),
				extraCycle = 0,
			};
		}
	}

	/// <summary>
	/// 
	/// </summary>
	public class Implied : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			return AddressingModeResult.Empty();
		}
	}

	/// <summary>
	/// 
	/// </summary>
	public class Accumulator : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			return AddressingModeResult.Empty();
		}
	}

	/// <summary>
	/// 절대 주소(16bit) 로 해석
	/// </summary>
	public class Absolute : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			if (Cpu == null)
				throw new NullReferenceException();

			return new AddressingModeResult
			{
				address = Cpu.Fetch2byte(),
				extraCycle = 0,
			};
		}
	}

	public class AbsoluteX : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			if (Cpu == null)
				throw new NullReferenceException();

			var baseAddress = Cpu.Fetch2byte();
			var address = (ushort)(baseAddress + Cpu.Register.X);
			int extraCycle = CPUUtils.HasPageCrossPenalty(baseAddress, address) ? 1 : 0;
			return new AddressingModeResult
			{
				address = address,
				extraCycle = extraCycle,
			};
		}
	}

	public class AbsoluteY : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			if (Cpu == null)
				throw new NullReferenceException();

			var baseAddress = Cpu.Fetch2byte();
			var address = (ushort)(baseAddress + Cpu.Register.Y);
			int extraCycle = CPUUtils.HasPageCrossPenalty(baseAddress, address) ? 1 : 0;
			return new AddressingModeResult
			{
				address = address,
				extraCycle = extraCycle,
			};
		}
	}

	/// <summary>
	/// Indreict
	/// 
	/// The JMP instruction has a special indirect addressing mode 
	/// that can jump to the address stored in a 16-bit pointer anywhere in memory.
	/// </summary>
	public class Indirect : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			ushort address = Cpu.Fetch2byte();

			byte low = Cpu.Bus.Read(address);

			// 하위 1byte 가 모두 1 일땐
			// 상위 1byte 만 이용해 데이터를 읽어들이고 
			// 아니라면 address 다음 byte 
			// ??? 왜 이렇게 하는건가?
			byte high = (address & 0x00FF) == 0x00FF ?
				Cpu.Bus.Read((ushort)(address & 0xFF00)) :
				Cpu.Bus.Read((ushort)(address + 1));

			return new AddressingModeResult
			{
				address = (ushort)((high << 8) | low),
				extraCycle = 0,
			};
		}

	}

	public class IndirectX : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{

			byte zp = Cpu.Fetch();
			byte ptr = (byte)(zp + Cpu.Register.X);

			var bus = Cpu.Bus;
			ushort address = (ushort)(bus.Read(ptr) | (bus.Read((byte)(ptr + 1)) << 8));
			return new AddressingModeResult
			{
				address = address,
				extraCycle = 0,
			};
		}
	}

	public class IndirectY : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			byte zp = Cpu.Fetch();
			var bus = Cpu.Bus;
			ushort baseAddress = (ushort)(bus.Read(zp) | bus.Read((byte)(zp + 1)) << 8);
			ushort effective = (ushort)(baseAddress + Cpu.Register.Y);

			int extraCycle = CPUUtils.HasPageCrossPenalty(baseAddress, effective) ? 1 : 0;

			return new AddressingModeResult
			{
				address = effective,
				extraCycle = extraCycle,
			};
		}
	}

	public class Relative : BaseAddressingMode
	{
		public override AddressingModeResult Execute()
		{
			sbyte offset = (sbyte)Cpu.Fetch();
			ushort address = (ushort)(Cpu.Register.PC + offset);

			int extraCycle = CPUUtils.HasPageCrossPenalty(Cpu.Register.PC, address) ? 1 : 0;

			return new AddressingModeResult
			{
				address = address,
				extraCycle = extraCycle,
			};
		}
	}
}