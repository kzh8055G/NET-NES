// using FC.CPU;

using FC.Controller;

namespace FC
{
	public class FamilyComputer
	{
		private CPU.CPU _cpu;
		private PPU _ppu;
		private Bus _bus;
		private Input _input;

		private Cartridge _cartridge = null!;

		public FamilyComputer()
		{
			_cpu = new CPU.CPU();
			_bus = new Bus();
			_ppu = new PPU();
			_input = new Input();

			_bus.ppu = _ppu;
			_bus.Cpu = _cpu;

			// setup
			_cpu.Bus = _bus;
			_ppu.Bus = _bus;
		}

		public bool InsertCartridge(string romFilePath)
		{
			if (!File.Exists(romFilePath))
			{
				Console.WriteLine($"No Exist File - Path : {romFilePath}");
				return false;
			}
			var romData = File.ReadAllBytes(romFilePath);
			if (!Cartridge.CheckValidRomData(romData))
			{
				Console.WriteLine($"This Rom File Not Valid NES Roms");
				return false;
			}
			_cartridge = new Cartridge(romData);
			_bus.Cartridge = _cartridge;

			_cpu.Reset();
			return true;
		}

		public void Run()
		{
			int currentCycle = 0;

			_input.UpdateController();
			while (currentCycle < 29829)
			{
				int usedCycle = _cpu.ExecuteInstruction();
				currentCycle += usedCycle;

				_ppu.Step(usedCycle * 3);
			}

			_ppu.DrawFrame(2);
		}
	}
}