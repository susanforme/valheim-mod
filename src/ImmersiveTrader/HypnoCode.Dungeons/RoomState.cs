using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class RoomState
{
	internal readonly ZNetView View;

	private Dictionary<string, Dictionary<string, string>> keys;

	private int keysEpoch;

	internal bool Valid
	{
		get
		{
			if (View != null)
			{
				return View.IsValid();
			}
			return false;
		}
	}

	private ZDO Z => View.GetZDO();

	internal int Epoch
	{
		get
		{
			if (!Valid)
			{
				return 0;
			}
			return Z.GetInt("tdm_epoch");
		}
	}

	internal int Level
	{
		get
		{
			if (!Valid)
			{
				return 2;
			}
			return Mathf.Clamp(Z.GetInt("tdr_level", 2), 1, 4);
		}
	}

	internal RoomState(ZNetView view)
	{
		View = view;
	}

	internal string K(string id, string what)
	{
		int epoch = Epoch;
		if (keys == null || epoch != keysEpoch)
		{
			keys = new Dictionary<string, Dictionary<string, string>>();
			keysEpoch = epoch;
		}
		if (!keys.TryGetValue(id ?? "", out var value))
		{
			value = (keys[id ?? ""] = new Dictionary<string, string>());
		}
		if (!value.TryGetValue(what, out var value2))
		{
			value2 = (value[what] = "tdm" + epoch + "_" + id + "_" + what);
		}
		return value2;
	}

	internal int GetInt(string key, int fallback = 0)
	{
		if (!Valid)
		{
			return fallback;
		}
		return Z.GetInt(key, fallback);
	}

	internal long GetLong(string key, long fallback = 0L)
	{
		if (!Valid)
		{
			return fallback;
		}
		return Z.GetLong(key, fallback);
	}

	internal float GetFloat(string key, float fallback = 0f)
	{
		if (!Valid)
		{
			return fallback;
		}
		return Z.GetFloat(key, fallback);
	}

	internal string GetString(string key, string fallback = "")
	{
		if (!Valid)
		{
			return fallback;
		}
		return Z.GetString(key, fallback);
	}

	private bool Own()
	{
		if (!Valid)
		{
			return false;
		}
		if (!View.IsOwner())
		{
			View.ClaimOwnership();
		}
		return true;
	}

	internal void Set(string key, int value)
	{
		if (Own())
		{
			Z.Set(key, value);
		}
	}

	internal void Set(string key, long value)
	{
		if (Own())
		{
			Z.Set(key, value);
		}
	}

	internal void Set(string key, float value)
	{
		if (Own())
		{
			Z.Set(key, value);
		}
	}

	internal void Set(string key, string value)
	{
		if (Own())
		{
			Z.Set(key, value);
		}
	}

	internal static long Now()
	{
		if (!(ZNet.instance != null))
		{
			return 0L;
		}
		return ZNet.instance.GetTime().Ticks;
	}

	internal static double Since(long ticks)
	{
		if (ticks == 0L || ZNet.instance == null)
		{
			return 1000000000.0;
		}
		return (ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds;
	}

	internal void Reset()
	{
		if (Own())
		{
			Z.Set("tdm_epoch", Epoch + 1);
		}
	}
}
