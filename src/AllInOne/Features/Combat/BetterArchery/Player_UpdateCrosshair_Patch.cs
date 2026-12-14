using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

[HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
[HarmonyPriority(0)]
public static class Player_UpdateCrosshair_Patch
{
	private static void Postfix(Hud __instance, Player player, float bowDrawPercentage)
	{
		if (__instance.m_crosshair.enabled != BetterArchery.IsCrosshairVisible.Value)
		{
			__instance.m_crosshair.enabled = BetterArchery.IsCrosshairVisible.Value;
		}
		if (__instance.m_crosshairBow.enabled != BetterArchery.IsBowCrosshairVisible.Value)
		{
			__instance.m_crosshairBow.enabled = BetterArchery.IsBowCrosshairVisible.Value;
		}
		PlayerBody.onBowDrawing = bowDrawPercentage > 0.1f;
		if (BetterArchery.BowDrawMovementSpeedReductionEnabled.Value)
		{
			if (PlayerBody.onBowDrawing)
			{
				player.SetWalk(walk: true);
				BetterArchery.SpeedReduction = true;
			}
			else if (player.GetWalk() && BetterArchery.SpeedReduction)
			{
				BetterArchery.SpeedReduction = false;
				player.SetWalk(walk: false);
			}
		}
		if (!BetterArchery.ConfigBowZoomEnabled.Value || BetterArchery.__BaseFov == 0f)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			ZoomOut();
			return;
		}
		float skillFactor = player.GetSkillFactor(currentWeapon.m_shared.m_skillType);
		float num = 2f * (1f - skillFactor);
		if (num <= 0.1f)
		{
			num = 0.1f;
		}
		bool key = Input.GetKey(BetterArchery.BowZoomKey.Value.MainKey);
		if (BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingIn && !BetterArchery.ZoomSfx)
		{
			BetterArchery.PlayCustomSFX("inhale", checkIfPlaying: false);
			BetterArchery.ZoomSfx = true;
		}
		else if (BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingOut && BetterArchery.ZoomSfx)
		{
			BetterArchery.PlayCustomSFX("exhale", checkIfPlaying: false);
			BetterArchery.ZoomSfx = false;
		}
		if (BetterArchery.AutomaticBowZoom.Value)
		{
			if (bowDrawPercentage > 0.01f)
			{
				BetterArchery.ZoomInTimer += Time.deltaTime;
				BetterArchery.__ZoomState = BetterArchery.ZoomState.ZoomingIn;
				float t = ((!(BetterArchery.BowZoomConstantTime.Value > 0f)) ? Mathf.InverseLerp(0.05f, num, BetterArchery.ZoomInTimer) : Mathf.InverseLerp(0.05f, BetterArchery.BowZoomConstantTime.Value, BetterArchery.ZoomInTimer));
				GameCamera.instance.m_fov = (BetterArchery.__LastZoomFov = Mathf.Lerp(BetterArchery.__BaseFov, BetterArchery.__BaseFov / BetterArchery.BowZoomFactor.Value, t));
				BetterArchery.__NewZoomFov = (BetterArchery.__LastZoomFov = Mathf.Lerp(BetterArchery.__BaseFov, BetterArchery.__BaseFov / BetterArchery.BowZoomFactor.Value, t));
				return;
			}
			ZoomOut();
		}
		if (key)
		{
			if (!PlayerBody.onBowDrawing)
			{
				BetterArchery.ZoomOutDelayTimer += Time.deltaTime;
				if (BetterArchery.ZoomOutDelayTimer > BetterArchery.StayInZoomTime.Value)
				{
					ZoomOut();
				}
			}
			else
			{
				BetterArchery.ZoomInTimer += Time.deltaTime;
				BetterArchery.ZoomOutDelayTimer = 0f;
				BetterArchery.__ZoomState = BetterArchery.ZoomState.ZoomingIn;
				float t2 = ((!(BetterArchery.BowZoomConstantTime.Value > 0f)) ? Mathf.InverseLerp(0.05f, num, BetterArchery.ZoomInTimer) : Mathf.InverseLerp(0.05f, BetterArchery.BowZoomConstantTime.Value, BetterArchery.ZoomInTimer));
				GameCamera.instance.m_fov = (BetterArchery.__LastZoomFov = Mathf.Lerp(BetterArchery.__BaseFov, BetterArchery.__BaseFov / BetterArchery.BowZoomFactor.Value, t2));
				BetterArchery.__NewZoomFov = (BetterArchery.__LastZoomFov = Mathf.Lerp(BetterArchery.__BaseFov, BetterArchery.__BaseFov / BetterArchery.BowZoomFactor.Value, t2));
			}
		}
		else
		{
			BetterArchery.ZoomOutDelayTimer = 1f;
			ZoomOut();
		}
	}

	public static void ZoomOut()
	{
		if (BetterArchery.__ZoomState != BetterArchery.ZoomState.Fixed)
		{
			if (BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingIn)
			{
				BetterArchery.__ZoomState = BetterArchery.ZoomState.ZoomingOut;
				BetterArchery.ZoomOutTimer = 0f;
				BetterArchery.ZoomInTimer = 0f;
			}
			else
			{
				BetterArchery.ZoomOutTimer += Time.deltaTime;
				if (BetterArchery.ZoomOutTimer > 1f)
				{
					GameCamera.instance.m_fov = BetterArchery.__BaseFov;
					BetterArchery.__ZoomState = BetterArchery.ZoomState.Fixed;
					BetterArchery.ZoomOutDelayTimer = 0f;
					return;
				}
			}
			float t = Mathf.InverseLerp(0f, 0.3f, BetterArchery.ZoomOutTimer);
			GameCamera.instance.m_fov = Mathf.Lerp(BetterArchery.__LastZoomFov, BetterArchery.__BaseFov, t);
			BetterArchery.__NewZoomFov = Mathf.Lerp(BetterArchery.__LastZoomFov, BetterArchery.__BaseFov, t);
		}
		else if (GameCamera.instance.m_fov != BetterArchery.__BaseFov)
		{
			GameCamera.instance.m_fov = BetterArchery.__BaseFov;
		}
	}
}
