using System;
using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class JsonSlot : ConfigSlot
{
	internal string File;

	internal Func<object> Read;

	internal Func<object, ShippedDefaults, object> Default;

	internal Action<JObject, object> Write;

	internal Action<JObject, object, object> WriteWithBaseline;

	internal Func<object, object, bool> Changed;

	internal bool CanWrite
	{
		get
		{
			if (Write == null)
			{
				return WriteWithBaseline != null;
			}
			return true;
		}
	}

	internal bool IsDirty(object staged, object baseline)
	{
		if (Changed == null)
		{
			return !StagedConfig.ValuesEqual(staged, baseline);
		}
		return Changed(staged, baseline);
	}

	internal override object ReadLive()
	{
		return Read();
	}

	internal override object DefaultFor(object current, ShippedDefaults shipped)
	{
		return Default?.Invoke(current, shipped);
	}

	internal void Apply(JObject root, object staged, object baseline)
	{
		if (WriteWithBaseline != null)
		{
			WriteWithBaseline(root, staged, baseline);
		}
		else
		{
			Write?.Invoke(root, staged);
		}
	}
}
