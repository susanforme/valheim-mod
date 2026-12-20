using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class MagicFontManager
{
	public enum FontOptions
	{
		[InternalName("AveriaSerifLibre-Regular")]
		AveriaSerifLibre
	}

	public enum TMP_FontOptions
	{
		[TMP_Attributes("Valheim-Norsebold", "Valheim-Norsebold - Outline")]
		NorseBoldOutline,
		[TMP_Attributes("Valheim-AveriaSansLibre", "Valheim-AveriaSansLibre")]
		AveriaSansLibre,
		[TMP_Attributes("Valheim-AveriaSansLibre", "Valheim-AveriaSansLibre - Outline")]
		AveriaSansLibreOutline,
		[TMP_Attributes("Valheim-AveriaSerifLibre", "Valheim-AveriaSerifLibre - Outline")]
		AveriaSerifLibreOutline,
		[TMP_Attributes("Valheim-AveriaSerifLibre", "Valheim-AveriaSerifLibre")]
		AveriaSerifLibre
	}

	private class InternalName(string internalName) : Attribute
	{
		public readonly string internalName = internalName;
	}

	private class TMP_Attributes(string fontName, string materialName) : Attribute
	{
		public readonly string fontName = fontName;

		public readonly string materialName = materialName;
	}

	public class TMP_FontData
	{
		public TMP_FontAsset font;

		public Material material;
	}

	private static readonly Dictionary<FontOptions, Font> m_fonts = new Dictionary<FontOptions, Font>();

	private static readonly Dictionary<TMP_FontOptions, TMP_FontData> m_fontAssets = new Dictionary<TMP_FontOptions, TMP_FontData>();

	private static readonly HashSet<string> _warnedLookups = new HashSet<string>();

	private static readonly HashSet<string> _warnedAtlases = new HashSet<string>();

	public static Font GetFont(FontOptions option)
	{
		if (m_fonts.TryGetValue(option, out var value))
		{
			return value;
		}
		string name = option.GetAttributeOfType<InternalName>().internalName;
		Font font = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault((Font x) => x.name == name);
		if (font != null)
		{
			m_fonts[option] = font;
		}
		return font;
	}

	public static TMP_FontData GetTMPFont(TMP_FontOptions option)
	{
		if (!m_fontAssets.TryGetValue(option, out var value))
		{
			ResolvePendingOptions();
			return m_fontAssets[option];
		}
		return value;
	}

	private static void ResolvePendingOptions()
	{
		List<TMP_FontOptions> list = (from TMP_FontOptions x in Enum.GetValues(typeof(TMP_FontOptions))
			where !m_fontAssets.ContainsKey(x)
			select x).ToList();
		HashSet<string> names = new HashSet<string>(list.Select((TMP_FontOptions x) => x.GetAttributeOfType<TMP_Attributes>()).SelectMany((TMP_Attributes x) => new string[2] { x.fontName, x.materialName }));
		HashSet<TMP_FontAsset> hashSet = new HashSet<TMP_FontAsset>();
		HashSet<Material> hashSet2 = new HashSet<Material>();
		CollectVanillaGuiFonts(hashSet, hashSet2);
		Dictionary<string, List<TMP_FontAsset>> fonts = ByName(hashSet, names);
		Dictionary<string, List<Material>> materials = ByName(hashSet2, names);
		for (int num = list.Count - 1; num >= 0; num--)
		{
			TMP_FontData tMP_FontData = PickFontAndMaterial(list[num].GetAttributeOfType<TMP_Attributes>(), fonts, materials);
			if (tMP_FontData.font != null && tMP_FontData.font.material != null && IsOnFontAtlas(tMP_FontData.font, tMP_FontData.material))
			{
				m_fontAssets[list[num]] = tMP_FontData;
				list.RemoveAt(num);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		EpicLoot.Log("[fonts] " + string.Join(", ", list) + " not found in vanilla's GUI, scanning loaded assets.");
		fonts = ByName(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), names);
		materials = ByName(Resources.FindObjectsOfTypeAll<Material>(), names);
		foreach (TMP_FontOptions item in list)
		{
			TMP_Attributes attributeOfType = item.GetAttributeOfType<TMP_Attributes>();
			int num2 = (fonts.TryGetValue(attributeOfType.fontName, out var value) ? value.Count : 0);
			TMP_FontData tMP_FontData2 = PickFontAndMaterial(attributeOfType, fonts, materials);
			if (tMP_FontData2.font == null && num2 > 0)
			{
				WarnOnce(_warnedLookups, attributeOfType.fontName + "|" + attributeOfType.materialName, $"{item}: {num2} font asset(s) named '{attributeOfType.fontName}' are loaded, but none has a " + "default material, so TextMeshPro cannot render with any of them. Another mod most likely ships a broken copy of this font. Keeping the panel's own font.");
			}
			else if (tMP_FontData2.font == null || tMP_FontData2.material == null)
			{
				WarnOnce(_warnedLookups, attributeOfType.fontName + "|" + attributeOfType.materialName, string.Format("{0}: font '{1}' {2}, ", item, attributeOfType.fontName, (tMP_FontData2.font == null) ? "NOT FOUND" : "ok") + "material '" + attributeOfType.materialName + "' " + ((tMP_FontData2.material == null) ? "NOT FOUND" : "ok"));
			}
			m_fontAssets[item] = tMP_FontData2;
		}
	}

	private static void CollectVanillaGuiFonts(HashSet<TMP_FontAsset> fonts, HashSet<Material> materials)
	{
		Component[] array = new Component[3]
		{
			InventoryGui.instance,
			Hud.instance,
			FejdStartup.instance
		};
		foreach (Component component in array)
		{
			if (component == null)
			{
				continue;
			}
			TMP_Text[] componentsInChildren = component.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			foreach (TMP_Text tMP_Text in componentsInChildren)
			{
				if (tMP_Text.font != null && fonts.Add(tMP_Text.font) && tMP_Text.font.material != null)
				{
					materials.Add(tMP_Text.font.material);
				}
				if (tMP_Text.fontSharedMaterial != null)
				{
					materials.Add(tMP_Text.fontSharedMaterial);
				}
			}
		}
	}

	private static Dictionary<string, List<T>> ByName<T>(IEnumerable<T> objects, HashSet<string> names) where T : UnityEngine.Object
	{
		Dictionary<string, List<T>> dictionary = new Dictionary<string, List<T>>();
		foreach (T @object in objects)
		{
			if (@object == null)
			{
				continue;
			}
			string name = @object.name;
			if (names.Contains(name))
			{
				if (!dictionary.TryGetValue(name, out var value))
				{
					value = (dictionary[name] = new List<T>());
				}
				value.Add(@object);
			}
		}
		return dictionary;
	}

	private static TMP_FontData PickFontAndMaterial(TMP_Attributes attributes, Dictionary<string, List<TMP_FontAsset>> fonts, Dictionary<string, List<Material>> materials)
	{
		List<TMP_FontAsset> list = (fonts.TryGetValue(attributes.fontName, out var value) ? value.Where((TMP_FontAsset x) => x.material != null).ToList() : new List<TMP_FontAsset>());
		if (!materials.TryGetValue(attributes.materialName, out var value2))
		{
			value2 = new List<Material>();
		}
		foreach (TMP_FontAsset font in list)
		{
			Material material = value2.FirstOrDefault((Material x) => IsOnFontAtlas(font, x));
			if (material != null)
			{
				return new TMP_FontData
				{
					font = font,
					material = material
				};
			}
		}
		return new TMP_FontData
		{
			font = list.FirstOrDefault(),
			material = value2.FirstOrDefault()
		};
	}

	private static bool IsOnFontAtlas(TMP_FontAsset font, Material material)
	{
		if (font == null || material == null || font.atlasTextures == null || font.atlasTextures.Length == 0)
		{
			return false;
		}
		ShaderUtilities.GetShaderPropertyIDs();
		if (!material.HasProperty(ShaderUtilities.ID_MainTex))
		{
			return false;
		}
		Texture texture = material.GetTexture(ShaderUtilities.ID_MainTex);
		Texture atlasTexture = font.atlasTexture;
		if (texture != null && atlasTexture != null)
		{
			return texture.GetInstanceID() == atlasTexture.GetInstanceID();
		}
		return false;
	}

	public static void RetryFailedLookups()
	{
		foreach (TMP_FontOptions item in (from x in m_fontAssets
			where x.Value?.font == null || x.Value.font.material == null || x.Value.material == null
			select x.Key).ToList())
		{
			m_fontAssets.Remove(item);
		}
	}

	public static bool Apply(TMP_Text text, TMP_FontOptions option)
	{
		if (text == null)
		{
			return false;
		}
		TMP_FontData tMPFont = GetTMPFont(option);
		if (tMPFont?.font == null || tMPFont.font.material == null)
		{
			return false;
		}
		text.font = tMPFont.font;
		text.fontSharedMaterial = MaterialForCurrentAtlas(tMPFont.font, tMPFont.material, option);
		return true;
	}

	public static bool ApplyAll(GameObject root, Func<TMP_Text, TMP_FontOptions> select)
	{
		bool flag = true;
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			flag &= Apply(tMP_Text, select(tMP_Text));
		}
		return flag;
	}

	private static Material MaterialForCurrentAtlas(TMP_FontAsset font, Material material, TMP_FontOptions option)
	{
		if (material == null)
		{
			return font.material;
		}
		if (IsOnFontAtlas(font, material))
		{
			return material;
		}
		WarnOnce(_warnedAtlases, font.name + "|" + material.name, $"{option}: material '{material.name}' is not on the current atlas of font '{font.name}'. " + Describe(font, material) + " Using the font's own material.");
		return font.material;
	}

	private static string Describe(TMP_FontAsset font, Material material)
	{
		ShaderUtilities.GetShaderPropertyIDs();
		Texture texture = ((font == null || font.atlasTextures == null || font.atlasTextures.Length == 0) ? null : font.atlasTexture);
		Texture texture2 = ((material == null) ? null : material.GetTexture(ShaderUtilities.ID_MainTex));
		string text = ((font == null) ? "font=<null>" : ($"font atlas id={((!(texture == null)) ? texture.GetInstanceID() : 0)} " + string.Format("{0}x{1} actual={2} ", font.atlasWidth, font.atlasHeight, (texture == null) ? "none" : $"{texture.width}x{texture.height}") + $"textures={font.atlasTextures.Length} mode={font.atlasPopulationMode}"));
		if (material == null)
		{
			return text + ", material=<null>";
		}
		return $"{text}, material atlas id={((!(texture2 == null)) ? texture2.GetInstanceID() : 0)} " + "_TextureWidth=" + Prop(material, ShaderUtilities.ID_TextureWidth) + " _TextureHeight=" + Prop(material, ShaderUtilities.ID_TextureHeight) + " _GradientScale=" + Prop(material, ShaderUtilities.ID_GradientScale) + " _ScaleRatioA=" + Prop(material, ShaderUtilities.ID_ScaleRatio_A) + " shader='" + material.shader?.name + "'";
	}

	private static string Prop(Material material, int id)
	{
		if (!material.HasProperty(id))
		{
			return "n/a";
		}
		return material.GetFloat(id).ToString("0.###");
	}

	private static void WarnOnce(HashSet<string> seen, string key, string message)
	{
		if (seen.Add(key))
		{
			EpicLoot.LogWarningForce("[fonts] " + message);
		}
	}
}
