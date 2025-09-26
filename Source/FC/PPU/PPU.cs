using Core;
using Raylib_cs;
// using Temp;

namespace FC
{
	/// <summary>
	/// Picture Processing Unit
	/// </summary>
	public partial class PPU
	{
		#region Const
		private const int Defined_TotalScanlines = 262;
		private const int Defined_CyclesPerScanline = 341;

		public const int ScreenWidth = 256;
		public const int ScreenHeight = 240;

		#endregion

		#region Register
		private PPURegister _register = new PPURegister();

		#endregion

		/// <summary>
		/// 2KB VRAM
		/// </summary>
		private byte[] _vram = null!;

		/// <summary>
		/// 32 bytes Palette RAM
		/// </summary>
		private byte[] _paletteRAM = null!;
		/// <summary>
		/// OAM(Object Attribute Memory)
		/// https://www.nesdev.org/wiki/PPU_OAM
		/// 
		/// </summary>
		private byte[] _oam = null!; //256 bytes OAM

		/// <summary>
		/// 현재 주사선
		/// </summary>
		private int _scanline;

		/// <summary>
		/// scanline Cycle
		/// 
		/// NES PPU는 262개의 스캔라인 × 각 스캔라인당 341 사이클이라는 정확한 타이밍에 따라 동작
		/// </summary>
		private int _scanlineCycle;

		private byte ppuDataBuffer;

		private Color[] _frameBuffer;
		private Color[] scanlineBuffer = new Color[ScreenWidth];

		private bool[] bgMask = new bool[ScreenWidth];

		public Bus Bus{ get; set; }

		private Image _image;
		private Texture2D _texture;
		public int textureX = 0;
		public int textureY = 0;

		// public Func<TRaw
		public PPU()
		{
			_vram = new byte[2048];
			_paletteRAM = new byte[32];
			_oam = new byte[256];

			_image = Raylib.GenImageColor(ScreenWidth, ScreenHeight, Color.Black);
			_texture = Raylib.LoadTextureFromImage(_image);
			_frameBuffer = new Color[ScreenWidth * ScreenHeight];

			ppuDataBuffer = 0x00;

			_scanlineCycle = 0;
			_scanline = 0;

			_spriteRenderer = new SpriteRenderer(this);

			_register.V.ChangedValue += (prev, current) =>
			{
				_bgRenderLogger.Log($"PPU V -> {current}");
			};

			Console.WriteLine("PPU init");
		}
		/// <summary>
		/// PPU 처리
		/// </summary>
		/// <param name="elapsedCycles"></param>
		public void Step(int elapsedCycles)
		{
			for (int i = 0; i < elapsedCycles; i++)
			{
				// 첫번째 Scanline 의 첫번째 cycle 일때
				if (_scanline == 0 && _scanlineCycle == 0)
				{
					_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Sprite0Hit, false);
					_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Vblank, false);
				}

				// * Mapper4 관련 처리는 무시한다
				// 일단 Mapper0 ( Super Mario Bros )만 고려할것이므로 무시

				// // 한 화면을 그리고 있는 동안?
				// if (_scanline >= 0 && _scanline < 240 && _scanlineCycle == 260)
				// {
				// 	// 일단 Mapper0 ( Super Mario Bros )만 고려할것이므로 무시
				// 	// 0001 1000 -> Enable sprite rendering, Enable background rendering
				// 	if ((PPUMASK & 0x18) != 0 && bus.cartridge.mapper is Mapper4)
				// 	{
				// 		Mapper4 mmc3 = (Mapper4)bus.cartridge.mapper;
				// 		mmc3.RunScanlineIRQ();
				// 		if (mmc3.IRQPending())
				// 		{
				// 			bus.cpu.RequestIRQ(true);
				// 			mmc3.ClearIRQ();
				// 		}
				// 	}
				// }

				_scanlineCycle++;

				// 341 이 최대 사이클이고 이시점에 랜더링을 한번 한다
				// 그럼 대략 scanlineCycle 이 341 마다 한번씩 렌더링?
				if (_scanlineCycle >= Defined_CyclesPerScanline)
				{
					_scanlineCycle = 0;

					if (IsScanlineInRenderingRange())
					{
						// 스캔라인 렌더링
						// - 수평 스크롤 정보를 복사(T -> V)
						// - 현재 스캔라인 기준 렌더링
						// - Y 좌표 증감 
						_register.CopyHorizontalScrollInfoT2V();
						_RenderScanline(_scanline);
						_IncrementY();
					}
					// 실질적인 마지막 다음 라인(255x240 이므로). 즉 다 그린 상태?
					if (_scanline == 241)
					{
						_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Vblank);
						if (_register.PPUCTRL.IsFlagSet(EPPUControlFlag.VblankNMIEnable))
						{
							Bus.RequestNMI();
						}
					}
					if (_scanline == 261)
					{
						_register.V.SetRawValue(_register.T);
					}
					// 스캔라인 증감
					IncreaseScanline();
				}
			}
			#region Local
			// 스캔라인이 렌더링 범위 안에 있는지 체크
			bool IsScanlineInRenderingRange()
			{
				return _scanline >= 0 && _scanline < 240;
			}
			// 스캔라인을 증감 시킨다
			void IncreaseScanline()
			{
				_scanline++;
				if (_scanline >= Defined_TotalScanlines)
				{
					_scanline = 0;
				}
			}
			#endregion
		}

		private void _RenderScanline(int scanline)
		{
			Array.Clear(scanlineBuffer, 0, ScreenWidth);
			Array.Clear(bgMask, 0, ScreenWidth);

			_RenderBackground(bgMask);
			_RenderSprite(bgMask);

			Array.Copy(scanlineBuffer, 0, _frameBuffer, scanline * ScreenWidth, ScreenWidth);
		}

		public void DrawFrame(int scale)
		{
			for (int y = 0; y < ScreenHeight; y++)
			{
				for (int x = 0; x < ScreenWidth; x++)
				{
					Color color = _frameBuffer[y * ScreenWidth + x];
					Raylib.ImageDrawPixel(ref _image, x, y, color);
				}
			}

			unsafe
			{
				Raylib.UpdateTexture(_texture, _image.Data);
			}

			Raylib.DrawTextureEx(_texture, new System.Numerics.Vector2(textureX, textureY), 0.0f, scale, Color.White);
		}
		
		// public byte Read(ushort address)
		// {
		// 	return 0;
		// }

		/// <summary>
		/// PPU 레지스터에 값을 쓴다
		/// 
		/// * 여기서 address ($2000 ~ ) 특정 register(T, V 등) 가 아닌 register port 를 의미한다. 
		/// 헷갈리지 맙시다 
		/// </summary>
		/// <param name="address"></param>
		/// <param name="value"></param>
		public void WritePPURegister(ushort address, byte value)
		{
			switch (address)
			{
				case 0x2000:
					{
						// PPUCTRL = value;
						// t = (ushort)((t & 0xF3FF) | ((value & 0x03) << 10));


						// - PPUCTRL 업데이트
						// - nameTalbe 갱신
						_register.PPUCTRL.SetRawValue(value);
						var nameTableIndex =
							_register.PPUCTRL.GetRangeValue(EPPUControlFlag.NameTableIndex0, EPPUControlFlag.NameTableIndex1);

						BitFlag<EVFlag, ushort> tempT = new(_register.T);
						tempT.SetRangeValue(EVFlag.NameTableIndex0, EVFlag.NameTableIndex1, nameTableIndex);
						_register.T = tempT.RawValue;
					}


					break;
				case 0x2001:
					// PPUMASK = value;

					// - PPUMASK 갱신
					_register.PPUMASK.SetRawValue(value);

					break;
				case 0x2002:

					// PPUSTATUS &= 0x7F;  // 0111 1111
					// scrollLatch = false;
					_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Vblank, false);
					_register.scrollLatch = false;
					break;
				case 0x2003:
					// OAMADDR = value;

					_register.OAMADDR = value;
					break;
				case 0x2004:
					// OAMDATA = value;
					// _oam[OAMADDR++] = OAMDATA;

					_register.OAMADDR = value;
					_oam[_register.OAMADDR++] = _register.OAMDATA;

					break;
				case 0x2005:
					{
						// Scroll 정보 
						BitFlag<EPPUScrollFlag, byte> scrollFlag = new(value);
						byte fine = (byte)scrollFlag.GetRangeValue(EPPUScrollFlag.Fine0, EPPUScrollFlag.Fine2);
						int coarse = scrollFlag.GetRangeValue(EPPUScrollFlag.Coarse0, EPPUScrollFlag.Coarse4);
						if (!_register.scrollLatch)
						{
							_register.PPUSCROLLX = value;
							fineX = fine;

							var tempT = new BitFlag<EVFlag, ushort>(_register.T);
							tempT.SetRangeValue(EVFlag.CoarseX0, EVFlag.CoarseX4, coarse);
							_register.T = tempT.RawValue;

						}
						else
						{
							_register.PPUSCROLLY = value;

							var tempT = new BitFlag<EVFlag, ushort>(_register.T);
							tempT.SetRangeValue(EVFlag.FineY0, EVFlag.FineY2, fine);
							tempT.SetRangeValue(EVFlag.CoarseY0, EVFlag.CoarseY4, coarse);
							_register.T = tempT.RawValue;
						}
						_register.scrollLatch = !_register.scrollLatch;
					}
					break;
				case 0x2006:
					//
					if (!_register.addrLatch)
					{
						// t = (ushort)((value << 8) | (t & 0x00FF));
						// PPUADDR = t;

						// PPUADDR 의 상위 bit 를 채운다
						BitFlag<EPPUADDRFlag, ushort> tempT = new(_register.T);
						tempT.SetRangeValue(EPPUADDRFlag.HighBegin, EPPUADDRFlag.HighEnd, value);
						_register.T = tempT.RawValue;

						_register.PPUADDR.SetRawValue(_register.T);

					}
					else
					{
						// 하위 byte

						// t = (ushort)((t & 0xFF00) | value);
						// PPUADDR = t;
						// v = t;

						BitFlag<EPPUADDRFlag, ushort> tempT = new(_register.T);
						tempT.SetRangeValue(EPPUADDRFlag.LowBegin, EPPUADDRFlag.LowEnd, value);
						_register.T = tempT.RawValue;

						_register.PPUADDR.SetRawValue(_register.T);
						_register.V.SetRawValue(_register.T);
					}
					_register.addrLatch = !_register.addrLatch;
					break;
				case 0x2007:
					// PPUDATA = value;
					// Write(PPUADDR, PPUDATA);
					// PPUADDR += ((PPUCTRL & 0x04) != 0) ? (ushort)32 : (ushort)1;
					// v = PPUADDR;

					_register.PPUDATA = value;
					Write(_register.PPUADDR.RawValue, _register.PPUDATA);


					// ushort increment = (ushort)(_register.PPUCTRL.IsFlagSet(EPPUControlFlag.Increment) ? 32 : 1);
					// _register.PPUADDR.SetRawValue((ushort)(_register.PPUADDR.RawValue + increment));
					_register.IncreasePPUADDR();
					_register.V.SetRawValue(_register.PPUADDR.RawValue);

					break;
			}
		}

		public byte ReadPPURegister(ushort address) {
			byte result = 0x00;

			switch (address)
				{
				case 0x2000:
					result = _register.PPUCTRL.RawValue;
					break;
				case 0x2002:
					// result = PPUSTATUS;
					// PPUSTATUS &= 0x3F;
					// addrLatch = false;

					result = _register.PPUSTATUS.RawValue;
					_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Sprite0Hit, false);
					_register.PPUSTATUS.SetFlag(EPPUStatusFlag.Vblank, false);
					_register.addrLatch = false;

					break;
				case 0x2004:
					result = _oam[Register.OAMADDR];
					break;
				case 0x2006:
					// result = (byte)(PPUADDR >> 8);
					result = (byte)_register.PPUADDR.GetRangeValue(EPPUADDRFlag.HighBegin, EPPUADDRFlag.HighEnd);

					break;
				case 0x2007:
					result = ppuDataBuffer;
					ppuDataBuffer = Read(_register.PPUADDR.RawValue);
					
					// ???
					if (_register.PPUADDR.RawValue >= 0x3F00)
					{
						result = ppuDataBuffer;
					}
					Register.IncreasePPUADDR();
					return result;
			}
			return result;
		}

    	public byte Read(ushort address)
		{
			address = (ushort)(address & 0x3FFF);

			if (address < 0x2000)
			{
				return Bus.Cartridge.PPURead(address);
			}
			else if (address >= 0x2000 && address <= 0x3EFF)
			{
				ushort mirrored = MirrorVRAMAddress(address);
				return _vram[mirrored];
			}
			else if (address >= 0x3F00 && address <= 0x3FFF)
			{
				ushort mirrored = (ushort)(address & 0x1F);
				if (mirrored >= 0x10 && (mirrored % 4) == 0) mirrored -= 0x10;
				return _paletteRAM[mirrored];
			}
			return 0;
		}

		public void Write(ushort address, byte value)
		{
			address = (ushort)(address & 0x3FFF);

			if (address < 0x2000)
			{
				Bus.Cartridge.PPUWrite(address, value);
			}
			else if (address >= 0x2000 && address <= 0x3EFF)
			{
				ushort mirrored = MirrorVRAMAddress(address);
				_vram[mirrored] = value;
				if (_vram[0] != 0)
				{
					int i = 0;
				}
			}
			else if (address >= 0x3F00 && address <= 0x3FFF)
			{
				ushort mirrored = (ushort)(address & 0x1F);
				if (mirrored >= 0x10 && (mirrored % 4) == 0) mirrored -= 0x10;
				_paletteRAM[mirrored] = value;
			}
		}

    private ushort MirrorVRAMAddress(ushort address) {
        ushort offset = (ushort)(address & 0x0FFF);

        int ntIndex = offset / 0x400;
        int innerOffset = offset % 0x400;

        switch (Bus.Cartridge.mirroringMode) {
            case Mirroring.Vertical:
                return (ushort)((ntIndex % 2) * 0x400 + innerOffset);
            case Mirroring.Horizontal:
                return (ushort)(((ntIndex / 2) * 0x400) + innerOffset);
            case Mirroring.SingleScreenA:
                return (ushort)(innerOffset);
            case Mirroring.SingleScreenB:
                return (ushort)(0x400 + innerOffset);
            default:
                return offset;
        }
    }

		public Color GetSpriteColor(int colorIndex, int paletteIndex)
		{
			int paletteBase = 0x11 + paletteIndex * 4;
			byte paletteColor = _paletteRAM[paletteBase + (colorIndex - 1)];
			return NesPalette[paletteColor % 64];
		}
		/// <summary>
		/// v 레지스터에서 Y 좌표 증가(수직 스크롤 처리).
		/// </summary>
		private void _IncrementY()
		{
			// 0b 0111 0000 0000 0000
			// if ((_register.V & 0x7000) != 0x7000)
			// {
			// 	_register.V += 0x1000;
			// }
			// else
			// {
			// 	_register.V &= 0x8FFF;
			// 	int y = (_register.V & 0x03E0) >> 5;
			// 	if (y == 29)
			// 	{
			// 		y = 0;
			// 		_register.V ^= 0x0800;
			// 	}
			// 	else if (y == 31)
			// 	{
			// 		y = 0;
			// 	}
			// 	else
			// 	{
			// 		y += 1;
			// 	}
			// 	_register.V = (ushort)((_register.V & 0xFC1F) | (y << 5));
			// }
			var fineY = _register.GetVFineY();
			if (_register.GetVFineY() < 7)
			{
				_register.IncreaseVFineY();
			}
			else
			{
				// Update coarseY 
				_register.ClearVFineY();
				int coarseY = _register.GetVCoarseY();
				if (coarseY == 29)
				{
					coarseY = 0;
					// _register.V ^= 0x0800;
					_register.V.Toggle(EVFlag.NameTableIndex1);
				}
				else if (coarseY == 31)
				{
					coarseY = 0;
				}
				else
				{
					++coarseY;
				}
				_register.SetVCoarseY(coarseY);
			}
		}

		public void WriteOAMDMA(byte page)
		{
			ushort baseAddr = (ushort)(page << 8);
			for (int i = 0; i < 256; i++)
			{
				byte value = Bus.Read((ushort)(baseAddr + i));
				_oam[_register.OAMADDR++] = value;
			}
		}

		//NES 64 Color Palette
		static readonly Color[] NesPalette = new Color[] {
			new Color(84, 84, 84, 255),    new Color(0, 30, 116, 255),   new Color(8, 16, 144, 255),   new Color(48, 0, 136, 255),
			new Color(68, 0, 100, 255),    new Color(92, 0, 48, 255),    new Color(84, 4, 0, 255),     new Color(60, 24, 0, 255),
			new Color(32, 42, 0, 255),     new Color(8, 58, 0, 255),     new Color(0, 64, 0, 255),     new Color(0, 60, 0, 255),
			new Color(0, 50, 60, 255),     new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255),
			new Color(152, 150, 152, 255), new Color(8, 76, 196, 255),   new Color(48, 50, 236, 255),  new Color(92, 30, 228, 255),
			new Color(136, 20, 176, 255),  new Color(160, 20, 100, 255), new Color(152, 34, 32, 255),  new Color(120, 60, 0, 255),
			new Color(84, 90, 0, 255),     new Color(40, 114, 0, 255),   new Color(8, 124, 0, 255),    new Color(0, 118, 40, 255),
			new Color(0, 102, 120, 255),   new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255),
			new Color(236, 238, 236, 255), new Color(76, 154, 236, 255), new Color(120, 124, 236, 255),new Color(176, 98, 236, 255),
			new Color(228, 84, 236, 255),  new Color(236, 88, 180, 255), new Color(236, 106, 100, 255),new Color(212, 136, 32, 255),
			new Color(160, 170, 0, 255),   new Color(116, 196, 0, 255),  new Color(76, 208, 32, 255),  new Color(56, 204, 108, 255),
			new Color(56, 180, 204, 255),  new Color(60, 60, 60, 255),   new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255),
			new Color(236, 238, 236, 255), new Color(168, 204, 236, 255),new Color(188, 188, 236, 255),new Color(212, 178, 236, 255),
			new Color(236, 174, 236, 255), new Color(236, 174, 212, 255),new Color(236, 180, 176, 255),new Color(228, 196, 144, 255),
			new Color(204, 210, 120, 255), new Color(180, 222, 120, 255),new Color(168, 226, 144, 255),new Color(152, 226, 180, 255),
			new Color(160, 214, 228, 255), new Color(160, 162, 160, 255),new Color(0, 0, 0, 255),      new Color(0, 0, 0, 255)
		};

	}
}