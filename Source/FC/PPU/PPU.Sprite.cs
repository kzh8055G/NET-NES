using Core;
using Raylib_cs;
// using Temp;

namespace FC
{
	/// <summary>
	/// Sprite Attribute 
	/// </summary>
	// 76543210
	// ||||||||
	// ||||||++- Palette (4 to 7) of sprite
	// |||+++--- Unimplemented (read 0)
	// ||+------ Priority (0: in front of background; 1: behind background)
	// |+------- Flip sprite horizontally
	// +-------- Flip sprite vertically
	public enum ESpriteAttributeFlag : byte
	{
		None = 0,
		/// <summary>
		/// Palette Index 를 위한 첫번째 bit 
		/// </summary>
		PaletteIndex0 = 1 << 0,
		/// <summary>
		/// Palette Index 를 위한 두번째 bit
		/// </summary>
		PaletteIndex1 = 1 << 1,
		#region Unimplemented
		Unimplemented0 = 1 << 2,
		Unimplemented1 = 1 << 3,
		Unimplemented2 = 1 << 4,
		#endregion
		/// <summary>
		/// 
		/// </summary>
		Priority = 1 << 5,
		/// <summary>
		/// Flip X
		/// </summary>
		FlipX = 1 << 6,
		/// <summary>
		/// Flip Y
		/// </summary>
		FlipY = 1 << 7,
	}
	/// <summary>
	/// IPPU 
	/// </summary>
	public interface IPPU
	{
		byte Read(ushort address);

		PPURegister Register { get; }

		// byte[] OAM { get; }
		byte GetOAMData(int index);

		Color GetSpriteColor(int colorIndex, int paletteIndex);

		void SetBufferColor(int index, Color color);
		Color GetBufferColor(int index);
	}
	/// <summary>
	/// PPU.Sprite
	/// </summary>
	public partial class PPU : IPPU
	{
		public PPURegister Register => _register;

		private SpriteRenderer _spriteRenderer = null!;

		/// <summary>
		/// 현재 scanline 에 포함된(걸려있는) sprite 를 그린다
		/// </summary>
		/// <param name="bgMask"></param>
		private void _RenderSprite(bool[] bgMask)
		{
			_spriteRenderer.RenderSprites(bgMask, _scanline);
		}

		public byte GetOAMData(int index)
		{
			return _oam[index];
		}

		public void SetBufferColor(int index, Color color)
		{
			scanlineBuffer[index] = color;
		}

		public Color GetBufferColor(int index)
		{
			return scanlineBuffer[index];
		}
	}
	/// <summary>
	/// SpriteRenderInfo - OAM 데이터
	/// </summary>
	public class SpriteRenderInfo
	{
		private int _index;
		private byte _posX;
		private byte _posY;
		private byte _tileIndex;
		private BitFlag<ESpriteAttributeFlag, byte> _attribute;
		private bool _is8x16Sprite;

		private byte _plane0;
		private byte _plane1;

		#region Properties
		public int Index => _index;
		public byte PosX => _posX;
		public byte PosY => _posY;
		public byte TileIndex => _tileIndex;
		public BitFlag<ESpriteAttributeFlag, byte> Attributes => _attribute;
		public bool Is8x16Sprite => _is8x16Sprite;
		public byte Plane0
		{
			get => _plane0;

			set
			{
				if (_plane0 != value)
				{
					// Console.WriteLine();
				}
				_plane0 = value;
			}
		}
		public byte Plane1
		{
			get => _plane1;
			set
			{
				if (Plane1 != value)
				{
					// Console.WriteLine();
				}
				_plane1 = value;
			}
		}

		#endregion Properties

		#region Debug
		public int patternTableAddress;

		public int localY;

		#endregion Debug
		public void Initialize(int index,
			byte posX,
			byte posY,
			byte tileIndex,
			byte attribute,
			bool is8x16Sprite)
		{
			_index = index;
			_posX = posX;
			_posY = posY;
			_tileIndex = tileIndex;
			_attribute.SetRawValue(attribute);
			_is8x16Sprite = is8x16Sprite;
		}

		public void Reset()
		{
			_index = 0;
			_posX = 0;
			_posY = 0;
			_tileIndex = 0;
			_attribute.Clear();
			_is8x16Sprite = false;

			_plane0 = 0;
			_plane1 = 0;
		}
	}
	
	/// <summary>
	/// Sprite 들을 그린다
	/// </summary>
	public class SpriteRenderer
	{
		private int _currentScanline; 
		private IPPU _ppu;

		private SpriteRenderInfo _renderInfo = new SpriteRenderInfo();

		public SpriteRenderer(IPPU ppu)
		{
			_ppu = ppu;
		}
		
		public void RenderSprites(bool[] bgMask, int scanline)
		{
			_currentScanline = scanline;

			if (!_ppu.Register.EnableSpriteRendering())
				return;

			bool is8x16 = _ppu.Register.Is8x16Sprite();
			bool[] pixelDrawn = new bool[PPU.ScreenWidth];

			// 총 64 장의 sprite 를 그린다
			for (int spriteIndex = 0; spriteIndex < 64; ++spriteIndex)
			{
				_InitializeRenderInfo(spriteIndex, is8x16);

				if (_renderInfo.IsExcludeScanline(scanline))
					continue;

				_DrawSpritePixels(_renderInfo, bgMask, ref pixelDrawn);
			}
		}

		private void _InitializeRenderInfo(int index, bool is8x16Sprite)
		{
			int offset = index * 4;

			byte posY = _ppu.GetOAMData(offset);
			byte tileIndex = _ppu.GetOAMData(offset + 1);
			byte attribute = _ppu.GetOAMData(offset + 2);
			byte posX = _ppu.GetOAMData(offset + 3);

			_renderInfo.Reset();
			_renderInfo.Initialize(index, posX, posY, tileIndex, attribute, is8x16Sprite);
		}
		/// <summary>
		/// 해당 Sprite 의 Pixel 을 그린다
		/// </summary>
		/// <param name="renderInfo"></param>
		/// <param name="bgMask"></param>
		/// <param name="spritePixelDrawn"></param>
		private void _DrawSpritePixels(SpriteRenderInfo renderInfo,
			bool[] bgMask,
			ref bool[] spritePixelDrawn)
		{
			renderInfo.UpdatePlane(_currentScanline, _ppu);
			for (int x = 0; x < 8; x++)
			{
				int colorIndex = renderInfo.GetColorIndex(x);
				if (colorIndex == 0) continue;
				
				int pixelX = renderInfo.PosX + x;

				// clipping
				if (pixelX < 0 || pixelX >= PPU.ScreenWidth) continue;

				//Sprite 0 hit detection
				if (renderInfo.Index == 0 && bgMask[pixelX] && colorIndex != 0)
				{
					_ppu.Register.PPUSTATUS.SetFlag(EPPUStatusFlag.Sprite0Hit);
				}

				if (spritePixelDrawn[pixelX]) continue;

				bool shouldDraw = true;
				if (!renderInfo.Priority() && bgMask[pixelX])
					shouldDraw = false;

				if (shouldDraw)
				{
					var color = _ppu.GetSpriteColor(colorIndex, renderInfo.GetPaletteIndex());
					_ppu.SetBufferColor(pixelX, color);
					spritePixelDrawn[pixelX] = true;
				}
			}
		}
	}
	/// <summary>
	/// SpriteRenderInfo Extension
	/// </summary>
	public static class SpriteRenderInfoExtension
	{
		/// <summary>
		/// 해당 sprite 가 scanline 을 벗어나는지 여부
		/// </summary>
		/// <param name="info"></param>
		/// <param name="scanline"></param>
		/// <returns></returns>
		public static bool IsExcludeScanline(this SpriteRenderInfo info, int scanline)
		{
			// left, top 기준
			return scanline < info.PosY || scanline >= info.PosY + info.GetHeight();
		}
		/// <summary>
		/// Sprite Hieght 반환 
		/// </summary>
		/// <param name="info"></param>
		/// <returns></returns>
		public static int GetHeight(this SpriteRenderInfo info)
		{
			return info.Is8x16Sprite ? 16 : 8;
		}
		/// <summary>
		/// 해당 스캔 라인에서 그려야할 스프라이트 내부 로컬 Y 좌표를 반환
		/// </summary>
		/// <param name="info"></param>
		/// <param name="scanline"></param>
		/// <returns></returns>
		public static int GetSpriteLocalPosY(this SpriteRenderInfo info, int scanline)
		{
			// sub Y ???
			// subY 는 (* FlipX 가 0 이라면) 스프라이트 y 좌표(top) 와 scaneline 간의 차이다.
			// 앞서 scanline 에 걸치지 않는 것들은 스프라이트들은 제외됐기때문에
			// subY 는 8x8 스프라이트라면 이라면 0~7 의 범위를 갖고
			// 8x16 이라면 0~15 의 범위를 갖는다.
			// 이때 8x16 은 subY/8 의 결과를 통해 상위 스프라이트(0), 하위 스프라이트(1)을 판별할수 있다.
			int localPosY = scanline - info.PosY;
			if (info.Attributes.IsFlagSet(ESpriteAttributeFlag.FlipY))
			{
				localPosY = info.GetHeight() - 1 - localPosY;
			}
			return localPosY;
		}

		/// <summary>
		/// Palette Index(2bit) 반환
		/// </summary>
		/// <param name="info"></param>
		/// <returns></returns>
		public static int GetPaletteIndex(this SpriteRenderInfo info)
		{
			int bit0 = info.Attributes.IsFlagSet(ESpriteAttributeFlag.PaletteIndex0) ? 1 : 0;
			int bit1 = info.Attributes.IsFlagSet(ESpriteAttributeFlag.PaletteIndex1) ? 1 : 0;

			return bit0 | (bit1 << 1);
		}
		/// <summary>
		/// 해당 패턴 테이블의 주소를 반환
		/// </summary>
		/// <param name="info"></param>
		/// <param name="scanline"></param>
		/// <param name="regisrer"></param>
		/// <returns></returns>
		public static int GetPatternTableAddress(this SpriteRenderInfo info,
			int scanline,
			PPURegister regisrer)
		{
			int spriteLocalY = info.GetSpriteLocalPosY(scanline);
			// 8x16 스프라이트 일 경우 스프라이트 2개로 구성되므로(상위, 하위)
			// 2개 중에 실제 그려야할 스프라이트 인덱스를 구한다
			// (info.tileIndex & 0xFE) + (spriteLocalY / 8)
			// -> 8x16 스프라이트는 패턴 테이블 메모리에서 연속하게 저장된 상태이고 첫번째(상위)는 항상 짝수 주소에 저장되고
			// 다음 스프라이트는 그 다음 주소에 존재한다
			// 그래서 0xFE(1~7 bit) 를 주소로 사용하는데 이는 항상 짝수 이다(1bit 부터 시작했으니 x2 효과)
			// 그것과 spriteLocalY / 8( 상위 스프라이트면 0, 하위면 1 )을 더해  실제 타일 인덱스를 구한다.
			int subTileIndex = info.Is8x16Sprite ?
				(info.TileIndex & 0xFE) + (spriteLocalY / 8) :
				info.TileIndex;

			int baseAddress;
			if (info.Is8x16Sprite)
			{
				baseAddress = (info.TileIndex & 1) != 0 ? 0x1000 : 0x0000;
			}
			else
			{
				baseAddress = regisrer.PPUCTRL.IsFlagSet(EPPUControlFlag.SpritePatternTableAddress) ?
					0x1000 :
					0x0000;
			}
			int patternTableAddress = baseAddress + subTileIndex * 16; // pattern data 가 2byte 씩이니 16을 곱하는 것으로 추정? 
			return patternTableAddress;
		}
		/// <summary>
		/// SpriteRenderInfo 의 Plane 정보를 갱신한다
		/// </summary>
		/// <param name="info"></param>
		/// <param name="scanline"></param>
		/// <param name="ppu"></param>
		/// <returns></returns>
		public static void UpdatePlane(this SpriteRenderInfo info, int scanline, IPPU ppu)
		{
			int patternTableAddress = info.GetPatternTableAddress(scanline, ppu.Register);
			int localY = info.GetSpriteLocalPosY(scanline);

			info.localY = localY;
			info.patternTableAddress = patternTableAddress;

			byte plane0 = ppu.Read((ushort)(patternTableAddress + (localY % 8)));
			byte plane1 = ppu.Read((ushort)(patternTableAddress + (localY % 8) + 8));

			info.Plane0 = plane0;
			info.Plane1 = plane1;
		}
		/// <summary>
		/// 해당 스프라이트의 x 지점 Color Index 를 반환
		/// </summary>
		/// <param name="info"></param>
		/// <param name="x"></param>
		/// <returns></returns>
		public static int GetColorIndex(this SpriteRenderInfo info, int x)
		{
			int bit = info.IsFlipX() ? x : 7 - x;
			int bit0 = (info.Plane0 >> bit) & 1;
			int bit1 = (info.Plane1 >> bit) & 1;
			return bit0 | (bit1 << 1);
		}

		public static bool Priority(this SpriteRenderInfo info)
		{
			return info.Attributes.IsFlagSet(ESpriteAttributeFlag.Priority);
		}

		public static bool IsFlipX(this SpriteRenderInfo info)
		{
			return info.Attributes.IsFlagSet(ESpriteAttributeFlag.FlipX);
		}
	}
}
