using System.Collections;
using Core;

namespace FC.CPU
{
	/// <summary>
	/// CPU 접근 가능
	/// 
	/// TODO[kzh8055] 이름 변경 고려
	/// - ICPUAccessible 는 'CPU 에 접근 가능한' 이므로 CPU 가 아닌 CPU 에 접근하려는 측에서 갖을만한 이름
	/// </summary>
	public interface ICpu
	{
		IBus Bus { get; }
		CPURegister Register { get; }

		byte Fetch();
		ushort Fetch2byte();
		void StackPush(byte value);
		void StackPushAddress(ushort value);
		byte StackPop();

		void RequestNMI();
	}

	public partial class CPU : ICpu
	{
		private bool _nmiRequested;
		private bool _irqRequested;

		private CPURegister _register = new CPURegister();

		private IBus _bus = null!;
		// private InstructionParser _parser;

		public CPU()
		{
			// _parser = new(this);
		}

		public void SetStatusFlag(EStatusFlag flag, bool value)
		{
			_register.Status.SetFlag(flag, value);
		}

		public bool GetStatusFlag(EStatusFlag flag)
		{
			return _register.Status.IsFlagSet(flag);
		}

		private int _tempCount = 0;

		private FileLogger _fileLogger = new FileLogger("../../../Test.txt");
		public int ExecuteInstruction()
		{
			var instruction = Parse();
			var baseInstruction = instruction as BaseInstruction;
			if (baseInstruction != null)
			{
				baseInstruction.OpCode = _currentOpCode;
				baseInstruction.Logger = _fileLogger;
				
			}
			var cycle = instruction.Execute();
			// instruction.Log();

			return cycle;
		}

		#region ICpu
		public IBus Bus
		{
			get { return _bus; }
			set { _bus = value; }
		}

		public CPURegister Register => _register;

		/// <summary>
		/// 현재 PC 가 가르키는 요소 1byte 를 가져온다
		/// 
		/// * (원본 코드에서)함수를 별도로 만든 이유는 PC 를 address 로 사용했기때문
		/// </summary>
		/// <returns></returns>
		public byte Fetch()
		{
			return _bus.Read(_register.PC++);
		}
		/// <summary>
		/// 현재 PC 가 가르키는 요소 2byte 를 가져온다
		/// </summary>
		/// <returns></returns>
		public ushort Fetch2byte()
		{
			var lowByte = Fetch();
			var highByte = Fetch();

			return CPUUtils.Merge2Byte(lowByte, highByte);
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="value"></param>
		public void StackPush(byte value)
		{
			_bus.Write((ushort)(0x0100 + _register.SP), value);
			--_register.SP;
			_register.SP &= 0x00FF;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="value"></param>
		public void StackPushAddress(ushort value)
		{
			StackPush((byte)((value >> 8) & 0xFF));
			StackPush((byte)(value & 0xFF));
		}

		public byte StackPop()
		{
			++_register.SP;
			_register.SP &= 0x00FF;

			return _bus.Read((ushort)(0x0100 + _register.SP));
		}

		public void RequestNMI()
		{
			// throw new NotImplementedException();
			_nmiRequested = true;
		}
		#endregion ICpu

		public void Reset()
		{
			// A = X = Y = 0;
			_register.A = 0;
			_register.X = 0;
			_register.Y = 0;

			// SP = 0xFD;
			// status = 0x24;
			// // 0b 0010 0100

			_register.SP = 0xFD;
			_register.Status.SetFlag(EStatusFlag.Unused);
			_register.Status.SetFlag(EStatusFlag.Interrupt);

			// byte low = bus.Read(0xFFFC);
			// byte high = bus.Read(0xFFFD);
			// PC = (ushort)((high << 8) | low);

			byte low = _bus.Read(0xFFFC);
			byte high = _bus.Read(0xFFFD);
			_register.PC = (ushort)((high << 8) | low);

			_fileLogger.Log(_register.GetStatusDetailString("Init "));
		}
	}

	public static class ICpuExtension
	{
		/// <summary>
		/// 
		/// </summary>
		/// <param name="cpu"></param>
		/// <param name="value"></param>
		public static void StackPush2Byte(this ICpu cpu, ushort value)
		{
			var result = CPUUtils.Seperate(value);

			cpu.StackPush(result.high);
			cpu.StackPush(result.low);
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="cpu"></param>
		/// <returns></returns>
		public static ushort StackPop2Byte(this ICpu cpu)
		{
			byte low = cpu.StackPop();
			byte high = cpu.StackPop();

			return CPUUtils.Merge2Byte(low, high);
		}
	}
}