using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using ImmersiveTrader;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Valheim.SettingsGui;

namespace HypnoCode;

internal sealed class HubSettingsPage : MonoBehaviour, ISettingsTab
{
	internal const string PageName = "HypnoModsPage";

	private const float SideWidth = 220f;

	private const float LineAt = 228f;

	private const float MainAt = 244f;

	private const float ControlWidth = 260f;

	private const float SectionLine = 300f;

	private static readonly Color Dark = new Color(0f, 0f, 0f, 0.47f);

	private static int mod;

	private static int category;

	internal Toggle toggle;

	internal Slider slider;

	internal Transform stepper;

	internal Button button;

	internal Sprite arrow;

	internal HubText orange;

	internal HubText white;

	private RectTransform side;

	private RectTransform options;

	private TMP_InputField search;

	private readonly List<HubFold> folds = new List<HubFold>();

	private TabHandler muted;

	private bool mutedKeys;

	private bool mutedTab;

	private readonly Dictionary<ConfigEntryBase, object> pending = new Dictionary<ConfigEntryBase, object>();

	private readonly Dictionary<ConfigEntryBase, object[]> owners = new Dictionary<ConfigEntryBase, object[]>();

	private ConfigEntryBase capturing;

	private TMP_Text capturingText;

	private int captureFrame;

	private int releaseFrame;

	private static readonly HashSet<string> OpenMods = new HashSet<string>();

	private static readonly HashSet<string> OpenSections = new HashSet<string>();

	private Color Rule => new Color(orange.colour.r, orange.colour.g, orange.colour.b, 0.45f);

	public event Action<string, int> SharedSettingChanged;

	public void Initialize()
	{
	}

	public void Terminate()
	{
	}

	public void OnSharedSettingChanged(string setting, int value)
	{
	}

	public void OnTabOpen(Button backButton, Button okButton)
	{
		try
		{
			if (side == null)
			{
				Build();
				if (HubSettings.Mods.Count > 0)
				{
					OpenMods.Add((string)HubSettings.Mods[Mathf.Clamp(mod, 0, HubSettings.Mods.Count - 1)][0]);
				}
			}
			Show();
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Hypnogoogic Mods: the settings page: " + ex);
		}
	}

	public void OnOkAsync(OkActionCompletedHandler done)
	{
		try
		{
			Apply();
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Hypnogoogic Mods: the settings could not be written: " + ex);
		}
		done?.Invoke();
	}

	public void OnBack()
	{
		pending.Clear();
	}

	private void Apply()
	{
		foreach (IGrouping<object[], KeyValuePair<ConfigEntryBase, object>> item in (from p in pending
			group p by owners[p.Key]).ToList())
		{
			object[] key = item.Key;
			(key[5] as Action)?.Invoke();
			foreach (KeyValuePair<ConfigEntryBase, object> item2 in item)
			{
				item2.Key.BoxedValue = item2.Value;
			}
			(key[6] as Action)?.Invoke();
		}
		pending.Clear();
	}

	private void Build()
	{
		RectTransform rectTransform = NewRect("Sidebar", transform);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.offsetMin = new Vector2(0f, 4f);
		rectTransform.offsetMax = new Vector2(220f, -4f);
		RectTransform rectTransform2 = NewRect("Search", rectTransform);
		rectTransform2.anchorMin = new Vector2(0f, 1f);
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = new Vector2(8f, -36f);
		rectTransform2.offsetMax = new Vector2(-8f, -6f);
		search = Input(rectTransform2, "Search settings...");
		search.onValueChanged.AddListener((string _) =>
		{
			options.anchoredPosition = Vector2.zero;
			Show();
		});
		RectTransform rectTransform3 = NewRect("List", rectTransform);
		Stretch(rectTransform3);
		rectTransform3.offsetMin = new Vector2(4f, 50f);
		rectTransform3.offsetMax = new Vector2(-4f, -44f);
		side = Scroll(rectTransform3, 2f);
		Link(rectTransform, "Discord", 0f, "https://discord.gg/QygN9rEKEw");
		Link(rectTransform, "Website", 0.5f, "https://hypnomods.pages.dev/");
		RectTransform rectTransform4 = NewRect("Line", transform);
		rectTransform4.anchorMin = Vector2.zero;
		rectTransform4.anchorMax = new Vector2(0f, 1f);
		rectTransform4.offsetMin = new Vector2(228f, 8f);
		rectTransform4.offsetMax = new Vector2(229f, -8f);
		Fill(rectTransform4, Rule);
		RectTransform rectTransform5 = NewRect("Options", transform);
		Stretch(rectTransform5);
		rectTransform5.offsetMin = new Vector2(244f, 4f);
		rectTransform5.offsetMax = new Vector2(-4f, -4f);
		options = Scroll(rectTransform5, 0f);
	}

	private void Link(RectTransform left, string title, float from, string address)
	{
		RectTransform rectTransform = (RectTransform)MakeButton(left, title, () =>
		{
			Application.OpenURL(address);
		}).transform;
		rectTransform.anchorMin = new Vector2(from, 0f);
		rectTransform.anchorMax = new Vector2(from + 0.5f, 0f);
		rectTransform.pivot = new Vector2(0.5f, 0f);
		rectTransform.offsetMin = new Vector2((from > 0f) ? 3f : 8f, 8f);
		rectTransform.offsetMax = new Vector2((from > 0f) ? (-8f) : (-3f), 44f);
	}

	private static RectTransform Scroll(RectTransform host, float spacing)
	{
		RectTransform rectTransform = NewRect("View", host);
		Stretch(rectTransform);
		rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
		rectTransform.gameObject.AddComponent<RectMask2D>();
		RectTransform rectTransform2 = NewRect("Content", rectTransform);
		rectTransform2.anchorMin = new Vector2(0f, 1f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(0.5f, 1f);
		Vector2 offsetMin = (rectTransform2.offsetMax = Vector2.zero);
		rectTransform2.offsetMin = offsetMin;
		VerticalLayoutGroup verticalLayoutGroup = rectTransform2.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = spacing;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		verticalLayoutGroup.padding = new RectOffset(0, 12, 0, 12);
		rectTransform2.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect scrollRect = rectTransform.gameObject.AddComponent<ScrollRect>();
		scrollRect.content = rectTransform2;
		scrollRect.viewport = rectTransform;
		scrollRect.horizontal = false;
		scrollRect.scrollSensitivity = 80f;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		return rectTransform2;
	}

	private static void Empty(Transform t)
	{
		for (int num = t.childCount - 1; num >= 0; num--)
		{
			GameObject gameObject = t.GetChild(num).gameObject;
			gameObject.transform.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(gameObject);
		}
	}

	private string[] Words()
	{
		return ((search != null) ? search.text : "").ToLowerInvariant().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
	}

	private void Show()
	{
		folds.Clear();
		Empty(side);
		Empty(options);
		List<object[]> mods = HubSettings.Mods;
		if (mods.Count == 0)
		{
			return;
		}
		mod = Mathf.Clamp(mod, 0, mods.Count - 1);
		List<List<object[]>> list = mods.Select((object[] m) => ((Func<List<object[]>>)m[2])()).ToList();
		category = Mathf.Clamp(category, 0, Mathf.Max(0, list[mod].Count - 1));
		string[] array = Words();
		for (int num = 0; num < mods.Count; num++)
		{
			int at = num;
			RectTransform list2 = Fold(side, (string)mods[num][1], 28f, underline: false, OpenMods, (string)mods[num][0], 2f, out var fold);
			for (int num2 = 0; num2 < list[num].Count; num2++)
			{
				int which = num2;
				Choice(list2, (string)list[num][num2][0], array.Length == 0 && num == mod && num2 == category, () =>
				{
					mod = at;
					category = which;
					search.SetTextWithoutNotify("");
					options.anchoredPosition = Vector2.zero;
					Show();
				});
			}
			fold.Snap();
		}
		if (array.Length != 0)
		{
			Found(list, array);
		}
		else
		{
			if (list[mod].Count == 0)
			{
				return;
			}
			Heading((string)list[mod][category][0]);
			RectTransform rectTransform = options;
			HubFold fold2 = null;
			foreach (object item in (List<object>)list[mod][category][1])
			{
				if (item is string text)
				{
					fold2?.Snap();
					rectTransform = Fold(options, text, 34f, underline: true, OpenSections, (string)mods[mod][0] + "/" + (string)list[mod][category][0] + "/" + text, 4f, out fold2);
				}
				else if (item is ConfigEntryBase entry)
				{
					Add(rectTransform, entry, mods[mod]);
				}
			}
			fold2?.Snap();
		}
	}

	private void Found(List<List<object[]>> all, string[] words)
	{
		List<object[]> mods = HubSettings.Mods;
		bool flag = false;
		for (int i = 0; i < mods.Count; i++)
		{
			foreach (object[] item in all[i])
			{
				string text = "";
				bool flag2 = false;
				foreach (object item2 in (List<object>)item[1])
				{
					if (item2 is string text2)
					{
						text = text2;
					}
					else
					{
						if (!(item2 is ConfigEntryBase configEntryBase))
						{
							continue;
						}
						string hay = (configEntryBase.Definition.Key + " " + configEntryBase.Description?.Description + " " + (string)item[0] + " " + text).ToLowerInvariant();
						if ((string)mods[i][0] == ImmersiveTrader.Plugin.ModGuid && Tr.Chinese)
							hay += " " + SettingText.Name(configEntryBase) + " " + Tr.T(configEntryBase.Description?.Description) +
								" " + SettingText.Section((string)item[0]) + " " + SettingText.Section(text);
						if (words.All((string w) => hay.Contains(w)))
						{
							if (!flag2)
							{
								Heading((mods.Count > 1) ? (Tr.T((string)mods[i][1]) + ": " + SettingText.Section((string)item[0])) : ((string)item[0]));
							}
							flag2 = (flag = true);
							Add(options, configEntryBase, mods[i]);
						}
					}
				}
			}
		}
		if (!flag)
		{
			Heading("No settings match.");
		}
	}

	private void Add(RectTransform into, ConfigEntryBase entry, object[] owner)
	{
		owners[entry] = owner;
		try
		{
			Row(into, entry, owner);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Hypnogoogic Mods: the option " + entry.Definition.Key + ": " + ex.Message);
		}
	}

	private RectTransform Mark(RectTransform parent, float size, out float right, out float down)
	{
		RectTransform rectTransform;
		if (arrow != null)
		{
			Image image = NewRect("Arrow", parent).gameObject.AddComponent<Image>();
			image.sprite = arrow;
			image.preserveAspect = true;
			image.color = orange.colour;
			image.raycastTarget = false;
			rectTransform = image.rectTransform;
			right = 90f;
			down = 0f;
		}
		else
		{
			TMP_Text tMP_Text = Label(parent, ">", size, orange);
			tMP_Text.alignment = TextAlignmentOptions.Center;
			rectTransform = tMP_Text.rectTransform;
			right = 0f;
			down = -90f;
		}
		RectTransform rectTransform2 = rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 0.5f));
		rectTransform2.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(size, size);
		rectTransform.anchoredPosition = new Vector2(8f, 0f);
		return rectTransform;
	}

	private static void Clickable(RectTransform line, TMP_Text label, Action click)
	{
		line.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
		Button button = line.gameObject.AddComponent<Button>();
		button.targetGraphic = label;
		ColorBlock colors = button.colors;
		Color normalColor = (colors.selectedColor = Color.white);
		colors.normalColor = normalColor;
		normalColor = (colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f));
		colors.highlightedColor = normalColor;
		colors.colorMultiplier = 1f;
		button.colors = colors;
		button.onClick.AddListener(() =>
		{
			click();
		});
	}

	private RectTransform Fold(RectTransform list, string title, float height, bool underline, HashSet<string> open, string key, float spacing, out HubFold fold)
	{
		RectTransform rectTransform = NewRect("Fold " + title, list);
		Height(rectTransform, height);
		RectTransform mark = Mark(rectTransform, 12f, out var right, out var down);
		TMP_Text tMP_Text = Label(rectTransform, title, 14f, orange);
		Stretch(tMP_Text.rectTransform);
		tMP_Text.rectTransform.offsetMin = new Vector2(20f, 0f);
		Vector2 anchorMin;
		if (underline)
		{
			RectTransform rectTransform2 = NewRect("Rule", rectTransform);
			Vector2 vector = (rectTransform2.pivot = Vector2.zero);
			anchorMin = (rectTransform2.anchorMax = vector);
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.sizeDelta = new Vector2(300f, 1f);
			rectTransform2.anchoredPosition = Vector2.zero;
			Fill(rectTransform2, Rule);
		}
		RectTransform rectTransform3 = NewRect("Folded " + title, list);
		LayoutElement body = rectTransform3.gameObject.AddComponent<LayoutElement>();
		rectTransform3.gameObject.AddComponent<RectMask2D>();
		CanvasGroup fade = rectTransform3.gameObject.AddComponent<CanvasGroup>();
		RectTransform rectTransform4 = NewRect("Rows", rectTransform3);
		rectTransform4.anchorMin = new Vector2(0f, 1f);
		rectTransform4.anchorMax = new Vector2(1f, 1f);
		rectTransform4.pivot = new Vector2(0.5f, 1f);
		anchorMin = (rectTransform4.offsetMax = Vector2.zero);
		rectTransform4.offsetMin = anchorMin;
		VerticalLayoutGroup verticalLayoutGroup = rectTransform4.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = spacing;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		rectTransform4.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		HubFold hubFold = new HubFold
		{
			open = open,
			key = key,
			rows = rectTransform4,
			body = body,
			fade = fade,
			mark = mark,
			shut = right,
			wide = down
		};
		folds.Add(hubFold);
		Clickable(rectTransform, tMP_Text, hubFold.Toggle);
		fold = hubFold;
		return rectTransform4;
	}

	private void Choice(RectTransform list, string title, bool chosen, Action click)
	{
		RectTransform rectTransform = NewRect("Side " + title, list);
		Height(rectTransform, 30f);
		if (chosen)
		{
			Mark(rectTransform, 10f, out var right, out var _).localRotation = Quaternion.Euler(0f, 0f, right);
		}
		TMP_Text tMP_Text = Label(rectTransform, title, 16f, chosen ? orange : white);
		Stretch(tMP_Text.rectTransform);
		tMP_Text.rectTransform.offsetMin = new Vector2(20f, 0f);
		Clickable(rectTransform, tMP_Text, click);
	}

	private void Heading(string text)
	{
		RectTransform rectTransform = NewRect("Heading", options);
		Height(rectTransform, 40f);
		Stretch(Label(rectTransform, text, 24f, orange).rectTransform);
	}

	private void Row(RectTransform list, ConfigEntryBase entry, object[] owner)
	{
		bool num = (owner[3] as Func<ConfigEntryBase, bool>)?.Invoke(entry) ?? false;
		bool trader = (string)owner[0] == ImmersiveTrader.Plugin.ModGuid;
		string text = entry.Description?.Description ?? "";
		if (trader) text = Tr.T(text);
		string text2 = (owner[4] as Func<ConfigEntryBase, string>)?.Invoke(entry);
		if (!string.IsNullOrEmpty(text2))
		{
			if (trader) text2 = Tr.T(text2);
			text = ((text.Length > 0) ? (text + " " + text2) : text2);
		}
		RectTransform rectTransform = NewRect("Row " + entry.Definition.Key, list);
		TMP_Text tMP_Text = Label(rectTransform, trader ? SettingText.Name(entry) : entry.Definition.Key, 15f, orange);
		RectTransform rectTransform2 = tMP_Text.rectTransform;
		rectTransform2.anchorMin = new Vector2(0f, 1f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(0f, 1f);
		rectTransform2.offsetMin = new Vector2(0f, -28f);
		rectTransform2.offsetMax = new Vector2(-274f, -6f);
		TMP_Text tMP_Text2 = Label(rectTransform, text, 12f, white);
		tMP_Text2.fontStyle = FontStyles.Normal;
		tMP_Text2.alpha = 0.7f;
		tMP_Text2.textWrappingMode = TextWrappingModes.Normal;
		tMP_Text2.alignment = TextAlignmentOptions.TopLeft;
		RectTransform rectTransform3 = tMP_Text2.rectTransform;
		rectTransform3.anchorMin = Vector2.zero;
		rectTransform3.anchorMax = Vector2.one;
		rectTransform3.offsetMin = new Vector2(0f, 6f);
		rectTransform3.offsetMax = new Vector2(-274f, -28f);
		float width = ((RectTransform)transform).rect.width;
		width = Mathf.Max(200f, ((width > 10f) ? width : 920f) - 244f - 16f - 260f - 14f);
		Height(rectTransform, Mathf.Max(52f, 34f + ((text.Length > 0) ? tMP_Text2.GetPreferredValues(text, width, 0f).y : 0f)));
		RectTransform rectTransform4 = NewRect("Control", rectTransform);
		Vector2 vector = (rectTransform4.pivot = new Vector2(1f, 0.5f));
		Vector2 anchorMin = (rectTransform4.anchorMax = vector);
		rectTransform4.anchorMin = anchorMin;
		rectTransform4.sizeDelta = new Vector2(260f, 46f);
		rectTransform4.anchoredPosition = Vector2.zero;
		Control(entry, rectTransform4);
		if (num)
		{
			CanvasGroup canvasGroup = rectTransform4.gameObject.AddComponent<CanvasGroup>();
			canvasGroup.alpha = 0.45f;
			canvasGroup.interactable = false;
			float alpha = (tMP_Text2.alpha = 0.45f);
			tMP_Text.alpha = alpha;
		}
	}

	private object Current(ConfigEntryBase entry)
	{
		if (!pending.TryGetValue(entry, out var value))
		{
			return entry.BoxedValue;
		}
		return value;
	}

	private void Stage(ConfigEntryBase entry, object value)
	{
		if (object.Equals(value, entry.BoxedValue))
		{
			pending.Remove(entry);
		}
		else
		{
			pending[entry] = value;
		}
	}

	private static bool Range(ConfigEntryBase entry, out float min, out float max)
	{
		min = (max = 0f);
		AcceptableValueBase acceptableValueBase = entry.Description?.AcceptableValues;
		if (acceptableValueBase == null || !acceptableValueBase.GetType().Name.StartsWith("AcceptableValueRange", StringComparison.Ordinal))
		{
			return false;
		}
		min = Convert.ToSingle(AccessTools.Property(acceptableValueBase.GetType(), "MinValue").GetValue(acceptableValueBase, null), CultureInfo.InvariantCulture);
		max = Convert.ToSingle(AccessTools.Property(acceptableValueBase.GetType(), "MaxValue").GetValue(acceptableValueBase, null), CultureInfo.InvariantCulture);
		return true;
	}

	private void Control(ConfigEntryBase entry, RectTransform host)
	{
		Type settingType = entry.SettingType;
		if (settingType == typeof(bool))
		{
			if (toggle != null)
			{
				Check(entry, host);
				return;
			}
			Steps(entry, host, new object[2] { false, true });
			return;
		}
		if (settingType == typeof(KeyCode) || settingType == typeof(KeyboardShortcut))
		{
			KeyButton(entry, host);
			return;
		}
		if (settingType.IsEnum)
		{
			Steps(entry, host, Enum.GetValues(settingType).Cast<object>().ToArray());
			return;
		}
		AcceptableValueBase acceptableValueBase = entry.Description?.AcceptableValues;
		if (acceptableValueBase != null && acceptableValueBase.GetType().Name.StartsWith("AcceptableValueList", StringComparison.Ordinal) && AccessTools.Property(acceptableValueBase.GetType(), "AcceptableValues")?.GetValue(acceptableValueBase, null) is Array source)
		{
			Steps(entry, host, source.Cast<object>().ToArray());
			return;
		}
		bool flag = settingType == typeof(int) || settingType == typeof(float) || settingType == typeof(double);
		if (flag && slider != null && Range(entry, out var min, out var max) && max - min <= 200f)
		{
			Bar(entry, host, min, max);
		}
		else
		{
			Field(entry, host, flag);
		}
	}

	private static GameObject Copy(GameObject model, RectTransform host)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(model, host);
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = gameObject.transform.GetChild(num);
			if (child.GetComponentInChildren<TMP_Text>(includeInactive: true) != null)
			{
				UnityEngine.Object.DestroyImmediate(child.gameObject);
			}
		}
		HubSettings.Clean(gameObject);
		gameObject.SetActive(value: true);
		return gameObject;
	}

	private static void Right(RectTransform r, float width, float height, float from = 0f)
	{
		Vector2 vector = (r.pivot = new Vector2(1f, 0.5f));
		Vector2 anchorMin = (r.anchorMax = vector);
		r.anchorMin = anchorMin;
		r.sizeDelta = new Vector2(width, height);
		r.anchoredPosition = new Vector2(0f - from, 0f);
	}

	private void Check(ConfigEntryBase entry, RectTransform host)
	{
		Vector2 size = ((RectTransform)toggle.transform).rect.size;
		Toggle component = Copy(toggle.gameObject, host).GetComponent<Toggle>();
		component.group = null;
		component.onValueChanged = new Toggle.ToggleEvent();
		Right((RectTransform)component.transform, (size.x > 4f) ? Mathf.Min(size.x, 60f) : 20f, (size.y > 4f) ? Mathf.Min(size.y, 40f) : 20f, 4f);
		component.interactable = true;
		component.SetIsOnWithoutNotify((bool)Current(entry));
		component.onValueChanged.AddListener((bool v) =>
		{
			Stage(entry, v);
		});
	}

	private void Bar(ConfigEntryBase entry, RectTransform host, float min, float max)
	{
		Slider bar = Copy(slider.gameObject, host).GetComponent<Slider>();
		bar.onValueChanged = new Slider.SliderEvent();
		Right((RectTransform)bar.transform, 200f, 20f, 60f);
		RectTransform rectTransform = NewRect("Box", host);
		Right(rectTransform, 54f, 30f);
		TMP_InputField value = Input(rectTransform, null);
		bool whole = entry.SettingType == typeof(int);
		bar.direction = Slider.Direction.LeftToRight;
		bar.wholeNumbers = whole;
		bar.minValue = min;
		bar.maxValue = max;
		bar.interactable = true;
		bar.SetValueWithoutNotify(Convert.ToSingle(Current(entry), CultureInfo.InvariantCulture));
		value.SetTextWithoutNotify(Shown());
		bar.onValueChanged.AddListener((float x) =>
		{
			Take(x);
			value.SetTextWithoutNotify(Shown());
		});
		value.onEndEdit.AddListener((string typed) =>
		{
			if (float.TryParse(typed.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !float.IsNaN(result) && (!whole || result == Mathf.Floor(result)))
			{
				Take(Mathf.Clamp(result, min, max));
				bar.SetValueWithoutNotify(Convert.ToSingle(Current(entry), CultureInfo.InvariantCulture));
			}
			value.SetTextWithoutNotify(Shown());
		});
		string Shown()
		{
			return Convert.ToSingle(Current(entry), CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture);
		}
		void Take(float x)
		{
			float num = (whole ? Mathf.Round(x) : ((float)Math.Round(x, 2)));
			Stage(entry, Convert.ChangeType(num, entry.SettingType, CultureInfo.InvariantCulture));
		}
	}

	private void Steps(ConfigEntryBase entry, RectTransform host, object[] values)
	{
		TMP_Text text = null;
		if (stepper == null)
		{
			Button button = MakeButton(host, Shown(), () =>
			{
				Step(1);
			});
			Right((RectTransform)button.transform, 260f, 40f);
			text = button.GetComponentInChildren<TMP_Text>(includeInactive: true);
			return;
		}
		Transform go = UnityEngine.Object.Instantiate(stepper.gameObject, host).transform;
		HubSettings.Clean(go.gameObject);
		go.gameObject.SetActive(value: true);
		Right((RectTransform)go, 260f, 46f);
		text = go.Find("Value").GetComponentInChildren<TMP_Text>(includeInactive: true);
		text.fontSizeMax = text.fontSize;
		text.fontSizeMin = 10f;
		text.enableAutoSizing = true;
		text.textWrappingMode = TextWrappingModes.NoWrap;
		text.text = Shown();
		Arrow("Left", -1);
		Arrow("Right", 1);
		void Arrow(string name, int by)
		{
			Button component = go.Find(name).GetComponent<Button>();
			component.onClick = new Button.ButtonClickedEvent();
			component.interactable = true;
			component.onClick.AddListener(() =>
			{
				Step(by);
			});
		}
		string Shown()
		{
			object obj = Current(entry);
			if (!(obj is bool))
			{
				return SettingText.Value(entry, Convert.ToString(obj, CultureInfo.InvariantCulture));
			}
			if (!(bool)obj)
			{
				return Tr.T("Off");
			}
			return Tr.T("On");
		}
		void Step(int by)
		{
			int num = Array.IndexOf(values, Current(entry));
			Stage(entry, values[((num + by) % values.Length + values.Length) % values.Length]);
			if (text != null)
			{
				text.text = Shown();
			}
		}
	}

	private TMP_InputField Input(RectTransform host, string hint)
	{
		RectTransform rectTransform = NewRect("Field", host);
		Stretch(rectTransform);
		rectTransform.gameObject.SetActive(value: false);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Dark;
		RectTransform rectTransform2 = NewRect("Area", rectTransform);
		Stretch(rectTransform2);
		rectTransform2.offsetMin = new Vector2(8f, 2f);
		rectTransform2.offsetMax = new Vector2(-8f, -2f);
		rectTransform2.gameObject.AddComponent<RectMask2D>();
		TMP_Text tMP_Text = null;
		if (hint != null)
		{
			tMP_Text = Label(rectTransform2, hint, 14f, white);
			tMP_Text.fontStyle = FontStyles.Italic;
			tMP_Text.alpha = 0.5f;
			Stretch(tMP_Text.rectTransform);
		}
		TMP_Text tMP_Text2 = Label(rectTransform2, "", 16f, white);
		Stretch(tMP_Text2.rectTransform);
		tMP_Text2.richText = false;
		tMP_Text2.overflowMode = TextOverflowModes.Overflow;
		TMP_InputField tMP_InputField = rectTransform.gameObject.AddComponent<TMP_InputField>();
		tMP_InputField.textViewport = rectTransform2;
		tMP_InputField.textComponent = (TextMeshProUGUI)tMP_Text2;
		tMP_InputField.placeholder = tMP_Text;
		tMP_InputField.targetGraphic = image;
		tMP_InputField.lineType = TMP_InputField.LineType.SingleLine;
		tMP_InputField.customCaretColor = true;
		tMP_InputField.caretColor = white.colour;
		if (tMP_Text2.font != null)
		{
			tMP_InputField.fontAsset = tMP_Text2.font;
		}
		tMP_InputField.pointSize = 16f;
		rectTransform.gameObject.SetActive(value: true);
		return tMP_InputField;
	}

	private void Field(ConfigEntryBase entry, RectTransform host, bool narrow)
	{
		RectTransform rectTransform = NewRect("Box", host);
		Right(rectTransform, narrow ? 100f : 260f, 30f);
		TMP_InputField input = Input(rectTransform, null);
		Type type = entry.SettingType;
		input.SetTextWithoutNotify(Shown());
		input.onEndEdit.AddListener((string typed) =>
		{
			try
			{
				object value = ((type == typeof(string)) ? typed : TomlTypeConverter.ConvertToValue((type == typeof(float) || type == typeof(double)) ? typed.Trim().Replace(',', '.') : typed.Trim(), type));
				AcceptableValueBase acceptableValueBase = entry.Description?.AcceptableValues;
				if (acceptableValueBase != null)
				{
					value = acceptableValueBase.Clamp(value);
				}
				Stage(entry, value);
			}
			catch (Exception)
			{
			}
			input.SetTextWithoutNotify(Shown());
		});
		string Shown()
		{
			if (!(type == typeof(string)))
			{
				return TomlTypeConverter.ConvertToString(Current(entry), type);
			}
			return ((string)Current(entry)) ?? "";
		}
	}

	private static string KeyName(object value)
	{
		string text;
		if (value is KeyboardShortcut keyboardShortcut)
		{
			text = ((keyboardShortcut.MainKey == KeyCode.None) ? "None" : keyboardShortcut.ToString());
		}
		else
		{
			text = Convert.ToString(value);
		}
		if (!string.IsNullOrEmpty(text))
		{
			return Tr.T(text);
		}
		return Tr.T("None");
	}

	private void KeyButton(ConfigEntryBase entry, RectTransform host)
	{
		Button b = null;
		b = MakeButton(host, KeyName(Current(entry)), () =>
		{
			if (capturing == null)
			{
				capturing = entry;
				capturingText = b.GetComponentInChildren<TMP_Text>(includeInactive: true);
				captureFrame = Time.frameCount;
				releaseFrame = 0;
				HubSettings.SetText(b.gameObject, "press a key (Del = none)");
				if (Settings.instance != null)
				{
					Settings.instance.BlockNavigation(block: true);
				}
			}
		});
		Right((RectTransform)b.transform, 260f, 40f);
	}

	private void Typing()
	{
		GameObject gameObject = ((EventSystem.current != null) ? EventSystem.current.currentSelectedGameObject : null);
		TMP_InputField tMP_InputField = ((gameObject != null && gameObject.transform.IsChildOf(transform)) ? gameObject.GetComponent<TMP_InputField>() : null);
		bool flag = tMP_InputField != null && tMP_InputField.isFocused;
		if (flag && muted == null)
		{
			muted = ((Settings.instance != null) ? Settings.instance.GetComponentInChildren<TabHandler>() : null);
			if (!(muted == null))
			{
				mutedKeys = muted.m_keybaordInput;
				mutedTab = muted.m_tabKeyInput;
				muted.m_keybaordInput = (muted.m_tabKeyInput = false);
			}
		}
		else if (!flag)
		{
			Unmute();
		}
	}

	private void Unmute()
	{
		if (!(muted == null))
		{
			muted.m_keybaordInput = mutedKeys;
			muted.m_tabKeyInput = mutedTab;
			muted = null;
		}
	}

	private void Update()
	{
		foreach (HubFold fold in folds)
		{
			fold.Tick();
		}
		Typing();
		if (releaseFrame > 0 && Time.frameCount > releaseFrame)
		{
			releaseFrame = 0;
			if (Settings.instance != null)
			{
				Settings.instance.BlockNavigation(block: false);
			}
		}
		if (capturing == null || Time.frameCount <= captureFrame)
		{
			return;
		}
		foreach (KeyCode value in Enum.GetValues(typeof(KeyCode)))
		{
			if (value == KeyCode.None || value == KeyCode.Mouse0 || value == KeyCode.Mouse1 || value >= KeyCode.JoystickButton0)
			{
				continue;
			}
			bool keyDown;
			try
			{
				keyDown = ZInput.GetKeyDown(value, logWarning: false);
			}
			catch (Exception)
			{
				continue;
			}
			if (!keyDown)
			{
				continue;
			}
			if (value != KeyCode.Escape)
			{
				KeyCode keyCode2 = ((value != KeyCode.Delete && value != KeyCode.Backspace) ? value : KeyCode.None);
				if (capturing.SettingType == typeof(KeyCode))
				{
					Stage(capturing, keyCode2);
				}
				else
				{
					Stage(capturing, (keyCode2 == KeyCode.None) ? KeyboardShortcut.Empty : new KeyboardShortcut(keyCode2));
				}
			}
			if (capturingText != null)
			{
				capturingText.text = KeyName(Current(capturing));
			}
			capturing = null;
			releaseFrame = Time.frameCount + 1;
			break;
		}
	}

	private void OnDisable()
	{
		Unmute();
		if (capturing != null || releaseFrame != 0)
		{
			capturing = null;
			releaseFrame = 0;
			if (Settings.instance != null)
			{
				Settings.instance.BlockNavigation(block: false);
			}
		}
	}

	private static RectTransform NewRect(string name, Transform parent)
	{
		RectTransform component = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
		component.SetParent(parent, worldPositionStays: false);
		return component;
	}

	private static void Stretch(RectTransform r)
	{
		r.anchorMin = Vector2.zero;
		r.anchorMax = Vector2.one;
		Vector2 offsetMin = (r.offsetMax = Vector2.zero);
		r.offsetMin = offsetMin;
	}

	private static void Fill(RectTransform r, Color colour)
	{
		Image image = r.gameObject.AddComponent<Image>();
		image.color = colour;
		image.raycastTarget = false;
	}

	private static void Height(RectTransform r, float height)
	{
		LayoutElement layoutElement = r.gameObject.AddComponent<LayoutElement>();
		float preferredHeight = (layoutElement.minHeight = height);
		layoutElement.preferredHeight = preferredHeight;
	}

	private TMP_Text Label(Transform parent, string text, float size, HubText look)
	{
		GameObject gameObject = NewRect("Text", parent).gameObject;
		gameObject.SetActive(value: false);
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		if (look.font != null)
		{
			textMeshProUGUI.font = look.font;
		}
		textMeshProUGUI.text = SettingText.Section(text);
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.color = look.colour;
		textMeshProUGUI.fontStyle = look.style;
		textMeshProUGUI.alignment = TextAlignmentOptions.MidlineLeft;
		textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
		textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
		textMeshProUGUI.raycastTarget = false;
		gameObject.SetActive(value: true);
		if (look.material != null)
		{
			textMeshProUGUI.fontSharedMaterial = look.material;
		}
		return textMeshProUGUI;
	}

	private Button MakeButton(Transform parent, string title, Action click)
	{
		Button component = UnityEngine.Object.Instantiate(button.gameObject, parent).GetComponent<Button>();
		component.name = "HypnoButton";
		HubSettings.Clean(component.gameObject);
		component.gameObject.SetActive(value: true);
		component.onClick = new Button.ButtonClickedEvent();
		component.interactable = true;
		HubSettings.SetText(component.gameObject, title);
		TMP_Text[] componentsInChildren = component.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text obj in componentsInChildren)
		{
			obj.textWrappingMode = TextWrappingModes.NoWrap;
			obj.enableAutoSizing = true;
			obj.fontSizeMax = 16f;
			obj.fontSizeMin = 10f;
		}
		component.onClick.AddListener(() =>
		{
			click();
		});
		return component;
	}
}
