using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.SkillFeatures;

public static class Voyaging
{
	private static bool Active => Settings.Ready && SkillServices.Settings.Sailing.Perks &&
		SkillRegistry.IsSkillEnabled(VoyagingSkill);

	[HarmonyPatch(typeof(Ship), "GetSailForce")]
	public static class VoyagerSpeedPatch
	{
		private static void Postfix(Ship __instance, ref Vector3 __result)
		{
			if (!Active || !Player.m_localPlayer || !__instance.IsPlayerInBoat(Player.m_localPlayer))
			{
				return;
			}
			float bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(VoyagingSkill, PerkConfig.VoyagerBonusesPastLevel100);
			if (bonusSkillFactor > 0f && !SailingSkill.HandlesSpeed(__instance))
			{
				float num = 1f + bonusSkillFactor * PerkConfig.VoyagerSailingSpeedFactor.Value;
				__result *= num;
			}
			if (!PerkConfig.EnableFriendsRowSpeedBonus.Value || __instance.m_players.Count <= 1)
			{
				return;
			}
			float num2 = 1f;
			foreach (Player player in __instance.m_players)
			{
				if (!(player == Player.m_localPlayer))
				{
					num2 += player.GetBonusSkillFactor(VoyagingSkill, PerkConfig.VoyagerBonusesPastLevel100) * PerkConfig.MaxFriendsRowSpeedBonus.Value;
				}
			}
			__result *= num2;
		}
	}

	private static Ship sampled;
	private static Vector3 last;
	private static float next;

	internal static void Reset() => sampled = null;

	internal static void Sample(Player player, Ship ship)
	{
		if (!ship || !Active || !ship.IsPlayerInBoat(player) || player.IsDead() || player.IsTeleporting())
		{
			Reset();
			return;
		}
		if (sampled != ship)
		{
			sampled = ship;
			last = ship.transform.position;
			next = Time.unscaledTime + PerkConfig.VoyagerSkillXPCheckFrequency.Value;
			return;
		}
		if (Time.unscaledTime < next) return;
		int seconds = PerkConfig.VoyagerSkillXPCheckFrequency.Value;
		next = Time.unscaledTime + seconds;
		float distance = Vector3.Distance(last, ship.transform.position);
		if (distance <= 2f) return;
		last = ship.transform.position;
		if (distance <= seconds * 50f)
			SkillXpRouter.Raise(player, VoyagingSkill, SkillPairs.LegacyAmount(SkillPairs.Sailing,
				PerkConfig.VoyagerSkillGainRate.Value), "Crew voyage");
	}

	[HarmonyPatch(typeof(WearNTear))]
	public static class ShipDamageReduction
	{
		[HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
		private static void Prefix(WearNTear __instance, ref HitData hit)
		{
			if (!Active || hit == null || (hit.m_hitType == HitData.HitType.Boat && SkillServices.Settings.Sailing.Core)) return;
			if (__instance.m_materialType == WearNTear.MaterialType.Wood && PerkConfig.EnableBoatDamageReduction.Value && !(Player.m_localPlayer == null) &&
				(PerkConfig.LinearRewards.Value || Player.m_localPlayer.GetSkillLevel(VoyagingSkill) >= PerkConfig.BoatDamageReductionLevel.Value))
			{
				Ship component = __instance.GetComponent<Ship>();
				if (!(component == null) && component.m_players.Contains(Player.m_localPlayer))
				{
					float num = Mathf.Clamp01(Player.m_localPlayer.GetBonusSkillFactor(VoyagingSkill, PerkConfig.VoyagerBonusesPastLevel100) * PerkConfig.VoyagerDamageReductionAmount.Value);
					if (Logger.DebugEnabled) Logger.LogDebug($"Reducing Ship damage by {num * 100f}%");
					hit.m_damage.Modify(1f - num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(ImpactEffect))]
	public static class ShipDamageImpactReduction
	{
		[HarmonyTranspiler]
		[HarmonyPatch("OnCollisionEnter")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Voyager impact resistance.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ImpactEffect), "m_damageToSelf"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<bool, ImpactEffect, bool>>(ImpactDamagesSelf));
			}
			return codeMatcher.Instructions();
		}

		public static bool ImpactDamagesSelf(bool damageToSelf, ImpactEffect impact)
		{
			if (!Active || !damageToSelf || !PerkConfig.VoyagerImpactResistance.Value || Player.m_localPlayer == null)
			{
				return damageToSelf;
			}
			if (Player.m_localPlayer.GetSkillLevel(VoyagingSkill) < (float)PerkConfig.VoyagerImpactResistanceLevel.Value)
			{
				return damageToSelf;
			}
			Ship component = impact.GetComponent<Ship>();
			if (component == null || !component.IsPlayerInBoat(Player.m_localPlayer))
			{
				return damageToSelf;
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Ship))]
	public static class PaddlingIsFasterPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("CustomFixedUpdate")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch paddle speed improvement.", new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Ship), "m_body")), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Ship), "m_body")), new CodeMatch(OpCodes.Callvirt), new CodeMatch(OpCodes.Ldarg_1)))
			{
				codeMatcher.Advance(3).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Vector3, Ship, Vector3>>(PaddleSpeedImprovement));
			}
			return codeMatcher.Instructions();
		}

		public static Vector3 PaddleSpeedImprovement(Vector3 ship_motion, Ship ship)
		{
			if (Active && Player.m_localPlayer != null && Player.m_localPlayer.GetControlledShip() == ship)
			{
				float skillLevel = Player.m_localPlayer.GetSkillLevel(VoyagingSkill);
				if (PerkConfig.LinearRewards.Value || skillLevel >= PerkConfig.VoyagerPaddleSpeedBonusLevel.Value)
				{
					return ship_motion * (1f + PerkConfig.VoyagerPaddleSpeedBonus.Value * (SkillCaps.BonusLevel(skillLevel, PerkConfig.VoyagerBonusesPastLevel100) / 100f));
				}
			}
			return ship_motion;
		}
	}

	[HarmonyPatch(typeof(Ship), "GetWindAngleFactor")]
	public static class VoyagerAnglePatch
	{
		private static void Postfix(Ship __instance, ref float __result)
		{
			if (Active && Player.m_localPlayer && !SailingSkill.HandlesWind(__instance) && Player.m_localPlayer.GetControlledShip() == __instance)
			{
				float cuttingProgress = GetCuttingProgress(Player.m_localPlayer.GetSkillLevel(VoyagingSkill));
				if (!(cuttingProgress <= 0f))
				{
					float headwind = Vector3.Dot(EnvMan.instance.GetWindDir(), -__instance.transform.forward);
					__result = SkilledWindAngleFactor(headwind, cuttingProgress);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateShipHud")]
	public static class VoyagerCuttingHudPatch
	{
		private const float RingDarkArcAngle = 44f;

		private const float RingInnerRadius = 0.912f;

		private const float RingOuterRadius = 0.988f;

		private const float RingLitBrightness = 0.7f;

		private static Sprite ringSprite;

		private static Image starboardShade;

		private static Image portShade;

		private static Hud failedHud;

		private static void Postfix(Hud __instance, Player player)
		{
			float num = 0f;
			if (Active && player != null && player.GetControlledShip() != null && !SailingSkill.HandlesWind(player.GetControlledShip()))
			{
				num = GetCuttingProgress(player.GetSkillLevel(VoyagingSkill));
			}
			if (num <= 0f)
			{
				if (starboardShade != null)
				{
					starboardShade.enabled = false;
				}
				if (portShade != null)
				{
					portShade.enabled = false;
				}
			}
			else if (!(starboardShade == null) || (!(failedHud == __instance) && TryCreateShades(__instance)))
			{
				float cuttingAngle = GetCuttingAngle(num);
				float fillAmount = (44f - cuttingAngle) / 360f;
				starboardShade.fillAmount = fillAmount;
				starboardShade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 0f - cuttingAngle);
				starboardShade.enabled = true;
				portShade.fillAmount = fillAmount;
				portShade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, cuttingAngle);
				portShade.enabled = true;
			}
		}

		private static bool TryCreateShades(Hud hud)
		{
			Transform transform = hud.m_shipWindIndicatorRoot.Find("Circle");
			Image image = ((transform != null) ? transform.GetComponent<Image>() : null);
			if (image == null)
			{
				Logger.LogWarning("Voyager cutting HUD: could not find the 'Circle' image under the ship wind indicator.");
				failedHud = hud;
				return false;
			}
			Color color = image.color;
			Color color2 = new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.7f, color.a);
			starboardShade = CreateShade("ImpactfulSkills_VoyagerCuttingStarboard", transform, color2, clockwise: true);
			portShade = CreateShade("ImpactfulSkills_VoyagerCuttingPort", transform, color2, clockwise: false);
			return true;
		}

		private static Image CreateShade(string name, Transform circle, Color color, bool clockwise)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform))
			{
				layer = circle.gameObject.layer
			};
			RectTransform obj2 = (RectTransform)obj.transform;
			obj2.SetParent(circle.parent, worldPositionStays: false);
			obj2.SetSiblingIndex(circle.GetSiblingIndex() + 1);
			obj2.anchorMin = Vector2.zero;
			obj2.anchorMax = Vector2.one;
			obj2.sizeDelta = Vector2.zero;
			obj2.anchoredPosition = Vector2.zero;
			Image image = obj.AddComponent<Image>();
			image.sprite = GetRingSprite();
			image.color = color;
			image.raycastTarget = false;
			image.type = Image.Type.Filled;
			image.fillMethod = Image.FillMethod.Radial360;
			image.fillOrigin = 2;
			image.fillClockwise = clockwise;
			image.enabled = false;
			return image;
		}

		private static Sprite GetRingSprite()
		{
			if (ringSprite != null)
			{
				return ringSprite;
			}
			float num = 128f;
			Color32[] array = new Color32[65536];
			for (int i = 0; i < 256; i++)
			{
				for (int j = 0; j < 256; j++)
				{
					float num2 = Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), new Vector2(num, num)) / num;
					float num3 = Mathf.Clamp01((num2 - 0.912f) * num + 0.5f) * Mathf.Clamp01((0.988f - num2) * num + 0.5f);
					array[i * 256 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num3 * 255f));
				}
			}
			Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "ImpactfulSkills_VoyagerRing";
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.filterMode = FilterMode.Bilinear;
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			ringSprite = Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			return ringSprite;
		}
	}

	[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
	{
		typeof(Vector3),
		typeof(float)
	})]
	private class VoyagerNotSoBlindWhileSailingPatch
	{
		private static void Prefix(ref float radius)
		{
			if (Active && Player.m_localPlayer != null && Player.m_localPlayer.m_attachedToShip && Player.m_localPlayer.IsAttached())
			{
				radius *= Player.m_localPlayer.GetBonusSkillFactor(VoyagingSkill, PerkConfig.VoyagerBonusesPastLevel100) * PerkConfig.VoyagerIncreaseExplorationRadius.Value + 1f;
			}
		}
	}

	public static Skills.SkillType VoyagingSkill = Skills.SkillType.None;

	private const float VanillaFullWindHeadwind = 0.75f;

	private const float VanillaNoWindHeadwind = 0.8f;

	private static readonly float VanillaCuttingAngle = Mathf.Acos(0.75f) * 57.29578f;

	public static void SetupSailingSkill()
	{
		VoyagingSkill = (Skills.SkillType)SkillPairs.Sailing;
		SkillServices.Settings.HookCustomSkillEnablement(PerkConfig.EnableVoyager, SkillPairs.Sailing);
	}

	internal static float GetCuttingProgress(float skillLevel)
	{
		return Mathf.InverseLerp(PerkConfig.VoyagerReduceCuttingStart.Value, 100f, skillLevel);
	}

	private static float GetCuttingAngle(float cuttingProgress)
	{
		return Mathf.Lerp(VanillaCuttingAngle, PerkConfig.VoyagerCuttingMinAngle.Value, cuttingProgress);
	}

	private static float SkilledWindAngleFactor(float headwind, float cuttingProgress)
	{
		float num = Mathf.Min(1f, Mathf.Lerp(0.7f, 1f, 1f - Mathf.Abs(headwind)) + cuttingProgress);
		float cuttingAngle = GetCuttingAngle(cuttingProgress);
		if (cuttingAngle <= 0f)
		{
			return num;
		}
		float value = Mathf.Cos(Mathf.Min(Mathf.Acos(Mathf.Clamp(headwind, -1f, 1f)) * 57.29578f * VanillaCuttingAngle / cuttingAngle, 180f) * ((float)Math.PI / 180f));
		return num * (1f - Mathf.InverseLerp(0.75f, 0.8f, value));
	}
}
