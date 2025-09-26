using System.Text;

namespace FC.CPU
{
	/// <summary>
	/// InstructionParser 
	/// </summary>
	public partial class CPU
	{
		#region Debug
		private byte _currentOpCode;
		#endregion
		public IInstruction Parse()
		{
			++_tempCount;
			if (_nmiRequested)
			{
				_nmiRequested = false;
				return new NMI(this);
			}

			if (_register.Status.IsFlagSet(EStatusFlag.Interrupt) && _irqRequested)
			{
				_irqRequested = false;

				return new IRQ(this);
			}

			_currentOpCode = Fetch();
			var status = Register.Status;
			switch (_currentOpCode)
			{
				case 0x00: return Break();
				case 0xEA: return NOP();
				case 0x40: return RTI();

				#region Load
				// LDA - A register
				case 0xA9: return Load(ECPURegister.A, Immediate, 2);
				case 0xA5: return Load(ECPURegister.A, ZeroPage, 3);
				case 0xB5: return Load(ECPURegister.A, ZeroPageX, 4);
				case 0xAD: return Load(ECPURegister.A, Absolute, 4);
				case 0xBD: return Load(ECPURegister.A, AbsoluteX, 4);
				case 0xB9: return Load(ECPURegister.A, AbsoluteY, 4);
				case 0xA1: return Load(ECPURegister.A, IndirectX, 6);
				case 0xB1: return Load(ECPURegister.A, IndirectY, 5);
				// LDX - X Register
				case 0xA2: return Load(ECPURegister.X, Immediate, 2);
				case 0xA6: return Load(ECPURegister.X, ZeroPage, 3);
				case 0xB6: return Load(ECPURegister.X, ZeroPageY, 4);
				case 0xAE: return Load(ECPURegister.X, Absolute, 4);
				case 0xBE: return Load(ECPURegister.X, AbsoluteY, 4);
				// LDY - Y Register
				case 0xA0: return Load(ECPURegister.Y, Immediate, 2);
				case 0xA4: return Load(ECPURegister.Y, ZeroPage, 3);
				case 0xB4: return Load(ECPURegister.Y, ZeroPageX, 4);
				case 0xAC: return Load(ECPURegister.Y, Absolute, 4);
				case 0xBC: return Load(ECPURegister.Y, AbsoluteX, 4);
				#endregion LOAD

				#region STORE
				// STA
				case 0x85: return Store(ECPURegister.A, ZeroPage, 3);
				case 0x95: return Store(ECPURegister.A, ZeroPageX, 4);
				case 0x8D: return Store(ECPURegister.A, Absolute, 4);
				case 0x9D: return Store(ECPURegister.A, AbsoluteX, 5);
				case 0x99: return Store(ECPURegister.A, AbsoluteY, 5);
				case 0x81: return Store(ECPURegister.A, IndirectX, 6);
				case 0x91: return Store(ECPURegister.A, IndirectY, 6);
				// STX
				case 0x86: return Store(ECPURegister.X, ZeroPage, 3);
				case 0x96: return Store(ECPURegister.X, ZeroPageY, 4);
				case 0x8E: return Store(ECPURegister.X, Absolute, 4);
				case 0x84: return Store(ECPURegister.Y, ZeroPage, 3);
				case 0x94: return Store(ECPURegister.Y, ZeroPageX, 4);
				case 0x8C: return Store(ECPURegister.Y, Absolute, 4);

				#endregion STORE
				#region TRR
				case 0xAA: return TRR(ECPURegister.X, ECPURegister.A, 2);
				case 0xA8: return TRR(ECPURegister.Y, ECPURegister.A, 2);
				case 0x8A: return TRR(ECPURegister.A, ECPURegister.X, 2);
				case 0x98: return TRR(ECPURegister.A, ECPURegister.Y, 2);
				#endregion TRR

				//TSX, TXS, PHA, PHP, PLA, PLP
				case 0xBA: return TSX(2);
				case 0x9A: return TXS(2);
				case 0x48: return PHA(3);
				case 0x08: return PHP(3);
				case 0x68: return PLA(4);
				case 0x28: return PLP(4);

				//AND, EOR, ORA, BIT
				case 0x29: return AND(Immediate, 2);
				case 0x25: return AND(ZeroPage, 3);
				case 0x35: return AND(ZeroPageX, 4);
				case 0x2D: return AND(Absolute, 4);
				case 0x3D: return AND(AbsoluteX, 4);
				case 0x39: return AND(AbsoluteY, 4);
				case 0x21: return AND(IndirectX, 6);
				case 0x31: return AND(IndirectY, 5);
				case 0x49: return EOR(Immediate, 2);
				case 0x45: return EOR(ZeroPage, 3);
				case 0x55: return EOR(ZeroPageX, 4);
				case 0x4D: return EOR(Absolute, 4);
				case 0x5D: return EOR(AbsoluteX, 4);
				case 0x59: return EOR(AbsoluteY, 4);
				case 0x41: return EOR(IndirectX, 6);
				case 0x51: return EOR(IndirectY, 5);
				case 0x09: return ORA(Immediate, 2);
				case 0x05: return ORA(ZeroPage, 3);
				case 0x15: return ORA(ZeroPageX, 4);
				case 0x0D: return ORA(Absolute, 4);
				case 0x1D: return ORA(AbsoluteX, 4);
				case 0x19: return ORA(AbsoluteY, 4);
				case 0x01: return ORA(IndirectX, 6);
				case 0x11: return ORA(IndirectY, 5);
				case 0x24: return BIT(ZeroPage, 3);
				case 0x2C: return BIT(Absolute, 4);

				//ADC, SBC, CMP, CPX, CPY
				case 0x69: return ADC(Immediate, 2);
				case 0x65: return ADC(ZeroPage, 3);
				case 0x75: return ADC(ZeroPageX, 4);
				case 0x6D: return ADC(Absolute, 4);
				case 0x7D: return ADC(AbsoluteX, 4);
				case 0x79: return ADC(AbsoluteY, 4);
				case 0x61: return ADC(IndirectX, 6);
				case 0x71: return ADC(IndirectY, 5);
				case 0xE9: return SBC(Immediate, 2);
				case 0xE5: return SBC(ZeroPage, 3);
				case 0xF5: return SBC(ZeroPageX, 4);
				case 0xED: return SBC(Absolute, 4);
				case 0xFD: return SBC(AbsoluteX, 4);
				case 0xF9: return SBC(AbsoluteY, 4);
				case 0xE1: return SBC(IndirectX, 6);
				case 0xF1: return SBC(IndirectY, 5);
				case 0xC9: return CPR(ECPURegister.A, Immediate, 2);
				case 0xC5: return CPR(ECPURegister.A, ZeroPage, 3);
				case 0xD5: return CPR(ECPURegister.A, ZeroPageX, 4);
				case 0xCD: return CPR(ECPURegister.A, Absolute, 4);
				case 0xDD: return CPR(ECPURegister.A, AbsoluteX, 4);
				case 0xD9: return CPR(ECPURegister.A, AbsoluteY, 4);
				case 0xC1: return CPR(ECPURegister.A, IndirectX, 6);
				case 0xD1: return CPR(ECPURegister.A, IndirectY, 5);
				case 0xE0: return CPR(ECPURegister.X, Immediate, 2);
				case 0xE4: return CPR(ECPURegister.X, ZeroPage, 3);
				case 0xEC: return CPR(ECPURegister.X, Absolute, 4);
				case 0xC0: return CPR(ECPURegister.Y, Immediate, 2);
				case 0xC4: return CPR(ECPURegister.Y, ZeroPage, 3);
				case 0xCC: return CPR(ECPURegister.Y, Absolute, 4);

				//INC, INX, INY, DEC, DEX, DEY
				case 0xE6: return INC(ZeroPage, 5);
				case 0xF6: return INC(ZeroPageX, 6);
				case 0xEE: return INC(Absolute, 6);
				case 0xFE: return INC(AbsoluteX, 7);
				case 0xE8: return INR(ECPURegister.X, 2);
				case 0xC8: return INR(ECPURegister.Y, 2);
				case 0xC6: return DEC(ZeroPage, 5);
				case 0xD6: return DEC(ZeroPageX, 6);
				case 0xCE: return DEC(Absolute, 6);
				case 0xDE: return DEC(AbsoluteX, 7);
				case 0xCA: return DER(ECPURegister.X, 2);
				case 0x88: return DER(ECPURegister.Y, 2);

				//ASL, LSR, ROL, ROR
				case 0x0A: return ASL(Accumulator, 2);
				case 0x06: return ASL(ZeroPage, 5);
				case 0x16: return ASL(ZeroPageX, 6);
				case 0x0E: return ASL(Absolute, 6);
				case 0x1E: return ASL(AbsoluteX, 7);
				case 0x4A: return LSR(Accumulator, 2);
				case 0x46: return LSR(ZeroPage, 5);
				case 0x56: return LSR(ZeroPageX, 6);
				case 0x4E: return LSR(Absolute, 6);
				case 0x5E: return LSR(AbsoluteX, 7);
				case 0x2A: return ROL(Accumulator, 2);
				case 0x26: return ROL(ZeroPage, 5);
				case 0x36: return ROL(ZeroPageX, 6);
				case 0x2E: return ROL(Absolute, 6);
				case 0x3E: return ROL(AbsoluteX, 7);
				case 0x6A: return ROR(Accumulator, 2);
				case 0x66: return ROR(ZeroPage, 5);
				case 0x76: return ROR(ZeroPageX, 6);
				case 0x6E: return ROR(Absolute, 6);
				case 0x7E: return ROR(AbsoluteX, 7);

				//JMP, JSR, RTS
				case 0x4C: return JMP(Absolute, 3);
				case 0x6C: return JMP(Indirect, 5);
				case 0x20: return JSR();
				case 0x60: return RTS();

				//BCC, BCS, BEQ, BMI, BNE, BPL, BVC, BVS
				case 0x90: return BIF(!status.IsFlagSet(EStatusFlag.Carry), 2);
				case 0xB0: return BIF(status.IsFlagSet(EStatusFlag.Carry), 2);
				case 0xF0: return BIF(status.IsFlagSet(EStatusFlag.Zero), 2);
				case 0x30: return BIF(status.IsFlagSet(EStatusFlag.Negative), 2);
				case 0xD0: return BIF(!status.IsFlagSet(EStatusFlag.Zero), 2);
				case 0x10: return BIF(!status.IsFlagSet(EStatusFlag.Negative), 2);
				case 0x50: return BIF(!status.IsFlagSet(EStatusFlag.Overflow), 2);
				case 0x70: return BIF(status.IsFlagSet(EStatusFlag.Overflow), 2);

				//CLC, CLD, CLI, CLV, SEC, SED, SEI
				case 0x18: return FSC(EStatusFlag.Carry, false, 2);
				case 0xD8: return FSC(EStatusFlag.DecimalMode, false, 2); //FLAG_D, false, Implied, 2);
				case 0x58: return FSC(EStatusFlag.Interrupt, false, 2); // FLAG_I, false, Implied, 2);
				case 0xB8: return FSC(EStatusFlag.Overflow, false, 2); // FLAG_V, false, Implied, 2);
				case 0x38: return FSC(EStatusFlag.Carry, true, 2);
				case 0xF8: return FSC(EStatusFlag.DecimalMode, true, 2); // FLAG_D, true, Implied, 2);
				case 0x78: return FSC(EStatusFlag.Interrupt, true, 2); // FLAG_I, true, Implied, 2);
																	   // 예외 처리?
				default:
					{
						Console.WriteLine("Unimplemented Opcode: " + _currentOpCode.ToString("X2") + " , PC: " + (Register.PC - 1).ToString("X4"));
						Environment.Exit(1);
						return null;
					}
			}
		}

		#region Instruction Create Helper
		private IInstruction Load(ECPURegister targetReg, Func<BaseAddressingMode> modeCreater, int cycle)
		{
			var mode = modeCreater.Invoke();
			mode.Cpu = this;

			var instruction = new Load(this, targetReg, mode, cycle);

			return instruction;
		}

		private IInstruction Store(ECPURegister targetReg, Func<BaseAddressingMode> modeCreater, int cycle)
		{
			var mode = modeCreater.Invoke();
			mode.Cpu = this;
			return new Store(this, targetReg, mode, cycle);
		}

		private IInstruction Break()
		{
			return new Break(this);
		}
		private IInstruction NOP()
		{
			return new NOP(this);
		}
		private IInstruction RTI()
		{
			return new RTI(this);
		}

		private IInstruction TRR(ECPURegister destReg, ECPURegister srcReg, int cycle)
		{
			var mode = Implied();
			mode.Cpu = this;

			return new TransferRegToReg(this, destReg, srcReg, cycle);
		}

		private IInstruction FSC(EStatusFlag flag, bool value, int cycle)
		{
			return new FSC(this, flag, value, cycle);
		}

		private IInstruction BIF(bool condition, int v)
		{
			var mode = new Relative();
			mode.Cpu = this;

			return new BIF(this, mode, condition, v);
		}

		private IInstruction RTS()
		{
			return new ReturnFromSubroutine(this, 6);
		}

		private IInstruction JSR()
		{
			return new JumpSubroutine(this, 6);
		}

		private IInstruction JMP(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new Jump(this, mode, v);
		}

		private IInstruction ASL(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new ASL(this, mode, v);
		}

		private IInstruction LSR(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new LSR(this, mode, v);
		}

		private IInstruction ROL(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new ROL(this, mode, v);
		}

		private IInstruction ROR(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new ROR(this, mode, v);
		}

		private IInstruction DER(ECPURegister targetReg, int v)
		{
			return new DecrementRegister(this, targetReg, v);
		}

		private IInstruction DEC(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new Decrement(this, mode, v);
		}

		private IInstruction INR(ECPURegister targetReg, int v)
		{
			return new IncrementRegister(this, targetReg, v);
		}

		private IInstruction INC(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new Increment(this, mode, v);
			// throw new NotImplementedException();
		}

		private IInstruction CPR(ECPURegister regTarget, Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new CPR(this, regTarget, mode, v);
		}

		private IInstruction SBC(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new SubtractCarry(this, mode, v);
		}

		private IInstruction ADC(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new AddCarry(this, mode, v);
		}

		private IInstruction BIT(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new BIT(this, mode, v);
		}

		private IInstruction ORA(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new OrA(this, mode, v);
		}

		private IInstruction EOR(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new ExclusiveOrA(this, mode, v);
		}

		private IInstruction AND(Func<BaseAddressingMode> getMode, int v)
		{
			var mode = getMode.Invoke();
			mode.Cpu = this;

			return new AND(this, mode, v);
		}

		private IInstruction PLP(int v)
		{
			return new PLP(this, v);
		}

		private IInstruction PLA(int cycle)
		{
			return new PLA(this, cycle);
		}

		private IInstruction PHP(int cycle)
		{
			return new PHP(this, cycle);
		}

		private IInstruction PHA(int cycle)
		{
			return new PHA(this, cycle);
		}

		private IInstruction TXS(int cycle)
		{
			return new TransferX2SP(this, cycle);
		}

		private IInstruction TSX(int cycle)
		{
			return new TransferSP2X(this, cycle);
		}

		#endregion Instruction

		#region  AddressingMode Create Helper

		private BaseAddressingMode Immediate()
		{
			return new Immediate();
		}
		private BaseAddressingMode Accumulator()
		{
			return new Accumulator();
		}

		private BaseAddressingMode ZeroPage()
		{
			return new ZeroPage();
		}
		private BaseAddressingMode ZeroPageX()
		{
			return new ZeroPage(ECPURegister.X);
		}

		private BaseAddressingMode ZeroPageY()
		{
			return new ZeroPage(ECPURegister.Y);
		}

		private BaseAddressingMode Absolute()
		{
			return new Absolute();
		}

		private BaseAddressingMode AbsoluteX()
		{
			return new AbsoluteX();
		}

		private BaseAddressingMode AbsoluteY()
		{
			return new AbsoluteY();
		}

		private BaseAddressingMode Indirect()
		{
			return new Indirect();
		}

		private BaseAddressingMode IndirectX()
		{
			return new IndirectX();
		}
		private BaseAddressingMode IndirectY()
		{
			return new IndirectY();
		}

		private BaseAddressingMode Implied()
		{
			return new Implied();
		}

		private BaseAddressingMode Relative()
		{
			return new Relative();
		}

		#endregion AddressingMode Create Helper
	}
}