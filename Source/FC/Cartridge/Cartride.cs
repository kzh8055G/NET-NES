namespace FC
{
	// https://www.nesdev.org/wiki/INES

	public enum Mirroring
	{
		Horizontal,
		Vertical,
		SingleScreenA,
		SingleScreenB
	}

	// 76543210
	// ||||||||
	// |||||||+- Nametable arrangement: 0: vertical arrangement ("horizontal mirrored") (CIRAM A10 = PPU A11)
	// |||||||                          1: horizontal arrangement ("vertically mirrored") (CIRAM A10 = PPU A10)
	// ||||||+-- 1: Cartridge contains battery-backed PRG RAM ($6000-7FFF) or other persistent memory
	// |||||+--- 1: 512-byte trainer at $7000-$71FF (stored before PRG data)
	// ||||+---- 1: Alternative nametable layout
	// ++++----- Lower nybble of mapper number( 매퍼 Id 조합시 사용할 하위 4bit)
	public enum EFlag6
	{
		None = 0,
		/// <summary>
		/// 
		/// </summary>
		MirrorVertical = 1 << 0,
		HasBattery = 1 << 1,
	}

	// 76543210
	// ||||||||
	// |||||||+- VS Unisystem
	// ||||||+-- PlayChoice-10 (8 KB of Hint Screen data stored after CHR data)
	// ||||++--- If equal to 2, flags 8-15 are in NES 2.0 format
	// ++++----- Upper nybble of mapper number( 매퍼 Id 조합시 사용할 상위 4bit)
	public enum EFlag7
	{

	}


	/// <summary>
	/// Mapper 에서 접근하는 interface
	/// 
	/// TODO[kzh8055] : 이름 바꿉시다
	/// </summary>
	public interface ICartridgeMapper
	{

	}

	/// <summary>
	/// PPU 에서 접근하는 interface
	/// 
	/// TODO[kzh8055] : 이름 바꿉시다
	/// </summary>
	public interface ICardtrigePPU
	{
	}

	/// <summary>
	/// https://www.nesdev.org/wiki/INES
	/// </summary>
	public class Cartridge : ICartridgeMapper
		, ICardtrigePPU
	{
		private byte[] rom;

		private int mapperID;
		private bool mirrorHorizontal;
		private bool mirrorVertical;

		private bool hasBattery;

		/// <summary>
		/// * Mapper 에서 접근
		/// </summary>
		public byte[] prgROM;
		/// <summary>
		/// * Mppaer 에서 접근
		/// </summary>
		public byte[] chrROM;
		/// <summary>
		/// * Mapper 에서 접근
		/// </summary>
		public int prgBanks;
		/// <summary>
		/// * Mapper 에서 접근
		/// </summary>
		public int chrBanks;
		/// <summary>
		/// Mapper 에서 접근
		/// </summary>
		public byte[] prgRAM;
		/// <summary>
		/// Mapper 에서 접근
		/// </summary>
		public byte[] chrRAM;

		/// <summary>
		/// PPU 에서 접근
		/// </summary>
		public IMapper mapper;

		/// <summary>
		/// * PPU 에서 접근
		/// </summary>
		public Mirroring mirroringMode;

		public Cartridge(byte[] romData)
		{
			// rom 파일을 byte 단위로 읽어들인다
			// rom = File.ReadAllBytes(romPath);
			rom = romData;
			// header check
			// + byte 0-3 : Constant $4E $45 $53 $1A (ASCII "NES" followed by MS-DOS end-of-file)
			if (rom[0] != 'N' || rom[1] != 'E' || rom[2] != 'S' || rom[3] != 0x1A)
			{
				Console.WriteLine("Invalid iNES Header!");
				Environment.Exit(1);
			}
			// + byte 4 : Size of PRG ROM in 16 KB units
			// + byte 5 : Size of CHR ROM in 8 KB units (value 0 means the board uses CHR RAM)
			// + byte 6 : Flags 6 – Mapper, mirroring, battery, trainer
			// + byte 7 : Flags 7 – Mapper, VS/Playchoice, NES 2.0
			prgBanks = rom[4];
			chrBanks = rom[5];
			byte flag6 = rom[6];
			byte flag7 = rom[7];

			// background mirroring setting
			mirrorVertical = (flag6 & 0x01) != 0;
			mirrorHorizontal = !mirrorVertical;
			hasBattery = (flag6 & 0x02) != 0;

			if ((flag6 & 0x08) != 0)
			{

			}
			else if ((flag6 & 0x01) != 0)
			{
				mirroringMode = Mirroring.Vertical;
			}
			else
			{
				mirroringMode = Mirroring.Horizontal;
			}

			// flag 6, flag 6 의 상위 4bit 를 조합해서 mapperId 를 얻는다
			mapperID = flag6 >> 4 | ((flag7 >> 4) << 4);

			int prgSize = prgBanks * 16 * 1024;
			int chrSize = chrBanks * 8 * 1024;

			// PRG ROM 세팅
			int offset = 16; //iNES rom is 16 bytes
			prgROM = new byte[prgSize];
			Array.Copy(rom, offset, prgROM, 0, prgSize);
			// CHR ROM 세팅
			offset += prgSize;
			chrROM = new byte[chrSize];
			Array.Copy(rom, offset, chrROM, 0, chrSize);

			prgRAM = new byte[8 * 1024];
			chrRAM = new byte[8 * 1024];

			mapper = MapperUtils.CreateMapper(mapperID, this);
			mapper.Reset();

			//Console.WriteLine($"Cartridge loaded: Mapper {mapperID}, PRG {prgBanks * 16}KB, CHR {(chrSize > 0 ? chrBanks * 8 : 8)}KB");
			Console.WriteLine($"Cartridge loaded: Mapper {mapperID}, PRG-ROM {prgBanks * 16}KB, {(chrSize > 0 ? $"{chrBanks * 8}KB CHR-ROM" : "CHR-RAM")}");
		}

		// TODO[kzh8055] : Read & Write 는 
		public byte CPURead(ushort address)
		{
			return mapper.CPURead(address);
		}

		public void CPUWrite(ushort address, byte value)
		{
			mapper.CPUWrite(address, value);
		}

		public byte PPURead(ushort address)
		{
			return mapper.PPURead(address);
		}
		public void PPUWrite(ushort address, byte value)
		{
			mapper.PPUWrite(address, value);
		}

		public void SetMirroring(Mirroring mode)
		{
			mirroringMode = mode;
			mirrorVertical = mode == Mirroring.Vertical;
			mirrorHorizontal = mode == Mirroring.Horizontal;
		}

		#region Static Helper
		/// <summary>
		/// 유효한 
		/// </summary>
		/// <param name="romData"></param>
		/// <returns></returns>
		public static bool CheckValidRomData(byte[] romData)
		{
			if (romData[0] != 'N' || romData[1] != 'E' || romData[2] != 'S' || romData[3] != 0x1A)
			{
				Console.WriteLine("Invalid iNES Header!");
				return false;
			}

			byte flag6 = romData[6];
			byte flag7 = romData[7];

			// flag 6, flag 6 의 상위 4bit 를 조합해서 mapperId 를 얻는다
			int mapperId = flag6 >> 4 | ((flag7 >> 4) << 4);
			if (!MapperUtils.IsMapperIdValid(mapperId))
			{
				return false;
			}
			return true;
		}
		#endregion Static Helper
	}
}