using FC.Controller;
using FC.CPU;

namespace FC
{
	public interface IBus
	{
		void Write(ushort address, byte value);
		byte Read(ushort address);
	}

	public class Bus : IBus
	{
		public Input input = new Input();

		public ICpu Cpu { get; set; } = null!;

		public PPU ppu { get; set; } = null!;

		public byte[] _ram; //2KB RAM

		private Cartridge _cartiridge = null!;
		public Cartridge Cartridge
		{
			get => _cartiridge;
			set
			{
				_cartiridge = value;
			}
		}

		// ram = new byte[2048];
		public Bus()
		{
			_ram = new byte[2048];
		}


		public byte Read(ushort address)
		{
			if (address == 0x4016)
			{
				return input.Read4016(); //NES controller input
			}

			if (address >= 0x2000 && address <= 0x3FFF)
			{
				ushort reg = (ushort)(0x2000 + (address & 0x0007));
				byte result = ppu.ReadPPURegister(reg);
				return result;
			}
			else if (address >= 0x0000 && address < 0x2000)
			{
				return _ram[address & 0x07FF];
			}
			else if (address >= 0x6000 && address <= 0xFFFF)
			{
				return Cartridge.CPURead(address);
			}

			return 0;
		}

		public void Write(ushort address, byte value)
		{
			if (address == 0x4016)
			{
				input.Write4016(value);
				return;
			}

			if (address == 0x4014)
			{
				ppu.WriteOAMDMA(value);
				return;
			}

			if (address >= 0x2000 && address <= 0x3FFF)
			{
				// PPU Register Port
				ushort reg = (ushort)(0x2000 + (address & 0x0007));
				ppu.WritePPURegister(reg, value);

			}
			else if (address >= 0x0000 && address < 0x2000)
			{
				// RAM
				_ram[address & 0x07FF] = value;
			}
			else if (address >= 0x6000 && address <= 0xFFFF)
			{
				Cartridge.CPUWrite(address, value);
			}
		}

		public void RequestNMI()
		{
			Cpu.RequestNMI();
		}
	}
}