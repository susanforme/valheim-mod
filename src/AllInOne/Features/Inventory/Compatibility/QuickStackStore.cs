using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class QuickStackStore
{
	[HarmonyPatch]
	public static class QuickStackStore_InternalIsEquipOrQuickSlot_IgnoreExtraSlots
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (!Chainloader.PluginInfos.TryGetValue("goldenrevolver.quick_stack_store", out var value))
			{
				return false;
			}
			if ((object)target == null)
			{
				target = AccessTools.Method(Assembly.GetAssembly(value.Instance.GetType()).GetType("QuickStackStore.CompatibilitySupport"), "InternalIsEquipOrQuickSlot");
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("QuickStackStore.CompatibilitySupport:InternalIsEquipOrQuickSlot method is patched to ignore items in equipment slots and restock other slots");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		public static void Postfix(Vector2i itemPos, bool includeRestockableSlots, ref bool __result)
		{
			__result = __result || (includeRestockableSlots ? (Slots.GetSlotInGrid(itemPos) != null) : (Slots.GetSlotInGrid(itemPos)?.IsEquipmentSlot ?? false));
		}
	}

	public const string GUID = "goldenrevolver.quick_stack_store";
}
