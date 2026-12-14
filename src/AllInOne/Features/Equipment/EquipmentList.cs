using System;
using System.Collections.Generic;

namespace AllInOne.Equipment;

// Read the active value on each call so a session switch cannot reuse another server's list.
internal sealed class EquipmentList
{
	private string _source;
	private readonly HashSet<string> _names = new(StringComparer.Ordinal);

	internal bool Contains(string source, string name)
	{
		if (source != _source)
		{
			_names.Clear();
			if (!string.IsNullOrEmpty(source))
				foreach (var part in source.Split(',')) _names.Add(part.Trim());
			_source = source;
		}
		return !string.IsNullOrEmpty(name) && _names.Contains(name);
	}
}
