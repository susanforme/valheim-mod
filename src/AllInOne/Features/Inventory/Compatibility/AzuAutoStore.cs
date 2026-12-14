using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class AzuAutoStore
{
	[HarmonyPatch]
	public static class AzuAutoStore_AzuEPI_IsLoaded_Impersonate
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (!Chainloader.PluginInfos.TryGetValue("Azumatt.AzuAutoStore", out var value))
			{
				return false;
			}
			if ((object)target == null)
			{
				target = AccessTools.Method(Assembly.GetAssembly(value.Instance.GetType()).GetType("AzuExtendedPlayerInventory.API"), "IsLoaded");
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("AzuAutoStore.AzuExtendedPlayerInventory.API:IsLoaded method is patched to return true as if AzuEPI is used");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		public static void Postfix(ref bool __result)
		{
			__result = true;
		}
	}

	[HarmonyPatch]
	public static class AzuAutoStore_AzuEPI_GetQuickSlotsItems_ReturnExtraSlots
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (!Chainloader.PluginInfos.TryGetValue("Azumatt.AzuAutoStore", out var value))
			{
				return false;
			}
			if ((object)target == null)
			{
				target = AccessTools.Method(Assembly.GetAssembly(value.Instance.GetType()).GetType("AzuExtendedPlayerInventory.API"), "GetQuickSlotsItems");
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("AzuAutoStore.AzuExtendedPlayerInventory.API:GetQuickSlotsItems method is patched to return items in extra slots");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		public static void Postfix(ref List<ItemDrop.ItemData> __result)
		{
			__result.AddRange(API.GetAllExtraSlotsItems());
		}
	}

	public const string GUID = "Azumatt.AzuAutoStore";
}
