using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HypnoCode;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal sealed class QuestCompass : MonoBehaviour
{
	private const float Size = 96f;

	private const float Down = 0.15f;

	internal static ConfigEntry<bool>? Enabled;

	internal static ConfigEntry<float>? OffsetX;

	internal static ConfigEntry<float>? OffsetY;

	internal static ConfigEntry<float>? Scale;

	private static QuestCompass? shown;

	private static Sprite? disc;

	private static Sprite? rim;

	private static Sprite? wedge;

	private static Sprite? rose;

	private static Sprite? mark;

	private static TMP_FontAsset? face;

	private static readonly string[] Winds = new string[8] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

	private static readonly Color RoseTint = new Color(0.85f, 0.62f, 0.4f, 0.22f);

	private RectTransform? rect;

	private RectTransform? arrow;

	private RectTransform? dial;

	private RectTransform? quest;

	private TMP_Text? metres;

	private Text? metresPlain;

	private Vector3 target;

	private float radius;

	private int written = -1;

	private readonly Vector3[] corners = new Vector3[4];

	private bool told;

	internal static void Bind(ConfigFile cfg)
	{
		Enabled = cfg.Bind("Visual", "QuestCompass", defaultValue: true, new ConfigDescription("The compass at the top of the screen that shows the way to the circle of the quest you follow. Off: no compass.", null, ConfigLayout.Attr(46)));
		OffsetX = cfg.Bind("Visual", "QuestCompass - OffsetX", 0f, new ConfigDescription("Moves the compass sideways from its place in the middle of the screen (negative is left).", null, ConfigLayout.Attr(45)));
		OffsetY = cfg.Bind("Visual", "QuestCompass - OffsetY", 0f, new ConfigDescription("Moves the compass up or down from its place under the top of the screen (negative is down).", null, ConfigLayout.Attr(44)));
		Scale = cfg.Bind("Visual", "QuestCompass - Scale", 1f, new ConfigDescription("The size of the compass: 1 is its own size, 0.5 half of it, 2 twice.", new AcceptableValueRange<float>(0.5f, 2f), ConfigLayout.Attr(43)));
	}

	internal static void Point(Vector3? centre, float r)
	{
		if (!centre.HasValue || Home() == null || (Enabled != null && !Enabled.Value))
		{
			if ((bool)shown)
			{
				shown.gameObject.SetActive(value: false);
			}
			return;
		}
		if (!shown)
		{
			shown = Make();
		}
		shown.target = centre.Value;
		shown.radius = r;
		if (!shown.gameObject.activeSelf)
		{
			shown.gameObject.SetActive(value: true);
			shown.Turn();
		}
	}

	private static Transform? Home()
	{
		if (Hud.instance != null && Hud.instance.m_rootObject != null)
		{
			return Hud.instance.m_rootObject.transform;
		}
		if (!(GUIManager.CustomGUIFront != null))
		{
			return null;
		}
		return GUIManager.CustomGUIFront.transform;
	}

	private static QuestCompass Make()
	{
		Vector2 vector = new Vector2(0.5f, 1f);
		Vector2 vector2 = new Vector2(0.5f, 0.5f);
		RectTransform rectTransform = QuestUi.Rect("IT_QuestCompass", Home(), vector, vector2, new Vector2(0f, -153.6f), new Vector2(96f, 96f));
		QuestCompass questCompass = rectTransform.gameObject.AddComponent<QuestCompass>();
		questCompass.rect = rectTransform;
		RectTransform rectTransform2 = QuestUi.Rect("ground", rectTransform, vector2, vector2, Vector2.zero, new Vector2(80.64f, 80.64f));
		Image image = rectTransform2.gameObject.AddComponent<Image>();
		image.sprite = Disc();
		image.raycastTarget = false;
		rectTransform2.gameObject.AddComponent<Mask>().showMaskGraphic = false;
		Image image2 = QuestUi.Rect("slot", rectTransform2, vector2, vector2, Vector2.zero, new Vector2(144f, 144f)).gameObject.AddComponent<Image>();
		image2.raycastTarget = false;
		Dress(image2);
		questCompass.dial = QuestUi.Rect("dial", rectTransform, vector2, vector2, Vector2.zero, new Vector2(96f, 96f));
		Image image3 = QuestUi.Rect("vegvisir", questCompass.dial, vector2, vector2, Vector2.zero, new Vector2(74.88f, 74.88f)).gameObject.AddComponent<Image>();
		image3.sprite = Rose();
		image3.color = RoseTint;
		image3.raycastTarget = false;
		for (int i = 0; i < Winds.Length; i++)
		{
			bool flag = i % 2 == 0;
			float f = (float)i * 45f * (MathF.PI / 180f);
			Vector2 at = new Vector2(Mathf.Sin(f), Mathf.Cos(f)) * (96f * (flag ? 0.335f : 0.345f));
			Write(Winds[i], questCompass.dial, vector2, vector2, at, new Vector2(40f, 24f), flag ? 15f : 10.5f, (i == 0) ? QuestUi.HudGold : QuestUi.HudBeige, out Text _).localRotation = Quaternion.Euler(0f, 0f, (float)(-i) * 45f);
		}
		Image image4 = QuestUi.Rect("copper", rectTransform, vector2, vector2, Vector2.zero, new Vector2(96f, 96f)).gameObject.AddComponent<Image>();
		image4.sprite = Rim();
		image4.raycastTarget = false;
		questCompass.quest = QuestUi.Rect("quest", rectTransform, vector2, vector2, Vector2.zero, new Vector2(96f, 96f));
		Image image5 = QuestUi.Rect("mark", questCompass.quest, vector, vector, new Vector2(0f, 14.016f), new Vector2(24f, 34.56f)).gameObject.AddComponent<Image>();
		image5.sprite = Mark();
		image5.raycastTarget = false;
		questCompass.arrow = QuestUi.Rect("arrow", rectTransform, vector2, vector2, Vector2.zero, new Vector2(48f, 48f));
		Image image6 = questCompass.arrow.gameObject.AddComponent<Image>();
		image6.raycastTarget = false;
		image6.sprite = Wedge();
		image6.color = Color.white;
		image6.preserveAspect = true;
		RectTransform rectTransform3 = Write("", rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -16.32f), new Vector2(200f, 28f), 19f, QuestUi.HudBeige, out Text plain2);
		questCompass.metres = rectTransform3.GetComponent<TMP_Text>();
		questCompass.metresPlain = plain2;
		return questCompass;
	}

	private static TMP_FontAsset? Face()
	{
		if (face != null)
		{
			return face;
		}
		try
		{
			TextMeshProUGUI textMeshProUGUI = ((Hud.instance != null) ? Hud.instance.m_hoverName : null);
			if (textMeshProUGUI != null && textMeshProUGUI.font != null)
			{
				face = textMeshProUGUI.font;
			}
			if (face == null)
			{
				face = UiKit.BodyFont();
			}
		}
		catch (Exception)
		{
		}
		return face;
	}

	private static RectTransform Write(string text, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, float fontSize, Color colour, out Text? plain)
	{
		plain = null;
		TMP_FontAsset tMP_FontAsset = Face();
		if (tMP_FontAsset == null)
		{
			plain = QuestUi.Label("text", parent, anchor, pivot, at, size, Mathf.RoundToInt(fontSize), colour, TextAnchor.MiddleCenter, outline: true);
			plain.text = text;
			plain.raycastTarget = false;
			plain.horizontalOverflow = HorizontalWrapMode.Overflow;
			plain.verticalOverflow = VerticalWrapMode.Overflow;
			return plain.rectTransform;
		}
		RectTransform rectTransform = QuestUi.Rect("text", parent, anchor, pivot, at, size);
		TextMeshProUGUI textMeshProUGUI = QuestUi.Tmp(rectTransform.gameObject, tMP_FontAsset);
		textMeshProUGUI.fontSize = fontSize;
		textMeshProUGUI.fontStyle = FontStyles.Bold;
		textMeshProUGUI.color = colour;
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.text = text;
		textMeshProUGUI.outlineWidth = 0.2f;
		textMeshProUGUI.outlineColor = new Color32(0, 0, 0, 215);
		return rectTransform;
	}

	private static void Dress(Image slot)
	{
		HotkeyBar hotkeyBar = ((Hud.instance != null) ? Hud.instance.m_rootObject.GetComponentInChildren<HotkeyBar>(includeInactive: true) : null);
		Image image = ((hotkeyBar != null && hotkeyBar.m_elementPrefab != null) ? hotkeyBar.m_elementPrefab.GetComponent<Image>() : null);
		if (image != null && image.color.a > 0.1f)
		{
			slot.sprite = image.sprite;
			slot.type = image.type;
			slot.color = image.color;
			slot.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
		}
		else
		{
			slot.color = new Color(0f, 0f, 0f, 0.45f);
		}
	}

	private void LateUpdate()
	{
		Turn();
	}

	private void Turn()
	{
		Player localPlayer = Player.m_localPlayer;
		Camera mainCamera = Utils.GetMainCamera();
		if (!localPlayer || !mainCamera || rect == null || arrow == null)
		{
			return;
		}
		Place();
		Vector3 vector = target - localPlayer.transform.position;
		vector.y = 0f;
		float num = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
		float y = mainCamera.transform.eulerAngles.y;
		arrow.localRotation = Quaternion.identity;
		if (dial != null)
		{
			dial.localRotation = Quaternion.Euler(0f, 0f, y);
		}
		if (quest != null)
		{
			quest.localRotation = Quaternion.Euler(0f, 0f, 0f - (num - y));
		}
		int num2 = Mathf.Max(1, Mathf.RoundToInt(vector.magnitude - radius));
		if (num2 != written)
		{
			written = num2;
			if (metres != null)
			{
				metres.text = num2 + " m";
			}
			if (metresPlain != null)
			{
				metresPlain.text = num2 + " m";
			}
		}
	}

	private void Place()
	{
		if (rect == null || (Hud.instance != null && Hud.instance.m_rootObject != null && rect.IsChildOf(Hud.instance.m_rootObject.transform) && Hud.instance.m_rootObject.transform.localPosition.sqrMagnitude > 1f))
		{
			return;
		}
		rect.localScale = Vector3.one * ((Scale != null) ? Mathf.Clamp(Scale.Value, 0.5f, 2f) : 1f);
		Canvas componentInParent = rect.GetComponentInParent<Canvas>();
		if (componentInParent == null)
		{
			return;
		}
		Canvas rootCanvas = componentInParent.rootCanvas;
		Camera cam = ((rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? rootCanvas.worldCamera : null);
		rect.GetWorldCorners(corners);
		Vector2 vector = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
		Vector2 vector2 = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
		float num = vector2.y - vector.y;
		if (!(num < 1f))
		{
			float num2 = num / Mathf.Max(rect.rect.height * rect.localScale.y, 0.01f);
			Vector2 vector3 = new Vector2((float)Screen.width * 0.5f, (float)Screen.height * 0.85f);
			if (OffsetX != null && OffsetY != null)
			{
				vector3 += new Vector2(OffsetX.Value, OffsetY.Value) * num2;
			}
			Vector2 vector4 = vector3 - (vector + vector2) * 0.5f;
			if (!told)
			{
				told = true;
				Plugin.Instance.LoggerGarden("Quest compass: screen " + Screen.width + "x" + Screen.height + ", in " + rect.parent.name + " (canvas " + rootCanvas.name + ", " + rootCanvas.renderMode.ToString() + ", scale " + rootCanvas.scaleFactor.ToString("F2") + "), " + num.ToString("F0") + " px tall, its middle was at " + ((vector + vector2) * 0.5f).ToString("F0") + ", moved by " + vector4.ToString("F0") + " px to " + vector3.ToString("F0") + ".");
			}
			if (!(vector4.sqrMagnitude < 0.25f))
			{
				rect.anchoredPosition += vector4 / num2;
			}
		}
	}

	private static Sprite Rose()
	{
		if (rose != null)
		{
			return rose;
		}
		List<Vector4> lines = new List<Vector4>();
		for (int i = 0; i < 8; i++)
		{
			float f = (float)i * 45f * (MathF.PI / 180f);
			Vector2 vector = new Vector2(Mathf.Sin(f), Mathf.Cos(f));
			Vector2 vector2 = new Vector2(vector.y, 0f - vector.x);
			bool flag = i % 2 == 0;
			float num = (flag ? 0.72f : 0.52f);
			Line(vector * 14.4f, vector * (num * 120f));
			if (i == 0)
			{
				Line(vector * ((num - 0.22f) * 120f), (vector * num + vector2 * 0.17f) * 120f);
				Line(vector * ((num - 0.22f) * 120f), (vector * num - vector2 * 0.17f) * 120f);
				Line((vector * 0.3f - vector2 * 0.11f) * 120f, (vector * 0.3f + vector2 * 0.11f) * 120f);
				Line((vector * 0.42f - vector2 * 0.11f) * 120f, (vector * 0.42f + vector2 * 0.11f) * 120f);
			}
			else if (flag)
			{
				Line(vector * ((num - 0.18f) * 120f), (vector * num + vector2 * 0.14f) * 120f);
				Line(vector * ((num - 0.18f) * 120f), (vector * num - vector2 * 0.14f) * 120f);
				Line((vector * 0.36f - vector2 * 0.1f) * 120f, (vector * 0.36f + vector2 * 0.1f) * 120f);
			}
			else
			{
				Line((vector * num - vector2 * 0.1f) * 120f, (vector * num + vector2 * 0.1f) * 120f);
			}
		}
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear
		};
		for (int j = 0; j < 256; j++)
		{
			for (int k = 0; k < 256; k++)
			{
				Vector2 vector3 = new Vector2((float)k - 127.5f, (float)j - 127.5f);
				float num2 = Mathf.Abs(vector3.magnitude - 12f);
				foreach (Vector4 item in lines)
				{
					Vector2 vector4 = new Vector2(item.x, item.y);
					Vector2 vector5 = new Vector2(item.z, item.w) - vector4;
					float num3 = Mathf.Clamp01(Vector2.Dot(vector3 - vector4, vector5) / Mathf.Max(vector5.sqrMagnitude, 0.0001f));
					float magnitude = (vector3 - vector4 - vector5 * num3).magnitude;
					if (magnitude < num2)
					{
						num2 = magnitude;
					}
				}
				texture2D.SetPixel(k, j, new Color(1f, 1f, 1f, Mathf.Clamp01(5f - num2)));
			}
		}
		texture2D.Apply(updateMipmaps: true);
		return rose = Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f);
		void Line(Vector2 a, Vector2 b)
		{
			lines.Add(new Vector4(a.x, a.y, b.x, b.y));
		}
	}

	private static Sprite Disc()
	{
		if (disc != null)
		{
			return disc;
		}
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear
		};
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = Vector2.Distance(new Vector2(j, i), new Vector2(127.5f, 127.5f));
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, Mathf.Clamp01(127f - num)));
			}
		}
		texture2D.Apply(updateMipmaps: true);
		return disc = Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Sprite Rim()
	{
		if (rim != null)
		{
			return rim;
		}
		Color color = new Color(0.72f, 0.45f, 0.22f);
		Vector2 rhs = new Vector2(-0.6f, 0.8f);
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear
		};
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				Vector2 vector = new Vector2((float)j - 127.5f, (float)i - 127.5f);
				float magnitude = vector.magnitude;
				float num = Mathf.Atan2(vector.y, vector.x);
				float num2 = MathF.PI / 12f;
				int num3 = Mathf.RoundToInt(num / num2);
				bool flag = (num3 % 6 + 6) % 6 == 0;
				float num4 = (flag ? 10.5f : 6.5f);
				Vector2 vector2 = new Vector2(Mathf.Cos((float)num3 * num2), Mathf.Sin((float)num3 * num2)) * 114f;
				Vector2 vector3 = vector - vector2;
				float magnitude2 = vector3.magnitude;
				float a = Mathf.Clamp01(127f - magnitude) * Mathf.Clamp01(magnitude - 101f);
				float b = Mathf.Clamp01(num4 - magnitude2);
				float num5 = Mathf.Max(a, b);
				if (num5 <= 0f)
				{
					texture2D.SetPixel(j, i, Color.clear);
					continue;
				}
				float num6 = Mathf.Sin(MathF.PI * Mathf.Clamp01((magnitude - 101f) / 26f));
				float num7 = ((magnitude > 0.01f) ? Vector2.Dot(vector / magnitude, rhs) : 0f);
				float num8 = (0.62f + 0.26f * num6) * (0.9f + 0.26f * num7);
				num8 *= 1f - 0.38f * Mathf.Clamp01(1.6f - Mathf.Abs(magnitude - 104.5f)) - 0.38f * Mathf.Clamp01(1.6f - Mathf.Abs(magnitude - 123.5f));
				if (magnitude2 < num4 + 1.5f)
				{
					float num9 = Mathf.Sqrt(Mathf.Clamp01(1f - magnitude2 * magnitude2 / (num4 * num4)));
					float num10 = ((magnitude2 > 0.01f) ? (Vector2.Dot(vector3 / magnitude2, rhs) * (1f - num9)) : 0f);
					float num11 = (flag ? 1.02f : 0.9f) * (0.72f + 0.34f * num9 + 0.42f * num10);
					float num12 = Mathf.Clamp01(magnitude2 - num4 + 1.5f);
					num8 = ((magnitude2 <= num4) ? Mathf.Lerp(num11, num11 * 0.6f, Mathf.Clamp01(magnitude2 - num4 + 1.2f)) : (num8 * (1f - 0.35f * (1f - num12))));
				}
				texture2D.SetPixel(j, i, new Color(Mathf.Clamp01(color.r * num8), Mathf.Clamp01(color.g * num8), Mathf.Clamp01(color.b * num8), num5));
			}
		}
		texture2D.Apply(updateMipmaps: true);
		return rim = Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Sprite Mark()
	{
		if (mark != null)
		{
			return mark;
		}
		Color a = new Color(1f, 0.8f, 0.22f);
		Color b = new Color(1f, 0.93f, 0.55f);
		Color color = new Color(0.22f, 0.13f, 0.04f);
		float num = 132f / Mathf.Sqrt(19069.6f);
		Texture2D texture2D = new Texture2D(128, 184, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear
		};
		for (int i = 0; i < 184; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num2 = (float)j + 0.5f;
				float num3 = (float)i + 0.5f;
				float num4 = Mathf.Abs(num2 - 64f);
				float a2 = 44f - Vector2.Distance(new Vector2(num2, num3), new Vector2(64f, 136f));
				float b2 = ((num3 >= 4f && num3 <= 136f) ? ((40.48f * (num3 - 4f) / 132f - num4) * num) : (-1f));
				float num5 = Mathf.Max(a2, b2);
				Color a3 = Color.Lerp(color, Color.Lerp(a, b, Mathf.Clamp01((num3 - 4f) / 180f)), Mathf.Clamp01((num5 - 6f) / 3f));
				float a4 = ((num3 >= 128f && num3 <= 163f) ? Mathf.Min(5f + 3.5f * (num3 - 128f) / 35f - num4, Mathf.Min(num3 - 128f, 163f - num3)) : (-1f));
				float b3 = 7f - Vector2.Distance(new Vector2(num2, num3), new Vector2(64f, 114f));
				a3 = Color.Lerp(a3, color, Mathf.Clamp01(Mathf.Max(a4, b3) + 0.5f));
				a3.a = Mathf.Clamp01(num5 + 0.5f);
				texture2D.SetPixel(j, i, a3);
			}
		}
		texture2D.Apply(updateMipmaps: true);
		return mark = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 184f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Sprite Wedge()
	{
		if (wedge != null)
		{
			return wedge;
		}
		Vector2[] array = new Vector2[4]
		{
			new Vector2(0f, 0.92f),
			new Vector2(0.6f, -0.8f),
			new Vector2(0f, -0.4f),
			new Vector2(-0.6f, -0.8f)
		};
		Color b = new Color(1f, 0.95f, 0.78f);
		Color a = new Color(0.16f, 0.11f, 0.05f);
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear
		};
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				Vector2 vector = new Vector2(((float)j + 0.5f) / 256f * 2f - 1f, ((float)i + 0.5f) / 256f * 2f - 1f);
				bool flag = false;
				float num = float.MaxValue;
				int num2 = 0;
				int num3 = array.Length - 1;
				while (num2 < array.Length)
				{
					Vector2 vector2 = array[num2];
					Vector2 vector3 = array[num3];
					if (vector2.y > vector.y != vector3.y > vector.y && vector.x < (vector3.x - vector2.x) * (vector.y - vector2.y) / (vector3.y - vector2.y) + vector2.x)
					{
						flag = !flag;
					}
					Vector2 vector4 = vector3 - vector2;
					float num4 = Mathf.Clamp01(Vector2.Dot(vector - vector2, vector4) / vector4.sqrMagnitude);
					num = Mathf.Min(num, (vector - vector2 - vector4 * num4).magnitude);
					num3 = num2++;
				}
				float num5 = (flag ? num : (0f - num)) * 256f * 0.5f;
				Color color = Color.Lerp(a, b, Mathf.Clamp01((num5 - 7f) / 3f));
				color.a = Mathf.Clamp01(num5 + 0.5f);
				texture2D.SetPixel(j, i, color);
			}
		}
		texture2D.Apply(updateMipmaps: true);
		return wedge = Sprite.Create(texture2D, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f);
	}
}
