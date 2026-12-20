using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch]
internal static class HealthBarSize_Patch
{
	private const float LengthPerHealth = 1.28f;

	private const float FullGrowthHealth = 100f;

	private const float MaxLengthHealth = 1000f;

	private const float MaxScreenFraction = 0.5f;

	private static Hud _hud;

	private static RectTransform _canvas;

	[HarmonyPatch(typeof(Hud), "SetHealthBarSize")]
	[HarmonyPrefix]
	private static void SetHealthBarSize_Prefix(Hud __instance, ref float size)
	{
		size = Compress(__instance, size);
	}

	[HarmonyPatch(typeof(Hud), "UpdateFood")]
	[HarmonyPostfix]
	private static void UpdateFood_Postfix(Hud __instance, Player player)
	{
		float num = player.GetMaxHealth() * 1.28f;
		float num2 = Compress(__instance, num);
		if (!(num2 >= num))
		{
			float num3 = num2 / num;
			__instance.m_foodBarRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Ceil(num2));
			__instance.m_foodBaseBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, player.GetBaseFoodHP() * 1.28f * num3);
		}
	}

	private static float Compress(Hud hud, float length)
	{
		float num = 128f;
		if (length <= num || EpicLoot.HasAuga || !TryGetMaxLength(hud, out var max))
		{
			return length;
		}
		max = Mathf.Max(max, num);
		float num2 = 1280f;
		float num3 = Mathf.Clamp01((length - num) / (num2 - num));
		float num4 = 1f - (1f - num3) * (1f - num3);
		return Mathf.Min(length, num + (max - num) * num4);
	}

	private static bool TryGetMaxLength(Hud hud, out float max)
	{
		max = 0f;
		RectTransform healthBarRoot = hud.m_healthBarRoot;
		if (healthBarRoot == null)
		{
			return false;
		}
		if (_hud != hud || _canvas == null)
		{
			_hud = hud;
			Canvas componentInParent = healthBarRoot.GetComponentInParent<Canvas>();
			_canvas = ((componentInParent != null) ? ((RectTransform)componentInParent.rootCanvas.transform) : null);
		}
		if (_canvas == null)
		{
			return false;
		}
		float num = Mathf.Abs(_canvas.lossyScale.y);
		float num2 = Mathf.Abs(healthBarRoot.lossyScale.x);
		float height = _canvas.rect.height;
		if (num <= 0f || num2 <= 0f || height <= 0f)
		{
			return false;
		}
		max = 0.5f * height * num / num2;
		return true;
	}
}
