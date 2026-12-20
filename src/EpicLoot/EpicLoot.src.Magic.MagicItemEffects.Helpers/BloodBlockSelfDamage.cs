using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class BloodBlockSelfDamage
{
	public const float DefaultSelfDamagePercent = 5f;

	public static float SelfDamagePercent = 5f;

	private static GameObject sfx = null;

	private static GameObject vfx = null;

	public static void RefreshGlobalConfig()
	{
		SelfDamagePercent = Mathf.Clamp(EffectConfig.Global("BloodBlockSelfDamagePercent", 5f), 0f, 100f);
	}

	public static void OnBlockStart(Humanoid instance, string effectType)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !(instance != localPlayer) && instance.IsBlocking() && instance.m_blockTimer == 0f && localPlayer.HasActiveMagicEffect(effectType, out var _))
		{
			HitData hitData = new HitData();
			hitData.SetAttacker(localPlayer);
			hitData.m_damage.m_damage = localPlayer.GetMaxHealth() * (SelfDamagePercent / 100f);
			hitData.m_staggerMultiplier = 0f;
			hitData.m_point = localPlayer.GetCenterPoint();
			hitData.m_dir = Vector3.zero;
			hitData.m_hitType = HitData.HitType.Self;
			hitData.m_ignorePVP = true;
			localPlayer.Damage(hitData);
			if (sfx == null)
			{
				sfx = PrefabManager.Instance.GetPrefab("sfx_hit");
			}
			if (vfx == null)
			{
				vfx = PrefabManager.Instance.GetPrefab("vfx_BloodHit");
			}
			if (sfx != null)
			{
				Object.Instantiate(sfx, ((Humanoid)localPlayer).m_visEquipment.m_leftHand.position, Quaternion.identity);
			}
			if (vfx != null)
			{
				Object.Instantiate(vfx, ((Humanoid)localPlayer).m_visEquipment.m_leftHand.position, Quaternion.identity);
			}
		}
	}
}
