using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class Recycle_N_Reclaim
{
	[HarmonyPatch]
	public static class AdventureBackpacks_PlayerExtensions_CustomSlotItem
	{
		public static List<MethodBase> targets;

		public static List<MethodBase> GetTargets()
		{
			List<MethodBase> list = new List<MethodBase>();
			if (assembly == null)
			{
				return list;
			}
			assembly.TryAddMethodToPatch(list, "Recycle_N_Reclaim.GamePatches.Recycling.Reclaimer", "RecycleInventoryForAllRecipes", "ignore items in extra slots");
			assembly.TryAddMethodToPatch(list, "Recycle_N_Reclaim.GamePatches.Recycling.Reclaimer", "GetRecyclingAnalysisForInventory", "ignore items in extra slots");
			assembly.TryAddMethodToPatch(list, "Recycle_N_Reclaim.GamePatches.Recycling.Reclaimer", "RecycleOneItemInInventory", "ignore items in extra slots");
			return list;
		}

		public static bool Prepare()
		{
			return isEnabled && (targets ?? (targets = GetTargets())).Count > 0;
		}

		private static IEnumerable<MethodBase> TargetMethods()
		{
			return targets;
		}

		public static void Prefix(MethodBase __originalMethod, Inventory inventory)
		{
			if (SlotSettings.recycle_N_ReclaimExcludeExtraSlots.Value && inventory == Slots.PlayerInventory)
			{
				itemsToIgnore.Clear();
				Slots.slots.DoIf((Slots.Slot slot) => !slot.IsFree, KeepItem);
			}
			void KeepItem(Slots.Slot slot)
			{
				ItemDrop.ItemData item = slot.Item;
				itemsToIgnore.Add(item, item.m_gridPos);
				item.m_gridPos.y = 0;
				SlotSettings.LogDebug(string.Format("{0}.Prefix: Recycling prevented for {1} from slot {2}. Item temporary moved into hotbar {3}.", new object[4]
				{
					__originalMethod.Name,
					item.m_shared.m_name,
					slot,
					item.m_gridPos
				}));
			}
		}

		public static void Finalizer(MethodBase __originalMethod, Inventory inventory)
		{
			if (itemsToIgnore.Count == 0)
			{
				return;
			}
			foreach (KeyValuePair<ItemDrop.ItemData, Vector2i> item in itemsToIgnore)
			{
				item.Key.m_gridPos = item.Value;
				SlotSettings.LogDebug($"{__originalMethod.Name}.Finalizer: {item.Key.m_shared.m_name} moved back to {item.Key.m_gridPos} after recycling preventing.");
			}
			itemsToIgnore.Clear();
		}
	}

	public const string GUID = "Azumatt.Recycle_N_Reclaim";

	private static readonly Dictionary<ItemDrop.ItemData, Vector2i> itemsToIgnore = new Dictionary<ItemDrop.ItemData, Vector2i>();

	public static PluginInfo plugin;

	public static Assembly assembly;

	public static bool isEnabled;

	public static void CheckForCompatibility()
	{
		if ((isEnabled = Chainloader.PluginInfos.TryGetValue("Azumatt.Recycle_N_Reclaim", out plugin)) && (object)assembly == null)
		{
			assembly = Assembly.GetAssembly(plugin.Instance.GetType());
		}
	}
}
