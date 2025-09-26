using System.Diagnostics.CodeAnalysis;
using System.Text;
using Core;

namespace FC.CPU
{

	public interface IInstruction
	{
		int Execute();
	}

	public abstract class BaseInstruction : IInstruction
	{
		protected int Cycle { get; private set; }
		protected ICpu _cpu;
		public ILogger Logger { get; set; } = null!;

		public byte OpCode { get; set; } = 0;

		public BaseInstruction(ICpu cpuAccessible,
			int cycle)
		{
			_cpu = cpuAccessible;
			Cycle = cycle;
		}

		public int Execute()
		{
			byte prevStatus = _cpu.Register.Status.RawValue;
			int result = _Execute();
			byte currentStatus = _cpu.Register.Status.RawValue;
			var builder = Log();
			if (prevStatus != currentStatus)
			{
				builder.AppendLine();
				builder.Append(_cpu.Register.GetStatusDetailString("=> "));
			}
			Logger.Log(builder.ToString());
			return result;
		}

		protected abstract int _Execute();

		public abstract string OpCodeName { get; }

		public StringBuilder Log()
		{
			StringBuilder strbuilder = new();
			strbuilder.Append($"{BitFlagUtils.ToHexString(OpCode)}.");
			strbuilder.Append(OpCodeName);
			_Log(strbuilder);
			return strbuilder;
		}

		protected abstract void _Log(StringBuilder strBuilder);
	}

	// public interface IAccessor
	// {
	// 	byte Read();
	// 	void Write(byte value);
	// 	void Log(StringBuilder builder);
	// }
	/// <summary>
	/// 
	/// </summary>
	public struct ShiftAdapter
	{
		private ICpu _cpu;
		private BaseAddressingMode _addressingMode;

		private AddressingModeResult _modeResult;
		private byte _memoryValue;

		private byte _resultValue;
		public ShiftAdapter(ICpu cpu, BaseAddressingMode mode)
		{
			_cpu = cpu;
			_addressingMode = mode;
		}

		public byte Read()
		{
			if (_addressingMode is Accumulator)
			{
				return _cpu.Register.A;
			}
			else
			{
				_modeResult = _addressingMode.Execute();
				_memoryValue = _cpu.Bus.Read(_modeResult.address);
				return _memoryValue;
			}
		}

		public void Write(byte value)
		{
			_resultValue = value;
			if (_addressingMode is Accumulator)
			{
				_cpu.Register.A = value;
			}
			else
			{
				_cpu.Bus.Write(_modeResult.address, value);
			}
			_cpu.Register.SetStatusZeroNegative(_resultValue);
		}

		public void Log(StringBuilder strBuilder)
		{
			if (_addressingMode is Accumulator)
				strBuilder.Append(" A");
			else if (_addressingMode is Immediate)
				strBuilder.Append($" #${_memoryValue}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_resultValue}");
		}
	}
	/// <summary>
	/// LOAD 
	/// 
	/// 특정 register 에 값을 로드한다
	/// </summary>
	public class Load : BaseInstruction
	{
		private BaseAddressingMode _mode;
		private ECPURegister _targetReg;
		private AddressingModeResult _modeResult;

		public override string OpCodeName => $"LD{_targetReg}";

		public Load(ICpu cpuAccessible,
			ECPURegister targetReg,
			BaseAddressingMode addressingMode,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = addressingMode;
			_targetReg = targetReg;
		}

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();
			var value = _cpu.Bus.Read(_modeResult.address);
			_cpu.Register.SetRegister(_targetReg, value);
			_cpu.Register.SetStatusZeroNegative(value);

			var resultCycle = Cycle + _modeResult.extraCycle;

			return resultCycle;
		}

		protected override void _Log(StringBuilder builder)
		{
			var value = _cpu.Register.GetRegister(_targetReg);
			if (_mode is Immediate)
				builder.Append($" #${value}");
			else
				builder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			builder.Append(Utils.GetAddressingModeString(_mode));
			builder.Append($" -> {value}");
		}
	}

	/// <summary>
	/// STORE
	/// 
	/// 특정 register 의 값을 메모리에 저장한다
	/// </summary>
	public class Store : BaseInstruction
	{
		private BaseAddressingMode _mode;
		private ECPURegister _targetReg;
		private AddressingModeResult _modeResult;

		public Store(ICpu cpuAccessible,
			ECPURegister targetReg,
			BaseAddressingMode addressingMode,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = addressingMode;
			_targetReg = targetReg;
		}

		public override string OpCodeName => $"ST{_targetReg}";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();
			var regValue = (byte)_cpu.Register.GetRegister(_targetReg);

			_cpu.Bus.Write(_modeResult.address, regValue);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");
			strBuilder.Append(Utils.GetAddressingModeString(_mode));
			strBuilder.Append($" -> {_cpu.Register.GetRegister(_targetReg)}");
		}
	}

	/// <summary>
	/// TRR - Transfer Register To Register 간 복사
	/// </summary>
	public class TransferRegToReg : BaseInstruction
	{
		private ECPURegister _sourceReg;
		private ECPURegister _destReg;

		public TransferRegToReg(ICpu cpuAccessible,
			ECPURegister destReg,
			ECPURegister sourceReg,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_destReg = destReg;
			_sourceReg = sourceReg;
		}

		public override string OpCodeName => $"T{_sourceReg}{_destReg}";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			var sourceValue = register.GetRegister(_sourceReg);
			register.SetRegister(_destReg, sourceValue);

			register.SetStatusZeroNegative((byte)sourceValue);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.GetRegister(_destReg)}");
		}
	}
	/// <summary>
	/// TSX - Transfer StackPointer To reg X
	/// </summary>
	public class TransferSP2X : BaseInstruction
	{
		public TransferSP2X(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "TSX";

		protected override int _Execute()
		{
			var register = _cpu.Register;
			register.X = (byte)register.SP;

			register.SetStatusZeroNegative(register.X);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.X}");
		}
	}

	/// <summary>
	/// TXS - Transfer reg X To StackPointer
	/// </summary>
	public class TransferX2SP : BaseInstruction
	{
		public TransferX2SP(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "TXS";

		protected override int _Execute()
		{
			_cpu.Register.SP = _cpu.Register.X;
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.SP}");
		}
	}
	/// <summary>
	/// PHA - Push A Reg Value
	/// </summary>
	public class PHA : BaseInstruction
	{
		public PHA(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "PHA";

		protected override int _Execute()
		{
			_cpu.StackPush(_cpu.Register.A);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}
	/// <summary>
	/// PHP - 
	/// </summary>
	public class PHP : BaseInstruction
	{
		public PHP(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "PHP";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			BitFlag<EStatusFlag, byte> tempStatus = new(register.Status.Value);
			tempStatus.SetFlag(EStatusFlag.Break | EStatusFlag.Unused);
			_cpu.StackPush(tempStatus.RawValue);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.Status.RawValue}");
		}
	}

	/// <summary>
	/// PLA - Pop To reg A
	/// </summary>
	public class PLA : BaseInstruction
	{
		public PLA(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "PLA";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			register.A = _cpu.StackPop();
			register.SetStatusZeroNegative(register.A);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}
	/// <summary>
	/// PLP - Pop To Status Reg
	/// </summary>
	public class PLP : BaseInstruction
	{
		public PLP(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "PLP";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			var value = _cpu.StackPop();
			register.Status.SetRawValue(value);
			register.Status.SetFlag(EStatusFlag.Unused);
			register.Status.SetFlag(EStatusFlag.Break, false);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.Status}");
		}
	}

	/// <summary>
	/// AND - reg A 와 AND 연산 후 다시 A에 대
	/// </summary>
	public class AND : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		private AddressingModeResult _modeResult;
		private byte _value;
		#endregion Debug

		public AND(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
			_mode.Cpu = cpuAccessible;
		}

		public override string OpCodeName => "AND";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			_modeResult = _mode.Execute();
			_value = _cpu.Bus.Read(_modeResult.address);
			register.A = (byte)(register.A & _value);
			register.SetStatusZeroNegative(register.A);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append(Utils.GetAddressingModeString(_mode));
			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}

	/// <summary>
	/// EOR - A 와 XOR 논리 베타 연산
	/// </summary>
	public class ExclusiveOrA : BaseInstruction
	{
		private BaseAddressingMode _mode;
		#region Debug
		private AddressingModeResult _modeResult;
		private byte _value;
		#endregion
		public ExclusiveOrA(ICpu cpu, BaseAddressingMode mode, int cycle)
		: base(cpu, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => "EOR";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			_modeResult = _mode.Execute();
			_value = _cpu.Bus.Read(_modeResult.address);

			register.A = (byte)(register.A ^ _value);
			register.SetStatusZeroNegative(register.A);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append(Utils.GetAddressingModeString(_mode));
			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}

	/// <summary>
	/// ORA - A 와 OR 연산 후 결과를 A 에 저장
	/// </summary>
	public class OrA : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		private AddressingModeResult _modeResult;
		private byte _value;

		#endregion

		public OrA(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => "ORA";

		protected override int _Execute()
		{
			var register = _cpu.Register;
			_modeResult = _mode.Execute();
			_value = _cpu.Bus.Read(_modeResult.address);

			register.A = (byte)(register.A | _value);
			register.SetStatusZeroNegative(register.A);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append(Utils.GetAddressingModeString(_mode));
			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.A}");

		}
	}

	/// <summary>
	/// BIT
	/// </summary>
	public class BIT : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		private AddressingModeResult _modeResult;
		private byte _result;
		#endregion

		public BIT(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => "BIT";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			_modeResult = _mode.Execute();
			_result = _cpu.Bus.Read(_modeResult.address);

			register.Status.SetFlag(EStatusFlag.Zero, (register.A & _result) == 0);
			register.Status.SetFlag(EStatusFlag.Negative, (_result & 0x80) != 0);
			register.Status.SetFlag(EStatusFlag.Overflow, (_result & 0x40) != 0);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append(Utils.GetAddressingModeString(_mode));
			if (_mode is Immediate)
				strBuilder.Append($" #${_result}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.Status.RawValue}");
		}
	}

	/// <summary>
	/// ADC - Add with Carry
	/// 
	/// A = A + memory + C
	/// </summary>
	public class AddCarry : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		private AddressingModeResult _modeResult;
		private byte _value;
		#endregion

		public AddCarry(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => $"ADC";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();

			var register = _cpu.Register;
			_value = _cpu.Bus.Read(_modeResult.address);
			byte carry = (byte)(register.Status.IsFlagSet(EStatusFlag.Carry) ? 1 : 0);
			var result = (ushort)(register.A + _value + carry);

			register.Status.SetFlag(EStatusFlag.Carry, result > 0xFF);
			register.Status.SetFlag(EStatusFlag.Zero, (result & 0xFF) == 0);
			register.Status.SetFlag(EStatusFlag.Negative, (result & 0x80) != 0);

			// 같은 부호끼리 더했는데, 결과가 다른 부호가 되면 FLAG_V = 1
			register.Status.SetFlag(EStatusFlag.Overflow,
				(~(register.A ^ _value) & (register.A ^ result) & 0x80) != 0);

			// 100 + 100 => 200
			register.A = (byte)(result & 0xFF);
			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append(Utils.GetAddressingModeString(_mode));

			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}

	/// <summary>
	/// SBC - SubtractCarry
	/// </summary>
	public class SubtractCarry : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug

		private AddressingModeResult _modeResult;

		private ushort _value;

		#endregion Debug
		public SubtractCarry(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => $"SBC[{_mode.GetType().Name}]";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();

			var register = _cpu.Register;

			// 보수를 구한다
			_value = (ushort)(_cpu.Bus.Read(_modeResult.address) ^ 0xFF);
			// 보수를 더해 뺄샘 실행
			ushort result = (ushort)(_cpu.Register.A + _value + (_cpu.Register.Status.IsFlagSet(EStatusFlag.Carry) ? 1 : 0));

			// SetFlag(FLAG_V, ((A ^ sum) & (value ^ sum) & 0x80) != 0);
			// 0x80 기준(부호 비트)
			// A ^ sum => A 와 뺄샘 결과의 부호 비트가 달려졌는가? A 와 결과가 부호 비트가 달라졌고
			// value ^ sum => value 와 뺄샘 결과의 부호 비트가 달라졌는가? value 와 결과가 부호비트 달라졌다면

			// throw new NotImplementedException();
			// A < value => 
			// 10 + (- 120) => - 110
			// (10 ^ -90) 부호 비트 다르다 -> 1
			// (90 ^ (-100)) 부호 비트가 다르다 -> 1
			// A > value
			// - 50 - 150 => - 200

			register.Status.SetFlag(EStatusFlag.Carry, result > 0xFF);
			register.Status.SetFlag(EStatusFlag.Zero, (result & 0xFF) == 0);
			register.Status.SetFlag(EStatusFlag.Negative, (result & 0x80) != 0);
			register.Status.SetFlag(EStatusFlag.Overflow,
				((register.A ^ result) & (_value ^ result) & 0x80) != 0);

			register.A = (byte)(result & 0xFF);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.A}");
		}
	}

	/// <summary>
	/// CPR 
	/// </summary>
	public class CPR : BaseInstruction
	{
		private BaseAddressingMode _mode;
		private ECPURegister _targetReg;

		#region Debug
		private AddressingModeResult _modeResult;
		private byte _value;

		#endregion

		public CPR(ICpu cpuAccessible,
			ECPURegister targetReg,
			BaseAddressingMode mode,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_targetReg = targetReg;
			_mode = mode;
		}

		public override string OpCodeName =>
			$"CP{_targetReg}[{_mode.GetType().Name}]";

		protected override int _Execute()
		{
			var register = _cpu.Register;
			_modeResult = _mode.Execute();

			_value = _cpu.Bus.Read(_modeResult.address);
			var regValue = register.GetRegister(_targetReg);
			ushort temp = (ushort)(regValue - _value);

			register.Status.SetFlag(EStatusFlag.Carry, regValue >= _value);
			register.Status.SetFlag(EStatusFlag.Zero, (temp & 0xFF) == 0);
			register.Status.SetFlag(EStatusFlag.Negative, (temp & 0x80) != 0);

			return Cycle + _modeResult.extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			if (_mode is Immediate)
				strBuilder.Append($" #${_value}");
			else
				strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");

			strBuilder.Append($" -> {_cpu.Register.Status.RawValue}");
		}
	}

	/// <summary>
	/// INC - Increment
	/// </summary>
	public class Increment : BaseInstruction
	{
		private BaseAddressingMode _mode;
		#region Debug
		private AddressingModeResult _modeResult;
		private byte _result;
		#endregion

		public Increment(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => $"INC[{_mode.GetType().Name}]";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();
			_result = (byte)(_cpu.Bus.Read(_modeResult.address) + 1);
			_cpu.Bus.Write(_modeResult.address, _result);
			_cpu.Register.SetStatusZeroNegative(_result);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");
			strBuilder.Append($" -> {_result}");
		}
	}

	/// <summary>
	/// DEC
	/// </summary>
	public class Decrement : BaseInstruction
	{
		private BaseAddressingMode _mode;
		#region Debug
		private AddressingModeResult _modeResult;
		private byte _result;
		#endregion Debug
		public Decrement(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => $"DEC[{_mode.GetType().Name}]";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();

			_result = (byte)(_cpu.Bus.Read(_modeResult.address) - 1);
			_cpu.Bus.Write(_modeResult.address, _result);
			_cpu.Register.SetStatusZeroNegative(_result);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");
			strBuilder.Append($" -> {_result}");
		}
	}

	/// <summary>
	/// INR - Increment Register
	/// </summary>
	public class IncrementRegister : BaseInstruction
	{
		private ECPURegister _targetReg;
		public IncrementRegister(ICpu cpuAccessible,
			ECPURegister targetReg,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_targetReg = targetReg;
		}

		public override string OpCodeName => $"IN{_targetReg}";

		protected override int _Execute()
		{
			var regValue = _cpu.Register.GetRegister(_targetReg) + 1;
			_cpu.Register.SetRegister(_targetReg, regValue);
			_cpu.Register.SetStatusZeroNegative((byte)regValue);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.GetRegister(_targetReg)}");
		}
	}

	/// <summary>
	/// DER - DecrementRegister
	/// </summary>
	public class DecrementRegister : BaseInstruction
	{
		private ECPURegister _targetReg;
		public DecrementRegister(ICpu cpuAccessible,
			ECPURegister targetReg,
			int cycle)
		: base(cpuAccessible, cycle)
		{
			_targetReg = targetReg;
		}

		public override string OpCodeName => $"DE{_targetReg}";

		protected override int _Execute()
		{
			var regValue = (byte)(_cpu.Register.GetRegister(_targetReg) - 1);
			_cpu.Register.SetRegister(_targetReg, regValue);
			_cpu.Register.SetStatusZeroNegative(regValue);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.GetRegister(_targetReg)}");
		}
	}

	/// <summary>
	/// ASL - Shifit Left
	/// </summary>
	public class ASL : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		// private AddressingModeResult _modeResult;
		// private byte _memoryValue;
		// private byte _resultValue;
		private ShiftAdapter _adapter;

		#endregion
		public ASL(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
			_adapter = new(cpuAccessible, mode);
		}

		public override string OpCodeName => "ASL";

		protected override int _Execute()
		{
			// _modeResult = _mode.Execute();
			// _memoryValue = _cpu.Bus.Read(_modeResult.address);

			// var value = _mode is Accumulator ? _cpu.Register.A : _memoryValue;
			// _cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x80) != 0);
			// _resultValue = (byte)(value << 1);
			// if (_mode is Accumulator)
			// {
			// 	_cpu.Register.A = _resultValue;
			// }
			// else
			// {
			// 	_cpu.Bus.Write(_modeResult.address, _resultValue);
			// }
			// _cpu.Register.SetStatusZeroNegative(_resultValue);

			var value = _adapter.Read();

			_cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x80) != 0);
			var resultValue = (byte)(value << 1);

			_adapter.Write(resultValue);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			_adapter.Log(strBuilder);
		}
	}

	/// <summary>
	/// LSR - Shift Right
	/// </summary>
	public class LSR : BaseInstruction
	{
		private BaseAddressingMode _mode;
		#region Debug
		// private AddressingModeResult _modeResult;
		// private byte _memoryValue;
		// private byte _resultValue;

		private ShiftAdapter _temp;
		#endregion
		public LSR(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;

			_temp = new(cpuAccessible, mode);
		}

		public override string OpCodeName => "LSR";

		protected override int _Execute()
		{
			// var modeResult = _mode.Execute();
			// bool isTargetA = _mode is Accumulator;
			// _memoryValue = _cpu.Bus.Read(modeResult.address);
			// byte value = isTargetA ? _cpu.Register.A : _memoryValue;
			// _cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x01) != 0);
			// _resultValue = (byte)(value >> 1);
			// if (isTargetA)
			// {
			// 	_cpu.Register.A = _resultValue;
			// }
			// else
			// {
			// 	_cpu.Bus.Write(modeResult.address, _resultValue);
			// }
			// _cpu.Register.SetStatusZeroNegative(_resultValue);

			byte value = _temp.Read();

			_cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x01) != 0);
			var resultValue = (byte)(value >> 1);

			_temp.Write(resultValue);
			// _cpu.Register.SetStatusZeroNegative(resultValue);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			_temp.Log(strBuilder);
		}
	}
	/// <summary>
	/// ROL - 
	/// </summary>
	public class ROL : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		// private AddressingModeResult _modeResult;

		// private byte _memoryValue;
		// private byte _resultValue;
		#endregion

		private ShiftAdapter _adapter;

		public ROL(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
			_adapter = new(cpuAccessible, mode);
		}

		public override string OpCodeName => "ROL";

		protected override int _Execute()
		{
			// var modeResult = _mode.Execute();
			// bool isTargetA = _mode is Accumulator;
			// _memoryValue = _cpu.Bus.Read(modeResult.address);

			// byte value = isTargetA ? _cpu.Register.A : _memoryValue;
			// bool oldCarry = _cpu.Register.Status.IsFlagSet(EStatusFlag.Carry);
			// _cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x80) != 0);

			// _resultValue = (byte)((value << 1) | (oldCarry ? 1 : 0));

			// if (isTargetA)
			// {
			// 	_cpu.Register.A = _resultValue;
			// }
			// else
			// {
			// 	_cpu.Bus.Write(modeResult.address, _resultValue);
			// }
			// _cpu.Register.SetStatusZeroNegative(_resultValue);

			byte value = _adapter.Read();

			bool oldCarry = _cpu.Register.Status.IsFlagSet(EStatusFlag.Carry);
			_cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x80) != 0);
			var resultValue = (byte)((value << 1) | (oldCarry ? 1 : 0));

			_adapter.Write(resultValue);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			_adapter.Log(strBuilder);
		}
	}
	/// <summary>
	/// ROR -
	/// </summary>
	public class ROR : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug

		// private byte _memoryValue;
		// private AddressingModeResult _modeResult;
		// private byte _resultValue;

		#endregion

		private ShiftAdapter _adapter;

		public ROR(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
			_adapter = new(cpuAccessible, mode);
		}

		public override string OpCodeName => "ROR";

		protected override int _Execute()
		{
			// _modeResult = _mode.Execute();
			// bool isTargetA = _mode is Accumulator;
			// _memoryValue = _cpu.Bus.Read(_modeResult.address);
			// byte value = isTargetA ? _cpu.Register.A : _memoryValue;
			// bool oldCarry = _cpu.Register.Status.IsFlagSet(EStatusFlag.Carry);
			// _cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x01) != 0);
			// _resultValue = (byte)((value >> 1) | (oldCarry ? 0x80 : 0));

			// if (isTargetA)
			// {
			// 	_cpu.Register.A = _resultValue;
			// }
			// else
			// {
			// 	_cpu.Bus.Write(_modeResult.address, _resultValue);
			// }

			// _cpu.Register.SetStatusZeroNegative(_resultValue);

			var value = _adapter.Read();

			bool oldCarry = _cpu.Register.Status.IsFlagSet(EStatusFlag.Carry);
			_cpu.Register.Status.SetFlag(EStatusFlag.Carry, (value & 0x01) != 0);
			var resultValue = (byte)((value >> 1) | (oldCarry ? 0x80 : 0));

			_adapter.Write(resultValue);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			_adapter.Log(strBuilder);
		}
	}

	/// <summary>
	/// JMP - Jump
	/// </summary>
	public class Jump : BaseInstruction
	{
		private BaseAddressingMode _mode;

		#region Debug
		private AddressingModeResult _modeResult;

		#endregion

		public Jump(ICpu cpuAccessible, BaseAddressingMode mode, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
		}

		public override string OpCodeName => "JMP";

		protected override int _Execute()
		{
			_modeResult = _mode.Execute();
			_cpu.Register.PC = _modeResult.address;

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_modeResult.address)}");
			strBuilder.Append($" -> {_cpu.Register.PC}");
		}
	}

	/// <summary>
	/// JSR - JumpSubroutine
	///
	/// 함수 호출
	/// </summary>
	public class JumpSubroutine : BaseInstruction
	{
		public JumpSubroutine(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "JSR";

		protected override int _Execute()
		{
			ushort targetAddress = _cpu.Fetch2byte();
			ushort returnAddress = (ushort)(_cpu.Register.PC - 1);

			_cpu.StackPushAddress(returnAddress);

			_cpu.Register.PC = targetAddress;

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_cpu.Register.PC)}");
		}
	}

	/// <summary>
	/// RTS - Return From Subroutine
	/// </summary>
	public class ReturnFromSubroutine : BaseInstruction
	{
		public ReturnFromSubroutine(ICpu cpuAccessible, int cycle)
		: base(cpuAccessible, cycle)
		{ }

		public override string OpCodeName => "RTS";

		protected override int _Execute()
		{
			byte low = _cpu.StackPop();
			byte high = _cpu.StackPop();

			ushort targetAddress = (ushort)(CPUUtils.Merge2Byte(low, high) + 1);

			_cpu.Register.PC = targetAddress;
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" ${BitFlagUtils.ToHexString(_cpu.Register.PC)}");
		}
	}

	/// <summary>
	/// 
	/// </summary>
	public class BIF : BaseInstruction
	{
		private bool _condition;
		private BaseAddressingMode _mode;
		public BIF(ICpu cpuAccessible, BaseAddressingMode mode, bool condition, int cycle)
		: base(cpuAccessible, cycle)
		{
			_mode = mode;
			_condition = condition;
		}

		public override string OpCodeName => "BIF";

		protected override int _Execute()
		{
			var modeResult = _mode.Execute();

			int extraCycle = 0;
			if (_condition)
			{
				_cpu.Register.PC = modeResult.address;
				extraCycle = 1 + modeResult.extraCycle;
			}
			return Cycle + extraCycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" {_condition} ${_cpu.Register.PC}");
		}
	}

	/// <summary>
	/// Flag Status Change
	/// </summary>
	public class FSC : BaseInstruction
	{
		private EStatusFlag _flag;
		private bool _value;

		public FSC(ICpu cpuAccessible, EStatusFlag flag, bool value, int cycle)
		: base(cpuAccessible, cycle)
		{
			_flag = flag;
			_value = value;
		}

		public override string OpCodeName => "FSC";

		protected override int _Execute()
		{
			_cpu.Register.Status.SetFlag(_flag, _value);
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" bit:{BitFlagUtils.GetBitPosition(_flag)} state:{_value}");
			strBuilder.Append($" -> {_cpu.Register.Status.RawValue}");
		}
	}

	public class NOP : BaseInstruction
	{
		public NOP(ICpu cpuAccessible)
		: base(cpuAccessible, 2)
		{
		}

		public override string OpCodeName => "NOP";

		protected override int _Execute()
		{
			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{

		}
	}
	/// <summary>
	/// BRK = break 
	/// </summary>
	public class Break : BaseInstruction
	{
		public Break(ICpu cpuAccessible)
		: base(cpuAccessible, 7)
		{ }

		public override string OpCodeName => "BRK";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			++register.PC;

			// _cpu.StackPush((byte)((register.PC >> 8) & 0xFF));
			// _cpu.StackPush((byte)(register.PC & 0xFF));
			_cpu.StackPush2Byte(register.PC);


			BitFlag<EStatusFlag, byte> tempStatus = new(register.Status.Value);

			tempStatus.SetFlag(EStatusFlag.Break | EStatusFlag.Unused);
			_cpu.StackPush(tempStatus.RawValue);

			register.Status.SetFlag(EStatusFlag.Break, false);
			register.Status.SetFlag(EStatusFlag.Interrupt, true);

			byte low = _cpu.Bus.Read(0xFFFE);
			byte high = _cpu.Bus.Read(0xFFFF);

			register.PC = CPUUtils.Merge2Byte(low, high);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{

		}
	}

	/// <summary>
	/// [IRQ]Interrupt Request ?
	/// </summary>
	public class IRQ : BaseInstruction
	{
		public IRQ(ICpu cpuAccessible)
		: base(cpuAccessible, 7)
		{
		}

		public override string OpCodeName => "IRQ";

		protected override int _Execute()
		{
			var register = _cpu.Register;
			if (register.Status.IsFlagSet(EStatusFlag.Interrupt))
				return 0;

			// - 현재 PC 를 Push( 돌아갈 포인트)
			// - Status Push ?
			// - Interrup Flag Set
			// - Jump 0xFFFE/0xFFFF

			_cpu.StackPush2Byte(register.PC);

			register.Status.SetFlag(EStatusFlag.Break, false);
			register.Status.SetFlag(EStatusFlag.Unused, true);
			_cpu.StackPush(register.Status.RawValue);
			register.Status.SetFlag(EStatusFlag.Interrupt);

			// TODO[kzh8055] : 미리 정의된 특정 영역으로 추측. 나중에 함수로 뺍시다
			byte low = _cpu.Bus.Read(0xFFFE);
			byte high = _cpu.Bus.Read(0xFFFF);

			register.PC = CPUUtils.Merge2Byte(low, high);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
		}
	}
	/// <summary>
	/// Return From Interrupt ?
	/// 
	/// Interrupt Request 와 역관계?
	/// </summary>
	public class RTI : BaseInstruction
	{
		public RTI(ICpu cpuAccessible)
		: base(cpuAccessible, 6)
		{ }

		public override string OpCodeName => "RTI";

		protected override int _Execute()
		{
			var register = _cpu.Register;

			// * IRQ 역순 
			// - Pop -> Status
			// - Pop -> Return Address
			register.Status.SetRawValue(_cpu.StackPop());
			register.Status.SetFlag(EStatusFlag.Unused);
			register.Status.SetFlag(EStatusFlag.Break, false);

			register.PC = _cpu.StackPop2Byte();

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.PC}");
		}
	}
	/// <summary>
	/// NMI - Non Maskable Interrupt
	/// 
	/// * 뭔뜻인지 모름. I 는 일단 interrupt 
	/// </summary>
	public class NMI : BaseInstruction
	{
		public NMI(ICpu cpuAccessible)
		: base(cpuAccessible, 7)
		{
		}

		public override string OpCodeName => "NMI";

		protected override int _Execute()
		{
			var register = _cpu.Register;
			_cpu.StackPush2Byte(register.PC);

			register.Status.SetFlag(EStatusFlag.Break, false);
			register.Status.SetFlag(EStatusFlag.Unused);
			_cpu.StackPush(register.Status.RawValue);

			register.Status.SetFlag(EStatusFlag.Interrupt);

			byte low = _cpu.Bus.Read(0xFFFA);
			byte high = _cpu.Bus.Read(0xFFFB);

			register.PC = CPUUtils.Merge2Byte(low, high);

			return Cycle;
		}

		protected override void _Log(StringBuilder strBuilder)
		{
			strBuilder.Append($" -> {_cpu.Register.PC}");
		}
	}

	public static class Utils
	{
		public static string GetAddressingModeString(BaseAddressingMode mode)
		{
			return $"[{mode.GetType().Name}]";
		}

		// public static string ToHex
	}
}