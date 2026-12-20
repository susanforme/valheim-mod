using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using EpicLoot_UnityLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal sealed class RowBinder
{
	private sealed class BoundRow
	{
		internal Binding Binding;

		internal GameObject Root;

		internal CanvasGroup Group;

		internal Action Sync;

		internal bool ReadOnly;
	}

	private sealed class ClonedList
	{
		private readonly Transform template;

		private readonly List<GameObject> clones = new List<GameObject>();

		private string built;

		internal ClonedList(Transform template)
		{
			this.template = template;
			template.gameObject.SetActive(value: false);
		}

		internal bool Rebuild<T>(IList<T> entries, string signature, Action<Transform, T> bind, GameObject styleRoot)
		{
			if (signature == built)
			{
				return false;
			}
			if (FocusIsInside(template.parent))
			{
				return false;
			}
			built = signature;
			foreach (GameObject clone in clones)
			{
				if (clone != null)
				{
					UnityEngine.Object.Destroy(clone);
				}
			}
			clones.Clear();
			foreach (T entry in entries)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(template.gameObject, template.parent, worldPositionStays: false);
				gameObject.name = template.name;
				gameObject.SetActive(value: true);
				clones.Add(gameObject);
				bind(gameObject.transform, entry);
			}
			QuickConfigStyle.Apply(styleRoot);
			return true;
		}
	}

	private sealed class WeightListView
	{
		private const float NewEntryWeight = 10f;

		private readonly ClonedList list;

		private readonly Button add;

		private readonly TMP_Text total;

		private readonly GameObject styleRoot;

		private List<Action> refreshers = new List<Action>();

		private List<WeightEntry> entries;

		private int minCount;

		private int maxCount;

		private Action commit;

		private WeightListView(Transform container, Transform template, GameObject styleRoot)
		{
			list = new ClonedList(template);
			this.styleRoot = styleRoot;
			Transform root = QuickConfigUi.FindChild(container, "Head") ?? container;
			add = QuickConfigUi.FindComponent<Button>(root, "Add");
			total = QuickConfigUi.TextAt(root, "Total");
			if (add != null)
			{
				QuickConfigUi.Wire(add, OnAdd);
			}
		}

		internal static WeightListView Find(Transform row, string name)
		{
			Transform transform = QuickConfigUi.FindChild(row, name);
			if (transform == null)
			{
				return null;
			}
			ScrollRect scrollRect = QuickConfigUi.FindComponent<ScrollRect>(transform, "Items");
			Transform transform2 = ((scrollRect != null && scrollRect.content != null) ? scrollRect.content : QuickConfigUi.FindChild(transform, "Items"));
			Transform transform3 = ((transform2 != null) ? QuickConfigUi.FindChild(transform2, "Item") : null);
			if (!(transform3 != null))
			{
				return null;
			}
			return new WeightListView(transform, transform3, row.gameObject);
		}

		internal void Show(List<WeightEntry> shown, IList<string> keyNames, int min, int max, Action onCommit)
		{
			entries = shown ?? new List<WeightEntry>();
			minCount = min;
			maxCount = max;
			commit = onCommit;
			if (add != null)
			{
				add.gameObject.SetActive(keyNames == null);
			}
			List<WeightEntry> owner = entries;
			string signature = RuntimeHelpers.GetHashCode(owner) + "|" + string.Join(",", owner.Select((WeightEntry entry) => entry.Count));
			List<Action> built = new List<Action>();
			if (list.Rebuild(owner, signature, (Transform clone, WeightEntry entry) =>
			{
				built.Add(BindItem(clone, entry, owner, keyNames));
			}, styleRoot))
			{
				refreshers = built;
			}
			foreach (Action refresher in refreshers)
			{
				refresher();
			}
			if (total != null)
			{
				total.text = WeightTable.TotalWarning(owner) ?? "";
			}
		}

		private Action BindItem(Transform clone, WeightEntry entry, List<WeightEntry> owner, IList<string> keyNames)
		{
			bool flag = keyNames == null;
			TMP_Text tMP_Text = QuickConfigUi.TextAt(clone, "Name");
			TMP_InputField count = QuickConfigUi.FindComponent<TMP_InputField>(clone, "Count");
			Slider slider = QuickConfigUi.FindComponent<Slider>(clone, "Slider");
			TMP_InputField value = QuickConfigUi.FindComponent<TMP_InputField>(clone, "Value");
			Button button = QuickConfigUi.FindComponent<Button>(clone, "Remove");
			if (tMP_Text != null)
			{
				tMP_Text.gameObject.SetActive(!flag);
				tMP_Text.text = ((!flag && entry.Count >= 0 && entry.Count < keyNames.Count) ? keyNames[entry.Count] : "");
			}
			if (count != null)
			{
				count.gameObject.SetActive(flag);
				count.contentType = TMP_InputField.ContentType.IntegerNumber;
				count.onEndEdit.RemoveAllListeners();
				count.onEndEdit.AddListener((string text) =>
				{
					entry.Count = Mathf.Clamp(QuickConfigBindings.ToInt(text, entry.Count), minCount, maxCount);
					commit?.Invoke();
				});
			}
			if (slider != null)
			{
				slider.maxValue = 100f;
				slider.minValue = 0f;
				slider.wholeNumbers = true;
				slider.onValueChanged.RemoveAllListeners();
				slider.onValueChanged.AddListener((float weight) =>
				{
					entry.Weight = weight;
					commit?.Invoke();
				});
			}
			if (value != null)
			{
				value.contentType = TMP_InputField.ContentType.IntegerNumber;
				value.onEndEdit.RemoveAllListeners();
				value.onEndEdit.AddListener((string text) =>
				{
					entry.Weight = Mathf.Clamp(QuickConfigBindings.ToInt(text, Mathf.RoundToInt(entry.Weight)), 0, 100);
					commit?.Invoke();
				});
			}
			if (button != null)
			{
				button.gameObject.SetActive(flag);
				QuickConfigUi.Wire(button, () =>
				{
					owner.Remove(entry);
					commit?.Invoke();
				});
			}
			return () =>
			{
				if (slider != null)
				{
					slider.SetValueWithoutNotify(entry.Weight);
				}
				if (value != null && !value.isFocused)
				{
					value.SetTextWithoutNotify(entry.Weight.ToString("0.#", CultureInfo.InvariantCulture));
				}
				if (count != null && !count.isFocused)
				{
					count.SetTextWithoutNotify(entry.Count.ToString(CultureInfo.InvariantCulture));
				}
			};
		}

		private void OnAdd()
		{
			if (entries == null)
			{
				return;
			}
			int next = WeightTable.NextFreeCount(entries, minCount, maxCount);
			if (next >= 0)
			{
				int num = entries.FindIndex((WeightEntry entry) => entry.Count > next);
				entries.Insert((num < 0) ? entries.Count : num, new WeightEntry
				{
					Count = next,
					Weight = 10f
				});
				commit?.Invoke();
			}
		}
	}

	private static readonly string[] ContainerNames = new string[3] { "Column", "Left", "Right" };

	private static readonly HashSet<string> warned = new HashSet<string>(StringComparer.Ordinal);

	private readonly GameObject page;

	private readonly StagedConfig staged;

	private readonly Action<string> onEdited;

	private readonly List<BoundRow> rows = new List<BoundRow>();

	private const string GroupPrefix = "Row_Group";

	internal bool HasReadOnlyRows { get; private set; }

	internal List<string> ResettableKeys()
	{
		List<string> list = new List<string>();
		foreach (BoundRow row in rows)
		{
			Binding binding = row.Binding;
			if (!row.ReadOnly && binding.Kind != BindingKind.Action && binding.Kind != BindingKind.Readout)
			{
				list.Add(binding.Key);
				if (binding.IconKey != null)
				{
					list.Add(binding.IconKey);
				}
			}
		}
		return list;
	}

	internal RowBinder(GameObject page, StagedConfig staged, Action<string> onEdited)
	{
		this.page = page;
		this.staged = staged;
		this.onEdited = onEdited;
	}

	internal void Bind()
	{
		if (page == null)
		{
			return;
		}
		QuickConfigUi.LocalizeTexts(page);
		foreach (Transform item in RowContainers(page.transform))
		{
			foreach (Transform item2 in ChildrenOf(item))
			{
				if (item2.name.StartsWith("Row_Group", StringComparison.Ordinal))
				{
					foreach (Transform item3 in ChildrenOf(item2))
					{
						BindRow(item3.gameObject);
					}
				}
				else
				{
					BindRow(item2.gameObject);
				}
			}
		}
	}

	private static List<Transform> ChildrenOf(Transform parent)
	{
		List<Transform> list = new List<Transform>();
		foreach (Transform item in parent)
		{
			list.Add(item);
		}
		return list;
	}

	internal void Refresh()
	{
		foreach (BoundRow row in rows)
		{
			if (row.Root == null)
			{
				continue;
			}
			Binding binding = row.Binding;
			bool flag = binding.IsVisible(staged) && (binding.Scope != BindingScope.Json || staged.IsAvailable(binding.Key));
			if (row.Root.activeSelf != flag)
			{
				row.Root.SetActive(flag);
			}
			if (flag)
			{
				bool flag2 = !row.ReadOnly && binding.IsEnabled(staged);
				if (row.Group != null)
				{
					row.Group.interactable = flag2;
					row.Group.alpha = (flag2 ? 1f : 0.55f);
				}
				try
				{
					row.Sync?.Invoke();
				}
				catch (Exception ex)
				{
					EpicLoot.LogWarning("Quick Configure could not refresh row '" + binding.Key + "': " + ex.Message);
				}
			}
		}
	}

	private static IEnumerable<Transform> RowContainers(Transform pageRoot)
	{
		List<Transform> list = new List<Transform>();
		string[] containerNames = ContainerNames;
		foreach (string name in containerNames)
		{
			Transform transform = QuickConfigUi.FindChild(pageRoot, name);
			if (transform != null)
			{
				list.Add(ContentOf(transform));
			}
		}
		if (list.Count == 0)
		{
			list.Add(pageRoot);
		}
		return list;
	}

	private static Transform ContentOf(Transform column)
	{
		ScrollRect component = column.GetComponent<ScrollRect>();
		if (component == null)
		{
			foreach (Transform item in column)
			{
				component = item.GetComponent<ScrollRect>();
				if (component != null)
				{
					break;
				}
			}
		}
		if (!(component != null) || !(component.content != null))
		{
			return column;
		}
		return component.content;
	}

	private void BindRow(GameObject root)
	{
		string name = root.name;
		Binding binding = QuickConfigBindings.Get(name);
		if (binding == null)
		{
			if (!string.IsNullOrEmpty(name) && !name.StartsWith("Row_", StringComparison.Ordinal))
			{
				if (warned.Add(name))
				{
					EpicLoot.LogWarningForce("Quick Configure page '" + page.name + "' has a row named '" + name + "' that matches no setting; the row is disabled.");
				}
				Disable(root);
			}
			return;
		}
		TMP_Text tMP_Text = QuickConfigUi.TextAt(root.transform, "Label");
		if (tMP_Text != null && binding.Kind != BindingKind.Action && string.IsNullOrWhiteSpace(tMP_Text.text) && !string.IsNullOrEmpty(binding.DisplayName))
		{
			tMP_Text.text = QuickConfigureTool.L(binding.DisplayName);
		}
		AttachTooltip(root, binding);
		BoundRow boundRow = new BoundRow
		{
			Binding = binding,
			Root = root,
			Group = (root.GetComponent<CanvasGroup>() ?? root.AddComponent<CanvasGroup>()),
			ReadOnly = (binding.EditsFiles && !QuickConfigBindings.CanEditFiles())
		};
		bool flag;
		try
		{
			flag = Wire(boundRow);
		}
		catch (Exception arg)
		{
			EpicLoot.LogWarningForce($"Quick Configure could not bind row '{name}': {arg}");
			flag = false;
		}
		if (!flag)
		{
			Disable(root);
			return;
		}
		if (boundRow.ReadOnly)
		{
			HasReadOnlyRows = true;
		}
		rows.Add(boundRow);
	}

	private static void AttachTooltip(GameObject root, Binding binding)
	{
		string text = TooltipOverride(root.transform) ?? binding.TooltipText();
		GameObject target = root;
		if (IsListKind(binding.Kind))
		{
			Transform transform = QuickConfigUi.FindChild(root.transform, "Head");
			if (transform != null)
			{
				target = transform.gameObject;
			}
		}
		QuickConfigTooltip.Attach(target, text);
	}

	private static bool IsListKind(BindingKind kind)
	{
		if (kind != BindingKind.BiomeCosts && kind != BindingKind.ItemCategories && kind != BindingKind.BiomeDrops && kind != BindingKind.EffectConfigs && kind != BindingKind.Bounties && kind != BindingKind.RarityCounts)
		{
			return kind == BindingKind.UpgradeCosts;
		}
		return true;
	}

	private static string TooltipOverride(Transform root)
	{
		TMP_Text tMP_Text = QuickConfigUi.TextAt(root, "Tooltip");
		if (tMP_Text == null || string.IsNullOrWhiteSpace(tMP_Text.text))
		{
			return null;
		}
		return QuickConfigureTool.L(tMP_Text.text);
	}

	private static void Disable(GameObject root)
	{
		CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>() ?? root.AddComponent<CanvasGroup>();
		canvasGroup.interactable = false;
		canvasGroup.alpha = 0.4f;
	}

	private bool Wire(BoundRow row)
	{
		switch (row.Binding.Kind)
		{
		case BindingKind.Bool:
			return WireToggle(row);
		case BindingKind.Float:
		case BindingKind.Int:
			return WireNumber(row);
		case BindingKind.Enum:
		case BindingKind.String:
		case BindingKind.Key:
			return WireChoice(row);
		case BindingKind.Flags:
			return WireFlags(row);
		case BindingKind.Color:
			return WireColor(row);
		case BindingKind.RarityCounts:
			return WireRarityCounts(row);
		case BindingKind.BiomeCosts:
			return WireBiomeCosts(row);
		case BindingKind.ItemCategories:
			return WireItemCategories(row);
		case BindingKind.BiomeDrops:
			return WireBiomeDrops(row);
		case BindingKind.EffectConfigs:
			return WireEffectConfigs(row);
		case BindingKind.Bounties:
			return WireBounties(row);
		case BindingKind.UpgradeCosts:
			return WireUpgradeCosts(row);
		case BindingKind.Action:
			return WireButton(row);
		case BindingKind.Readout:
			return WireReadout(row);
		default:
			return false;
		}
	}

	private bool MissingWidget(BoundRow row, string widget)
	{
		if (warned.Add(row.Binding.Key + "/" + widget))
		{
			EpicLoot.LogWarningForce("Quick Configure row '" + row.Binding.Key + "' has no '" + widget + "' child; the row is disabled.");
		}
		return false;
	}

	private void Edited(string message)
	{
		onEdited?.Invoke(message);
	}

	private bool WireToggle(BoundRow row)
	{
		Toggle toggle = QuickConfigUi.FindComponent<Toggle>(row.Root.transform, "Toggle");
		if (toggle == null)
		{
			return MissingWidget(row, "Toggle");
		}
		Binding binding = row.Binding;
		toggle.onValueChanged.RemoveAllListeners();
		toggle.onValueChanged.AddListener((bool value) =>
		{
			binding.Set(staged, value);
			Edited(null);
		});
		row.Sync = () =>
		{
			Toggle toggle2 = toggle;
			object obj = binding.Get(staged);
			bool flag = default;
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			toggle2.SetIsOnWithoutNotify((byte)((uint)num & (flag ? 1u : 0u)) != 0);
		};
		return true;
	}

	private bool WireNumber(BoundRow row)
	{
		Binding binding = row.Binding;
		Slider slider = QuickConfigUi.FindComponent<Slider>(row.Root.transform, "Slider");
		TMP_InputField value = QuickConfigUi.FindComponent<TMP_InputField>(row.Root.transform, "Value") ?? QuickConfigUi.FindComponent<TMP_InputField>(row.Root.transform, "Field");
		if (slider == null && value == null)
		{
			return MissingWidget(row, "Slider");
		}
		bool flag = binding.Kind == BindingKind.Int || (binding.Step >= 1f && Math.Abs((double)binding.Step - Math.Round(binding.Step)) < 9.999999747378752E-05);
		if (slider != null)
		{
			slider.maxValue = binding.Max;
			slider.minValue = binding.Min;
			slider.wholeNumbers = flag;
			slider.onValueChanged.RemoveAllListeners();
			slider.onValueChanged.AddListener((float v) =>
			{
				binding.Set(staged, v);
				Edited(null);
			});
		}
		if (value != null)
		{
			value.contentType = (flag ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.DecimalNumber);
			value.onEndEdit.RemoveAllListeners();
			value.onEndEdit.AddListener((string text) =>
			{
				binding.Set(staged, text);
				Edited(null);
			});
		}
		row.Sync = () =>
		{
			float num = Current(binding);
			if (slider != null)
			{
				slider.SetValueWithoutNotify(num);
			}
			if (value != null && !value.isFocused)
			{
				value.SetTextWithoutNotify(Format(binding, num));
			}
		};
		return true;
	}

	private float Current(Binding binding)
	{
		object obj = binding.Get(staged);
		if (!(obj is int num))
		{
			return QuickConfigBindings.ToFloat(obj, binding.Min);
		}
		return num;
	}

	private static string Format(Binding binding, float value)
	{
		if (binding.Kind != BindingKind.Int)
		{
			return QuickConfigBindings.FormatFloat(value, binding.Step);
		}
		return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
	}

	private bool WireChoice(BoundRow row)
	{
		Binding binding = row.Binding;
		Button button = QuickConfigUi.FindComponent<Button>(row.Root.transform, "Cycle");
		bool flag = false;
		if (button != null)
		{
			WireCycle(row, button, binding);
			flag = true;
		}
		if (WireFieldAndPick(row, binding))
		{
			flag = true;
		}
		if (!flag)
		{
			return MissingWidget(row, "Cycle/Field");
		}
		return true;
	}

	private void WireCycle(BoundRow row, Button cycle, Binding binding)
	{
		TMP_Text caption = QuickConfigUi.CaptionOf(cycle);
		QuickConfigUi.Wire(cycle, () =>
		{
			IList<string> list = binding.Options?.Invoke();
			if (list != null && list.Count != 0)
			{
				int num = OptionIndex(binding, list);
				SetOption(binding, list, (num + 1) % list.Count);
				Edited(null);
			}
		});
		row.Sync = (Action)Delegate.Combine(row.Sync, (Action)(() =>
		{
			if (!(caption == null))
			{
				IList<string> list = binding.Options?.Invoke();
				int num = ((list != null) ? OptionIndex(binding, list) : (-1));
				string text = ((num >= 0 && list != null) ? list[num] : (binding.Get(staged)?.ToString() ?? ""));
				caption.text = QuickConfigureTool.L(text);
			}
		}));
	}

	private int OptionIndex(Binding binding, IList<string> options)
	{
		if (binding.Kind == BindingKind.Int)
		{
			return Mathf.Clamp(QuickConfigBindings.ToInt(binding.Get(staged), 0), 0, options.Count - 1);
		}
		string b = (binding.Get(staged) as string) ?? "";
		for (int i = 0; i < options.Count; i++)
		{
			if (string.Equals(options[i], b, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return -1;
	}

	private void SetOption(Binding binding, IList<string> options, int index)
	{
		if (binding.Kind == BindingKind.Int)
		{
			binding.Set(staged, index);
		}
		else
		{
			binding.Set(staged, options[index]);
		}
	}

	private bool WireFieldAndPick(BoundRow row, Binding binding)
	{
		TMP_InputField field = QuickConfigUi.FindComponent<TMP_InputField>(row.Root.transform, "Field");
		if (field == null)
		{
			return false;
		}
		Button button = QuickConfigUi.FindComponent<Button>(row.Root.transform, "Pick");
		TMP_Text status = QuickConfigUi.TextAt(row.Root.transform, "Status");
		field.onEndEdit.RemoveAllListeners();
		field.onEndEdit.AddListener((string text) =>
		{
			binding.Set(staged, text);
			Edited(null);
		});
		if (button != null)
		{
			BindPicker(button, binding.Options, binding.DisplayName, () => binding.Get(staged) as string, (string picked) =>
			{
				binding.Set(staged, picked);
				Edited(null);
			});
		}
		row.Sync = (Action)Delegate.Combine(row.Sync, (Action)(() =>
		{
			if (!field.isFocused)
			{
				field.SetTextWithoutNotify((binding.Get(staged) as string) ?? "");
			}
			if (status != null && binding.Validate != null)
			{
				string text = binding.Validate(staged);
				status.text = text ?? "";
			}
		}));
		return true;
	}

	private bool WireFlags(BoundRow row)
	{
		Binding binding = row.Binding;
		Transform transform = QuickConfigUi.FindChild(row.Root.transform, "Flags");
		Transform transform2 = ((transform != null) ? QuickConfigUi.FindChild(transform, "Flag") : null);
		if (transform2 == null)
		{
			return MissingWidget(row, "Flags/Flag");
		}
		transform2.gameObject.SetActive(value: false);
		IList<string> obj = binding.Options?.Invoke() ?? new List<string>();
		List<(string Member, Toggle Toggle)> toggles = new List<(string, Toggle)>();
		foreach (string item2 in obj)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(transform2.gameObject, transform2.parent, worldPositionStays: false);
			gameObject.name = item2;
			gameObject.SetActive(value: true);
			TMP_Text tMP_Text = QuickConfigUi.TextAt(gameObject.transform, "Label") ?? gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
			if (tMP_Text != null)
			{
				tMP_Text.text = Common.EpicText.Display(item2);
			}
			Toggle toggle = gameObject.GetComponent<Toggle>() ?? gameObject.GetComponentInChildren<Toggle>(includeInactive: true);
			if (toggle == null)
			{
				continue;
			}
			string name = item2;
			toggle.onValueChanged.RemoveAllListeners();
			toggle.onValueChanged.AddListener((bool on) =>
			{
				HashSet<string> hashSet = (binding.Get(staged) as HashSet<string>) ?? new HashSet<string>(StringComparer.Ordinal);
				if (on)
				{
					hashSet.Add(name);
				}
				else
				{
					hashSet.Remove(name);
				}
				binding.Set(staged, hashSet);
				Edited(null);
			});
			toggles.Add((name, toggle));
		}
		row.Sync = () =>
		{
			HashSet<string> hashSet = (binding.Get(staged) as HashSet<string>) ?? new HashSet<string>(StringComparer.Ordinal);
			foreach (var item3 in toggles)
			{
				var (item, _) = item3;
				item3.Toggle.SetIsOnWithoutNotify(hashSet.Contains(item));
			}
		};
		return true;
	}

	private bool WireColor(BoundRow row)
	{
		Binding binding = row.Binding;
		Image swatch = QuickConfigUi.FindComponent<Image>(row.Root.transform, "Swatch");
		if (!WireFieldAndPick(row, binding) && swatch == null)
		{
			return MissingWidget(row, "Field/Swatch");
		}
		Button button = QuickConfigUi.FindComponent<Button>(row.Root.transform, "Cycle");
		Binding binding2 = ((binding.IconKey != null) ? QuickConfigBindings.Get(binding.IconKey) : null);
		if (button != null)
		{
			if (binding2 != null)
			{
				WireCycle(row, button, binding2);
			}
			else
			{
				CanvasGroup canvasGroup = button.gameObject.GetComponent<CanvasGroup>() ?? button.gameObject.AddComponent<CanvasGroup>();
				canvasGroup.alpha = 0f;
				canvasGroup.interactable = false;
				canvasGroup.blocksRaycasts = false;
			}
		}
		row.Sync = (Action)Delegate.Combine(row.Sync, (Action)(() =>
		{
			if (!(swatch == null))
			{
				Color? color = QuickConfigBindings.ParseColor(binding.Get(staged) as string);
				swatch.color = color ?? new Color(0.35f, 0.35f, 0.35f, 1f);
			}
		}));
		return true;
	}

	private bool WireButton(BoundRow row)
	{
		Binding binding = row.Binding;
		Button button = QuickConfigUi.FindComponent<Button>(row.Root.transform, "Button") ?? row.Root.GetComponent<Button>() ?? row.Root.GetComponentInChildren<Button>(includeInactive: true);
		if (button == null)
		{
			return MissingWidget(row, "Button");
		}
		TMP_Text tMP_Text = QuickConfigUi.CaptionOf(button);
		if (tMP_Text != null && string.IsNullOrWhiteSpace(tMP_Text.text))
		{
			tMP_Text.text = QuickConfigureTool.L(binding.DisplayName);
		}
		QuickConfigUi.Wire(button, () =>
		{
			string text = null;
			try
			{
				text = binding.Act?.Invoke(staged);
			}
			catch (Exception ex)
			{
				EpicLoot.LogWarningForce($"Quick Configure action '{binding.Key}' failed: {ex}");
				text = ex.Message;
			}
			Edited(text);
		});
		return true;
	}

	private bool WireReadout(BoundRow row)
	{
		Binding binding = row.Binding;
		TMP_Text label = QuickConfigUi.TextAt(row.Root.transform, "Label") ?? row.Root.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (label == null)
		{
			return MissingWidget(row, "Label");
		}
		row.Sync = () =>
		{
			try
			{
				label.text = binding.Readout?.Invoke(staged) ?? "";
			}
			catch (Exception ex)
			{
				label.text = ex.Message;
			}
		};
		return true;
	}

	private static bool FocusIsInside(Transform root)
	{
		GameObject gameObject = ((EventSystem.current != null) ? EventSystem.current.currentSelectedGameObject : null);
		if (root != null && gameObject != null && gameObject.transform.IsChildOf(root))
		{
			return gameObject.GetComponent<TMP_InputField>() != null;
		}
		return false;
	}

	private Transform ItemTemplate(BoundRow row)
	{
		ScrollRect scrollRect = QuickConfigUi.FindComponent<ScrollRect>(row.Root.transform, "Items");
		Transform transform = ((scrollRect != null && scrollRect.content != null) ? scrollRect.content : QuickConfigUi.FindChild(row.Root.transform, "Items"));
		Transform obj = ((transform != null) ? QuickConfigUi.FindChild(transform, "Item") : null);
		if (obj == null)
		{
			MissingWidget(row, "Items/Item");
		}
		return obj;
	}

	private static Transform HeadOf(BoundRow row)
	{
		return QuickConfigUi.FindChild(row.Root.transform, "Head") ?? row.Root.transform;
	}

	private static TMP_InputField BindField(Transform parent, string name, string value, TMP_InputField.ContentType type, Action<string> commit)
	{
		TMP_InputField tMP_InputField = QuickConfigUi.FindComponent<TMP_InputField>(parent, name);
		if (tMP_InputField == null)
		{
			return null;
		}
		tMP_InputField.contentType = type;
		tMP_InputField.SetTextWithoutNotify(value ?? "");
		tMP_InputField.onEndEdit.RemoveAllListeners();
		tMP_InputField.onEndEdit.AddListener((string text) =>
		{
			commit(text ?? "");
		});
		return tMP_InputField;
	}

	private static Button BindButton(Transform parent, string name, UnityAction onClick)
	{
		Button button = QuickConfigUi.FindComponent<Button>(parent, name);
		if (button != null)
		{
			QuickConfigUi.Wire(button, onClick);
		}
		return button;
	}

	private static void BindPicker(Button pick, Func<IList<string>> options, string title, Func<string> current, Action<string> picked)
	{
		if (pick == null)
		{
			return;
		}
		bool flag = options != null && options() != null;
		pick.gameObject.SetActive(flag);
		if (flag)
		{
			QuickConfigUi.Wire(pick, () =>
			{
				QuickConfigPicker.Show(title, options(), current(), picked);
			});
		}
	}

	private static string Caption(Button button, string text)
	{
		TMP_Text tMP_Text = QuickConfigUi.CaptionOf(button);
		if (tMP_Text != null)
		{
			tMP_Text.text = text ?? "";
		}
		return text;
	}

	private bool WireEffectConfigs(BoundRow row)
	{
		Binding binding = row.Binding;
		Transform transform = ItemTemplate(row);
		if (transform == null)
		{
			return false;
		}
		ClonedList list = new ClonedList(transform);
		Transform root = HeadOf(row);
		Button effectButton = QuickConfigUi.FindComponent<Button>(root, "Effect") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Effect");
		Button add = QuickConfigUi.FindComponent<Button>(root, "Add") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Add");
		string selected = null;
		if (effectButton != null)
		{
			QuickConfigUi.Wire(effectButton, () =>
			{
				List<EffectConfigSet> sets = Value().PickerOrder();
				List<string> names = sets.Select((EffectConfigSet set) => set.PickerName).ToList();
				string selected2 = Value().Get(selected)?.PickerName;
				QuickConfigPicker.Show(binding.DisplayName, names, selected2, (string picked) =>
				{
					int num = names.IndexOf(picked);
					if (num >= 0)
					{
						selected = sets[num].Type;
					}
					row.Sync?.Invoke();
					EffectConfigSet effectConfigSet = Value().Get(selected);
					if (effectConfigSet != null && effectConfigSet.Source == EffectSource.ReadOnly)
					{
						Edited(effectConfigSet.DisplayName + " is read-only: it is registered by another mod or synthesized in code, so its values live outside these files.");
					}
				});
			});
		}
		if (add != null)
		{
			QuickConfigUi.Wire(add, () =>
			{
				EffectConfigsValue effectConfigsValue = Value();
				EffectConfigSet effectConfigSet = effectConfigsValue.Get(selected);
				if (effectConfigSet != null && effectConfigSet.OpenKeys && effectConfigSet.Source != EffectSource.ReadOnly)
				{
					effectConfigSet.Entries.Add(new EffectConfigEntry
					{
						Key = "",
						Value = 1f
					});
					Commit(effectConfigsValue);
				}
			});
		}
		row.Sync = () =>
		{
			EffectConfigsValue effectConfigsValue = Value();
			if (selected == null || effectConfigsValue.Get(selected) == null)
			{
				selected = effectConfigsValue.PickerOrder().FirstOrDefault()?.Type;
			}
			EffectConfigSet effectConfigSet = effectConfigsValue.Get(selected);
			Caption(effectButton, effectConfigSet?.PickerName ?? "");
			bool editable = effectConfigSet != null && effectConfigSet.Source != EffectSource.ReadOnly;
			bool open = editable && effectConfigSet.OpenKeys;
			if (add != null)
			{
				add.gameObject.SetActive(open);
			}
			List<EffectConfigEntry> list2 = effectConfigSet?.Entries ?? new List<EffectConfigEntry>();
			string signature = $"{selected}|{editable}|{open}|" + string.Join("|", list2.Select((EffectConfigEntry entry) => entry.Key + "=" + entry.Value.ToString("R", CultureInfo.InvariantCulture)));
			list.Rebuild(list2, signature, (Transform clone, EffectConfigEntry entry) =>
			{
				QuickConfigTooltip.Attach(clone.gameObject, QuickConfigTooltip.Text(entry.Key, EffectConfigTables.KeyLabel(selected, entry.Key)));
				TMP_InputField tMP_InputField = BindField(clone, "Key", entry.Key, TMP_InputField.ContentType.Standard, (string text) =>
				{
					entry.Key = text.Trim();
					Commit(Value());
				});
				if (tMP_InputField != null)
				{
					tMP_InputField.interactable = open;
				}
				TMP_InputField tMP_InputField2 = BindField(clone, "Value", entry.Value.ToString("0.####", CultureInfo.InvariantCulture), TMP_InputField.ContentType.Standard, (string text) =>
				{
					if (float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
					{
						entry.Value = result;
					}
					Commit(Value());
				});
				if (tMP_InputField2 != null)
				{
					tMP_InputField2.interactable = editable;
				}
				BindPicker(QuickConfigUi.FindComponent<Button>(clone, "Pick"), open ? binding.Options : null, binding.DisplayName, () => entry.Key, (string picked) =>
				{
					entry.Key = picked;
					Commit(Value());
				});
				Button button = QuickConfigUi.FindComponent<Button>(clone, "Remove");
				if (button != null)
				{
					button.gameObject.SetActive(open);
					if (open)
					{
						QuickConfigUi.Wire(button, () =>
						{
							EffectConfigsValue effectConfigsValue2 = Value();
							effectConfigsValue2.Get(selected)?.Entries.Remove(entry);
							Commit(effectConfigsValue2);
						});
					}
				}
			}, row.Root);
		};
		return true;
		void Commit(EffectConfigsValue value)
		{
			binding.Set(staged, value);
			Edited(null);
		}
		EffectConfigsValue Value()
		{
			return (binding.Get(staged) as EffectConfigsValue) ?? new EffectConfigsValue();
		}
	}

	private bool WireBounties(BoundRow row)
	{
		Binding binding = row.Binding;
		Transform transform = ItemTemplate(row);
		if (transform == null)
		{
			return false;
		}
		ClonedList list = new ClonedList(transform);
		Transform root = HeadOf(row);
		Button biomeButton = QuickConfigUi.FindComponent<Button>(root, "Biome") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Biome");
		Button button = QuickConfigUi.FindComponent<Button>(root, "Add") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Add");
		string selected = null;
		if (biomeButton != null)
		{
			QuickConfigUi.Wire(biomeButton, () =>
			{
				List<string> biomes = Value().BiomeOrder.ToList();
				List<string> display = biomes.Select(QuickConfigBindings.BiomeDisplayName).ToList();
				QuickConfigPicker.Show(binding.DisplayName, display, QuickConfigBindings.BiomeDisplayName(selected), (string picked) =>
				{
					int num = display.IndexOf(picked);
					if (num >= 0)
					{
						selected = biomes[num];
					}
					row.Sync?.Invoke();
				});
			});
		}
		if (button != null)
		{
			QuickConfigUi.Wire(button, () =>
			{
				BountiesValue bountiesValue = Value();
				List<BountyEntry> list2 = bountiesValue.Get(selected);
				if (list2 != null)
				{
					list2.Add(new BountyEntry
					{
						TargetID = ""
					});
					Commit(bountiesValue);
				}
			});
		}
		row.Sync = () =>
		{
			BountiesValue bountiesValue = Value();
			if (selected == null || bountiesValue.Get(selected) == null)
			{
				selected = bountiesValue.BiomeOrder.FirstOrDefault();
			}
			Caption(biomeButton, QuickConfigBindings.BiomeDisplayName(selected));
			List<BountyEntry> list2 = bountiesValue.Get(selected) ?? new List<BountyEntry>();
			string signature = selected + "|" + string.Join("|", list2.Select((BountyEntry entry) => $"{entry.TargetID}:{entry.RewardIron}:{entry.RewardGold}:{entry.RewardCoins}"));
			list.Rebuild(list2, signature, (Transform clone, BountyEntry entry) =>
			{
				BindField(clone, "Target", entry.TargetID, TMP_InputField.ContentType.Standard, (string text) =>
				{
					entry.TargetID = text.Trim();
					Commit(Value());
				});
				BindPicker(QuickConfigUi.FindComponent<Button>(clone, "Pick"), binding.Options, binding.DisplayName, () => entry.TargetID, (string picked) =>
				{
					entry.TargetID = picked;
					Commit(Value());
				});
				BindField(clone, "Iron", entry.RewardIron.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.RewardIron = Mathf.Max(0, QuickConfigBindings.ToInt(text, entry.RewardIron));
					Commit(Value());
				});
				BindField(clone, "Gold", entry.RewardGold.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.RewardGold = Mathf.Max(0, QuickConfigBindings.ToInt(text, entry.RewardGold));
					Commit(Value());
				});
				BindField(clone, "Coins", entry.RewardCoins.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.RewardCoins = Mathf.Max(0, QuickConfigBindings.ToInt(text, entry.RewardCoins));
					Commit(Value());
				});
				BindButton(clone, "Remove", () =>
				{
					BountiesValue bountiesValue2 = Value();
					bountiesValue2.Get(selected)?.Remove(entry);
					Commit(bountiesValue2);
				});
			}, row.Root);
		};
		return true;
		void Commit(BountiesValue value)
		{
			binding.Set(staged, value);
			Edited(null);
		}
		BountiesValue Value()
		{
			return (binding.Get(staged) as BountiesValue) ?? new BountiesValue();
		}
	}

	private bool WireBiomeCosts(BoundRow row)
	{
		Binding binding = row.Binding;
		Transform transform = ItemTemplate(row);
		if (transform == null)
		{
			return false;
		}
		ClonedList list = new ClonedList(transform);
		row.Sync = () =>
		{
			List<BiomeCostEntry> list2 = Entries();
			string signature = string.Join("|", list2.Select((BiomeCostEntry entry) => $"{entry.Biome}:{entry.Cost}:{entry.ForestTokens}"));
			list.Rebuild(list2, signature, (Transform clone, BiomeCostEntry entry) =>
			{
				TMP_Text tMP_Text = QuickConfigUi.TextAt(clone, "Name");
				if (tMP_Text != null)
				{
					tMP_Text.text = QuickConfigBindings.BiomeDisplayName(entry.Biome);
				}
				BindField(clone, "Cost", entry.Cost.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.Cost = Mathf.Max(-1, QuickConfigBindings.ToInt(text, entry.Cost));
					Commit();
				});
				BindField(clone, "Tokens", entry.ForestTokens.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.ForestTokens = Mathf.Max(0, QuickConfigBindings.ToInt(text, entry.ForestTokens));
					Commit();
				});
			}, row.Root);
		};
		return true;
		void Commit()
		{
			binding.Set(staged, Entries());
			Edited(null);
		}
		List<BiomeCostEntry> Entries()
		{
			return (binding.Get(staged) as List<BiomeCostEntry>) ?? new List<BiomeCostEntry>();
		}
	}

	private bool WireItemCategories(BoundRow row)
	{
		Binding binding = row.Binding;
		Transform transform = ItemTemplate(row);
		if (transform == null)
		{
			return false;
		}
		ClonedList list = new ClonedList(transform);
		Transform root = HeadOf(row);
		Button category = QuickConfigUi.FindComponent<Button>(root, "Category") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Category");
		Button button = QuickConfigUi.FindComponent<Button>(root, "Add") ?? QuickConfigUi.FindComponent<Button>(row.Root.transform, "Add");
		string selected = null;
		if (category != null)
		{
			QuickConfigUi.Wire(category, () =>
			{
				ItemCategoriesValue itemCategoriesValue = Value();
				QuickConfigPicker.Show(binding.DisplayName, itemCategoriesValue.Categories, selected, (string picked) =>
				{
					selected = picked;
					row.Sync?.Invoke();
				});
			});
		}
		if (button != null)
		{
			QuickConfigUi.Wire(button, () =>
			{
				ItemCategoriesValue itemCategoriesValue = Value();
				List<ItemByBossEntry> list2 = itemCategoriesValue.Get(selected);
				if (list2 != null)
				{
					list2.Add(new ItemByBossEntry
					{
						Boss = "none",
						Item = ""
					});
					Commit(itemCategoriesValue);
				}
			});
		}
		row.Sync = () =>
		{
			ItemCategoriesValue itemCategoriesValue = Value();
			if (selected == null || !itemCategoriesValue.Entries.ContainsKey(selected))
			{
				selected = ((itemCategoriesValue.Categories.Count > 0) ? itemCategoriesValue.Categories[0] : null);
			}
			Caption(category, selected ?? "");
			List<ItemByBossEntry> list2 = itemCategoriesValue.Get(selected) ?? new List<ItemByBossEntry>();
			string signature = selected + "|" + string.Join("|", list2.Select((ItemByBossEntry entry) => entry.Boss + ":" + entry.Item));
			list.Rebuild(list2, signature, (Transform clone, ItemByBossEntry entry) =>
			{
				Button button2 = QuickConfigUi.FindComponent<Button>(clone, "Boss");
				Caption(button2, entry.Boss);
				if (button2 != null)
				{
					QuickConfigUi.Wire(button2, () =>
					{
						QuickConfigPicker.Show("Boss key", binding.KeyOptions?.Invoke(staged) ?? new List<string> { "none" }, entry.Boss, (string picked) =>
						{
							entry.Boss = picked;
							Commit(Value());
						});
					});
				}
				BindField(clone, "Field", entry.Item, TMP_InputField.ContentType.Standard, (string text) =>
				{
					entry.Item = text.Trim();
					Commit(Value());
				});
				BindPicker(QuickConfigUi.FindComponent<Button>(clone, "Pick"), binding.Options, binding.DisplayName, () => entry.Item, (string picked) =>
				{
					entry.Item = picked;
					Commit(Value());
				});
				BindButton(clone, "Remove", () =>
				{
					ItemCategoriesValue itemCategoriesValue2 = Value();
					itemCategoriesValue2.Get(selected)?.Remove(entry);
					Commit(itemCategoriesValue2);
				});
			}, row.Root);
		};
		return true;
		void Commit(ItemCategoriesValue value)
		{
			binding.Set(staged, value);
			Edited(null);
		}
		ItemCategoriesValue Value()
		{
			return (binding.Get(staged) as ItemCategoriesValue) ?? new ItemCategoriesValue();
		}
	}

	private bool WireRarityCounts(BoundRow row)
	{
		Binding binding = row.Binding;
		WeightListView effects = WeightListView.Find(row.Root.transform, "Enchantments");
		WeightListView sockets = WeightListView.Find(row.Root.transform, "Sockets");
		if (effects == null && sockets == null)
		{
			return MissingWidget(row, "Enchantments/Sockets");
		}
		Button select = QuickConfigUi.FindComponent<Button>(HeadOf(row), "Rarity");
		string selected = null;
		if (select != null)
		{
			QuickConfigUi.Wire(select, () =>
			{
				QuickConfigPicker.Show(binding.DisplayName, Names(), selected, (string picked) =>
				{
					selected = picked;
					row.Sync?.Invoke();
				});
			});
		}
		row.Sync = () =>
		{
			IList<string> list = Names();
			if (selected == null || !list.Contains(selected))
			{
				selected = list.FirstOrDefault();
			}
			Caption(select, selected ?? "");
			RarityCountsValue rarityCountsValue = Value();
			effects?.Show(RarityCountsValue.Get(rarityCountsValue.Effects, selected), null, 1, int.MaxValue, Commit);
			sockets?.Show(RarityCountsValue.Get(rarityCountsValue.Sockets, selected), null, 0, 6, Commit);
		};
		return true;
		void Commit()
		{
			binding.Set(staged, Value());
			Edited(null);
		}
		IList<string> Names()
		{
			return binding.Options?.Invoke() ?? new List<string>();
		}
		RarityCountsValue Value()
		{
			return (binding.Get(staged) as RarityCountsValue) ?? new RarityCountsValue();
		}
	}

	private bool WireBiomeDrops(BoundRow row)
	{
		Binding binding = row.Binding;
		WeightListView amount = WeightListView.Find(row.Root.transform, "Amount");
		WeightListView rarity = WeightListView.Find(row.Root.transform, "Rarity");
		if (amount == null && rarity == null)
		{
			return MissingWidget(row, "Amount/Rarity");
		}
		Transform transform = HeadOf(row);
		Button biomeButton = QuickConfigUi.FindComponent<Button>(transform, "Biome");
		Button targetButton = QuickConfigUi.FindComponent<Button>(transform, "Target");
		List<string> rarityNames = Rarities.All.Select((ItemRarity r) => r.ToString()).ToList();
		string selectedBiome = null;
		string selectedId = null;
		if (biomeButton != null)
		{
			QuickConfigUi.Wire(biomeButton, () =>
			{
				List<string> groups = Groups(Rows());
				List<string> display = groups.Select(BiomeDropTables.GroupDisplayName).ToList();
				QuickConfigPicker.Show(binding.DisplayName, display, BiomeDropTables.GroupDisplayName(selectedBiome), (string picked) =>
				{
					int num = display.IndexOf(picked);
					if (num >= 0 && groups[num] != selectedBiome)
					{
						selectedBiome = groups[num];
						selectedId = null;
					}
					row.Sync?.Invoke();
				});
			});
		}
		if (targetButton != null)
		{
			QuickConfigUi.Wire(targetButton, () =>
			{
				List<BiomeDropRow> targets = Targets(Rows());
				List<string> display = targets.Select(TargetName).ToList();
				BiomeDropRow biomeDropRow = targets.FirstOrDefault((BiomeDropRow target) => target.Id == selectedId);
				string selected = ((biomeDropRow != null) ? TargetName(biomeDropRow) : null);
				QuickConfigPicker.Show("Loot table", display, selected, (string picked) =>
				{
					int num = display.IndexOf(picked);
					if (num >= 0)
					{
						selectedId = targets[num].Id;
					}
					row.Sync?.Invoke();
				});
			});
		}
		BindButton(transform, "Prev", () =>
		{
			Step(-1);
		});
		BindButton(transform, "Next", () =>
		{
			Step(1);
		});
		row.Sync = () =>
		{
			List<BiomeDropRow> list = Rows();
			List<string> list2 = Groups(list);
			if (selectedBiome == null || !list2.Contains(selectedBiome))
			{
				selectedBiome = list2.FirstOrDefault();
				selectedId = null;
			}
			Caption(biomeButton, BiomeDropTables.GroupDisplayName(selectedBiome));
			List<BiomeDropRow> source = Targets(list);
			BiomeDropRow biomeDropRow = source.FirstOrDefault((BiomeDropRow t) => t.Id == selectedId) ?? source.FirstOrDefault();
			selectedId = biomeDropRow?.Id;
			Caption(targetButton, (biomeDropRow != null) ? TargetName(biomeDropRow) : "");
			if (biomeDropRow != null && biomeDropRow.Amount == null)
			{
				biomeDropRow.Amount = new List<WeightEntry>();
			}
			amount?.Show(biomeDropRow?.Amount, null, 0, int.MaxValue, Commit);
			rarity?.Show(biomeDropRow?.Rarity, rarityNames, 0, rarityNames.Count - 1, Commit);
		};
		return true;
		void Commit()
		{
			binding.Set(staged, Rows());
			Edited(null);
		}
		static List<string> Groups(List<BiomeDropRow> rows)
		{
			return rows.Select((BiomeDropRow r) => r.Biome).Distinct().ToList();
		}
		List<BiomeDropRow> Rows()
		{
			return (binding.Get(staged) as List<BiomeDropRow>) ?? new List<BiomeDropRow>();
		}
		void Step(int delta)
		{
			List<BiomeDropRow> list = Targets(Rows());
			if (list.Count != 0)
			{
				int val = list.FindIndex((BiomeDropRow target) => target.Id == selectedId);
				selectedId = list[(Math.Max(val, 0) + delta + list.Count) % list.Count].Id;
				row.Sync?.Invoke();
			}
		}
		static string TargetName(BiomeDropRow target)
		{
			return target.Label + (target.Mixed ? " (mixed)" : "");
		}
		List<BiomeDropRow> Targets(List<BiomeDropRow> rows)
		{
			return rows.Where((BiomeDropRow r) => r.Biome == selectedBiome).ToList();
		}
	}

	private bool WireUpgradeCosts(BoundRow row)
	{
		Binding binding = row.Binding;
		ScrollRect scrollRect = QuickConfigUi.FindComponent<ScrollRect>(row.Root.transform, "Items");
		Transform transform = ((scrollRect != null && scrollRect.content != null) ? scrollRect.content : QuickConfigUi.FindChild(row.Root.transform, "Items"));
		Transform transform2 = ((transform != null) ? QuickConfigUi.FindChild(transform, "Level") : null);
		if (transform2 == null)
		{
			return MissingWidget(row, "Items/Level");
		}
		Transform transform3 = QuickConfigUi.FindChild(transform2, "Item");
		if (transform3 == null)
		{
			return MissingWidget(row, "Items/Level/Item");
		}
		ClonedList blocks = new ClonedList(transform2);
		GridLayoutGroup grid = transform.GetComponent<GridLayoutGroup>();
		Func<int, float> blockHeight = BlockHeight(transform2, transform3);
		Button featureButton = QuickConfigUi.FindComponent<Button>(HeadOf(row), "Feature");
		EnchantingFeature? feature = null;
		if (featureButton != null)
		{
			QuickConfigUi.Wire(featureButton, () =>
			{
				List<EnchantingFeature> features = Value().Levels.Keys.OrderBy((EnchantingFeature f) => f).ToList();
				List<string> display = features.Select(FeatureName).ToList();
				QuickConfigPicker.Show(binding.DisplayName, display, feature.HasValue ? FeatureName(feature.Value) : null, (string picked) =>
				{
					int num = display.IndexOf(picked);
					if (num >= 0)
					{
						feature = features[num];
					}
					row.Sync?.Invoke();
				});
			});
		}
		row.Sync = () =>
		{
			UpgradeCostsValue upgradeCostsValue = Value();
			if (!row.ReadOnly)
			{
				QuickConfigBindings.FitUpgradeLevels(staged, upgradeCostsValue);
			}
			if (!feature.HasValue || upgradeCostsValue.Get(feature.Value) == null)
			{
				feature = upgradeCostsValue.Levels.Keys.OrderBy((EnchantingFeature f) => f).Cast<EnchantingFeature?>().FirstOrDefault();
			}
			Caption(featureButton, feature.HasValue ? FeatureName(feature.Value) : "");
			List<List<CostEntry>> levels = (feature.HasValue ? upgradeCostsValue.Get(feature.Value) : null) ?? new List<List<CostEntry>>();
			int num = (feature.HasValue ? Math.Min(levels.Count, QuickConfigBindings.UpgradeLevelsShown(staged, feature.Value, levels.Count)) : 0);
			string signature = $"{feature}|{num}|{RuntimeHelpers.GetHashCode(levels)}|" + string.Join("|", from level in levels.Take(num)
				select (level != null) ? (RuntimeHelpers.GetHashCode(level) + ":" + string.Join(",", level.Select((CostEntry entry) => $"{entry.Item}*{entry.Amount}"))) : "-");
			blocks.Rebuild(Enumerable.Range(0, num).ToList(), signature, (Transform block, int index) =>
			{
				BindLevel(block, levels, index);
			}, row.Root);
			if (grid != null)
			{
				int val = ((num != 0) ? levels.Take(num).Max((List<CostEntry> level) => level?.Count ?? 0) : 0);
				grid.cellSize = new Vector2(grid.cellSize.x, blockHeight(Math.Max(1, val)));
			}
		};
		return true;
		void BindLevel(Transform block, List<List<CostEntry>> levels, int index)
		{
			TMP_Text tMP_Text = QuickConfigUi.TextAt(QuickConfigUi.FindChild(block, "Head") ?? block, "Label");
			if (tMP_Text != null)
			{
				tMP_Text.text = QuickConfigBindings.UpgradeLevelName(index);
			}
			BindButton(block, "Add", () =>
			{
				List<List<CostEntry>> list = levels;
				int index2 = index;
				(list[index2] ?? (list[index2] = new List<CostEntry>())).Add(new CostEntry
				{
					Item = "",
					Amount = 1
				});
				Commit();
			});
			Transform transform4 = QuickConfigUi.FindChild(block, "Item");
			if (transform4 == null)
			{
				return;
			}
			transform4.gameObject.SetActive(value: false);
			foreach (CostEntry entry in levels[index] ?? new List<CostEntry>())
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(transform4.gameObject, transform4.parent, worldPositionStays: false);
				gameObject.name = transform4.name;
				gameObject.SetActive(value: true);
				TMP_InputField field = BindField(gameObject.transform, "Field", entry.Item, TMP_InputField.ContentType.Standard, (string text) =>
				{
					entry.Item = text.Trim();
					Commit();
				});
				BindPicker(QuickConfigUi.FindComponent<Button>(gameObject.transform, "Pick"), binding.Options, binding.DisplayName, () => entry.Item, (string picked) =>
				{
					entry.Item = picked;
					if (field != null)
					{
						field.SetTextWithoutNotify(picked);
					}
					Commit();
				});
				BindField(gameObject.transform, "Amount", entry.Amount.ToString(CultureInfo.InvariantCulture), TMP_InputField.ContentType.IntegerNumber, (string text) =>
				{
					entry.Amount = Mathf.Max(1, QuickConfigBindings.ToInt(text, entry.Amount));
					Commit();
				});
				BindButton(gameObject.transform, "Remove", () =>
				{
					levels[index]?.Remove(entry);
					Commit();
				});
			}
		}
		void Commit()
		{
			binding.Set(staged, Value());
			Edited(null);
		}
		static string FeatureName(EnchantingFeature f)
		{
			return QuickConfigureTool.L(EnchantingTableUpgrades.GetFeatureName(f));
		}
		UpgradeCostsValue Value()
		{
			return (binding.Get(staged) as UpgradeCostsValue) ?? new UpgradeCostsValue();
		}
	}

	private static Func<int, float> BlockHeight(Transform levelTemplate, Transform itemTemplate)
	{
		VerticalLayoutGroup component = levelTemplate.GetComponent<VerticalLayoutGroup>();
		float padding = ((component != null) ? ((float)(component.padding.top + component.padding.bottom)) : 0f);
		float spacing = ((component != null) ? component.spacing : 0f);
		Transform transform = QuickConfigUi.FindChild(levelTemplate, "Head");
		float num;
		if (transform != null)
		{
			LayoutElement component2 = transform.GetComponent<LayoutElement>();
			if ((object)component2 != null)
			{
				num = component2.preferredHeight;
				goto IL_0083;
			}
		}
		num = 24f;
		goto IL_0083;
		IL_0083:
		float headHeight = num;
		float itemHeight = itemTemplate.GetComponent<LayoutElement>()?.preferredHeight ?? 26f;
		return (int count) => padding + headHeight + (float)count * (spacing + itemHeight);
	}
}
