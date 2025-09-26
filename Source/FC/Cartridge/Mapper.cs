using System.Net;

namespace FC
{
	public interface IMapper
	{
		void Reset();

		byte CPURead(ushort address);
		void CPUWrite(ushort address, byte value);

		byte PPURead(ushort address);
		void PPUWrite(ushort address, byte value);
	}
	/// <summary>
	/// Mapper0 
	/// </summary>
	public class Mapper0 : IMapper
	{
		private Cartridge _cartridge;
		public Mapper0(Cartridge cartridge)
		{
			_cartridge = cartridge;
		}

		public byte CPURead(ushort address)
		{
			if (address >= 0x6000 && address <= 0x7FFF)
			{
				return _cartridge.prgRAM[address - 0x6000];
			}
			else if (address >= 0x8000 && address <= 0xFFFF)
			{
				if (_cartridge.prgBanks == 1)
				{
					return _cartridge.prgROM[address & 0x3FFF];
				}
				else
				{
					return _cartridge.prgROM[address - 0x8000];
				}
			}
			return 0;
		}

		public void CPUWrite(ushort address, byte value)
		{
			if (address >= 0x6000 && address <= 0x7FFF)
			{
				_cartridge.prgRAM[address - 0x6000] = value;
			}

			//throw new NotImplementedException();
		}

		public byte PPURead(ushort address)
		{
			if (address < 0x2000)
			{
				if (_cartridge.chrBanks != 0)
				{
					return _cartridge.chrROM[address];
				}
				else
				{
					return _cartridge.chrRAM[address];
				}
			}
			return 0;

			// throw new NotImplementedException();
		}

		public void PPUWrite(ushort address, byte value)
		{
			if (address < 0x2000 && _cartridge.chrBanks == 0)
			{
				_cartridge.chrRAM[address] = value;
			}
		}

		public void Reset()
		{
			// throw new NotImplementedException();
		}
	}


	public static class MapperUtils
	{
		public static IMapper CreateMapper(int mapperId, Cartridge cartridge)
		{
			switch (mapperId)
			{
				case 0: return new Mapper0(cartridge);
			}
			return null!;
		}

		/// <summary>
		/// 유효한 MapperId 인지 
		/// </summary>
		/// <param name="mapperId"></param>
		/// <returns></returns>
		public static bool IsMapperIdValid(int mapperId)
		{
			// * 일단 0 만 인정
			return mapperId == 0;
		}
	}
}