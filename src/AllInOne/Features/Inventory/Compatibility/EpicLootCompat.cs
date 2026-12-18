using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class EpicLootCompat
{
	private enum CompatibilityMode
	{
		None,
		LegacyHarmony,
		ApiV1
	}

	[HarmonyPatch]
	public static class EpicLoot_Legacy_Player_GetMagicEquipment_AddItemsFromExtraUtilityAndCustomSlots
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (compatibilityMode != CompatibilityMode.LegacyHarmony)
			{
				return false;
			}
			Type type = assembly?.GetType("EpicLoot.PlayerExtensions");
			if (type == null)
			{
				return false;
			}
			if ((object)target == null)
			{
				target = FindStaticMethod(type, "GetMagicEquipment", new Type[1] { typeof(Player) }) ?? FindStaticMethod(type, "GetEquipment", new Type[1] { typeof(Player) });
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("EpicLoot.PlayerExtensions:" + target.Name + " method is patched to add extra utility and custom slot items");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		[HarmonyPriority(0)]
		public static void Postfix(Player player, List<ItemDrop.ItemData> __result)
		{
			AppendExtraEquippedItems(player, __result);
		}
	}

	[HarmonyPatch]
	public static class EpicLoot_Legacy_EnchantCostsHelper_GetSacrificeProducts_ExcludeItemsFromSacrifice
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (compatibilityMode != CompatibilityMode.LegacyHarmony)
			{
				return false;
			}
			Type type = assembly?.GetType("EpicLoot.Crafting.EnchantCostsHelper");
			if (type == null)
			{
				return false;
			}
			if ((object)target == null)
			{
				target = FindStaticMethod(type, "GetSacrificeProducts", new Type[1] { typeof(ItemDrop.ItemData) });
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("EpicLoot.Crafting.EnchantCostsHelper:GetSacrificeProducts method is patched to optionally exclude quick and misc slots");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		[HarmonyPriority(0)]
		public static bool Prefix(ItemDrop.ItemData item)
		{
			return CanSacrifice(item);
		}
	}

	public const string GUID = "randyknapp.mods.epicloot";

	private const string ShowEquippedAndHotbarItemsInSacrificeTabKey = "ShowEquippedAndHotbarItemsInSacrificeTab";

	private const int MinimumSupportedApiVersion = 1;

	public static PluginInfo epicLootPlugin;

	public static Assembly assembly;

	public static bool isEnabled;

	public static ConfigEntry<bool> ShowEquippedAndHotbarItemsInSacrificeTab;

	private static CompatibilityMode compatibilityMode;

	private static bool equipmentProviderRegistered;

	private static bool sacrificeFilterRegistered;

	private static MethodInfo registerEquipmentProvider;

	private static MethodInfo unregisterEquipmentProvider;

	private static MethodInfo registerSacrificeFilter;

	private static MethodInfo unregisterSacrificeFilter;

	private static MethodInfo invalidatePlayerEffectCache;

	private static MethodInfo getApiVersion;
	private static Func<bool> socketsOpen;
	internal static bool SocketsOpen => socketsOpen?.Invoke() == true;

	public static void CheckForCompatibility()
	{
		compatibilityMode = CompatibilityMode.None;
		if (isEnabled = Chainloader.PluginInfos.TryGetValue("randyknapp.mods.epicloot", out epicLootPlugin))
		{
			if ((object)assembly == null)
			{
				assembly = Assembly.GetAssembly(epicLootPlugin.Instance.GetType());
			}
			if (assembly.GetType("EpicLoot.ShardStones.ShardUI")?.GetProperty("IsOpen",
				BindingFlags.Public | BindingFlags.Static)?.GetMethod is { ReturnType: var result } getter &&
				result == typeof(bool))
				socketsOpen = (Func<bool>)getter.CreateDelegate(typeof(Func<bool>));
			FindShowEquippedAndHotbarItemsInSacrificeTabConfig();
			if (TryEnableApiCompatibility())
			{
				compatibilityMode = CompatibilityMode.ApiV1;
				SlotSettings.LogInfo("Epic Loot API v1 (0.13+) compatibility enabled");
			}
			else
			{
				compatibilityMode = CompatibilityMode.LegacyHarmony;
				SlotSettings.LogInfo("Epic Loot legacy Harmony compatibility enabled");
			}
		}
	}

	public static void UnregisterCompatibility()
	{
		socketsOpen = null;
		if (compatibilityMode == CompatibilityMode.ApiV1)
		{
			UnregisterApiProvider(unregisterEquipmentProvider, equipmentProviderRegistered, "equipment provider");
			UnregisterApiProvider(unregisterSacrificeFilter, sacrificeFilterRegistered, "sacrifice filter");
			equipmentProviderRegistered = false;
			sacrificeFilterRegistered = false;
			compatibilityMode = CompatibilityMode.None;
			ClearApiBindings();
		}
	}

	public static void InvalidatePlayerEffectCache(Player player)
	{
		if (compatibilityMode != CompatibilityMode.ApiV1 || player == null || invalidatePlayerEffectCache == null)
		{
			return;
		}
		try
		{
			invalidatePlayerEffectCache.Invoke(null, new object[1] { player });
		}
		catch (Exception ex)
		{
			SlotSettings.LogWarning("Epic Loot API failed to invalidate the player effect cache: " + ex.GetBaseException().Message);
		}
	}

	private static void FindShowEquippedAndHotbarItemsInSacrificeTabConfig()
	{
		ShowEquippedAndHotbarItemsInSacrificeTab = (from entry in epicLootPlugin.Instance.Config
			where entry.Key.Key == "ShowEquippedAndHotbarItemsInSacrificeTab"
			select entry.Value).OfType<ConfigEntry<bool>>().FirstOrDefault();
	}

	private static bool TryEnableApiCompatibility()
	{
		if (!TryResolveApiContract() || !HasSupportedApiVersion())
		{
			ClearApiBindings();
			return false;
		}
		equipmentProviderRegistered = RegisterApiProvider(registerEquipmentProvider, new Func<Player, List<ItemDrop.ItemData>>(GetExtraEquippedItems), "equipment provider");
		if (!equipmentProviderRegistered)
		{
			ClearApiBindings();
			return false;
		}
		sacrificeFilterRegistered = RegisterApiProvider(registerSacrificeFilter, new Func<ItemDrop.ItemData, bool>(CanSacrifice), "sacrifice filter");
		if (sacrificeFilterRegistered)
		{
			return true;
		}
		UnregisterApiProvider(unregisterEquipmentProvider, equipmentProviderRegistered, "equipment provider");
		equipmentProviderRegistered = false;
		ClearApiBindings();
		return false;
	}

	private static bool TryResolveApiContract()
	{
		Type type = assembly?.GetType("EpicLoot.API");
		if (type == null)
		{
			return false;
		}
		Type typeFromHandle = typeof(Func<Player, List<ItemDrop.ItemData>>);
		Type typeFromHandle2 = typeof(Func<ItemDrop.ItemData, bool>);
		getApiVersion = FindStaticMethod(type, "GetApiVersion", Type.EmptyTypes);
		registerEquipmentProvider = FindStaticMethod(type, "RegisterEquipmentProvider", new Type[2]
		{
			typeof(string),
			typeFromHandle
		});
		unregisterEquipmentProvider = FindStaticMethod(type, "UnregisterEquipmentProvider", new Type[1] { typeof(string) });
		registerSacrificeFilter = FindStaticMethod(type, "RegisterSacrificeFilter", new Type[2]
		{
			typeof(string),
			typeFromHandle2
		});
		unregisterSacrificeFilter = FindStaticMethod(type, "UnregisterSacrificeFilter", new Type[1] { typeof(string) });
		invalidatePlayerEffectCache = FindStaticMethod(type, "InvalidatePlayerEffectCache", new Type[1] { typeof(Player) });
		return getApiVersion != null && registerEquipmentProvider != null && unregisterEquipmentProvider != null && registerSacrificeFilter != null && unregisterSacrificeFilter != null && invalidatePlayerEffectCache != null;
	}

	private static MethodInfo FindStaticMethod(Type type, string methodName, Type[] parameterTypes)
	{
		return type?.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, parameterTypes, null);
	}

	private static bool HasSupportedApiVersion()
	{
		try
		{
			return getApiVersion?.Invoke(null, Array.Empty<object>()) is int num && num >= 1;
		}
		catch
		{
			return false;
		}
	}

	private static void ClearApiBindings()
	{
		getApiVersion = null;
		registerEquipmentProvider = null;
		unregisterEquipmentProvider = null;
		registerSacrificeFilter = null;
		unregisterSacrificeFilter = null;
		invalidatePlayerEffectCache = null;
	}

	private static bool RegisterApiProvider(MethodInfo method, Delegate provider, string providerName)
	{
		if (method == null)
		{
			return false;
		}
		try
		{
			object obj = method.Invoke(null, new object[2] { "shudnal.ExtraSlots", provider });
			bool flag = default(bool);
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (flag ? 1u : 0u)) != 0)
			{
				SlotSettings.LogInfo("Epic Loot API " + providerName + " registered");
				return true;
			}
			SlotSettings.LogWarning("Epic Loot API rejected the Extra Slots " + providerName + " registration");
		}
		catch (Exception ex)
		{
			SlotSettings.LogWarning("Epic Loot API failed to register the Extra Slots " + providerName + ": " + ex.GetBaseException().Message);
		}
		return false;
	}

	private static void UnregisterApiProvider(MethodInfo method, bool registered, string providerName)
	{
		if (!registered || method == null)
		{
			return;
		}
		try
		{
			method.Invoke(null, new object[1] { "shudnal.ExtraSlots" });
		}
		catch (Exception ex)
		{
			SlotSettings.LogWarning("Epic Loot API failed to unregister the Extra Slots " + providerName + ": " + ex.GetBaseException().Message);
		}
	}

	private static List<ItemDrop.ItemData> GetExtraEquippedItems(Player player)
	{
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		AppendExtraEquippedItems(player, list);
		return list;
	}

	private static void AppendExtraEquippedItems(Player player, List<ItemDrop.ItemData> items)
	{
		if (!Slots.IsValidPlayer(player) || items == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData equippedItem in ExtraUtilitySlots.GetEquippedItems(player))
		{
			if (equippedItem != null && !items.Contains(equippedItem))
			{
				items.Add(equippedItem);
			}
		}
		Slots.Slot[] equipmentSlots = Slots.GetEquipmentSlots();
		foreach (Slots.Slot slot in equipmentSlots)
		{
			if (slot.IsCustomSlot)
			{
				ItemDrop.ItemData item = slot.Item;
				if (item != null && player.IsItemEquiped(item) && !items.Contains(item))
				{
					items.Add(item);
				}
			}
		}
	}

	private static bool CanSacrifice(ItemDrop.ItemData item)
	{
		ConfigEntry<bool> showEquippedAndHotbarItemsInSacrificeTab = ShowEquippedAndHotbarItemsInSacrificeTab;
		if (showEquippedAndHotbarItemsInSacrificeTab != null && showEquippedAndHotbarItemsInSacrificeTab.Value)
		{
			return true;
		}
		Slots.Slot itemSlot = Slots.GetItemSlot(item);
		if (itemSlot == null)
		{
			return true;
		}
		return !itemSlot.IsQuickSlot && (!itemSlot.IsMiscSlot || !SlotSettings.epicLootExcludeMiscItemsFromSacrifice.Value);
	}
}
