using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "SpawnOnHit")]
public class Apportation
{
	public static void Postfix(Projectile __instance, GameObject go, Collider collider, Vector3 normal)
	{
		if (__instance.m_spawnItem == null)
		{
			return;
		}
		ItemDrop.ItemData spawnItem = __instance.m_spawnItem;
		GameObject gameObject = go ?? collider?.gameObject;
		if (!(gameObject == null) && ((bool)gameObject.GetComponent<MonsterAI>() || (bool)gameObject.GetComponent<BaseAI>()) && spawnItem != null && spawnItem.HasMagicEffect(MagicEffectType.Apportation))
		{
			Vector3 point = __instance.transform.position + __instance.transform.TransformDirection(__instance.m_spawnOffset);
			if (Player.m_localPlayer != null && Player.m_localPlayer == __instance.m_owner)
			{
				MagicEffectsHelper.MovePlayer(Player.m_localPlayer, point);
			}
		}
	}
}
