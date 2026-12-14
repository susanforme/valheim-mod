// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AimFix
{
	private const float MaxDistance = 1000f;

	private static readonly RaycastHit[] Hits = new RaycastHit[32];

	private static int _mask = -1;

	private static int Mask
	{
		get
		{
			if (_mask == -1)
			{
				_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle", "character", "character_net", "hitbox");
			}
			return _mask;
		}
	}

	internal static bool TryGetAimPoint(out Vector3 point)
	{
		point = Vector3.zero;
		GameCamera instance = GameCamera.instance;
		if (instance == null)
		{
			return false;
		}
		Transform transform = instance.transform;
		Ray ray = new Ray(transform.position, transform.forward);
		RaycastHit[] array = Hits;
		int count = Physics.RaycastNonAlloc(ray, array, MaxDistance, Mask, QueryTriggerInteraction.Ignore);
		if (count == array.Length)
		{
			array = Physics.RaycastAll(ray, MaxDistance, Mask, QueryTriggerInteraction.Ignore);
			count = array.Length;
		}
		Player localPlayer = Player.m_localPlayer;
		Transform transform2 = ((localPlayer != null) ? localPlayer.transform : null);
		float num = float.MaxValue;
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			if ((!(transform2 != null) || !(array[i].transform != null) || !array[i].transform.IsChildOf(transform2)) && array[i].distance < num)
			{
				num = array[i].distance;
				point = array[i].point;
				flag = true;
			}
		}
		if (!flag)
		{
			point = ray.origin + ray.direction * 1000f;
		}
		return true;
	}
}

[HarmonyPatch(typeof(Humanoid), "GetAimDir")]
internal static class Patch_Humanoid_GetAimDir
{
	private static void Postfix(Humanoid __instance, Vector3 fromPoint, ref Vector3 __result)
	{
		if (Settings.Ready && AllInOnePlugin.ConvergeAim != null && AllInOnePlugin.ConvergeAim.Value && (object)__instance == Player.m_localPlayer && AimFix.TryGetAimPoint(out var point))
		{
			Vector3 vector = point - fromPoint;
			if (!(vector.sqrMagnitude < 0.01f))
			{
				__result = vector.normalized;
			}
		}
	}
}
