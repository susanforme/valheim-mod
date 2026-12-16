using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class NoticeBoardNotes
{
	private const int Size = 128;

	private static readonly Color Paper = new Color(0.72f, 0.63f, 0.46f, 1f);

	private static readonly Color PaperEdge = new Color(0.46f, 0.35f, 0.21f, 1f);

	private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

	private static Shader? _shader;

	private static Material? _pin;

	private const float AtlasW = 2048f;

	private const float AtlasH = 512f;

	private const float CellW = 392f;

	private const float CellH = 496f;

	private const float CellPitch = 408f;

	private const float CellPad = 8f;

	internal const float SheetAspect = 49f / 62f;

	private static Material? _huntingNotes;

	private static bool _huntingNotesLoaded;

	internal static readonly Color Ink = new Color(0.16f, 0.1f, 0.05f, 1f);

	internal static readonly Color Carving = new Color(0.94f, 0.88f, 0.72f, 1f);

	private static TMP_FontAsset? _bodyFont;

	private static TMP_FontAsset? _headerFont;

	private static TMP_FontAsset? _signFont;

	private static bool _fontsResolved;

	private static float _lastSkipLog = -100f;

	private static float _fontsResolvedAt = -100f;

	private static Shader? Shader
	{
		get
		{
			object obj = _shader;
			if (obj == null)
			{
				obj = UnityEngine.Shader.Find("Standard") ?? UnityEngine.Shader.Find("Sprites/Default");
				_shader = (Shader?)obj;
			}
			return (Shader?)obj;
		}
	}

	internal static TMP_FontAsset? SignFont
	{
		get
		{
			ResolveFonts();
			if (_signFont == null)
			{
				GameObject gameObject = ZNetScene.instance?.GetPrefab("sign");
				_signFont = ((!(gameObject != null)) ? null : gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true)?.font);
				if (!Usable(_signFont))
				{
					_signFont = null;
				}
				if (_signFont != null)
				{
					Plugin.Log.LogDebug("Board sign font: " + _signFont.name + ".");
				}
			}
			if (!Usable(_signFont))
			{
				if (!Usable(_headerFont))
				{
					return _bodyFont;
				}
				return _headerFont;
			}
			return _signFont;
		}
	}

	internal static Material? PinMaterial()
	{
		if (_pin != null || Shader == null)
		{
			return _pin;
		}
		_pin = new Material(Shader)
		{
			name = "ImmersiveTrader_NotePin",
			color = new Color(0.62f, 0.07f, 0.05f)
		};
		if (_pin.HasProperty("_Glossiness"))
		{
			_pin.SetFloat("_Glossiness", 0.6f);
		}
		return _pin;
	}

	internal static Rect SheetUv(int index)
	{
		return new Rect((8f + (float)index * 408f) / 2048f, 1f / 64f, 49f / 256f, 31f / 32f);
	}

	internal static Material? HuntingNotesMaterial()
	{
		if (_huntingNotesLoaded)
		{
			return _huntingNotes;
		}
		_huntingNotesLoaded = true;
		if (Shader == null)
		{
			return null;
		}
		Texture2D texture2D = EmbeddedAssets.LoadTexture("ImmersiveTrader.Assets.BoardHuntingNotes.png", mipmaps: true, FilterMode.Trilinear, TextureWrapMode.Clamp, "ImmersiveTrader_BoardHuntingNotes", "Board hunting notes picture missing from the DLL.", missingIsError: true);
		if (texture2D == null)
		{
			return null;
		}
		_huntingNotes = new Material(Shader)
		{
			name = "ImmersiveTrader_BoardHuntingNotes",
			color = new Color(0.7f, 0.7f, 0.7f),
			mainTexture = texture2D
		};
		if (_huntingNotes.HasProperty("_Glossiness"))
		{
			_huntingNotes.SetFloat("_Glossiness", 0.03f);
		}
		if (_huntingNotes.HasProperty("_Metallic"))
		{
			_huntingNotes.SetFloat("_Metallic", 0f);
		}
		return _huntingNotes;
	}

	internal static void Text(Transform parent, string text, Vector3 position, Vector2 size, float maxFontSize, bool bold, Color color, bool header = false, bool sign = false)
	{
		ResolveFonts();
		TMP_FontAsset font;
		if (sign)
		{
			font = SignFont;
		}
		else if (header)
		{
			font = (Usable(_headerFont) ? _headerFont : _bodyFont);
		}
		else
		{
			font = (Usable(_bodyFont) ? _bodyFont : _headerFont);
		}
		if (!Usable(font))
		{
			if (Time.realtimeSinceStartup - _lastSkipLog > 30f)
			{
				_lastSkipLog = Time.realtimeSinceStartup;
				Plugin.Log.LogWarning("Board text not drawn, no usable font (header=" + (_headerFont?.name ?? "none") + ", notes=" + (_bodyFont?.name ?? "none") + ", sign=" + (_signFont?.name ?? "none") + "): '" + text + "'");
			}
		}
		else
		{
			GameObject gameObject = new GameObject("Text");
			gameObject.SetActive(value: false);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = position;
			TextMeshPro textMeshPro = gameObject.AddComponent<TextMeshPro>();
			textMeshPro.font = font;
			gameObject.SetActive(value: true);
			textMeshPro.text = text;
			textMeshPro.color = color;
			textMeshPro.alignment = TextAlignmentOptions.Center;
			textMeshPro.fontStyle = (bold ? FontStyles.Bold : FontStyles.Normal);
			textMeshPro.enableAutoSizing = true;
			textMeshPro.fontSizeMin = 0.05f;
			textMeshPro.fontSizeMax = maxFontSize;
			textMeshPro.textWrappingMode = TextWrappingModes.Normal;
			textMeshPro.overflowMode = TextOverflowModes.Truncate;
			textMeshPro.rectTransform.sizeDelta = size;
		}
	}

	internal static bool SignFontHas(string text)
	{
		TMP_FontAsset signFont = SignFont;
		uint[] missingCharacters;
		if (!(signFont == null))
		{
			return signFont.HasCharacters(text, out missingCharacters, searchFallbacks: true);
		}
		return true;
	}

	private static void ResolveFonts()
	{
		if (_fontsResolved)
		{
			if (Usable(_headerFont) || Usable(_bodyFont) || Time.realtimeSinceStartup - _fontsResolvedAt < 5f)
			{
				return;
			}
			Plugin.Log.LogDebug("Board fonts: the ones found before are gone, looking again.");
			_signFont = null;
		}
		_fontsResolved = true;
		_fontsResolvedAt = Time.realtimeSinceStartup;
		int num = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Length;
		TMP_FontAsset[] array = (from f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(Usable)
			orderby (!f.name.StartsWith("Valheim-", StringComparison.OrdinalIgnoreCase)) ? 1 : 0
			select f).ToArray();
		_headerFont = array.FirstOrDefault((TMP_FontAsset f) => f.name.IndexOf("Norse", StringComparison.OrdinalIgnoreCase) >= 0 && f.name.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0) ?? array.FirstOrDefault((TMP_FontAsset f) => f.name.IndexOf("Norse", StringComparison.OrdinalIgnoreCase) >= 0);
		_bodyFont = array.FirstOrDefault((TMP_FontAsset f) => f.name.IndexOf("Averia", StringComparison.OrdinalIgnoreCase) >= 0) ?? array.FirstOrDefault();
		Plugin.Log.LogDebug(string.Format("Board fonts: header={0}, notes={1} ({2} usable of {3}).", _headerFont?.name ?? "default", _bodyFont?.name ?? "default", array.Length, num));
	}

	private static bool Usable(TMP_FontAsset? font)
	{
		if (font == null)
		{
			return false;
		}
		try
		{
			return font.material != null && font.atlasTexture != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static Material? Material(string key, Sprite? icon)
	{
		if (Materials.TryGetValue(key, out Material value))
		{
			return value;
		}
		if (Shader == null)
		{
			return null;
		}
		Texture2D texture2D = null;
		try
		{
			texture2D = Compose(icon);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Notice board note " + key + ": " + ex.Message);
		}
		if (texture2D == null)
		{
			return null;
		}
		Material material = new Material(Shader)
		{
			name = "ImmersiveTrader_Note_" + key,
			color = Color.white,
			mainTexture = texture2D
		};
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.05f);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", 0f);
		}
		return Materials[key] = material;
	}

	private static Texture2D Compose(Sprite? icon)
	{
		RenderTexture active = RenderTexture.active;
		RenderTexture temporary = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGB32);
		try
		{
			RenderTexture.active = temporary;
			GL.Clear(clearDepth: true, clearColor: true, PaperEdge);
			GL.PushMatrix();
			try
			{
				GL.LoadPixelMatrix(0f, 128f, 128f, 0f);
				Graphics.DrawTexture(new Rect(5f, 5f, 118f, 118f), Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, Paper * 0.5f);
				if (icon != null)
				{
					Rect textureRect = icon.textureRect;
					Texture2D texture = icon.texture;
					Graphics.DrawTexture(sourceRect: new Rect(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height, textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), screenRect: new Rect(10f, 10f, 108f, 108f), texture: texture, leftBorder: 0, rightBorder: 0, topBorder: 0, bottomBorder: 0);
				}
			}
			finally
			{
				GL.PopMatrix();
			}
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
			texture2D.name = "ImmersiveTrader_NoteTexture";
			texture2D.ReadPixels(new Rect(0f, 0f, 128f, 128f), 0, 0);
			texture2D.Apply(updateMipmaps: true);
			texture2D.filterMode = FilterMode.Trilinear;
			return texture2D;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}
}
