using System.Runtime.CompilerServices;

namespace Test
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

	// public class PPUMaskValue
	// {
	// 	private EPPUMaskFlag value;
	// 	public bool IsSet(EPPUMaskFlag flag)
	// 	{
	// 		return value.HasFlag(flag);
	// 	}

	// 	public void SetFlag(EPPUMaskFlag flag, bool setOn)
	// 	{
	// 		value |= flag;
	// 	}

	// 	public void Set(byte flag)
	// 	{
	// 		value = (EPPUMaskFlag)flag;
	// 	}
	// }

}