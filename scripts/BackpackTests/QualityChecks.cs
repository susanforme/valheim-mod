using System;
using AllInOne.Display;

internal static class QualityChecks
{
	internal static void Run()
	{
		var labels = new QualitySymbols();
		labels.Refresh('★', 8, 8, 4, 2);
		if (labels.Stars(1) != "★" || labels.Stars(4) != "★★★★" || labels.Stars(5) != "★★★★\n★" ||
			labels.Stars(8) != "★★★★\n★★★★" || labels.Stars(9) != null || labels.Numeric(9) != "9★")
			throw new Exception("Unexpected quality rows or numeric fallback.");
		int revision = labels.Revision;
		labels.Refresh('+', 8, 3, 2, 2);
		if (labels.Revision == revision || labels.Stars(3) != "++\n+" || labels.Stars(4) != null || labels.Numeric(4) != "4+")
			throw new Exception("Changing quality settings left stale labels.");

		foreach (int width in new[] { 28, 48, 64, 70, 80 })
		{
			var area = new QualityArea(width, width, 7, 11);
			if (area.Right > width - 3 || area.Right - area.Width < 12 || area.Top + area.Height >= width / 2 ||
				area.Scale(42, 24) <= 0 || 42 * area.Scale(42, 24) > area.Width + .01f)
				throw new Exception("Quality overlaps the number, lower bar or adjacent slot.");
			var longKey = new QualityArea(width, width, width, 12, freeBottom: true);
			if (longKey.Top < 15 || longKey.Height <= 0 || longKey.Top + longKey.Height > width)
				throw new Exception("Quality overlaps long quick-slot shortcut.");
		}
		var mead = new QualityArea(64, 64, 32, 16, mead: true);
		if (mead.Top < 19 || mead.Right >= 64 * .6f || mead.Scale(16, 12) <= 0)
			throw new Exception("Quality overlaps mead icon or binding.");

		var amount = new HudCount();
		if (amount.Format(0) != "0" || amount.Format(12345) != "12345")
			throw new Exception("HUD stack change did not update its text.");
		long start = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < 100000; i++)
		{
			if (amount.Format(12345) != "12345" || labels.Stars(3) == null || new QualityArea(64, 64, 14, 16).Scale(42, 20) < .75f)
				throw new Exception("Normal quality label needlessly compacted.");
		}
		long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
		if (allocated != 0) throw new Exception($"Quality lookups and layout allocated {allocated} bytes.");
		Console.WriteLine("Quality symbols, compact layout and slot bounds passed. 100,000 cached lookups and area calculations: 0 bytes allocated.");
	}
}
