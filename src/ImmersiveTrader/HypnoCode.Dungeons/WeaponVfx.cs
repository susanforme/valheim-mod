using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class WeaponVfx
{
	[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
	internal static class Patch
	{
		private static void Postfix(VisEquipment __instance)
		{
			try
			{
				if (!(__instance == null))
				{
					Player localPlayer = Player.m_localPlayer;
					if (!(localPlayer == null) && __instance.transform.IsChildOf(localPlayer.transform))
					{
						Apply(__instance, localPlayer);
					}
				}
			}
			catch (Exception ex)
			{
				if (!(Time.unscaledTime < nextWarning))
				{
					nextWarning = Time.unscaledTime + 5f;
					Host.Log.LogWarning("WeaponVfx postfix: " + ex);
				}
			}
		}
	}

	internal static readonly string[] Names = new string[5] { "rainbow", "crimson", "gold", "ice", "green" };

	internal static readonly string RigName = "weapon look (" + typeof(WeaponVfx).Assembly.GetName().Name + ")";

	private static string current = "";

	private static readonly FieldInfo RightInst = AccessTools.Field(typeof(VisEquipment), "m_rightItemInstance");

	private static readonly FieldInfo LeftInst = AccessTools.Field(typeof(VisEquipment), "m_leftItemInstance");

	private static readonly FieldInfo RightItem = AccessTools.Field(typeof(Humanoid), "m_rightItem");

	private static readonly FieldInfo LeftItem = AccessTools.Field(typeof(Humanoid), "m_leftItem");

	private static float nextWarning;

	private static readonly MethodInfo UpdateVisuals = AccessTools.Method(typeof(VisEquipment), "UpdateEquipmentVisuals");

	internal static string Command(string argument)
	{
		string text = (argument ?? string.Empty).Trim().ToLowerInvariant();
		if (text == "off")
		{
			current = "";
			Refresh();
			return "Weapon VFX: off.";
		}
		if (Array.IndexOf(Names, text) >= 0)
		{
			current = text;
			Refresh();
			return "Weapon VFX: " + text + " on the weapon in your hand (it stays when you swap weapons, until 'testdung vfx off')." + ((Player.m_localPlayer == null) ? " No player yet." : "");
		}
		return "testdung vfx <" + string.Join("|", Names) + "|off>   (older study prototypes: flame | streak)";
	}

	private static void Refresh()
	{
		Player localPlayer = Player.m_localPlayer;
		VisEquipment visEquipment = ((localPlayer != null) ? localPlayer.GetComponent<VisEquipment>() : null);
		if (visEquipment == null || UpdateVisuals == null)
		{
			return;
		}
		try
		{
			UpdateVisuals.Invoke(visEquipment, null);
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("WeaponVfx refresh: " + ex.Message);
		}
	}

	private static void Apply(VisEquipment visuals, Player player)
	{
		GameObject gameObject = ((RightInst != null) ? (RightInst.GetValue(visuals) as GameObject) : null);
		GameObject gameObject2 = ((LeftInst != null) ? (LeftInst.GetValue(visuals) as GameObject) : null);
		GameObject gameObject3 = null;
		if (current.Length > 0)
		{
			ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
			if (currentWeapon != null && currentWeapon.m_shared != null)
			{
				bool num = RightItem != null && RightItem.GetValue(player) == currentWeapon;
				bool flag = LeftItem != null && LeftItem.GetValue(player) == currentWeapon;
				if (num)
				{
					gameObject3 = gameObject;
				}
				else
				{
					gameObject3 = (flag ? gameObject2 : null);
				}
			}
		}
		Strip(gameObject, gameObject3);
		Strip(gameObject2, gameObject3);
		if (gameObject3 == null)
		{
			return;
		}
		Transform transform = gameObject3.transform.Find(RigName);
		BladeRig bladeRig = ((transform != null) ? transform.GetComponent<BladeRig>() : null);
		if (!(bladeRig != null) || !(bladeRig.Look == current))
		{
			if (transform != null)
			{
				Remove(transform);
			}
			BladeRig.Create(gameObject3.transform, current);
		}
	}

	private static void Strip(GameObject instance, GameObject keep)
	{
		if (!(instance == null) && !(instance == keep))
		{
			Transform transform = instance.transform.Find(RigName);
			if (transform != null)
			{
				Remove(transform);
			}
		}
	}

	private static void Remove(Transform rig)
	{
		rig.name = RigName + " (old)";
		rig.gameObject.SetActive(value: false);
		UnityEngine.Object.Destroy(rig.gameObject);
	}
}
