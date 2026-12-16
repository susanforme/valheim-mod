using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class ExactDamage
{
	internal static void Hit(Player player, float hp, Vector3 point)
	{
		if (player == null || player.IsDead() || player.IsTeleporting())
		{
			return;
		}
		player.SetHealth(Mathf.Max(1f, player.GetHealth() - hp));
		try
		{
			if (player.m_hitEffects != null)
			{
				player.m_hitEffects.Create(point, Quaternion.identity, player.transform);
			}
			if (DamageText.instance != null)
			{
				DamageText.instance.ShowText(DamageText.TextType.Normal, player.GetHeadPoint() + Vector3.up * 0.4f, hp, player: true);
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung exact damage: " + ex.Message);
		}
		Fx.Play("vfx_clubhit", point, Quaternion.identity, 2f);
		Fx.Shake(point, 15f, 0.12f);
	}
}
