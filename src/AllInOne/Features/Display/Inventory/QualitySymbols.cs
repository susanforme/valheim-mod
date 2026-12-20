using System;
using System.Collections.Generic;
using System.Text;

namespace AllInOne.Display;

internal sealed class QualitySymbols
{
	private readonly Dictionary<int, string> labels = new();
	private char symbol;

	internal int Revision { get; private set; }

	internal void Refresh(char value, int max, int threshold, int columns, int rows)
	{
		Revision++;
		symbol = value;
		labels.Clear();
		columns = Math.Max(1, columns);
		long limit = Math.Min(Math.Min(max, threshold), (long)columns * rows);
		var text = new StringBuilder();
		for (int level = 1; level <= limit; level++)
		{
			text.Append(symbol);
			labels.Add(level, text.ToString());
			if (level % columns == 0) text.Append('\n');
		}
	}

	internal string Stars(int level) => labels.TryGetValue(level, out var text) ? text : null;

	internal string Numeric(int level) => $"{level}{symbol}";
}
