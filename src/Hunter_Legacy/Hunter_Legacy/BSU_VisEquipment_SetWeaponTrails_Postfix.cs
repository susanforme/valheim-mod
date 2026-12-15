using System;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

[HarmonyPatch(typeof(VisEquipment), "SetWeaponTrails")]
internal static class BSU_VisEquipment_SetWeaponTrails_Postfix
{
	private static readonly AccessTools.FieldRef<VisEquipment, GameObject> LeftItemInstanceRef = AccessTools.FieldRefAccess<VisEquipment, GameObject>("m_leftItemInstance");
	private static void Postfix(VisEquipment __instance, bool enabled)
	{
		try
		{
			if (__instance == null)
			{
				return;
			}
			Humanoid component = __instance.GetComponent<Humanoid>();
			if (component == null)
			{
				return;
			}
			ItemDrop.ItemData equippedBow = BSU_Util.GetEquippedBow(component);
			if (equippedBow == null)
			{
				return;
			}
			string prefabName = BSU_Util.GetPrefabName(equippedBow);
			if (!BSU_Whitelist.Match(prefabName))
			{
				return;
			}
			GameObject gameObject = LeftItemInstanceRef(__instance);
			if (gameObject == null)
			{
				return;
			}
			MeleeWeaponTrail[] componentsInChildren = gameObject.GetComponentsInChildren<MeleeWeaponTrail>(includeInactive: true);
			foreach (MeleeWeaponTrail meleeWeaponTrail in componentsInChildren)
			{
				if (meleeWeaponTrail != null)
				{
					meleeWeaponTrail.Emit = enabled;
				}
			}
			BSU_Log.Info($"Bow trails updated | prefab={prefabName} | enabled={enabled} | count={componentsInChildren.Length}");
		}
		catch (Exception ex)
		{
			BSU_Log.Err("Bow trail update error: " + ex.GetType().Name + ": " + ex.Message);
		}
	}
}
