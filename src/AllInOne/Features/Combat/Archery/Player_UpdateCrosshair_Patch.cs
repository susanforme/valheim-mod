using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
[HarmonyPriority(0)]
public static class Player_UpdateCrosshair_Patch
{
	private static void Postfix(Hud __instance, Player player, float bowDrawPercentage)
	{
		if (__instance.m_crosshair.enabled != ArcheryModule.IsCrosshairVisible.Value)
		{
			__instance.m_crosshair.enabled = ArcheryModule.IsCrosshairVisible.Value;
		}
		if (__instance.m_crosshairBow.enabled != ArcheryModule.IsBowCrosshairVisible.Value)
		{
			__instance.m_crosshairBow.enabled = ArcheryModule.IsBowCrosshairVisible.Value;
		}
		PlayerBody.onBowDrawing = bowDrawPercentage > 0.1f;
		if (ArcheryModule.BowDrawMovementSpeedReductionEnabled.Value)
		{
			if (PlayerBody.onBowDrawing)
			{
				player.SetWalk(walk: true);
				ArcheryModule.SpeedReduction = true;
			}
			else if (player.GetWalk() && ArcheryModule.SpeedReduction)
			{
				ArcheryModule.SpeedReduction = false;
				player.SetWalk(walk: false);
			}
		}
		if (!ArcheryModule.ConfigBowZoomEnabled.Value || ArcheryModule.__BaseFov == 0f)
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
		bool key = Input.GetKey(ArcheryModule.BowZoomKey.Value.MainKey);
		if (ArcheryModule.__ZoomState == ArcheryModule.ZoomState.ZoomingIn && !ArcheryModule.ZoomSfx)
		{
			ArcheryModule.PlayCustomSFX("inhale", checkIfPlaying: false);
			ArcheryModule.ZoomSfx = true;
		}
		else if (ArcheryModule.__ZoomState == ArcheryModule.ZoomState.ZoomingOut && ArcheryModule.ZoomSfx)
		{
			ArcheryModule.PlayCustomSFX("exhale", checkIfPlaying: false);
			ArcheryModule.ZoomSfx = false;
		}
		if (ArcheryModule.AutomaticBowZoom.Value)
		{
			if (bowDrawPercentage > 0.01f)
			{
				ArcheryModule.ZoomInTimer += Time.deltaTime;
				ArcheryModule.__ZoomState = ArcheryModule.ZoomState.ZoomingIn;
				float t = ((!(ArcheryModule.BowZoomConstantTime.Value > 0f)) ? Mathf.InverseLerp(0.05f, num, ArcheryModule.ZoomInTimer) : Mathf.InverseLerp(0.05f, ArcheryModule.BowZoomConstantTime.Value, ArcheryModule.ZoomInTimer));
				GameCamera.instance.m_fov = (ArcheryModule.__LastZoomFov = Mathf.Lerp(ArcheryModule.__BaseFov, ArcheryModule.__BaseFov / ArcheryModule.BowZoomFactor.Value, t));
				ArcheryModule.__NewZoomFov = (ArcheryModule.__LastZoomFov = Mathf.Lerp(ArcheryModule.__BaseFov, ArcheryModule.__BaseFov / ArcheryModule.BowZoomFactor.Value, t));
				return;
			}
			ZoomOut();
		}
		if (key)
		{
			if (!PlayerBody.onBowDrawing)
			{
				ArcheryModule.ZoomOutDelayTimer += Time.deltaTime;
				if (ArcheryModule.ZoomOutDelayTimer > ArcheryModule.StayInZoomTime.Value)
				{
					ZoomOut();
				}
			}
			else
			{
				ArcheryModule.ZoomInTimer += Time.deltaTime;
				ArcheryModule.ZoomOutDelayTimer = 0f;
				ArcheryModule.__ZoomState = ArcheryModule.ZoomState.ZoomingIn;
				float t2 = ((!(ArcheryModule.BowZoomConstantTime.Value > 0f)) ? Mathf.InverseLerp(0.05f, num, ArcheryModule.ZoomInTimer) : Mathf.InverseLerp(0.05f, ArcheryModule.BowZoomConstantTime.Value, ArcheryModule.ZoomInTimer));
				GameCamera.instance.m_fov = (ArcheryModule.__LastZoomFov = Mathf.Lerp(ArcheryModule.__BaseFov, ArcheryModule.__BaseFov / ArcheryModule.BowZoomFactor.Value, t2));
				ArcheryModule.__NewZoomFov = (ArcheryModule.__LastZoomFov = Mathf.Lerp(ArcheryModule.__BaseFov, ArcheryModule.__BaseFov / ArcheryModule.BowZoomFactor.Value, t2));
			}
		}
		else
		{
			ArcheryModule.ZoomOutDelayTimer = 1f;
			ZoomOut();
		}
	}

	public static void ZoomOut()
	{
		if (ArcheryModule.__ZoomState != ArcheryModule.ZoomState.Fixed)
		{
			if (ArcheryModule.__ZoomState == ArcheryModule.ZoomState.ZoomingIn)
			{
				ArcheryModule.__ZoomState = ArcheryModule.ZoomState.ZoomingOut;
				ArcheryModule.ZoomOutTimer = 0f;
				ArcheryModule.ZoomInTimer = 0f;
			}
			else
			{
				ArcheryModule.ZoomOutTimer += Time.deltaTime;
				if (ArcheryModule.ZoomOutTimer > 1f)
				{
					GameCamera.instance.m_fov = ArcheryModule.__BaseFov;
					ArcheryModule.__ZoomState = ArcheryModule.ZoomState.Fixed;
					ArcheryModule.ZoomOutDelayTimer = 0f;
					return;
				}
			}
			float t = Mathf.InverseLerp(0f, 0.3f, ArcheryModule.ZoomOutTimer);
			GameCamera.instance.m_fov = Mathf.Lerp(ArcheryModule.__LastZoomFov, ArcheryModule.__BaseFov, t);
			ArcheryModule.__NewZoomFov = Mathf.Lerp(ArcheryModule.__LastZoomFov, ArcheryModule.__BaseFov, t);
		}
		else if (GameCamera.instance.m_fov != ArcheryModule.__BaseFov)
		{
			GameCamera.instance.m_fov = ArcheryModule.__BaseFov;
		}
	}
}
