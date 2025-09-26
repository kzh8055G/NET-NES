using Core;

namespace FC
{
	/// <summary>
	/// PPUMASK - Rendering settings ($2001 write)
	/// </summary>
	// 7  bit  0
	// ---- ----
	// BGRs bMmG
	// |||| ||||
	// |||| |||+- Greyscale(0: normal color, 1: greyscale)
	// |||| ||+-- 1: Show background in leftmost 8 pixels of screen, 0: Hide
	// |||| |+--- 1: Show sprites in leftmost 8 pixels of screen, 0: Hide
	// |||| +---- 1: Enable background rendering
	// |||+------ 1: Enable sprite rendering
	// ||+------- Emphasize red(green on PAL/Dendy)
	// |+-------- Emphasize green(red on PAL/Dendy)
	// +--------- Emphasize blue
	[Flags]
	public enum EPPUMaskFlag : byte
	{
		None = 0,
		GrayScale = 1 << 0,
		ShowBackground = 1 << 1,
		ShowSprite = 1 << 2,
		EnableBGRendering = 1 << 3,
		EnableSpriteRendering = 1 << 4,
		EmphasizeRed = 1 << 5,
		EmphasizeGreen = 1 << 6,
		EmphasizeBlue = 1 << 7,
	}

	/// <summary>
	/// PPUCTRL - Miscellaneous settings ($2000 write)
	/// </summary>
	// 7  bit  0
	// ---- ----
	// VPHB SINN
	// |||| ||||
	// |||| ||++- Base nametable address
	// |||| ||    (0 = $2000; 1 = $2400; 2 = $2800; 3 = $2C00)
	// |||| |+--- VRAM address increment per CPU read/write of PPUDATA
	// |||| |     (0: add 1, going across; 1: add 32, going down)
	// |||| +---- Sprite pattern table address for 8x8 sprites
	// ||||       (0: $0000; 1: $1000; ignored in 8x16 mode)
	// |||+------ Background pattern table address(0: $0000; 1: $1000)
	// ||+------- Sprite size(0: 8x8 pixels; 1: 8x16 pixels – see PPU OAM#Byte 1)
	// |+-------- PPU master/slave select
	// |          (0: read backdrop from EXT pins; 1: output color on EXT pins)
	// +--------- Vblank NMI enable(0: off, 1: on)
	[Flags]
	public enum EPPUControlFlag : byte
	{
		None = 0,
		NameTableIndex0 = 1 << 0,
		NameTableIndex1 = 1 << 1,

		Increment = 1 << 2,

		SpritePatternTableAddress = 1 << 3,
		BGPatternTableAddress = 1 << 4,

		SpriteSize = 1 << 5,
		PPUSelect = 1 << 6,
		VblankNMIEnable = 1 << 7,
	}

	/// <summary>
	/// PPUSTATUS - Rendering events ($2002 read)
	/// </summary>
	// 7  bit  0
	// ---- ----
	// VSOx xxxx
	// |||| ||||
	// |||+-++++- (PPU open bus or 2C05 PPU identifier)
	// ||+------- Sprite overflow flag
	// |+-------- Sprite 0 hit flag
	// +--------- Vblank flag, cleared on read.Unreliable; see below.
	[Flags]
	public enum EPPUStatusFlag : byte
	{
		None = 0,

		OpenBusAddress0 = 1 << 0,
		OpenBusAddress1 = 1 << 1,
		OpenBusAddress2 = 1 << 2,
		OpenBusAddress3 = 1 << 3,
		OpenBusAddress4 = 1 << 4,

		SpriteOverflow = 1 << 5,
		Sprite0Hit = 1 << 6,
		Vblank = 1 << 7,
	}

	[Flags]
	public enum EPPUADDRFlag : ushort
	{
		None = 0,

		LowBegin = 1 << 0,
		// Low1 = 1 << 1,
		// Low2 = 1 << 2,
		// Low3 = 1 << 3,
		// Low4 = 1 << 4,
		// Low5 = 1 << 5,
		// Low6 = 1 << 6,
		LowEnd = 1 << 7,

		HighBegin = 1 << 8,
		// High1 = 1 << 0,
		// High2 = 1 << 0,
		// High3 = 1 << 0,
		// High4 = 1 << 0,
		// High5 = 1 << 0,
		// High6 = 1 << 0,
		HighEnd = 1 << 15,
	}



	/// <summary>
	/// OAMADDR - Sprite RAM address ($2003 write)
	/// </summary>
	// 7  bit  0
	// ---- ----
	// AAAA AAAA
	// |||| ||||
	// ++++-++++- OAM address
	public class OAMAddress
	{
		public byte address;
	}

	/// <summary>
	/// OAMDATA - Sprite RAM data ($2004 read/write)
	/// </summary>
	public class OAMData
	{
		public byte data;
	}


	public enum EPPUScrollFlag : byte
	{
		None = 0,

		#region Fine

		Fine0 = 1 << 0,
		Fine1 = 1 << 1,
		Fine2 = 1 << 2,

		#endregion Fine

		#region Coarse
		Coarse0 = 1 << 3,
		Coarse1 = 1 << 4,
		Coarse2 = 1 << 5,
		Coarse3 = 1 << 6,
		Coarse4 = 1 << 7,
		#endregion Coarse
	}
	/// <summary>
	/// PPUSCROLL - X and Y scroll ($2005 write)
	/// </summary>
	// 1st write
	// 7  bit  0
	// ---- ----
	// XXXX XXXX
	// |||| ||||
	// ++++-++++- X scroll bits 7-0 (bit 8 in PPUCTRL bit 0)
	//
	// 2nd write
	// 7  bit  0
	// ---- ----
	// YYYY YYYY
	// |||| ||||
	// ++++-++++- Y scroll bits 7-0 (bit 8 in PPUCTRL bit 1)
	public class PPUScroll
	{

	}

	/// <summary>
	/// PPUADDR - VRAM address ($2006 write)
	/// </summary>
	// 1st write  2nd write
	// 15 bit  8  7  bit  0
	// ---- ----  ---- ----
	// ..AA AAAA  AAAA AAAA
	//   || ||||  |||| ||||
	//   ++-++++--++++-++++- VRAM address
	public class PPUAddress
	{

	}

	/// <summary>
	/// PPUDATA - VRAM data ($2007 read/write)
	/// </summary>
	public class PPUData
	{

	}

	/// <summary>
	/// OAMDMA - Sprite DMA ($4014 write)
	/// </summary>
	public class OAMDMA
	{

	}

	public class PPURegister
	{
		/// <summary>
		/// v: During rendering, used for the scroll position. Outside of rendering, used as the current VRAM address.
		/// </summary>
		public BitFlag<EVFlag, ushort> V;
		/// <summary>
		/// t: During rendering, specifies the starting coarse-x scroll for the next scanline and the starting y scroll for the screen. Outside of rendering, holds the scroll or VRAM address before transferring it to v.
		/// </summary>
		public ushort T;
		/// <summary>
		/// x: The fine-x position of the current scroll, used during rendering alongside v.
		/// </summary>
		public byte x;
		/// <summary>
		/// w: Toggles on each write to either PPUSCROLL or PPUADDR, indicating whether this is the first or second write. Clears on reads of PPUSTATUS. Sometimes called the 'write latch' or 'write toggle'.
		/// </summary>
		public byte w;

		/// <summary>
		/// PPUCTRL
		/// </summary>
		public BitFlag<EPPUControlFlag, byte> PPUCTRL;
		/// <summary>
		/// PPUMASK
		/// </summary>
		public BitFlag<EPPUMaskFlag, byte> PPUMASK;
		/// <summary>
		/// PPUSTATUS
		/// </summary>
		public BitFlag<EPPUStatusFlag, byte> PPUSTATUS;
		public byte OAMADDR; // 
		public byte OAMDATA;

		public byte PPUSCROLLX;
		public byte PPUSCROLLY;
		/// <summary>
		/// ??? register 가 맞나?
		/// Scroll Latch
		/// 
		/// port $2005 로 넘어온 값을 어떤 좌표 축(X, Y)으로 해석할지 판단하는 쓰인다
		/// </summary>
		public bool scrollLatch;
		/// <summary>
		/// ??? register 가 맞나?
		/// Address Latch
		/// 
		/// port $2006 으로 넘어온 값을 
		/// </summary>
		public bool addrLatch;


		public byte PPUDATA;

		public BitFlag<EPPUADDRFlag, ushort> PPUADDR;

	}

	public static class PPURegisterExtension
	{
		public static bool IsNMIEnable(this PPURegister _register)
		{
			return _register.PPUCTRL.IsFlagSet(EPPUControlFlag.VblankNMIEnable);
		}

		public static ushort GetNameTableAddress(this PPURegister _register)
		{
			// (0 = $2000; 1 = $2400; 2 = $2800; 3 = $2C00)
			int nameTableIndex = _register.PPUCTRL.RawValue & 0x06;

			switch (nameTableIndex)
			{
				case 0: return 0x2000;
				case 1: return 0x2400;
				case 2: return 0x2800;
				case 3: return 0x2C00;
			}
			return 0;
		}

		public static bool EnableSpriteRendering(this PPURegister register)
		{
			return register.PPUMASK.IsFlagSet(EPPUMaskFlag.EnableSpriteRendering);
		}

		public static bool Is8x16Sprite(this PPURegister register)
		{
			return register.PPUCTRL.IsFlagSet(EPPUControlFlag.SpriteSize);
		}
		/// <summary>
		/// 수평 스크롤 정보를 레지스터 T 에서 V 로 복사
		/// </summary>
		/// <param name="register"></param>
		public static void CopyHorizontalScrollInfoT2V(this PPURegister register)
		{
			// 15 F(1111) 14 E(1110) 13 D(1101) 12 C 11 B 10 A

			// 0xFBE0 -> 0b 1111 1011 1110 0000
			// 0x041F -> 0b 0000 0100 0001 1111

			// t(임시 VRAM 주소)의 수평 관련 정보(= coarseX(5비트)와 수평 네임테이블 비트) 를 v(현재 렌더링 주소)에 복사합니다.
			// 즉 v의 하위 5비트(coarseX)와 nametable bit 10을 t의 값으로 덮어씌웁니다. (다른 비트는 그대로 유지)

			// 왜 필요한가?
			// PPU 하드웨어는 스캔라인 단위로 수평 스크롤 정보를 t→v로 복사합니다(정확히는 매 스캔라인의 특정 사이클, 보통 사이클 257). 이 복사는 화면 렌더링 시점에 사용되는 v의 수평 상태를 최신으로 맞추기 위함입니다.
			// _register.V = (ushort)((_register.V & 0xFBE0) | (_register.T & 0x041F));

			var tempT = new BitFlag<EVFlag, ushort>(register.T);
			var coarseX = tempT.GetRangeValue(EVFlag.CoarseX0, EVFlag.CoarseX4);
			register.V.SetRangeValue(EVFlag.CoarseX0, EVFlag.CoarseX4, (int)coarseX);

			register.V.SetFlag(EVFlag.NameTableIndex0, tempT.IsFlagSet(EVFlag.NameTableIndex0));

		}

		#region register V
		public static int GetVFineY(this PPURegister register)
		{
			return register.V.GetRangeValue(EVFlag.FineY0, EVFlag.FineY2);
		}

		public static void IncreaseVFineY(this PPURegister register)
		{
			register.V.SetRangeValue(EVFlag.FineY0, EVFlag.FineY2, register.GetVFineY() + 1);
		}

		public static void ClearVFineY(this PPURegister register)
		{
			register.V.SetRangeValue(EVFlag.FineY0, EVFlag.FineY2, 0);
		}

		public static int GetVCoarseY(this PPURegister register)
		{
			return register.V.GetRangeValue(EVFlag.CoarseY0, EVFlag.CoarseY4);
		}

		public static void SetVCoarseY(this PPURegister register, int value)
		{
			register.V.SetRangeValue(EVFlag.CoarseY0, EVFlag.CoarseY3, value);
		}
		#endregion

		#region PPUADDR

		public static void IncreasePPUADDR(this PPURegister register)
		{
			ushort increment = (ushort)(register.PPUCTRL.IsFlagSet(EPPUControlFlag.Increment) ? 32 : 1);
			register.PPUADDR.SetRawValue((ushort)(register.PPUADDR.RawValue + increment));
		}

		#endregion PPUADDR
	}
}

// public partial class PPU
// {
// 	public void SetPPUSTATUS(byte value)
// 	{
// 		this.
// 	}

// }