using System;
using System.Collections.Generic;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace EpicLoot.ShardStones;

public static class ShardTooltipSprites
{
	private const string AssetNamePrefix = "EpicLoot_Socket_";

	private static bool _initialized;

	private static Shader _shader;

	private static readonly Dictionary<string, string> _tagByPrefab = new Dictionary<string, string>();

	private static readonly List<UnityEngine.Object> _keepAlive = new List<UnityEngine.Object>();

	public static string GetSpriteTag(string sourcePrefab)
	{
		if (string.IsNullOrEmpty(sourcePrefab))
		{
			return string.Empty;
		}
		if (_tagByPrefab.TryGetValue(sourcePrefab, out var value))
		{
			return value;
		}
		string text = BuildTag(sourcePrefab);
		_tagByPrefab[sourcePrefab] = text;
		return text;
	}

	private static string BuildTag(string sourcePrefab)
	{
		EnsureInitialized();
		if (_shader == null)
		{
			return string.Empty;
		}
		try
		{
			Sprite sprite = PrefabManager.Instance.GetPrefab(sourcePrefab)?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
			if (sprite == null)
			{
				return string.Empty;
			}
			return BuildSpriteAsset(sourcePrefab, sprite, _shader) ? ("<sprite=\"EpicLoot_Socket_" + sourcePrefab + "\" index=0>") : string.Empty;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Failed to build socket tooltip icon for '" + sourcePrefab + "': " + ex.Message);
			return string.Empty;
		}
	}

	private static void EnsureInitialized()
	{
		if (!_initialized)
		{
			_initialized = true;
			_shader = ResolveSpriteShader();
			if (_shader == null)
			{
				EpicLoot.LogWarning("Socket tooltip icons disabled: TextMeshPro/Sprite shader not found.");
			}
		}
	}

	private static Shader ResolveSpriteShader()
	{
		Shader shader = Shader.Find("TextMeshPro/Sprite");
		if (shader != null)
		{
			return shader;
		}
		TMP_SpriteAsset defaultSpriteAsset = TMP_Settings.defaultSpriteAsset;
		if (!(defaultSpriteAsset != null) || !(defaultSpriteAsset.material != null))
		{
			return null;
		}
		return defaultSpriteAsset.material.shader;
	}

	private static bool BuildSpriteAsset(string key, Sprite sprite, Shader shader)
	{
		Texture2D texture = sprite.texture;
		if (texture == null)
		{
			return false;
		}
		Rect textureRect = sprite.textureRect;
		int num = Mathf.RoundToInt(textureRect.width);
		int num2 = Mathf.RoundToInt(textureRect.height);
		if (num <= 0 || num2 <= 0)
		{
			return false;
		}
		string text = "EpicLoot_Socket_" + key;
		Material material = new Material(shader)
		{
			name = text + "_Mat",
			mainTexture = texture
		};
		TMP_SpriteAsset tMP_SpriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
		tMP_SpriteAsset.name = text;
		tMP_SpriteAsset.hashCode = TMP_TextUtilities.GetHashCode(text);
		tMP_SpriteAsset.spriteSheet = texture;
		tMP_SpriteAsset.material = material;
		tMP_SpriteAsset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(material.name);
		tMP_SpriteAsset.faceInfo = new FaceInfo
		{
			familyName = text,
			pointSize = num2,
			scale = 1f,
			lineHeight = num2,
			ascentLine = num2,
			capLine = num2,
			meanLine = (float)num2 * 0.5f,
			baseline = 0f,
			descentLine = 0f
		};
		if (tMP_SpriteAsset.spriteInfoList == null)
		{
			tMP_SpriteAsset.spriteInfoList = new List<TMP_Sprite>();
		}
		tMP_SpriteAsset.UpdateLookupTables();
		List<TMP_SpriteGlyph> spriteGlyphTable = tMP_SpriteAsset.spriteGlyphTable;
		List<TMP_SpriteCharacter> spriteCharacterTable = tMP_SpriteAsset.spriteCharacterTable;
		if (spriteGlyphTable == null || spriteCharacterTable == null)
		{
			return false;
		}
		TMP_SpriteGlyph tMP_SpriteGlyph = new TMP_SpriteGlyph(0u, new GlyphMetrics(num, num2, 0f, num2, num), new GlyphRect(Mathf.RoundToInt(textureRect.x), Mathf.RoundToInt(textureRect.y), num, num2), 1f, 0)
		{
			sprite = sprite
		};
		spriteGlyphTable.Add(tMP_SpriteGlyph);
		spriteCharacterTable.Add(new TMP_SpriteCharacter(57344u, tMP_SpriteAsset, tMP_SpriteGlyph)
		{
			name = key,
			glyphIndex = 0u,
			scale = 1f
		});
		tMP_SpriteAsset.UpdateLookupTables();
		MaterialReferenceManager.AddSpriteAsset(tMP_SpriteAsset);
		_keepAlive.Add(material);
		_keepAlive.Add(tMP_SpriteAsset);
		return true;
	}
}
