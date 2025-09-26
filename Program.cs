// See https://aka.ms/new-console-template for more information
using Core;
using FC;
// using Raylib_cs;
using Test;

Console.WriteLine("Hello, World!");

// 0b 0000 0011 1110 0000
var ppuControl = new BitFlag<EVFlag, ushort>(0xFFFF);
ppuControl.SetRangeValue(EVFlag.CoarseY0, EVFlag.CoarseY4, 27);

Console.WriteLine($"{ppuControl.ToBinaryString()}");

GUI gui = new GUI();
gui.Run();
// Raylib.InitWindow(256 * Helper.scale, 240 * Helper.scale, "NES");