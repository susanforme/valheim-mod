using SlotSettings = ExtraSlots.ExtraSlots;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class VisEquipmentExtension
{
	[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
	public static class VisEquipment_UpdateEquipmentVisuals_CustomItemType
	{
		public static VisEquipment visEq;

		public static bool updateLodGroup;

		private static void Prefix(VisEquipment __instance)
		{
			ZDO zDO = __instance.m_nview?.GetZDO();
			updateLodGroup = false;
			for (int i = 0; i < 4; i++)
			{
				int hash = 0;
				if (zDO != null)
				{
					hash = zDO.GetInt(customItemStateZdoHash[i]);
				}
				else
				{
					VisEquipmentCustomItemState customItemState = __instance.GetCustomItemState(i);
					if (!string.IsNullOrEmpty(customItemState.m_item))
					{
						hash = customItemState.m_item.GetStableHashCode();
					}
				}
				if (__instance.SetCustomItemEquipped(hash, i))
				{
					updateLodGroup = true;
				}
			}
			visEq = __instance;
		}

		private static void Postfix(VisEquipment __instance)
		{
			if (updateLodGroup)
			{
				__instance.UpdateLodgroup();
			}
			visEq = null;
			updateLodGroup = false;
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "UpdateLodgroup")]
	public static class VisEquipment_UpdateLodgroup_CustomItemType
	{
		private static void Finalizer(VisEquipment __instance)
		{
			if (__instance == VisEquipment_UpdateEquipmentVisuals_CustomItemType.visEq)
			{
				VisEquipment_UpdateEquipmentVisuals_CustomItemType.updateLodGroup = false;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "SetupVisEquipment")]
	public static class Humanoid_SetupVisEquipment_CustomItemType
	{
		private static void Postfix(Humanoid __instance, VisEquipment visEq)
		{
			for (int i = 0; i < 4; i++)
			{
				ItemDrop.ItemData extraUtility = __instance.GetExtraUtility(i);
				visEq.SetCustomItemState(i, (SlotSettings.showExtraUtilityItems.Value && extraUtility != null && extraUtility.m_dropPrefab != null) ? extraUtility.m_dropPrefab.name : "");
			}
		}
	}

	private static readonly List<int> customItemStateZdoHash = new List<int>
	{
		AllInOne.SaveKeys.ExtraSlots_ExtraUtility_1.GetStableHashCode(),
		AllInOne.SaveKeys.ExtraSlots_ExtraUtility_2.GetStableHashCode(),
		AllInOne.SaveKeys.ExtraSlots_ExtraUtility_3.GetStableHashCode(),
		AllInOne.SaveKeys.ExtraSlots_ExtraUtility_4.GetStableHashCode()
	};

	private static readonly ConditionalWeakTable<VisEquipment, VisEquipmentCustomItem> data = new ConditionalWeakTable<VisEquipment, VisEquipmentCustomItem>();

	public static VisEquipmentCustomItem GetCustomItemData(this VisEquipment visEquipment)
	{
		return data.GetOrCreateValue(visEquipment);
	}

	public static VisEquipmentCustomItemState GetCustomItemState(this VisEquipment humanoid, int index)
	{
		VisEquipmentCustomItemState result = index switch
		{
			0 => humanoid.GetCustomItemData().customItem1,
			1 => humanoid.GetCustomItemData().customItem2,
			2 => humanoid.GetCustomItemData().customItem3,
			3 => humanoid.GetCustomItemData().customItem4,
			_ => null,
		};
		return result;
	}

	public static void SetCustomItemState(this VisEquipment visEquipment, int index, string name)
	{
		VisEquipmentCustomItemState customItemState = visEquipment.GetCustomItemState(index);
		if (customItemState.m_item != name)
		{
			customItemState.m_item = name;
			if (visEquipment.m_nview.IsValid() && visEquipment.m_nview.IsOwner())
			{
				visEquipment.m_nview.GetZDO().Set(customItemStateZdoHash[index], (!string.IsNullOrEmpty(name)) ? name.GetStableHashCode() : 0);
			}
		}
	}

	public static bool SetCustomItemEquipped(this VisEquipment visEquipment, int hash, int index)
	{
		VisEquipmentCustomItemState customItemState = visEquipment.GetCustomItemState(index);
		if (customItemState.m_hash == hash)
		{
			return false;
		}
		if (customItemState.m_instances != null)
		{
			foreach (GameObject instance in customItemState.m_instances)
			{
				if ((bool)visEquipment.m_lodGroup)
				{
					Utils.RemoveFromLodgroup(visEquipment.m_lodGroup, instance);
				}
				Object.Destroy(instance);
			}
			customItemState.m_instances = null;
		}
		customItemState.m_hash = hash;
		if (hash != 0)
		{
			customItemState.m_instances = visEquipment.AttachArmor(hash);
		}
		return true;
	}
}
