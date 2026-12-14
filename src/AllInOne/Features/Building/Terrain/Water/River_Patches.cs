using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class River_Patches
{
	[HarmonyPatch(typeof(WaterVolume), "SetupMaterial")]
	private static class SetupMaterial
	{
		private static bool Prepare() => LandscapeTools.IsHeadless();
		private static bool Prefix(WaterVolume __instance) => !RiverWater.Owns(__instance);
	}

	[HarmonyPatch(typeof(WaterVolume), "UpdateMaterials")]
	private static class UpdateMaterials
	{
		private static bool Prepare() => LandscapeTools.IsHeadless();
		private static bool Prefix(WaterVolume __instance) => !RiverWater.Owns(__instance);
	}

	[HarmonyPatch(typeof(WaterVolume), "GetWaterSurface")]
	private static class WaterVolume_GetWaterSurface_Patch
	{
		private static void Postfix(WaterVolume __instance, Vector3 point, ref float __result)
		{
			if (RiverWater.TryGetSurface(__instance, point, out var level))
			{
				__result = level;
			}
		}
	}

	[HarmonyPatch(typeof(Ship), "CustomFixedUpdate")]
	private static class Ship_CustomFixedUpdate_Patch
	{
		private static void Prefix(Ship __instance, out Vector3 __state)
		{
			ZNetView zNetView = ShipView(__instance);
			__state = ((zNetView != null && zNetView.IsValid() && zNetView.IsOwner()) ? EnterWater(ShipBody(__instance), 3f, 1.5f) : Vector3.zero);
		}

		private static void Postfix(Ship __instance, Vector3 __state)
		{
			LeaveWater(ShipBody(__instance), __state);
		}
	}

	[HarmonyPatch(typeof(Floating), "CustomFixedUpdate")]
	private static class Floating_CustomFixedUpdate_Patch
	{
		private static void Prefix(Floating __instance, out Vector3 __state)
		{
			ZNetView zNetView = FloatingView(__instance);
			__state = ((zNetView != null && zNetView.IsValid() && zNetView.IsOwner()) ? EnterWater(FloatingBody(__instance), 1.5f, 0.5f) : Vector3.zero);
		}

		private static void Postfix(Floating __instance, Vector3 __state)
		{
			LeaveWater(FloatingBody(__instance), __state);
		}
	}

	[HarmonyPatch(typeof(Character), "UpdateSwimming")]
	private static class Character_UpdateSwimming_Patch
	{
		private static void Prefix(Character __instance, out Vector3 __state)
		{
			ZNetView zNetView = CharacterView(__instance);
			__state = ((zNetView != null && zNetView.IsValid() && zNetView.IsOwner()) ? EnterWater(CharacterBody(__instance), 3f, 1f) : Vector3.zero);
		}

		private static void Postfix(Character __instance, Vector3 __state)
		{
			LeaveWater(CharacterBody(__instance), __state);
		}
	}

	[HarmonyPatch(typeof(Fish), "Start")]
	private static class Fish_Start_Patch
	{
		private static void Postfix(Fish __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid() && component.GetZDO().GetBool(RiverSection.FishHash))
			{
				__instance.m_minDepth = Mathf.Min(__instance.m_minDepth, 0.5f);
				__instance.m_maxDepth = Mathf.Clamp(__instance.m_maxDepth, __instance.m_minDepth + 0.5f, 2f);
				__instance.m_swimRange = Mathf.Min(__instance.m_swimRange, 10f);
			}
		}
	}

	[HarmonyPatch(typeof(Floating), "GetWaterLevel")]
	private static class Floating_GetWaterLevel_Patch
	{
		private static void Postfix(Vector3 p, ref WaterVolume previousAndOut, ref float __result)
		{
			if (RiverWater.TryGetRiverAt(p, out var volume, out var level) && level > __result)
			{
				__result = level;
				previousAndOut = volume;
			}
		}
	}

	private static readonly AccessTools.FieldRef<Ship, Rigidbody> ShipBody = AccessTools.FieldRefAccess<Ship, Rigidbody>("m_body");

	private static readonly AccessTools.FieldRef<Ship, ZNetView> ShipView = AccessTools.FieldRefAccess<Ship, ZNetView>("m_nview");

	private static readonly AccessTools.FieldRef<Floating, Rigidbody> FloatingBody = AccessTools.FieldRefAccess<Floating, Rigidbody>("m_body");

	private static readonly AccessTools.FieldRef<Floating, ZNetView> FloatingView = AccessTools.FieldRefAccess<Floating, ZNetView>("m_nview");

	private static readonly AccessTools.FieldRef<Character, Rigidbody> CharacterBody = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");

	private static readonly AccessTools.FieldRef<Character, ZNetView> CharacterView = AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

	private static Vector3 EnterWater(Rigidbody body, float below, float above)
	{
		float value = LandscapeTools.Enabled ? LandscapeSettings.riverCurrent.Value : 0f;
		if (body == null || value <= 0f)
		{
			return Vector3.zero;
		}
		Vector3 worldCenterOfMass = body.worldCenterOfMass;
		if (!RiverWater.TryGetFlow(worldCenterOfMass, value, out var direction, out var speed, out var level) || worldCenterOfMass.y < level - below || worldCenterOfMass.y > level + above)
		{
			return Vector3.zero;
		}
		Vector3 vector = direction * speed;
		body.WakeUp();
		body.linearVelocity -= vector;
		return vector;
	}

	private static void LeaveWater(Rigidbody body, Vector3 water)
	{
		if (body != null && water != Vector3.zero)
		{
			body.linearVelocity += water;
		}
	}
}
