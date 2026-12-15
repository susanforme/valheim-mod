using HarmonyLib;
using Jotunn.Managers;
using TMPro;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class TamingProgressHud
{
	[HarmonyPatch(typeof(Hud), "Update")]
	public static class ShowTamingProgress
	{
		private static void Postfix(Hud __instance)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!AnimalWhisper.PerksActive || !PerkConfig.EnableTamingProgressDisplay.Value || localPlayer == null)
			{
				Hide();
				return;
			}
			if (Time.time >= nextPick)
			{
				nextPick = Time.time + PickInterval;
				shown = PickCreature(localPlayer);
				if (shown != null && progressText == null && (failedHud == __instance || !TryCreateText(__instance)))
				{
					return;
				}
				if (progressText != null)
				{
					string text = shown != null ? ProgressLine(shown) : "";
					if (progressText.text != text) progressText.text = text;
				}
			}
			if (shown == null || progressText == null)
			{
				Hide();
				return;
			}
			Vector2 anchoredPosition = __instance.m_staminaBar2Root.anchoredPosition;
			anchoredPosition.y += OffsetAboveStamina;
			if (progressText.rectTransform.anchoredPosition != anchoredPosition) progressText.rectTransform.anchoredPosition = anchoredPosition;
			if (!progressText.enabled) progressText.enabled = true;
		}
	}

	private const float PickInterval = 0.25f;

	private const float OffsetAboveStamina = 62f;

	private static TextMeshProUGUI progressText;

	private static Hud failedHud;

	private static float nextPick;

	private static Tameable shown;

	private static void Hide()
	{
		if (progressText != null && progressText.enabled)
		{
			progressText.enabled = false;
		}
	}

	private static Tameable PickCreature(Player player)
	{
		float value = PerkConfig.TamingProgressDisplayRange.Value;
		if (!(value >= 0)) return null;
		float nearestSquared = value * value;
		Vector3 position = player.transform.position;
		Character hoverCreature = player.GetHoverCreature();
		if (hoverCreature != null)
		{
			Tameable component = hoverCreature.GetComponent<Tameable>();
			if ((position - hoverCreature.transform.position).sqrMagnitude <= nearestSquared && AnimalTaming.IsBeingTamed(component))
			{
				return component;
			}
		}
		Tameable result = null;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (allCharacter == null || allCharacter.IsPlayer() || allCharacter.IsTamed())
			{
				continue;
			}
			float squared = (position - allCharacter.transform.position).sqrMagnitude;
			if (squared <= nearestSquared)
			{
				Tameable component2 = allCharacter.GetComponent<Tameable>();
				if (AnimalTaming.IsBeingTamed(component2))
				{
					result = component2;
					nearestSquared = squared;
				}
			}
		}
		return result;
	}

	private static string ProgressLine(Tameable tameable)
	{
		string text = Loc.GameText("$taming_progress").Replace("{0}", Localization.instance.Localize(tameable.m_character.m_name)).Replace("{1}", tameable.GetTameness().ToString())
			.Replace("{2}", Localization.instance.Localize(tameable.GetStatusString()));
		if (AnimalTaming.HandFeedingEnabled)
		{
			float num = AnimalTaming.HandFeedCooldownLeft(tameable);
			text = text + ", " + ((num > 0f) ? Loc.GameText("$taming_feed_wait").Replace("{0}", Mathf.CeilToInt(num).ToString()) : Loc.GameText("$taming_feed_ready"));
		}
		return text;
	}

	private static bool TryCreateText(Hud hud)
	{
		if (hud.m_rootObject == null || hud.m_staminaBar2Root == null || hud.m_hoverName == null)
		{
			Logger.LogWarning("Taming progress HUD: could not find the HUD root, stamina bar or hover text.");
			failedHud = hud;
			return false;
		}
		if (!hud.m_hoverName.font) return false;
		GameObject obj = new GameObject("ImpactfulSkills_TamingProgress", typeof(RectTransform))
		{
			layer = hud.m_rootObject.layer
		};
		// Assign the game font before TMP.Awake looks for the absent default font.
		obj.SetActive(false);
		RectTransform obj2 = (RectTransform)obj.transform;
		obj2.SetParent(hud.m_rootObject.transform, worldPositionStays: false);
		obj2.anchorMin = new Vector2(0.5f, 0f);
		obj2.anchorMax = new Vector2(0.5f, 0f);
		obj2.pivot = new Vector2(0.5f, 0f);
		obj2.sizeDelta = new Vector2(600f, 30f);
		progressText = obj.AddComponent<TextMeshProUGUI>();
		progressText.font = hud.m_hoverName.font;
		progressText.fontSharedMaterial = hud.m_hoverName.fontSharedMaterial;
		progressText.fontSize = ((hud.m_hoverName.fontSize > 0f) ? (hud.m_hoverName.fontSize * 0.85f) : 16f);
		progressText.color = hud.m_hoverName.color;
		progressText.alignment = TextAlignmentOptions.Bottom;
		progressText.overflowMode = TextOverflowModes.Overflow;
		progressText.raycastTarget = false;
		progressText.enabled = false;
		obj.SetActive(true);
		return true;
	}
}
