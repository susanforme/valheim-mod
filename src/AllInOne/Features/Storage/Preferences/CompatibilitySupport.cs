// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using AllInOne;

namespace AllInOne.Storage;

public static class CompatibilitySupport
{
	// ExtraSlots normally looks up the standalone plugin GUID and patches this method.
	// The combined plugin calls the same slot API directly instead.
	private static MethodInfo azuRows, azuQuickSlots;

	internal static void InitializeSlots()
	{
		if (Chainloader.PluginInfos.TryGetValue(azuEPI, out var azu))
		{
			var asm = azu.Instance.GetType().Assembly;
			var api = asm.GetType("AzuEPI.API") ?? asm.GetType("AzuExtendedPlayerInventory.API");
			azuRows = api?.GetMethod("GetAddedRows", new[] { typeof(int) });
			azuQuickSlots = api?.GetMethod("GetQuickSlotsItems", Type.EmptyTypes);
			isUsingAzuEPIWithAPI = azuRows != null;
			isUsingAzuEPIWithQuickslotCompatibleAPI = azuQuickSlots != null && HasAzuEPIWithQuickslotCompatibleAPI();
		}
	}

	public enum RandyStatus
	{
		Disabled,
		EnabledWithoutQuickSlots,
		EnabledWithQuickSlots
	}

	private static MethodInfo IsComfyArmorSlot;

	private static MethodInfo IsRestrictedContainer;

	private static FieldInfo IsQuiverEnabled;

	private static FieldInfo QuiverRowIndex;

	private static FieldInfo AedenAddEquipmentRow;

	private static FieldInfo OdinExAddEquipmentRow;

	private static FieldInfo OdinQOLAddEquipmentRow;

	private static FieldInfo AzuEPIAddEquipmentRow;

	public const string aeden = "aedenthorn.ExtendedPlayerInventory";

	public const string comfy = "com.bruce.valheim.comfyquickslots";

	public const string odinPlus = "com.odinplusqol.mod";

	public const string odinExInv = "odinplusqol.OdinsExtendedInventory";

	public const string randy = "randyknapp.mods.equipmentandquickslots";

	public const string azuEPI = "Azumatt.AzuExtendedPlayerInventory";

	public const string auga = "randyknapp.mods.auga";

	public static bool isUsingAzuEPIWithAPI = false;

	public static bool isUsingAzuEPIWithQuickslotCompatibleAPI = false;

	public const string betterArchery = "ishid4.mods.betterarchery";

	public const string smartContainers = "flueno.SmartContainers";

	public const string backpacks = "org.bepinex.plugins.backpacks";

	public const string jewelCrafting = "org.bepinex.plugins.jewelcrafting";

	public const string recyclePlus = "TastyChickenLegs.RecyclePlus";

	public const string dynamicStoragePiles = "com.maxsch.valheim.DynamicStoragePiles";

	public const string currencyPockets = "Azumatt.CurrencyPocket";

	public static System.Version azuEPIOnOffUpdate = new System.Version(1, 2, 0);

	public static System.Version azuEPIQuickSlotAPIUpdate = new System.Version(1, 3, 2);

	public static bool HasAedenLikeEquipOrQuickSlotPlugin()
	{
		return HasPlugin("aedenthorn.ExtendedPlayerInventory") || HasPlugin("odinplusqol.OdinsExtendedInventory") || HasPlugin("com.odinplusqol.mod") || (HasPlugin("Azumatt.AzuExtendedPlayerInventory") && !isUsingAzuEPIWithAPI);
	}

	public static bool AllowAreaStackingRestocking()
	{
		return StorageTransfers.IsTrueSingleplayer() || AllInOne.MultiUser.ChestModule.Enabled || StorageSettings.QuickStackRestockConfig.AllowAreaStackingInMultiplayerWithoutMUC.Value;
	}

	public static bool DisallowAllTrashCanFeatures()
	{
		return HasPlugin("TastyChickenLegs.RecyclePlus");
	}

	public static bool ShouldBlockChangesToTakeAllButton()
	{
		return StorageSettings.StoreTakeAllConfig.NeverMoveTakeAllButton.Value || ShouldBlockChangesToTakeAllButtonDueToPlugin();
	}

	public static bool ShouldBlockChangesToTakeAllButtonDueToPlugin()
	{
		return HasPlugin("flueno.SmartContainers") || HasPlugin("org.bepinex.plugins.backpacks") || HasPlugin("org.bepinex.plugins.jewelcrafting") || HasRandyPlugin() == RandyStatus.EnabledWithQuickSlots;
	}

	public static bool HasAzuEPIWithQuickslotCompatibleAPI()
	{
		if (Chainloader.PluginInfos.ContainsKey("Azumatt.AzuExtendedPlayerInventory"))
		{
			PluginInfo pluginInfo = Chainloader.PluginInfos["Azumatt.AzuExtendedPlayerInventory"];
			return pluginInfo.Metadata.Version >= azuEPIQuickSlotAPIUpdate;
		}
		return false;
	}

	public static bool HasPlugin(string guid)
	{
		return Chainloader.PluginInfos.ContainsKey(guid);
	}

	public static RandyStatus HasRandyPlugin()
	{
		if (!HasPlugin("randyknapp.mods.equipmentandquickslots"))
		{
			return RandyStatus.Disabled;
		}
		return RandyStatus.EnabledWithQuickSlots;
	}

	public static bool HasPluginThatRequiresMiniButtonVMove()
	{
		return HasAedenLikeEquipOrQuickSlotPlugin() || (HasPlugin("Azumatt.AzuExtendedPlayerInventory") && isUsingAzuEPIWithAPI);
	}

	public static bool IsEquipSlot(int inventoryHeight, int inventoryWidth, Vector2i itemPos)
	{
		return InternalIsEquipOrQuickSlot(inventoryHeight, inventoryWidth, itemPos, includeRestockableSlots: false);
	}

	public static bool IsEquipOrQuickSlot(int inventoryHeight, int inventoryWidth, Vector2i itemPos)
	{
		return InternalIsEquipOrQuickSlot(inventoryHeight, inventoryWidth, itemPos, includeRestockableSlots: true);
	}

	private static bool InternalIsEquipOrQuickSlot(int inventoryHeight, int inventoryWidth, Vector2i itemPos, bool includeRestockableSlots)
	{
		if (global::ExtraSlots.API.IsReady() && global::ExtraSlots.Slots.IsGridPositionASlot(itemPos))
		{
			// The final hidden row may have unused cells. Never sort items into them.
			var slot = global::ExtraSlots.Slots.GetSlotInGrid(itemPos);
			return includeRestockableSlots || slot == null || slot.IsEquipmentSlot;
		}
		if (HasPlugin("aedenthorn.ExtendedPlayerInventory") && IsAedenLikeEquipOrQuickSlot(ref AedenAddEquipmentRow, "ExtendedPlayerInventory", "BepInExPlugin", "addEquipmentRow", inventoryHeight, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("odinplusqol.OdinsExtendedInventory") && IsAedenLikeEquipOrQuickSlot(ref OdinExAddEquipmentRow, "OdinsExtendedInventory", "OdinsExtendedInventoryPlugin", "addEquipmentRow", inventoryHeight, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("com.odinplusqol.mod") && IsAedenLikeEquipOrQuickSlot(ref OdinQOLAddEquipmentRow, "OdinQOL", "QuickAccessBar", "AddEquipmentRow", inventoryHeight, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("Azumatt.AzuExtendedPlayerInventory") && !isUsingAzuEPIWithAPI && IsAedenLikeEquipOrQuickSlot(ref AzuEPIAddEquipmentRow, "AzuExtendedPlayerInventory", "AzuExtendedPlayerInventoryPlugin", "AddEquipmentRow", inventoryHeight, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("Azumatt.AzuExtendedPlayerInventory") && isUsingAzuEPIWithAPI && IsNewAzuEPIEquipOrQuickSlot(inventoryHeight, inventoryWidth, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("com.bruce.valheim.comfyquickslots") && IsComfyEquipOrQuickSlot(inventoryHeight, itemPos, includeRestockableSlots))
		{
			return true;
		}
		if (HasPlugin("ishid4.mods.betterarchery") && IsBetterArcheryQuiverSlot(itemPos, includeRestockableSlots))
		{
			return true;
		}
		return false;
	}

	private static bool HasAedenLikeEquipmentRow(ref FieldInfo fieldInfo, string assemblyName, string className, string fieldName)
	{
		if (fieldInfo == null)
		{
			Assembly assembly = Assembly.Load(assemblyName);
			if (assembly != null)
			{
				Type type = assembly.GetTypes().First((Type a) => a.IsClass && a.Name == className);
				FieldInfo[] fields = type.GetFields(BindingFlags.Static | BindingFlags.Public);
				fieldInfo = fields.First((FieldInfo t) => t.Name?.ToLower() == fieldName.ToLower());
			}
		}
		if (fieldInfo == AzuEPIAddEquipmentRow && Chainloader.PluginInfos["Azumatt.AzuExtendedPlayerInventory"].Metadata.Version >= azuEPIOnOffUpdate)
		{
			return fieldInfo?.GetValue(null) is ConfigEntryBase configEntryBase && (int)configEntryBase.BoxedValue != 0;
		}
		return fieldInfo?.GetValue(null) is ConfigEntry<bool> configEntry && configEntry.Value;
	}

	private static bool IsNewAzuEPIEquipOrQuickSlot(int inventoryHeight, int inventoryWidth, Vector2i itemPos, bool includeRestockableSlots)
	{
		if (!HasAedenLikeEquipmentRow(ref AzuEPIAddEquipmentRow, "AzuExtendedPlayerInventory", "AzuExtendedPlayerInventoryPlugin", "AddEquipmentRow"))
		{
			return false;
		}
		if (!includeRestockableSlots && isUsingAzuEPIWithQuickslotCompatibleAPI)
		{
			foreach (ItemDrop.ItemData quickSlotsItem in (azuQuickSlots?.Invoke(null, null) as IEnumerable<ItemDrop.ItemData>) ?? Array.Empty<ItemDrop.ItemData>())
			{
				if (quickSlotsItem.m_gridPos == itemPos)
				{
					return false;
				}
			}
		}
		int addedRows = (int)(azuRows?.Invoke(null, new object[]{ inventoryWidth }) ?? 0);
		for (int i = 1; i <= addedRows; i++)
		{
			if (itemPos.y == inventoryHeight - i)
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsAedenLikeEquipOrQuickSlot(ref FieldInfo fieldInfo, string assemblyName, string className, string fieldName, int inventoryHeight, Vector2i itemPos, bool checkForRestockableSlots)
	{
		if (!HasAedenLikeEquipmentRow(ref fieldInfo, assemblyName, className, fieldName))
		{
			return false;
		}
		return itemPos.y == inventoryHeight - 1 && (checkForRestockableSlots || itemPos.x < 5 || itemPos.x > 7);
	}

	private static bool IsComfyEquipOrQuickSlot(int inventoryHeight, Vector2i itemPos, bool includeRestockableSlots)
	{
		if (IsComfyArmorSlot == null)
		{
			Assembly assembly = Assembly.Load("ComfyQuickSlots");
			if (assembly != null)
			{
				Type type = assembly.GetTypes().First((Type a) => a.IsClass && a.Name == "QuickSlotsManager");
				MethodInfo[] methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public);
				IsComfyArmorSlot = methods.First((MethodInfo t) => t.Name?.ToLower() == "IsArmorSlot".ToLower() && t.GetParameters().Length == 1);
			}
		}
		return IsComfyArmorSlot?.Invoke(null, new object[] { itemPos }) is true ||
			(includeRestockableSlots && IsComfyArmorSlot?.Invoke(null, new object[] { new Vector2i(itemPos.x - 3, itemPos.y) }) is true);
	}

	public static bool TryGetRestrictedContainer(string containerName, out string allowedItem)
	{
		allowedItem = null;
		if (!Chainloader.PluginInfos.TryGetValue(dynamicStoragePiles, out var plugin)) return false;
		IsRestrictedContainer ??= plugin.Instance.GetType().Assembly.GetTypes()
			.FirstOrDefault(type => type.Name == "RestrictContainers")?
			.GetMethods(BindingFlags.Static | BindingFlags.Public)
			.FirstOrDefault(method => method.Name == "IsRestrictedContainer" && method.GetParameters().Length == 2);
		object[] args = { containerName, null };
		if (IsRestrictedContainer?.Invoke(null, args) is not true) return false;
		allowedItem = args[1] as string;
		return allowedItem != null;
	}

	private static bool IsBetterArcheryQuiverSlot(Vector2i itemPos, bool includeRestockableSlots)
	{
		if (IsQuiverEnabled == null || QuiverRowIndex == null)
		{
			Type type = Chainloader.PluginInfos[betterArchery].Instance.GetType();
			IsQuiverEnabled = AccessTools.Field(type, "ConfigQuiverEnabled");
			QuiverRowIndex = AccessTools.Field(type, "QuiverRowIndex");
		}
		if (IsQuiverEnabled?.GetValue(null) is not ConfigEntry<bool> { Value: true } ||
			QuiverRowIndex?.GetValue(null) is not int row || row == 0) return false;
		return itemPos.y == row - 1 || (itemPos.y == row && (includeRestockableSlots || itemPos.x < 0 || itemPos.x > 2));
	}
}
