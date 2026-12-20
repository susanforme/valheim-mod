using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using BepInEx.Bootstrap;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Auga;

[PublicAPI]
internal static class API
{
	public static string RedText = "#CD2121";

	public static string Red = "#AD1616";

	public static string Brown1 = "#EAE1D9";

	public static string Brown2 = "#D1C9C2";

	public static string Brown3 = "#A39689";

	public static string Brown4 = "#706457";

	public static string Brown5 = "#2E2620";

	public static string Brown6 = "#EAE1D9";

	public static string Brown7 = "#181410";

	public static string Blue = "#216388";

	public static string LightBlue = "#1AACEF";

	public static string Gold = "#B98A12";

	public static string BrightGold = "#EAA800";

	public static string BrightestGold = "#FFBF1B";

	public static string GoldDark = "#755608";

	public static string Green = "#1B9B37";

	private const string AugaPluginID = "randyknapp.mods.auga";

	private static Type _realApi;

	private static readonly Dictionary<string, List<KeyValuePair<Type[], MethodInfo>>> _targets = new Dictionary<string, List<KeyValuePair<Type[], MethodInfo>>>();

	[UsedImplicitly]
	public static bool IsLoaded()
	{
		return RealApi() != null;
	}

	[UsedImplicitly]
	public static Font GetBoldFont()
	{
		return Forward<Font>("GetBoldFont", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static Font GetSemiBoldFont()
	{
		return Forward<Font>("GetSemiBoldFont", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static Font GetRegularFont()
	{
		return Forward<Font>("GetRegularFont", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static Sprite GetItemBackgroundSprite()
	{
		return Forward<Sprite>("GetItemBackgroundSprite", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static TMP_FontAsset GetBoldFontAsset()
	{
		return Forward<TMP_FontAsset>("GetBoldFontAsset", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static TMP_FontAsset GetSemiBoldFontAsset()
	{
		return Forward<TMP_FontAsset>("GetSemiBoldFontAsset", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static TMP_FontAsset GetRegularFontAsset()
	{
		return Forward<TMP_FontAsset>("GetRegularFontAsset", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static void Panel_Restyle(GameObject panel, bool replaceBackground = true, bool replaceButtons = true, bool replaceScrollbars = true, bool restyleTexts = true)
	{
		Forward("Panel_Restyle", new Type[5]
		{
			typeof(GameObject),
			typeof(bool),
			typeof(bool),
			typeof(bool),
			typeof(bool)
		}, new object[5] { panel, replaceBackground, replaceButtons, replaceScrollbars, restyleTexts });
	}

	[UsedImplicitly]
	public static void Text_Restyle(TMP_Text text, bool bold = false, string colorHex = null)
	{
		Forward("Text_Restyle", new Type[3]
		{
			typeof(TMP_Text),
			typeof(bool),
			typeof(string)
		}, new object[3] { text, bold, colorHex });
	}

	[UsedImplicitly]
	public static void Scrollbar_Restyle(Scrollbar scrollbar, bool vertical = true)
	{
		Forward("Scrollbar_Restyle", new Type[2]
		{
			typeof(Scrollbar),
			typeof(bool)
		}, new object[2] { scrollbar, vertical });
	}

	[UsedImplicitly]
	public static void Slider_Restyle(Slider slider)
	{
		Forward("Slider_Restyle", new Type[1] { typeof(Slider) }, new object[1] { slider });
	}

	[UsedImplicitly]
	public static void Toggle_Restyle(Toggle toggle)
	{
		Forward("Toggle_Restyle", new Type[1] { typeof(Toggle) }, new object[1] { toggle });
	}

	[UsedImplicitly]
	public static void AutoRestyle_Exclude(string pluginGUID)
	{
		Forward("AutoRestyle_Exclude", new Type[1] { typeof(string) }, new object[1] { pluginGUID });
	}

	[UsedImplicitly]
	public static GameObject Panel_Create(Transform parent, Vector2 size, string name, bool withCornerDecoration)
	{
		return Forward<GameObject>("Panel_Create", new Type[4]
		{
			typeof(Transform),
			typeof(Vector2),
			typeof(string),
			typeof(bool)
		}, new object[4] { parent, size, name, withCornerDecoration });
	}

	[UsedImplicitly]
	public static Button SmallButton_Create(Transform parent, string name, string labelText)
	{
		return Forward<Button>("SmallButton_Create", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(string)
		}, new object[3] { parent, name, labelText });
	}

	[UsedImplicitly]
	public static Button MediumButton_Create(Transform parent, string name, string labelText)
	{
		return Forward<Button>("MediumButton_Create", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(string)
		}, new object[3] { parent, name, labelText });
	}

	[UsedImplicitly]
	public static Button FancyButton_Create(Transform parent, string name, string labelText)
	{
		return Forward<Button>("FancyButton_Create", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(string)
		}, new object[3] { parent, name, labelText });
	}

	[UsedImplicitly]
	public static Button SettingsButton_Create(Transform parent, string name, string labelText)
	{
		return Forward<Button>("SettingsButton_Create", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(string)
		}, new object[3] { parent, name, labelText });
	}

	[UsedImplicitly]
	public static Button DiamondButton_Create(Transform parent, string name, [CanBeNull] Sprite icon)
	{
		return Forward<Button>("DiamondButton_Create", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(Sprite)
		}, new object[3] { parent, name, icon });
	}

	[UsedImplicitly]
	public static GameObject Divider_CreateSmall(Transform parent, string name, float width = -1f)
	{
		return Forward<GameObject>("Divider_CreateSmall", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(float)
		}, new object[3] { parent, name, width });
	}

	[UsedImplicitly]
	public static Tuple<GameObject, GameObject> Divider_CreateMedium(Transform parent, string name, float width = -1f)
	{
		return Forward<Tuple<GameObject, GameObject>>("Divider_CreateMedium", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(float)
		}, new object[3] { parent, name, width });
	}

	[UsedImplicitly]
	public static Tuple<GameObject, GameObject> Divider_CreateLarge(Transform parent, string name, float width = -1f)
	{
		return Forward<Tuple<GameObject, GameObject>>("Divider_CreateLarge", new Type[3]
		{
			typeof(Transform),
			typeof(string),
			typeof(float)
		}, new object[3] { parent, name, width });
	}

	[UsedImplicitly]
	public static void Button_SetTextColors(Button button, Color normal, Color highlighted, Color pressed, Color selected, Color disabled, Color baseTextColor)
	{
		Forward("Button_SetTextColors", new Type[7]
		{
			typeof(Button),
			typeof(Color),
			typeof(Color),
			typeof(Color),
			typeof(Color),
			typeof(Color),
			typeof(Color)
		}, new object[7] { button, normal, highlighted, pressed, selected, disabled, baseTextColor });
	}

	[UsedImplicitly]
	public static void Button_OverrideTextColor(Button button, Color color)
	{
		Forward("Button_OverrideTextColor", new Type[2]
		{
			typeof(Button),
			typeof(Color)
		}, new object[2] { button, color });
	}

	[UsedImplicitly]
	public static void Tooltip_MakeSimpleTooltip(GameObject obj)
	{
		Forward("Tooltip_MakeSimpleTooltip", new Type[1] { typeof(GameObject) }, new object[1] { obj });
	}

	[UsedImplicitly]
	public static void Tooltip_MakeItemTooltip(GameObject obj, ItemDrop.ItemData item)
	{
		Forward("Tooltip_MakeItemTooltip", new Type[2]
		{
			typeof(GameObject),
			typeof(ItemDrop.ItemData)
		}, new object[2] { obj, item });
	}

	[UsedImplicitly]
	public static void Tooltip_MakeFoodTooltip(GameObject obj, Player.Food food)
	{
		Forward("Tooltip_MakeFoodTooltip", new Type[2]
		{
			typeof(GameObject),
			typeof(Player.Food)
		}, new object[2] { obj, food });
	}

	[UsedImplicitly]
	public static void Tooltip_MakeStatusEffectTooltip(GameObject obj, StatusEffect statusEffect)
	{
		Forward("Tooltip_MakeStatusEffectTooltip", new Type[2]
		{
			typeof(GameObject),
			typeof(StatusEffect)
		}, new object[2] { obj, statusEffect });
	}

	[UsedImplicitly]
	public static void Tooltip_MakeSkillTooltip(GameObject obj, Skills.Skill skill)
	{
		Forward("Tooltip_MakeSkillTooltip", new Type[2]
		{
			typeof(GameObject),
			typeof(Skills.Skill)
		}, new object[2] { obj, skill });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_HasTab(string tabID)
	{
		return Forward<bool>("PlayerPanel_HasTab", new Type[1] { typeof(string) }, new object[1] { tabID });
	}

	[UsedImplicitly]
	public static PlayerPanelTabData PlayerPanel_AddTab(string tabID, Sprite tabIcon, string tabTitleText, Action<int> onTabSelected)
	{
		return Forward<PlayerPanelTabData>("PlayerPanel_AddTab", new Type[4]
		{
			typeof(string),
			typeof(Sprite),
			typeof(string),
			typeof(Action<int>)
		}, new object[4] { tabID, tabIcon, tabTitleText, onTabSelected });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_IsTabActive(GameObject tabButton)
	{
		return Forward<bool>("PlayerPanel_IsTabActive", new Type[1] { typeof(GameObject) }, new object[1] { tabButton });
	}

	[UsedImplicitly]
	public static Button PlayerPanel_GetTabButton(int index)
	{
		return Forward<Button>("PlayerPanel_GetTabButton", new Type[1] { typeof(int) }, new object[1] { index });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_AddLink(string linkID, Sprite icon, string tooltip, Action onClick)
	{
		return Forward<bool>("PlayerPanel_AddLink", new Type[4]
		{
			typeof(string),
			typeof(Sprite),
			typeof(string),
			typeof(Action)
		}, new object[4] { linkID, icon, tooltip, onClick });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_HasLink(string linkID)
	{
		return Forward<bool>("PlayerPanel_HasLink", new Type[1] { typeof(string) }, new object[1] { linkID });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_SetLinkVisible(string linkID, bool visible)
	{
		return Forward<bool>("PlayerPanel_SetLinkVisible", new Type[2]
		{
			typeof(string),
			typeof(bool)
		}, new object[2] { linkID, visible });
	}

	[UsedImplicitly]
	public static bool PlayerPanel_RemoveLink(string linkID)
	{
		return Forward<bool>("PlayerPanel_RemoveLink", new Type[1] { typeof(string) }, new object[1] { linkID });
	}

	[UsedImplicitly]
	public static GameObject PlayerPanel_GetLink(string linkID)
	{
		return Forward<GameObject>("PlayerPanel_GetLink", new Type[1] { typeof(string) }, new object[1] { linkID });
	}

	[UsedImplicitly]
	public static bool Workbench_HasWorkbenchTab(string tabID)
	{
		return Forward<bool>("Workbench_HasWorkbenchTab", new Type[1] { typeof(string) }, new object[1] { tabID });
	}

	[UsedImplicitly]
	public static WorkbenchTabData Workbench_AddWorkbenchTab(string tabID, Sprite tabIcon, string tabTitleText, Action<int> onTabSelected)
	{
		return Forward<WorkbenchTabData>("Workbench_AddWorkbenchTab", new Type[4]
		{
			typeof(string),
			typeof(Sprite),
			typeof(string),
			typeof(Action<int>)
		}, new object[4] { tabID, tabIcon, tabTitleText, onTabSelected });
	}

	[UsedImplicitly]
	public static WorkbenchTabData Workbench_AddVanillaWorkbenchTab(string tabID, Sprite tabIcon, string tabTitleText, Action<int> onTabSelected)
	{
		return Forward<WorkbenchTabData>("Workbench_AddVanillaWorkbenchTab", new Type[4]
		{
			typeof(string),
			typeof(Sprite),
			typeof(string),
			typeof(Action<int>)
		}, new object[4] { tabID, tabIcon, tabTitleText, onTabSelected });
	}

	[UsedImplicitly]
	public static bool Workbench_IsTabActive(GameObject tabButton)
	{
		return Forward<bool>("Workbench_IsTabActive", new Type[1] { typeof(GameObject) }, new object[1] { tabButton });
	}

	[UsedImplicitly]
	public static Button Workbench_GetCraftingTabButton()
	{
		return Forward<Button>("Workbench_GetCraftingTabButton", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static Button Workbench_GetUpgradeTabButton()
	{
		return Forward<Button>("Workbench_GetUpgradeTabButton", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static GameObject Workbench_CreateNewResultsPanel()
	{
		return Forward<GameObject>("Workbench_CreateNewResultsPanel", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, Text t, object s, bool localize = true)
	{
		Forward("TooltipTextBox_AddLine", new Type[4]
		{
			typeof(GameObject),
			typeof(Text),
			typeof(object),
			typeof(bool)
		}, new object[4] { tooltipTextBoxGO, t, s, localize });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, Text t, object s, bool localize, bool overwrite)
	{
		Forward("TooltipTextBox_AddLine", new Type[5]
		{
			typeof(GameObject),
			typeof(Text),
			typeof(object),
			typeof(bool),
			typeof(bool)
		}, new object[5] { tooltipTextBoxGO, t, s, localize, overwrite });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, bool localize = true)
	{
		Forward("TooltipTextBox_AddLine", new Type[3]
		{
			typeof(GameObject),
			typeof(object),
			typeof(bool)
		}, new object[3] { tooltipTextBoxGO, a, localize });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, bool localize, bool overwrite)
	{
		Forward("TooltipTextBox_AddLine", new Type[4]
		{
			typeof(GameObject),
			typeof(object),
			typeof(bool),
			typeof(bool)
		}, new object[4] { tooltipTextBoxGO, a, localize, overwrite });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, object b, bool localize = true)
	{
		Forward("TooltipTextBox_AddLine", new Type[4]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(bool)
		}, new object[4] { tooltipTextBoxGO, a, b, localize });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, object b, bool localize, bool overwrite)
	{
		Forward("TooltipTextBox_AddLine", new Type[5]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(bool),
			typeof(bool)
		}, new object[5] { tooltipTextBoxGO, a, b, localize, overwrite });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, object b, object parenthetical, bool localize = true)
	{
		Forward("TooltipTextBox_AddLine", new Type[5]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(object),
			typeof(bool)
		}, new object[5] { tooltipTextBoxGO, a, b, parenthetical, localize });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddLine(GameObject tooltipTextBoxGO, object a, object b, object parenthetical, bool localize, bool overwrite)
	{
		Forward("TooltipTextBox_AddLine", new Type[6]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(object),
			typeof(bool),
			typeof(bool)
		}, new object[6] { tooltipTextBoxGO, a, b, parenthetical, localize, overwrite });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddUpgradeLine(GameObject tooltipTextBoxGO, object label, object value1, object value2, string color2, bool localize = true)
	{
		Forward("TooltipTextBox_AddUpgradeLine", new Type[6]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(object),
			typeof(string),
			typeof(bool)
		}, new object[6] { tooltipTextBoxGO, label, value1, value2, color2, localize });
	}

	[UsedImplicitly]
	public static void TooltipTextBox_AddUpgradeLine(GameObject tooltipTextBoxGO, object label, object value1, object value2, string color2, bool localize, bool overwrite)
	{
		Forward("TooltipTextBox_AddUpgradeLine", new Type[7]
		{
			typeof(GameObject),
			typeof(object),
			typeof(object),
			typeof(object),
			typeof(string),
			typeof(bool),
			typeof(bool)
		}, new object[7] { tooltipTextBoxGO, label, value1, value2, color2, localize, overwrite });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_AddItemTooltipCreatedListener(Action<GameObject, ItemDrop.ItemData> listener)
	{
		Forward("ComplexTooltip_AddItemTooltipCreatedListener", new Type[1] { typeof(Action<GameObject, ItemDrop.ItemData>) }, new object[1] { listener });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_AddFoodTooltipCreatedListener(Action<GameObject, Player.Food> listener)
	{
		Forward("ComplexTooltip_AddFoodTooltipCreatedListener", new Type[1] { typeof(Action<GameObject, Player.Food>) }, new object[1] { listener });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_AddStatusEffectTooltipCreatedListener(Action<GameObject, StatusEffect> listener)
	{
		Forward("ComplexTooltip_AddStatusEffectTooltipCreatedListener", new Type[1] { typeof(Action<GameObject, StatusEffect>) }, new object[1] { listener });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_AddSkillTooltipCreatedListener(Action<GameObject, Skills.Skill> listener)
	{
		Forward("ComplexTooltip_AddSkillTooltipCreatedListener", new Type[1] { typeof(Action<GameObject, Skills.Skill>) }, new object[1] { listener });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_AddItemStatPreprocessor(Func<ItemDrop.ItemData, string, string, Tuple<string, string>> itemStatPreprocessor)
	{
		Forward("ComplexTooltip_AddItemStatPreprocessor", new Type[1] { typeof(Func<ItemDrop.ItemData, string, string, Tuple<string, string>>) }, new object[1] { itemStatPreprocessor });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_ClearTextBoxes(GameObject complexTooltipGO)
	{
		Forward("ComplexTooltip_ClearTextBoxes", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddTwoColumnTextBox(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddTwoColumnTextBox", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddCenteredTextBox(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddCenteredTextBox", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddUpgradeLabels(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddUpgradeLabels", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddUpgradeTwoColumnTextBox(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddUpgradeTwoColumnTextBox", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddCheckBoxTextBox(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddCheckBoxTextBox", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static GameObject ComplexTooltip_AddDivider(GameObject complexTooltipGO)
	{
		return Forward<GameObject>("ComplexTooltip_AddDivider", new Type[1] { typeof(GameObject) }, new object[1] { complexTooltipGO });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetTopic(GameObject complexTooltipGO, string topic)
	{
		Forward("ComplexTooltip_SetTopic", new Type[2]
		{
			typeof(GameObject),
			typeof(string)
		}, new object[2] { complexTooltipGO, topic });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetSubtitle(GameObject complexTooltipGO, string topic)
	{
		Forward("ComplexTooltip_SetSubtitle", new Type[2]
		{
			typeof(GameObject),
			typeof(string)
		}, new object[2] { complexTooltipGO, topic });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetDescription(GameObject complexTooltipGO, string desc)
	{
		Forward("ComplexTooltip_SetDescription", new Type[2]
		{
			typeof(GameObject),
			typeof(string)
		}, new object[2] { complexTooltipGO, desc });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetIcon(GameObject complexTooltipGO, Sprite icon)
	{
		Forward("ComplexTooltip_SetIcon", new Type[2]
		{
			typeof(GameObject),
			typeof(Sprite)
		}, new object[2] { complexTooltipGO, icon });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_EnableDescription(GameObject complexTooltipGO, bool enabled)
	{
		Forward("ComplexTooltip_EnableDescription", new Type[2]
		{
			typeof(GameObject),
			typeof(bool)
		}, new object[2] { complexTooltipGO, enabled });
	}

	[UsedImplicitly]
	public static string ComplexTooltip_GenerateItemSubtext(GameObject complexTooltipGO, ItemDrop.ItemData item)
	{
		return Forward<string>("ComplexTooltip_GenerateItemSubtext", new Type[2]
		{
			typeof(GameObject),
			typeof(ItemDrop.ItemData)
		}, new object[2] { complexTooltipGO, item });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetItem(GameObject complexTooltipGO, ItemDrop.ItemData item, int quality = -1, int variant = -1)
	{
		Forward("ComplexTooltip_SetItem", new Type[4]
		{
			typeof(GameObject),
			typeof(ItemDrop.ItemData),
			typeof(int),
			typeof(int)
		}, new object[4] { complexTooltipGO, item, quality, variant });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetItemNoTextBoxes(GameObject complexTooltipGO, ItemDrop.ItemData item, int quality = -1, int variant = -1)
	{
		Forward("ComplexTooltip_SetItemNoTextBoxes", new Type[4]
		{
			typeof(GameObject),
			typeof(ItemDrop.ItemData),
			typeof(int),
			typeof(int)
		}, new object[4] { complexTooltipGO, item, quality, variant });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetFood(GameObject complexTooltipGO, Player.Food food)
	{
		Forward("ComplexTooltip_SetFood", new Type[2]
		{
			typeof(GameObject),
			typeof(Player.Food)
		}, new object[2] { complexTooltipGO, food });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetStatusEffect(GameObject complexTooltipGO, StatusEffect statusEffect)
	{
		Forward("ComplexTooltip_SetStatusEffect", new Type[2]
		{
			typeof(GameObject),
			typeof(StatusEffect)
		}, new object[2] { complexTooltipGO, statusEffect });
	}

	[UsedImplicitly]
	public static void ComplexTooltip_SetSkill(GameObject complexTooltipGO, Skills.Skill skill)
	{
		Forward("ComplexTooltip_SetSkill", new Type[2]
		{
			typeof(GameObject),
			typeof(Skills.Skill)
		}, new object[2] { complexTooltipGO, skill });
	}

	[UsedImplicitly]
	public static Image RequirementsPanel_GetIcon(GameObject requirementsPanelGO)
	{
		return Forward<Image>("RequirementsPanel_GetIcon", new Type[1] { typeof(GameObject) }, new object[1] { requirementsPanelGO });
	}

	[UsedImplicitly]
	public static GameObject[] RequirementsPanel_RequirementList(GameObject requirementsPanelGO)
	{
		return Forward<GameObject[]>("RequirementsPanel_RequirementList", new Type[1] { typeof(GameObject) }, new object[1] { requirementsPanelGO });
	}

	[UsedImplicitly]
	public static void RequirementsPanel_SetWires(GameObject requirementsPanelGO, RequirementWireState[] wireStates, bool canCraft)
	{
		Forward("RequirementsPanel_SetWires", new Type[3]
		{
			typeof(GameObject),
			typeof(RequirementWireState[]),
			typeof(bool)
		}, new object[3] { requirementsPanelGO, wireStates, canCraft });
	}

	[UsedImplicitly]
	public static TMP_Text CustomVariantPanel_Enable(string buttonLabel, Action<bool> onShow)
	{
		return Forward<TMP_Text>("CustomVariantPanel_Enable", new Type[2]
		{
			typeof(string),
			typeof(Action<bool>)
		}, new object[2] { buttonLabel, onShow });
	}

	[UsedImplicitly]
	public static void CustomVariantPanel_SetButtonLabel(string buttonLabel)
	{
		Forward("CustomVariantPanel_SetButtonLabel", new Type[1] { typeof(string) }, new object[1] { buttonLabel });
	}

	[UsedImplicitly]
	public static void CustomVariantPanel_Disable()
	{
		Forward("CustomVariantPanel_Disable", Type.EmptyTypes, Array.Empty<object>());
	}

	[UsedImplicitly]
	public static CraftingControls GetCraftingControls()
	{
		return Forward<CraftingControls>("GetCraftingControls", Type.EmptyTypes, Array.Empty<object>());
	}

	private static Type RealApi()
	{
		if (_realApi == null && Chainloader.PluginInfos.TryGetValue("randyknapp.mods.auga", out var value) && value.Instance != null)
		{
			_realApi = value.Instance.GetType().Assembly.GetType("Auga.API");
		}
		return _realApi;
	}

	private static T Forward<T>(string name, Type[] types, object[] args)
	{
		object obj = Forward(name, types, args);
		if (obj != null)
		{
			return (T)ConvertTo(obj, typeof(T));
		}
		return default;
	}

	private static object Forward(string name, Type[] types, object[] args)
	{
		MethodInfo methodInfo = Target(name, types);
		if (methodInfo == null)
		{
			return null;
		}
		ParameterInfo[] parameters = methodInfo.GetParameters();
		for (int i = 0; i < args.Length; i++)
		{
			args[i] = ConvertTo(args[i], parameters[i].ParameterType);
		}
		try
		{
			return methodInfo.Invoke(null, args);
		}
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
			throw;
		}
	}

	private static MethodInfo Target(string name, Type[] types)
	{
		Type api = RealApi();
		if (api == null)
		{
			return null;
		}
		if (!_targets.TryGetValue(name, out var value))
		{
			value = (_targets[name] = new List<KeyValuePair<Type[], MethodInfo>>());
		}
		foreach (KeyValuePair<Type[], MethodInfo> item in value)
		{
			if (SameTypes(item.Key, types))
			{
				return item.Value;
			}
		}
		MethodInfo method = api.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, Array.ConvertAll(types, (Type t) => RealType(t, api.Assembly)), null);
		if (method == null)
		{
			Debug.LogWarning("[Auga API] The installed Auga has no " + name + "(" + string.Join(", ", Array.ConvertAll(types, (Type t) => t.Name)) + "), so the call does nothing.");
		}
		value.Add(new KeyValuePair<Type[], MethodInfo>(types, method));
		return method;
	}

	private static bool SameTypes(Type[] a, Type[] b)
	{
		if (a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	private static Type RealType(Type type, Assembly auga)
	{
		if (type.IsArray)
		{
			return RealType(type.GetElementType(), auga).MakeArrayType();
		}
		if (!(type.Assembly == typeof(API).Assembly))
		{
			return type;
		}
		return auga.GetType(type.FullName) ?? type;
	}

	private static object ConvertTo(object value, Type wanted)
	{
		if (value == null || wanted.IsInstanceOfType(value))
		{
			return value;
		}
		if (wanted.IsEnum)
		{
			return Enum.ToObject(wanted, Convert.ToInt32(value));
		}
		if (wanted.IsArray && value is Array array)
		{
			Type elementType = wanted.GetElementType();
			Array array2 = Array.CreateInstance(elementType, array.Length);
			for (int i = 0; i < array.Length; i++)
			{
				array2.SetValue(ConvertTo(array.GetValue(i), elementType), i);
			}
			return array2;
		}
		if (wanted.Assembly != typeof(API).Assembly && value.GetType().Assembly != typeof(API).Assembly)
		{
			return value;
		}
		object obj = Activator.CreateInstance(wanted);
		FieldInfo[] fields = wanted.GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo fieldInfo in fields)
		{
			FieldInfo field = value.GetType().GetField(fieldInfo.Name, BindingFlags.Instance | BindingFlags.Public);
			if (field != null)
			{
				fieldInfo.SetValue(obj, ConvertTo(field.GetValue(value), fieldInfo.FieldType));
			}
		}
		return obj;
	}
}
