using Core;
using Raylib_cs;

namespace FC
{
	// yyy NN YYYYY XXXXX
	// ||| || ||||| +++++-- coarse X scroll
	// ||| || +++++-------- coarse Y scroll
	// ||| ++-------------- nametable select
	// +++----------------- fine Y scroll
	/// <summary>
	/// EVFlag
	/// 
	/// register V 에 대한 Flag
	/// </summary>
	public enum EVFlag : ushort
	{
		None = 0,
		#region CoarseX
		CoarseX0 = 1 << 0,
		CoarseX1 = 1 << 1,
		CoarseX2 = 1 << 2,
		CoarseX3 = 1 << 3,
		CoarseX4 = 1 << 4,
		#endregion CoarseX

		#region CoarseY
		CoarseY0 = 1 << 5,
		CoarseY1 = 1 << 6,
		CoarseY2 = 1 << 7,
		CoarseY3 = 1 << 8,
		CoarseY4 = 1 << 9,
		#endregion CoraseY

		#region NameTable
		NameTableIndex0 = 1 << 10,
		NameTableIndex1 = 1 << 11,

		#endregion NameTable

		#region FineY
		FineY0 = 1 << 12,
		FineY1 = 1 << 13,
		FineY2 = 1 << 14,
		#endregion FineY
		// 15 는 없다!
	}
	/// <summary>
	/// 
	/// </summary>
	public class BGTileRenderInfo
	{
		/// <summary>
		/// 현재 그리려는 타일의 X 좌표
		/// * 특정 NameTable 의 요소에 대한 Index
		/// </summary>
		public int coarseX;
		/// <summary>
		/// 현재 그리려는 타일의 Y 좌표
		/// * 특정 NameTable 의 요소에 대한 Index
		/// </summary>
		public int coarseY;
		/// <summary>
		/// NameTable 에 대한 Index
		/// </summary>
		public int nameTableIndex;
		/// <summary>
		/// 타일 내부에서 몇 번째 줄(0~7)인지. 스크롤 세부 위치를 반영.
		/// </summary>
		public int fineY;
	}

	public static class BGTileRenderInfoExtension
	{
		/// <summary>
		/// NameTable 에서 특정 요소를 접근하기 위한 주소를 반환
		/// </summary>
		/// <param name="info"></param>
		/// <returns></returns>
		public static int GetNameTableTileAddress(this BGTileRenderInfo info)
		{
			return info.GetNameTableAddress() + (info.coarseY * 32) + info.coarseX;
		}

		public static int GetAttributeAddress(this BGTileRenderInfo info)
		{
			int attributeX = info.coarseX / 4;
			int attributeY = info.coarseY / 4;
			return info.GetAttributeTableAddress() + attributeY * 8 + attributeX;
		}

		/// <summary>
		/// Attribute Table 로 부터 Palette Talbe 의 Index(어떤 Palette Table 을 선택할지)를 구한다
		/// </summary>
		/// <param name="info"></param>
		/// <param name="ppu"></param>
		/// <returns></returns>
		public static int GetPaletteTalbeIndex(this BGTileRenderInfo info, PPU ppu)
		{
			int attrAddr = info.GetAttributeAddress();
			byte attrByte = ppu.Read((ushort)attrAddr);

			int attrShift = ((info.coarseY % 4) / 2) * 4 + ((info.coarseX % 4) / 2) * 2;
			int paletteIndex = (attrByte >> attrShift) & 0x03;

			return paletteIndex;
		}
		/// <summary>
		/// 패턴(타일)의 주소를 구한다 
		/// </summary>
		/// <param name="info"></param>
		/// <param name="patternTableAddress"></param>
		/// <param name="tileIndex"></param>
		/// <returns></returns>
		public static ushort GetPatternAddress(this BGTileRenderInfo info,
			int patternTableAddress,
			int tileIndex)
		{
			// * 패턴 테이블 에 저장된 패턴 형식
			// 패턴의 각 요소(픽셀)는 사실 2bit(4개의 값을 저장하기 ) 값으로 구성되는데
			// 그렇기 때문에 8x8 크기의 패턴 이미지는 한 Line 당 2 byte 이고 총 16 byte 가 필요하다.
			// NES 하드 웨어 특성 상 byte 단위로 접근이 가능하므로
			// 타일의 한 요소 2bit 를 하위, 상위 비트로 끊어서
			// 저장 시 상위 비트로 이뤄진 8byte(한 라인당 1byte(8x1 bit) 씩), 
			// 하위 비트로 이뤄진 8 byte, 총 2 byte 를 연속으로 저장한다.
			//------------------------------------------------------
			// Low (8 byte)
			// +----+----+----+----+----+----+----+----+
			// | L0 | L1 | L2 | L3 | L4 | L5 | L6 | L7 |
			// +----+----+----+----+----+----+----+----+
			// High (8byte)
			// +----+----+----+----+----+----+----+----+
			// | L0 | L1 | L2 | L3 | L4 | L5 | L6 | L7 |
			// +----+----+----+----+----+----+----+----+
			//------------------------------------------------------
			// 그래서 특정 타일의 특정 라인(fineY) 에 접근하기 위한 주소를 구하는 방법은
			// patternTableAddress + (tileIndex * 16(byte)) + fineY
			return (ushort)(patternTableAddress + (tileIndex * 16) + info.fineY);
		}

		// 		(0,0)     (256,0)     (511,0)
		//        +-----------+-----------+
		//        |           |           |
		//        |           |           |
		//        |   $2000   |   $2400   |
		//        |           |           |
		//        |           |           |
		// (0,240)+-----------+-----------+(511,240)
		//        |           |           |
		//        |           |           |
		//        |   $2800   |   $2C00   |
		//        |           |           |
		//        |           |           |
		//        +-----------+-----------+
		//      (0,479)   (256,479)   (511,479)
		/// <summary>
		/// NameTable Address 를 얻는다
		/// </summary>
		/// <param name="info"></param>
		/// <returns></returns>
		public static int GetNameTableAddress(this BGTileRenderInfo info)
		{
			// nametable Index 에 따라 $2000, $2400, $2800, $2800 중에 하나를 반환
			return PPU.Defined_BaseNameTableAddress + (info.nameTableIndex * 0x400);
		}
		/// <summary>
		/// Attribute 테이블 주소를 반환 
		/// </summary>
		/// <param name="info"></param>
		/// <returns></returns>
		public static int GetAttributeTableAddress(this BGTileRenderInfo info)
		{
			return info.GetNameTableAddress() + PPU.Defined_AttributeTablaAddressOffset;
		}
	}
	/// <summary>
	/// PPU Background Rendering
	/// </summary>
	public partial class PPU
	{
		#region Const
		public const int Defined_BaseNameTableAddress = 0x2000;
		public const int Defined_AttributeTablaAddressOffset = 0x3C0;
		#endregion Const
		private FileLogger _bgRenderLogger = new FileLogger("../../../bgRenderLog.txt");
		/// <summary>
		/// finX 
		/// </summary>
		private byte fineX;

		private BGTileRenderInfo _bgRenderInfo = new();

		private int _bgRenderCount = 0;
		private void _RenderBackground(bool[] bgMask)
		{
			++_bgRenderCount;
			if (!_register.PPUMASK.IsFlagSet(EPPUMaskFlag.EnableBGRendering))
				return;

			ushort renderV = _register.V.RawValue;

			_bgRenderLogger.Log($"RenderCount:{_bgRenderCount},renderV:{renderV}");

			// 화면에 타일 렌더링
			// NES 는 256x 240 픽셀로 렌더링을 하는데
			// 8x8타일이 가로 32, 세로 30 장으로 채워질수 있다.
			for (int tile = 0; tile < 33; tile++)
			{
				_InitializeBGTileRenderInfo(renderV);
				int tileAddress = _bgRenderInfo.GetNameTableTileAddress();
				byte tileIndex = Read((ushort)tileAddress);

				// patternTable 주소를 얻고 실제 패턴 데이터(plane0, plane1 )를 얻어낸다
				// * plane 이란?
				// 타일 이미지 데이터는 픽셀당 2bit(팔레트 인덱스 정보) 가 필요한데 
				// NES 는 bit 단위로 데이터에 접근할수 없어
				// 각 상위, 하위 비트를 byte 씩 끊어 저장
				// plane0 은 하위 bit 정보, plane1 은 상위 bit 정보
				// 최종적으로는 두 bit 를 합쳐서 팔레트로 부터 색 값을 가져오는데 이용
				int patternAddr = _bgRenderInfo.GetPatternAddress(_GetPatternTableAddress(), tileIndex);

				// plane 은 팔레트 테이블 인덱스
				byte plane0 = Read((ushort)patternAddr);
				byte plane1 = Read((ushort)(patternAddr + 8));

				int paletteIndex = _bgRenderInfo.GetPaletteTalbeIndex(this);

				// 타일(가로 픽셀)을 그린다
				for (int x = 0; x < 8; x++)
				{
					// pixel 현재 화면 상(256)의 위치
					int pixel = tile * 8 + x - fineX;
					// int pixel = viewportX - fineX;	// 스크롤 offset 조정
					if (pixel < 0 || pixel >= PPU.ScreenWidth) continue;
					// NES는 한 바이트 안에서 MSB→LSB 순으로 픽셀이 배치됨.
					int bitIndex = 7 - x;
					int bit0 = (plane0 >> bitIndex) & 1;
					int bit1 = (plane1 >> bitIndex) & 1;
					int colorIndex = bit0 | (bit1 << 1);

					if (colorIndex != 0) bgMask[pixel] = true;

					// _bgRenderLogger.Log
					var color = _GetPaletteBGColor(colorIndex, paletteIndex);

					scanlineBuffer[pixel] = color;

					_bgRenderLogger.Log($"SetColor:{pixel}, {color}");
				}
				// 2byte 씩?
				IncrementX(ref renderV);
			}
		}

		private void _InitializeBGTileRenderInfo(ushort renderV)
		{
			var vFlag = new BitFlag<EVFlag, ushort>(renderV);

			int coarseX = (int)vFlag.GetRangeValue(EVFlag.CoarseX0, EVFlag.CoarseX4);
			int coarseY = (int)vFlag.GetRangeValue(EVFlag.CoarseY0, EVFlag.CoarseY4);
			int nameTable = (int)vFlag.GetRangeValue(EVFlag.NameTableIndex0, EVFlag.NameTableIndex1);
			int fineY = (int)vFlag.GetRangeValue(EVFlag.FineY0, EVFlag.FineY2);

			_bgRenderInfo.coarseX = coarseX;
			_bgRenderInfo.coarseY = coarseY;
			_bgRenderInfo.nameTableIndex = nameTable;
			_bgRenderInfo.fineY = fineY;
		}

		private void IncrementX(ref ushort addr)
		{
			// 0x001F 는 Coarse X 이고 값이 31 이라면
			if ((addr & 0x001F) == 31)
			{
				addr &= 0xFFE0;	// 0b 1111 1111 1110 0000 -> Coarse X 를 reset
				addr ^= 0x0400;	// 0b 0000 0100 0000 0000 -> NameTable 하위 비트 토글?
			}
			else // 아니라면 값을 하나 증감시키는데 이것은 X 좌표만 올리는 효과
			{
				addr++;
			}
		}

		/// <summary>
		/// 패턴(타일) 테이블 주소를 얻어온다
		/// </summary>
		/// <returns></returns>
		private int _GetPatternTableAddress()
		{
			// *배경 패턴 테이블은 2개($0000, $1000) 이고 
			// PPUCTRL.BGPatternTableAddress(bit 4) 에 의해 결정된다
			return _register.PPUCTRL.IsFlagSet(EPPUControlFlag.BGPatternTableAddress) ?
				0x1000 :
				0x0000;
		}

		private Color _GetPaletteBGColor(int colorIndex, int paletteIndex)
		{
			if (colorIndex == 0)
			{
				byte bgColorIndex = _paletteRAM[0];
				return NesPalette[bgColorIndex % 64];
			}

			int paletteBase = 1 + (paletteIndex * 4);
			byte paletteColorIndex = _paletteRAM[(paletteBase + colorIndex - 1) % 32];
			return NesPalette[paletteColorIndex % 64];
		}
	}
}