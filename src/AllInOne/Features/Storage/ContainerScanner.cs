// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class ContainerScanner
{
	private const float CacheSeconds = 0.5f;

	private static readonly List<Container> Cache = new List<Container>();

	private static readonly HashSet<Container> Seen = new HashSet<Container>();

	private static float _lastScanTime = -999f;

	private static Vector3 _lastScanPos = Vector3.positiveInfinity;

	private static float _lastScanRange = -1f;

	private static int _layerMask = -1;

	private static MethodInfo _checkAccess;

	private static FieldInfo _nviewField;

	private static MethodInfo _saveMethod;

	private static MethodInfo _loadMethod;

	private static readonly List<Container> WithOpen = new List<Container>();

	internal static readonly HashSet<Container> All = new HashSet<Container>();

	private static int LayerMask
	{
		get
		{
			if (_layerMask == -1)
			{
				_layerMask = UnityEngine.LayerMask.GetMask("piece", "piece_nonsolid", "Default", "static_solid", "Default_small", "vehicle");
			}
			return _layerMask;
		}
	}

	internal static List<Container> GetNearby(Vector3 center, float range, bool force = false)
	{
		bool flag = _lastScanRange == range && (center - _lastScanPos).sqrMagnitude < 4f;
		if (!force && flag && Time.time - _lastScanTime < 0.5f)
		{
			return Cache;
		}
		_lastScanTime = Time.time;
		_lastScanPos = center;
		_lastScanRange = range;
		Cache.Clear();
		Seen.Clear();
		float num = range * range;
		All.RemoveWhere((Container c) => c == null);
		foreach (Container item in All)
		{
			if (!((item.transform.position - center).sqrMagnitude > num) && Seen.Add(item) && IsUsable(item))
			{
				Cache.Add(item);
			}
		}
		Cache.Sort(delegate(Container a, Container b)
		{
			float sqrMagnitude = (a.transform.position - center).sqrMagnitude;
			float sqrMagnitude2 = (b.transform.position - center).sqrMagnitude;
			return sqrMagnitude.CompareTo(sqrMagnitude2);
		});
		return Cache;
	}

	internal static List<Container> GetNearbyWithOpen(Vector3 center, float range)
	{
		WithOpen.Clear();
		float num = range * range;
		All.RemoveWhere((Container c) => c == null);
		foreach (Container item in All)
		{
			if (!((item.transform.position - center).sqrMagnitude > num) && IsUsable(item, allowOpen: true))
			{
				WithOpen.Add(item);
			}
		}
		return WithOpen;
	}

	internal static bool IsOpen(Container container)
	{
		if (container == null)
		{
			return false;
		}
		if (container.IsInUse())
		{
			return true;
		}
		ZNetView nView = GetNView(container);
		if (nView != null && nView.IsValid())
		{
			return nView.GetZDO().GetInt(ZDOVars.s_inUse) == 1;
		}
		return false;
	}

	private static bool IsUsable(Container container, bool allowOpen = false)
	{
		if (container.GetInventory() == null)
		{
			return false;
		}
		if (!allowOpen && container.IsInUse())
		{
			return false;
		}
		if (container.GetComponent<Incinerator>() != null)
		{
			return false;
		}
		if (container.GetComponentInParent<Incinerator>() != null)
		{
			return false;
		}
		if (container.GetComponent<TombStone>() != null)
		{
			return false;
		}
		if (container.GetComponentInParent<TombStone>() != null)
		{
			return false;
		}
		if (container.m_defaultItems != null && container.m_defaultItems.m_drops != null && container.m_defaultItems.m_drops.Count > 0)
		{
			return false;
		}
		ZNetView nView = GetNView(container);
		if (nView == null || !nView.IsValid())
		{
			return false;
		}
		if (!allowOpen && nView.GetZDO().GetInt(ZDOVars.s_inUse) == 1)
		{
			return false;
		}
		if (_checkAccess == null)
		{
			_checkAccess = AccessTools.Method(typeof(Container), "CheckAccess");
		}
		if (_checkAccess != null)
		{
			long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
			object obj = _checkAccess.Invoke(container, new object[1] { playerID });
			if (obj is bool && !(bool)obj)
			{
				return false;
			}
		}
		return true;
	}

	internal static ZNetView GetNView(Container container)
	{
		if (_nviewField == null)
		{
			_nviewField = AccessTools.Field(typeof(Container), "m_nview");
		}
		if (!(_nviewField == null))
		{
			return _nviewField.GetValue(container) as ZNetView;
		}
		return null;
	}

	internal static bool Claim(Container container)
	{
		ZNetView nView = GetNView(container);
		if (nView == null || !nView.IsValid() || Logistics.LogisticsModule.Reserved(nView.GetZDO()))
		{
			return false;
		}
		if (!nView.IsOwner())
		{
			nView.ClaimOwnership();
		}
		Refresh(container);
		return true;
	}

	internal static void Refresh(Container container)
	{
		if (container == null)
		{
			return;
		}
		if (_loadMethod == null)
		{
			_loadMethod = AccessTools.Method(typeof(Container), "Load");
		}
		if (_loadMethod == null)
		{
			return;
		}
		try
		{
			_loadMethod.Invoke(container, null);
		}
		catch
		{
		}
	}

	internal static void Save(Container container)
	{
		if (_saveMethod == null)
		{
			_saveMethod = AccessTools.Method(typeof(Container), "Save");
		}
		if (_saveMethod != null)
		{
			_saveMethod.Invoke(container, null);
		}
	}

	internal static void Invalidate()
	{
		_lastScanTime = -999f;
	}
}

[HarmonyPatch(typeof(Container), "Awake")]
internal static class Patch_Container_Awake_Register
{
	private static void Postfix(Container __instance)
	{
		if (__instance != null)
		{
			ContainerScanner.All.Add(__instance);
		}
	}
}
