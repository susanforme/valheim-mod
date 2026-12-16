using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

// The window follows the inventory scale, which may differ from its host canvas.
[HarmonyPatch]
internal static class QuestRendering
{
	internal static Transform? Active;

	private static bool InWindow(Graphic graphic) =>
		!ReferenceEquals(Active, null) && Active && graphic.transform.IsChildOf(Active);

	[HarmonyPostfix, HarmonyPatch(typeof(Text), nameof(Text.pixelsPerUnit), MethodType.Getter)]
	private static void TextDensity(Text __instance, ref float __result)
	{
		if (!InWindow(__instance) || !__instance.font || !__instance.font.dynamic) return;
		var canvas = __instance.canvas;
		if (!canvas || canvas.renderMode == RenderMode.WorldSpace) return;
		float scale = Mathf.Abs(canvas.transform.lossyScale.y);
		if (scale > 0.001f)
			__result *= Mathf.Clamp(Mathf.Abs(__instance.transform.lossyScale.y) / scale, 0.5f, 4f);
	}

	private static bool Adjust(Canvas canvas) =>
		canvas && canvas.renderMode != RenderMode.WorldSpace && !canvas.pixelPerfect && canvas.scaleFactor > 0f;

	[HarmonyPostfix, HarmonyPatch(typeof(Graphic), nameof(Graphic.PixelAdjustPoint))]
	private static void AlignText(Graphic __instance, Vector2 __0, ref Vector2 __result)
	{
		if (__instance is Text && InWindow(__instance) && Adjust(__instance.canvas))
			__result = RectTransformUtility.PixelAdjustPoint(__0, __instance.transform, __instance.canvas);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Graphic), nameof(Graphic.GetPixelAdjustedRect))]
	private static void AlignImage(Graphic __instance, ref Rect __result)
	{
		if (__instance is Image && InWindow(__instance) && Adjust(__instance.canvas))
			__result = RectTransformUtility.PixelAdjustRect(__instance.rectTransform, __instance.canvas);
	}
}
