using System;
using System.Runtime.InteropServices;

namespace AllInOne.Preloader;

// Selecting text in the Windows console can block synchronous log writes on
// the game thread. Leave shared terminals, redirected input and disk logs alone.
internal static class ConsoleInput
{
	private const int StdInput = -10;
	private const uint QuickEdit = 0x40, ExtendedFlags = 0x80;

	[DllImport("kernel32.dll")]
	private static extern uint GetConsoleProcessList([Out] uint[] processes, uint count);
	[DllImport("kernel32.dll")]
	private static extern IntPtr GetStdHandle(int id);
	[DllImport("kernel32.dll")]
	private static extern bool GetConsoleMode(IntPtr handle, out uint mode);
	[DllImport("kernel32.dll")]
	private static extern bool SetConsoleMode(IntPtr handle, uint mode);

	internal static uint InputMode(uint mode, uint processes) =>
		processes == 1 && (mode & QuickEdit) != 0 ? (mode | ExtendedFlags) & ~QuickEdit : mode;

	internal static void DisableQuickEdit()
	{
		if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
		var input = GetStdHandle(StdInput);
		if (!GetConsoleMode(input, out var mode)) return;
		var next = InputMode(mode, GetConsoleProcessList(new uint[1], 1));
		if (next != mode) SetConsoleMode(input, next);
	}
}
