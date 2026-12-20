using System;
using BepInEx.Configuration;

namespace EpicLoot.QuickConfig;

internal sealed class CfgSlot : ConfigSlot
{
	internal ConfigEntryBase Entry;

	internal Func<object> Read;

	internal Action<object> Write;

	internal Func<object> ReadDefault;

	internal override object ReadLive()
	{
		return Read();
	}

	internal override object DefaultFor(object current, ShippedDefaults shipped)
	{
		if (ReadDefault == null)
		{
			return Entry?.DefaultValue;
		}
		return ReadDefault();
	}
}
