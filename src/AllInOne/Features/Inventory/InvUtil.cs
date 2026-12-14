// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Reflection;
using HarmonyLib;

namespace AllInOne;

internal static class InvUtil
{
	private static MethodInfo _changed;

	private static bool _eaqsLooked;

	private static PropertyInfo _eaqsVisibleRows;

	internal static void Changed(Inventory inv)
	{
		if (inv == null)
		{
			return;
		}
		if (_changed == null)
		{
			_changed = AccessTools.Method(typeof(Inventory), "Changed");
		}
		if (!(_changed == null))
		{
			ParameterInfo[] parameters = _changed.GetParameters();
			object[] array = new object[parameters.Length];
			for (int i = 0; i < parameters.Length; i++)
			{
				array[i] = (parameters[i].HasDefaultValue ? parameters[i].DefaultValue : (parameters[i].ParameterType.IsValueType ? Activator.CreateInstance(parameters[i].ParameterType) : null));
			}
			_changed.Invoke(inv, array);
		}
	}

	internal static int VanillaRows(Player p, Inventory inv)
	{
		int height = inv.GetHeight();
		if (p != null && p == Player.m_localPlayer && global::ExtraSlots.API.IsReady()) return global::ExtraSlots.Slots.NativeInventoryHeight;
		if (p != null && p.TryGetUniqueKeyValue("invrows", out var value) && int.TryParse(value, out var result) && result > 0 && result <= height)
		{
			return result;
		}
		return height;
	}

	internal static int GridRows(Inventory inv)
	{
		if (inv == null)
		{
			return 0;
		}
		int height = inv.GetHeight();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetInventory() != inv)
		{
			return height;
		}
		if (global::ExtraSlots.API.IsReady()) return Math.Min(height, global::ExtraSlots.API.GetInventoryHeightPlayer());
		if (!_eaqsLooked)
		{
			_eaqsLooked = true;
			Type type = AccessTools.TypeByName("EquipmentAndQuickSlots.Slots");
			if (type != null)
			{
				_eaqsVisibleRows = AccessTools.Property(type, "VisibleRows");
			}
		}
		if (_eaqsVisibleRows != null)
		{
			try
			{
				int num = (int)_eaqsVisibleRows.GetValue(null, null);
				if (num > 0 && num <= height)
				{
					return num;
				}
			}
			catch
			{
				_eaqsVisibleRows = null;
			}
		}
		if (localPlayer.TryGetUniqueKeyValue("invrows", out var value) && int.TryParse(value, out var result) && result > 0 && result < height)
		{
			return result;
		}
		return height;
	}
}
