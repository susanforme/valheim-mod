using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.LegendarySystem;

public static class SetArmorTint
{
	private class TintState
	{
		public string SetID = "";

		public int OverrideVersion;

		public bool Dirty;

		public bool Tinted;
	}

	[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
	private static class VisEquipment_UpdateEquipmentVisuals_Patch
	{
		private static void Postfix(VisEquipment __instance)
		{
			Refresh(__instance);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetChestEquipped")]
	private static class VisEquipment_SetChestEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, bool __result)
		{
			MarkDirty(__instance, __result);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLegEquipped")]
	private static class VisEquipment_SetLegEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, bool __result)
		{
			MarkDirty(__instance, __result);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetHelmetEquipped")]
	private static class VisEquipment_SetHelmetEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, bool __result)
		{
			MarkDirty(__instance, __result);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetShoulderEquipped")]
	private static class VisEquipment_SetShoulderEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, bool __result)
		{
			MarkDirty(__instance, __result);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetUtilityEquipped")]
	private static class VisEquipment_SetUtilityEquipped_Patch
	{
		private static void Postfix(VisEquipment __instance, bool __result)
		{
			MarkDirty(__instance, __result);
		}
	}

	private const string ZdoKey = "el-tint";

	private static readonly int ZdoHash = "el-tint".GetStableHashCode();

	private static readonly int MainTexID = Shader.PropertyToID("_MainTex");

	private static readonly int ChestTexID = Shader.PropertyToID("_ChestTex");

	private static readonly int LegsTexID = Shader.PropertyToID("_LegsTex");

	private static readonly int[] TextureSlots = new int[3] { MainTexID, ChestTexID, LegsTexID };

	private static readonly Dictionary<Texture, Texture> TintedSources = new Dictionary<Texture, Texture>();

	private static readonly Dictionary<string, Texture2D> TintedCopies = new Dictionary<string, Texture2D>();

	private static readonly ConditionalWeakTable<VisEquipment, TintState> States = new ConditionalWeakTable<VisEquipment, TintState>();

	private static int _overrideVersion;

	public static ArmorTintInfo Override { get; private set; }

	public static void SetOverride(ArmorTintInfo tint)
	{
		Override = tint;
		_overrideVersion++;
	}

	public static void Publish(Player player)
	{
		SetLooks.PublishFullSet(player, ZdoHash, (LegendarySetInfo set) => set.ArmorTint != null);
	}

	private static void Refresh(VisEquipment vis)
	{
		if (vis == null || !vis.m_isPlayer || vis.m_isArmorStand || vis.m_nview == null)
		{
			return;
		}
		ZDO zDO = vis.m_nview.GetZDO();
		if (zDO == null)
		{
			return;
		}
		string text = zDO.GetString(ZdoHash);
		bool flag = Player.m_localPlayer != null && vis.gameObject == Player.m_localPlayer.gameObject;
		int num = (flag ? _overrideVersion : 0);
		TintState orCreateValue = States.GetOrCreateValue(vis);
		if (orCreateValue.SetID == text && orCreateValue.OverrideVersion == num && !orCreateValue.Dirty)
		{
			return;
		}
		orCreateValue.Dirty = false;
		orCreateValue.SetID = text;
		orCreateValue.OverrideVersion = num;
		ArmorTintInfo armorTintInfo = (flag ? Override : null);
		if (armorTintInfo == null && !string.IsNullOrEmpty(text) && UniqueLegendaryHelper.TryGetLegendarySetInfo(text, out var legendarySetInfo))
		{
			armorTintInfo = legendarySetInfo.ArmorTint;
		}
		if (armorTintInfo == null && !orCreateValue.Tinted)
		{
			return;
		}
		orCreateValue.Tinted = armorTintInfo != null;
		string key = ((armorTintInfo == null) ? null : TintKey(armorTintInfo));
		if (vis.m_bodyModel != null)
		{
			Material material = vis.m_bodyModel.material;
			TintSlot(material, ChestTexID, vis.m_emptyBodyTexture, armorTintInfo, key);
			TintSlot(material, LegsTexID, vis.m_emptyLegsTexture, armorTintInfo, key);
		}
		foreach (Renderer item in ArmorRenderers(vis))
		{
			Material[] array = ((armorTintInfo != null) ? item.materials : item.sharedMaterials);
			foreach (Material material2 in array)
			{
				if (!(material2 == null))
				{
					int[] textureSlots = TextureSlots;
					foreach (int texID in textureSlots)
					{
						TintSlot(material2, texID, null, armorTintInfo, key);
					}
				}
			}
		}
	}

	private static string TintKey(ArmorTintInfo tint)
	{
		return $"{tint.Color}|{tint.Strength:0.###}|{tint.Hue:0.###}|{tint.Saturation:0.###}|{tint.Value:0.###}";
	}

	private static void TintSlot(Material material, int texID, Texture empty, ArmorTintInfo tint, string key)
	{
		if (!material.HasProperty(texID))
		{
			return;
		}
		Texture texture = material.GetTexture(texID);
		if (texture == null)
		{
			return;
		}
		Texture texture2 = (TintedSources.TryGetValue(texture, out var value) ? value : texture);
		if (tint == null || texture2 == empty)
		{
			if (texture != texture2)
			{
				material.SetTexture(texID, texture2);
			}
			return;
		}
		string key2 = $"{texture2.GetInstanceID()}|{key}";
		if (!TintedCopies.TryGetValue(key2, out var value2) || value2 == null)
		{
			value2 = MakeTintedCopy(texture2, tint);
			TintedCopies[key2] = value2;
			TintedSources[value2] = texture2;
		}
		if (texture != value2)
		{
			material.SetTexture(texID, value2);
		}
	}

	private static Texture2D MakeTintedCopy(Texture source, ArmorTintInfo tint)
	{
		RenderTexture temporary = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		Graphics.Blit(source, temporary);
		RenderTexture.active = temporary;
		Texture2D texture2D = new Texture2D(source.width, source.height, TextureFormat.RGBA32, mipChain: true, linear: false);
		texture2D.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		Color color = Color.white;
		bool flag = !string.IsNullOrEmpty(tint.Color) && ColorUtility.TryParseHtmlString(tint.Color, out color);
		Color.RGBToHSV(color, out var H, out var S, out var _);
		float num = Mathf.Clamp01(tint.Strength);
		float num2 = Mathf.Clamp(tint.Hue, -0.5f, 0.5f);
		float num3 = Mathf.Clamp(tint.Saturation, -1f, 1f);
		float num4 = Mathf.Clamp(tint.Value, -1f, 1f);
		Color32[] pixels = texture2D.GetPixels32();
		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 color2 = pixels[i];
			Color.RGBToHSV(color2, out var H2, out var S2, out var V2);
			if (flag)
			{
				H2 = Mathf.Repeat(H2 + Mathf.DeltaAngle(H2 * 360f, H * 360f) / 360f * num, 1f);
				S2 = Mathf.Lerp(S2, S, num);
			}
			Color color3 = Color.HSVToRGB(Mathf.Repeat(H2 + num2, 1f), Mathf.Clamp01(S2 + num3), Mathf.Clamp01(V2 + num4));
			pixels[i] = new Color32((byte)Mathf.RoundToInt(color3.r * 255f), (byte)Mathf.RoundToInt(color3.g * 255f), (byte)Mathf.RoundToInt(color3.b * 255f), color2.a);
		}
		texture2D.SetPixels32(pixels);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: false);
		if (texture2D.width % 4 == 0 && texture2D.height % 4 == 0)
		{
			texture2D.Compress(highQuality: true);
		}
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		texture2D.name = source.name + "_tinted";
		texture2D.wrapMode = source.wrapMode;
		texture2D.filterMode = source.filterMode;
		texture2D.anisoLevel = source.anisoLevel;
		return texture2D;
	}

	private static IEnumerable<Renderer> ArmorRenderers(VisEquipment vis)
	{
		foreach (GameObject item in Instances(vis))
		{
			if (item == null)
			{
				continue;
			}
			Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!(renderer is ParticleSystemRenderer))
				{
					yield return renderer;
				}
			}
		}
	}

	private static IEnumerable<GameObject> Instances(VisEquipment vis)
	{
		if (vis.m_helmetItemInstance != null)
		{
			yield return vis.m_helmetItemInstance;
		}
		List<GameObject>[] array = new List<GameObject>[4] { vis.m_chestItemInstances, vis.m_legItemInstances, vis.m_shoulderItemInstances, vis.m_utilityItemInstances };
		foreach (List<GameObject> list in array)
		{
			if (list == null)
			{
				continue;
			}
			foreach (GameObject item in list)
			{
				yield return item;
			}
		}
	}

	private static void MarkDirty(VisEquipment vis, bool changed)
	{
		if (changed && vis != null)
		{
			States.GetOrCreateValue(vis).Dirty = true;
		}
	}
}
