using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EpicLoot.Compendium;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot_UnityLib;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot;

public class TemperPanel : MonoBehaviour
{
	[HarmonyPatch(typeof(StoreGui), "UpdateRecipeGamepadInput")]
	private static class StoreGui_UpdateRecipeGamepadInput_Patch
	{
		private static bool Prefix()
		{
			if (!Instance || !Instance.gameObject.activeSelf)
			{
				return true;
			}
			return !Instance.takeGamepadInput;
		}
	}

	private static bool fontsLoaded;

	public static TemperPanel Instance;

	private const float TIME_TO_TEMPER = 2f;

	[Header("Background")]
	public Image frame;

	public Image selectedFrame;

	[Header("List Elements")]
	public ItemElement itemListPrefab;

	public EnchantmentElement enchantmentListPrefab;

	public RequirementElement requirementListPrefab;

	[Header("List Roots")]
	public RectTransform itemListRoot;

	public ScrollRectEnsureVisible itemListEnsureVisible;

	public RectTransform enchantmentsListRoot;

	public ScrollRectEnsureVisible enchantmentListEnsureVisible;

	public RectTransform requirementListRoot;

	[Header("Tooltip Objects")]
	public TextSizeFitter itemTooltip;

	public TextSizeFitter infoTooltip;

	public TextSizeFitter logTooltip;

	[Header("Button Objects")]
	public Button temperButton;

	public GameObject progressPanel;

	public Button cancelButton;

	public GuiBar progressBar;

	[Header("Gamepad Objects")]
	public RectTransform tooltipAnchor;

	public GameObject gamepadPanelHints;

	[Header("Currency Objects")]
	public Image coinsImage;

	public TextMeshProUGUI coinsText;

	public Image forestImage;

	public TextMeshProUGUI forestText;

	public Image ironImage;

	public TextMeshProUGUI ironText;

	public Image goldImage;

	public TextMeshProUGUI goldText;

	private static readonly StringBuilder logSB = new StringBuilder();

	private StoreGui _storeGui;

	private RectTransform _rt;

	private EffectList temperStartEffects;

	private EffectList temperDoneEffects;

	private GameObject[] startEffects;

	private float progressTimer;

	private ItemElement selectedItemElement;

	private EnchantmentElement selectedEnchantmentElement;

	private TemperData temperData;

	private bool takeGamepadInput;

	private bool isItemListFocused;

	private bool isFirstChild = true;

	public static implicit operator bool(TemperPanel i)
	{
		return i != null;
	}

	public void Awake()
	{
		Instance = this;
		_storeGui = transform.parent.GetComponent<StoreGui>();
		_rt = (RectTransform)transform;
		cancelButton.onClick.AddListener(OnCancel);
		temperButton.onClick.AddListener(OnStartTemper);
		temperStartEffects = ZNetScene.instance.GetPrefab("forge").GetComponent<CraftingStation>().m_craftItemEffects;
		temperDoneEffects = _storeGui.m_buyEffects;
		Localization.instance.Localize(transform);
		LoadCurrencyIcons();
		SetUITooltipPrefabs();
		LoadButtonSfx();
		LoadImageSprites();
		FixScrollSensitivity();
		LocalizeUIGamePads();
		transform.SetAsFirstSibling();
		ApplyConfiguredPosition();
		TraderPanelDrag.Attach(_rt, (Vector2 position) =>
		{
			ELConfig.TemperPanelPositionX.Value = position.x;
			ELConfig.TemperPanelPositionY.Value = position.y;
		});
	}

	public void ApplyConfiguredPosition()
	{
		if (!(_rt == null))
		{
			_rt.anchoredPosition = new Vector2(ELConfig.TemperPanelPositionX.Value, ELConfig.TemperPanelPositionY.Value);
		}
	}

	private void LoadCurrencyIcons()
	{
		ItemDrop.ItemData itemData = ObjectDB.instance.GetItemPrefab("Coins").GetComponent<ItemDrop>().m_itemData;
		ItemDrop.ItemData itemData2 = ObjectDB.instance.GetItemPrefab("ForestToken").GetComponent<ItemDrop>().m_itemData;
		ItemDrop.ItemData itemData3 = ObjectDB.instance.GetItemPrefab("IronBountyToken").GetComponent<ItemDrop>().m_itemData;
		ItemDrop.ItemData itemData4 = ObjectDB.instance.GetItemPrefab("GoldBountyToken").GetComponent<ItemDrop>().m_itemData;
		coinsImage.sprite = itemData.GetIcon();
		forestImage.sprite = itemData2.GetIcon();
		ironImage.sprite = itemData3.GetIcon();
		goldImage.sprite = itemData4.GetIcon();
		coinsImage.GetComponent<UITooltip>().Set("", itemData.m_shared.m_name);
		forestImage.GetComponent<UITooltip>().Set("", itemData2.m_shared.m_name);
		ironImage.GetComponent<UITooltip>().Set("", itemData3.m_shared.m_name);
		goldImage.GetComponent<UITooltip>().Set("", itemData4.m_shared.m_name);
	}

	private void SetUITooltipPrefabs()
	{
		GameObject tooltipPrefab = _storeGui.m_buyButton.GetComponent<UITooltip>().m_tooltipPrefab;
		GameObject tooltipPrefab2 = _storeGui.m_listElement.GetComponent<UITooltip>().m_tooltipPrefab;
		UITooltip[] componentsInChildren = GetComponentsInChildren<UITooltip>(includeInactive: true);
		foreach (UITooltip uITooltip in componentsInChildren)
		{
			if (uITooltip.name == "Sundial" || uITooltip.name == "ItemElement")
			{
				uITooltip.m_tooltipPrefab = tooltipPrefab2;
			}
			else
			{
				uITooltip.m_tooltipPrefab = tooltipPrefab;
			}
		}
	}

	private void LoadButtonSfx()
	{
		ButtonSfx componentInChildren = InventoryGui.instance.GetComponentInChildren<ButtonSfx>(includeInactive: true);
		if (componentInChildren != null)
		{
			ButtonSfx[] componentsInChildren = GetComponentsInChildren<ButtonSfx>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].m_sfxPrefab = componentInChildren.m_sfxPrefab;
			}
		}
	}

	private void LoadImageSprites()
	{
		Image component = InventoryGui.instance.transform.Find("root/Player/selected_frame/selected (1)").GetComponent<Image>();
		selectedFrame.sprite = component.sprite;
		selectedFrame.color = component.color;
		frame.material = _storeGui.transform.Find("Store/SellPanel").GetComponent<Image>().material;
		temperButton.spriteState = _storeGui.m_buyButton.GetComponent<Button>().spriteState;
		temperButton.image.sprite = _storeGui.m_buyButton.image.sprite;
		Sprite sprite = _storeGui.transform.Find("Store/ItemList/Items/ItemElement/bkg").GetComponent<Image>().sprite;
		Material material = _storeGui.transform.Find("Store/ItemList/Items/ItemElement/icon").GetComponent<Image>().material;
		Color color = _storeGui.transform.Find("Store/ItemList/Items/ItemElement/selected").GetComponent<Image>().color;
		progressBar.m_bar.GetComponent<Image>().sprite = sprite;
		Image[] componentsInChildren = GetComponentsInChildren<Image>(includeInactive: true);
		foreach (Image image in componentsInChildren)
		{
			bool flag;
			switch (image.name)
			{
			case "ItemElement":
			case "ProgressBar":
			case "Background":
			case "Scrollbar":
			case "Handle":
			case "Selected":
			case "ResultDialogue":
			case "RequirementPanel":
			case "Panel":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				image.sprite = sprite;
				if (image.name == "Selected")
				{
					image.color = color;
				}
			}
			else if (image.name == "Icon")
			{
				image.material = material;
			}
		}
	}

	private void FixScrollSensitivity()
	{
		ScrollRect componentInChildren = _storeGui.GetComponentInChildren<ScrollRect>();
		ScrollRect[] componentsInChildren = GetComponentsInChildren<ScrollRect>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].scrollSensitivity = componentInChildren.scrollSensitivity;
		}
	}

	private void LocalizeUIGamePads()
	{
		TextMeshProUGUI[] componentsInChildren = gamepadPanelHints.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
		foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren)
		{
			GamepadGlyph.Localize(textMeshProUGUI, textMeshProUGUI.name);
		}
		GamepadGlyph.LocalizeHints(gameObject);
	}

	public void OnDestroy()
	{
		Instance = null;
	}

	public void Show(Player player)
	{
		gameObject.SetActive(value: true);
		progressPanel.SetActive(value: false);
		temperButton.gameObject.SetActive(value: true);
		selectedItemElement = null;
		selectedEnchantmentElement = null;
		temperData = null;
		FillItemList(player);
		UpdateInfo();
		UpdateCurrencies();
		ClearLog();
	}

	public void Hide()
	{
		gameObject.SetActive(value: false);
		progressPanel.SetActive(value: false);
		temperButton.gameObject.SetActive(value: true);
	}

	public void UpdateCurrencies()
	{
		if (!Player.m_localPlayer)
		{
			coinsText.text = "0";
			forestText.text = "0";
			ironText.text = "0";
			goldText.text = "0";
			return;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		List<ItemDrop.ItemData> allItems = Player.m_localPlayer.GetInventory().GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			switch (itemData.m_shared.m_name)
			{
			case "$item_coins":
				num += itemData.m_stack;
				break;
			case "$mod_epicloot_assets_foresttoken":
				num2 += itemData.m_stack;
				break;
			case "$mod_epicloot_assets_ironbountytoken":
				num3 += itemData.m_stack;
				break;
			case "$mod_epicloot_assets_goldbountytoken":
				num4 += itemData.m_stack;
				break;
			}
		}
		coinsText.text = num.ToString();
		forestText.text = num2.ToString();
		ironText.text = num3.ToString();
		goldText.text = num4.ToString();
	}

	public void UpdateSelectedItem()
	{
		for (int i = 0; i < ItemElement.elements.Count; i++)
		{
			ItemElement itemElement = ItemElement.elements[i];
			itemElement.selected.gameObject.SetActive(itemElement == selectedItemElement);
		}
	}

	public void UpdateSelectedEnchantment()
	{
		for (int i = 0; i < EnchantmentElement.elements.Count; i++)
		{
			EnchantmentElement enchantmentElement = EnchantmentElement.elements[i];
			enchantmentElement.selected.gameObject.SetActive(enchantmentElement == selectedEnchantmentElement);
		}
	}

	public void UpdateItemTooltip()
	{
		itemTooltip.SetText((temperData == null) ? "" : Localization.instance.Localize(temperData.GetTooltip()));
	}

	public void Update()
	{
		UpdateGamepadInput();
		UpdateItemTooltip();
		UpdateProgress();
	}

	private bool CanTemper()
	{
		if (!Player.m_localPlayer || temperData == null || temperData.selectedValues == null)
		{
			return false;
		}
		return HaveRequirements(Player.m_localPlayer);
	}

	private bool HaveRequirements(Player player)
	{
		if (!selectedItemElement)
		{
			return false;
		}
		if (!TemperMan.IsTemperableRarity(selectedItemElement._magicItem.Rarity))
		{
			return false;
		}
		if (player.NoCostCheat())
		{
			return true;
		}
		TemperRequirement[] resolvedRequirements = TemperMan.GetResolvedRequirements(selectedItemElement._magicItem.Rarity);
		foreach (TemperRequirement temperRequirement in resolvedRequirements)
		{
			if (player.GetInventory().CountItems(temperRequirement.item.m_itemData.m_shared.m_name) < temperRequirement.amount)
			{
				return false;
			}
		}
		return true;
	}

	private bool ConsumeRequirements(Player player)
	{
		if (!HaveRequirements(player))
		{
			return false;
		}
		if (player.NoCostCheat())
		{
			return true;
		}
		Piece.Requirement[] requirements = (from r in TemperMan.GetResolvedRequirements(selectedItemElement._magicItem.Rarity)
			select r.ToPieceRequirement()).ToArray();
		player.ConsumeResources(requirements, 1);
		UpdateCurrencies();
		return true;
	}

	public void FillItemList(Player player)
	{
		List<ItemDrop.ItemData> list = (from x in player.GetInventory().GetAllItems()
			where x.IsMagic() && !x.IsShardStone() && !x.IsSetRune() && TemperMan.IsTemperableRarity(x.GetMagicItem().Rarity)
			select x).ToList();
		for (int num = 0; num < itemListRoot.childCount; num++)
		{
			UnityEngine.Object.Destroy(itemListRoot.GetChild(num).gameObject);
		}
		ItemElement.elements.Clear();
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			ItemDrop.ItemData item = list[num2];
			ItemElement element = UnityEngine.Object.Instantiate(itemListPrefab, itemListRoot);
			element.gameObject.SetActive(value: true);
			element.SetItem(item);
			element.index = num2;
			element.button.onClick.AddListener(() =>
			{
				if (!IsTempering())
				{
					SetSelectedItem(element);
				}
			});
		}
		SetSelectedItem();
	}

	public void SetSelectedItem(int index = 0)
	{
		if (ItemElement.elements.Count > 0)
		{
			if (index > ItemElement.elements.Count - 1)
			{
				index = 0;
			}
			SetSelectedItem(ItemElement.elements[index]);
		}
	}

	public void SetSelectedItem(ItemElement element)
	{
		selectedItemElement = element;
		UpdateSelectedItem();
		FillEnchantmentList();
		FillRequirementList();
		ClearLog();
		if ((bool)element)
		{
			itemListEnsureVisible.CenterOnItem(element.transform as RectTransform);
			if (ZInput.IsGamepadActive())
			{
				if (_storeGui.m_selectedItem != null)
				{
					_storeGui.SelectItem(-1, false);
				}
				element.button.Select();
			}
		}
		else
		{
			EventSystem.current.SetSelectedGameObject(null);
		}
	}

	public void SetSelectedEnchantment(int index = 0)
	{
		if (EnchantmentElement.elements.Count > 0)
		{
			if (index > EnchantmentElement.elements.Count - 1)
			{
				index = 0;
			}
			SetSelectedEnchantment(EnchantmentElement.elements[index]);
		}
	}

	public void SetSelectedEnchantment(EnchantmentElement element)
	{
		selectedEnchantmentElement = element;
		temperData = (element ? new TemperData(selectedItemElement._item, element._effect.EffectType) : null);
		UpdateSelectedEnchantment();
		UpdateTemperButton();
		UpdateInfo();
		if ((bool)element)
		{
			enchantmentListEnsureVisible.CenterOnItem(element.transform as RectTransform);
			if (ZInput.IsGamepadActive())
			{
				if (_storeGui.m_selectedItem != null)
				{
					_storeGui.SelectItem(-1, false);
				}
				element.button.Select();
			}
		}
		else
		{
			EventSystem.current.SetSelectedGameObject(null);
		}
	}

	public void FillEnchantmentList(string selectedEffect = null)
	{
		for (int i = 0; i < enchantmentsListRoot.childCount; i++)
		{
			UnityEngine.Object.Destroy(enchantmentsListRoot.GetChild(i).gameObject);
		}
		EnchantmentElement.elements.Clear();
		SetSelectedEnchantment(null);
		if (!selectedItemElement)
		{
			return;
		}
		List<MagicItemEffect> effects = selectedItemElement._magicItem.GetEffects();
		int num = 0;
		for (int j = 0; j < effects.Count; j++)
		{
			MagicItemEffect magicItemEffect = effects[j];
			if (!TemperData.IsTemperable(selectedItemElement._magicItem, magicItemEffect))
			{
				continue;
			}
			EnchantmentElement element = UnityEngine.Object.Instantiate(enchantmentListPrefab, enchantmentsListRoot);
			element.gameObject.SetActive(value: true);
			element.selected.color = EpicLoot.GetRarityColorARGB(selectedItemElement._magicItem.Rarity);
			element.SetEffect(magicItemEffect, selectedItemElement._magicItem);
			element.index = num++;
			element.button.onClick.AddListener(() =>
			{
				if (!IsTempering())
				{
					SetSelectedEnchantment(element);
				}
			});
			if (!string.IsNullOrEmpty(selectedEffect) && magicItemEffect.EffectType == selectedEffect)
			{
				SetSelectedEnchantment(element);
			}
		}
	}

	public void FillRequirementList()
	{
		for (int i = 0; i < requirementListRoot.childCount; i++)
		{
			UnityEngine.Object.Destroy(requirementListRoot.GetChild(i).gameObject);
		}
		RequirementElement.elements.Clear();
		TemperRequirement[] array = (selectedItemElement ? TemperMan.GetResolvedRequirements(selectedItemElement._magicItem.Rarity) : Array.Empty<TemperRequirement>());
		for (int j = 0; j < 4; j++)
		{
			RequirementElement requirementElement = UnityEngine.Object.Instantiate(requirementListPrefab, requirementListRoot);
			requirementElement.gameObject.SetActive(value: true);
			requirementElement.Set((j < array.Length) ? array[j] : null);
		}
	}

	public void UpdateTemperButton()
	{
		temperButton.interactable = CanTemper();
	}

	public bool IsTempering()
	{
		if (progressPanel != null)
		{
			return progressPanel.activeSelf;
		}
		return false;
	}

	public void OnStartTemper()
	{
		if (IsTempering() || !CanTemper())
		{
			UpdateTemperButton();
			return;
		}
		progressBar.SetValue(0f);
		progressBar.SetMaxValue(2f);
		progressTimer = 0f;
		progressPanel.SetActive(value: true);
		temperButton.gameObject.SetActive(value: false);
		startEffects = temperStartEffects.Create(Player.m_localPlayer.transform.position, Quaternion.identity);
	}

	public void UpdateProgress()
	{
		if (progressPanel.activeSelf)
		{
			progressTimer += Time.deltaTime;
			progressBar.SetValue(progressTimer);
			if (progressTimer >= 2f)
			{
				OnTemper();
				progressPanel.SetActive(value: false);
				progressTimer = -1f;
				temperButton.gameObject.SetActive(value: true);
			}
		}
	}

	public void OnCancel()
	{
		if (progressPanel.activeSelf)
		{
			progressPanel.SetActive(value: false);
			progressTimer = -1f;
			temperButton.gameObject.SetActive(value: true);
			StopStartEffects();
		}
	}

	private void StopStartEffects()
	{
		if (startEffects == null)
		{
			return;
		}
		for (int i = 0; i < startEffects.Length; i++)
		{
			GameObject gameObject = startEffects[i];
			if (gameObject != null)
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}
		startEffects = null;
	}

	public void OnTemper()
	{
		if (!Player.m_localPlayer || temperData == null)
		{
			return;
		}
		if (!selectedItemElement || !Player.m_localPlayer.GetInventory().ContainsItem(selectedItemElement._item) || !ConsumeRequirements(Player.m_localPlayer))
		{
			EpicLoot.LogWarning("Tried to temper, but the item or the requirements were no longer there");
			StopStartEffects();
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			FillRequirementList();
			UpdateCurrencies();
			UpdateTemperButton();
			return;
		}
		temperData.RollOutcome();
		if (temperData.success)
		{
			temperData.OnSuccess();
		}
		else
		{
			if (TemperData.CAN_DESTROY_ITEM && UnityEngine.Random.value <= TemperData.DESTROY_CHANCE)
			{
				ItemDrop.ItemData item = selectedItemElement._item;
				if (Player.m_localPlayer.IsItemEquiped(item))
				{
					Player.m_localPlayer.UnequipItem(item, triggerEquipEffects: false);
				}
				Player.m_localPlayer.GetInventory().RemoveOneItem(item);
				ItemElement.elements.Remove(selectedItemElement);
				UnityEngine.Object.Destroy(selectedItemElement.gameObject);
				for (int i = 0; i < ItemElement.elements.Count; i++)
				{
					ItemElement.elements[i].index = i;
				}
				SetSelectedItem(null);
				UpdateLog(Localization.instance.Localize(Common.EpicText.Format("mod_epicloot_temper_destroyed", item.GetDisplayName())));
				temperDoneEffects.Create(Player.m_localPlayer.transform.position, Quaternion.identity);
				return;
			}
			temperData.OnFail();
		}
		selectedItemElement._magicItem = selectedItemElement._item.GetMagicItem();
		selectedItemElement.uiTooltip.m_text = selectedItemElement._item.GetTooltip();
		FillEnchantmentList(selectedEnchantmentElement._effect.EffectType);
		temperDoneEffects.Create(Player.m_localPlayer.transform.position, Quaternion.identity);
	}

	public void ClearLog()
	{
		logTooltip.SetText("");
		logSB.Clear();
	}

	public void UpdateLog(string message)
	{
		logSB.AppendLine(message);
		logTooltip.SetText(logSB.ToString());
	}

	public void UpdateInfo()
	{
		if (temperData == null)
		{
			infoTooltip.SetText("");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine($"$mod_epicloot_minmax: <color=yellow>[{temperData.selectedValues.MinValue}-{temperData.selectedValues.MaxValue}]</color>");
		stringBuilder.AppendLine($"$mod_epicloot_increment: <color=yellow>{temperData.selectedValues.Increment}</color>");
		stringBuilder.AppendLine($"$mod_epicloot_successchance: <color=yellow>{temperData.probability * 100f:F2}</color>%");
		stringBuilder.AppendLine($"$mod_epicloot_criticalsuccess: <color=yellow>{temperData.GetCriticalSuccessChance() * 100f:F2}</color>%");
		if (TemperData.CAN_DOWNGRADE)
		{
			stringBuilder.AppendLine($"$mod_epicloot_downgradechance: <color=yellow>{temperData.GetDowngradeChance() * 100f:F2}</color>%");
		}
		if (TemperData.CAN_DESTROY_ITEM)
		{
			stringBuilder.AppendLine($"$mod_epicloot_criticalfail: <color=yellow>{temperData.GetDestroyChance() * 100f:F2}</color>%");
		}
		infoTooltip.SetText(Localization.instance.Localize(stringBuilder.ToString()));
	}

	public void UpdateGamepadInput()
	{
		if (!ZInput.IsGamepadActive())
		{
			selectedFrame.enabled = false;
			isItemListFocused = true;
			takeGamepadInput = false;
			gamepadPanelHints.SetActive(value: false);
			return;
		}
		bool flag = takeGamepadInput;
		gamepadPanelHints.SetActive(value: true);
		if (IsTempering())
		{
			if (takeGamepadInput)
			{
				UpdateGamepadTooltipScroll();
			}
			return;
		}
		if (!takeGamepadInput && ZInput.GetButtonDown("JoyTabRight"))
		{
			selectedFrame.enabled = true;
			takeGamepadInput = true;
			isItemListFocused = true;
			SetSelectedItem();
		}
		else if (takeGamepadInput && ZInput.GetButtonDown("JoyTabLeft"))
		{
			transform.SetAsFirstSibling();
			isFirstChild = true;
			selectedFrame.enabled = false;
			takeGamepadInput = false;
			isItemListFocused = true;
			_storeGui.SelectItem(0, true);
			SetSelectedItem(null);
		}
		if (takeGamepadInput)
		{
			if (flag != takeGamepadInput)
			{
				transform.SetAsLastSibling();
				isFirstChild = false;
				if (_storeGui.m_selectedItem != null)
				{
					_storeGui.SelectItem(-1, false);
				}
			}
			if (isItemListFocused)
			{
				if (ItemElement.elements.Count <= 0)
				{
					return;
				}
				if (!selectedItemElement)
				{
					SetSelectedItem();
				}
				if (ZInput.GetButtonDown("JoyLStickDown") || ZInput.GetButtonDown("JoyDPadDown"))
				{
					int num = selectedItemElement.index + 1;
					if (num > ItemElement.elements.Count - 1)
					{
						num = 0;
					}
					SetSelectedItem(num);
				}
				if (ZInput.GetButtonDown("JoyLStickUp") || ZInput.GetButtonDown("JoyDPadUp"))
				{
					int num2 = selectedItemElement.index - 1;
					if (num2 < 0)
					{
						num2 = ItemElement.elements.Count - 1;
					}
					SetSelectedItem(num2);
				}
				if (ZInput.GetButtonDown("JoyLStickRight") || ZInput.GetButtonDown("JoyDPadRight"))
				{
					if (EnchantmentElement.elements.Count <= 0)
					{
						return;
					}
					isItemListFocused = false;
					SetSelectedEnchantment();
				}
			}
			else
			{
				if (EnchantmentElement.elements.Count <= 0 || EnchantmentElement.elements.All((EnchantmentElement x) => !x.button.interactable))
				{
					return;
				}
				if (!selectedEnchantmentElement)
				{
					SetSelectedEnchantment();
				}
				if (ZInput.GetButtonDown("JoyLStickDown") || ZInput.GetButtonDown("JoyDPadDown"))
				{
					bool flag2 = false;
					int num3 = selectedEnchantmentElement.index + 1;
					while (!flag2)
					{
						if (num3 > EnchantmentElement.elements.Count - 1)
						{
							num3 = 0;
						}
						if (EnchantmentElement.elements[num3].button.interactable)
						{
							SetSelectedEnchantment(num3);
							flag2 = true;
						}
						else
						{
							num3++;
						}
					}
				}
				if (ZInput.GetButtonDown("JoyLStickUp") || ZInput.GetButtonDown("JoyDPadUp"))
				{
					bool flag3 = false;
					int num4 = selectedEnchantmentElement.index - 1;
					while (!flag3)
					{
						if (num4 < 0)
						{
							num4 = EnchantmentElement.elements.Count - 1;
						}
						if (EnchantmentElement.elements[num4].button.interactable)
						{
							SetSelectedEnchantment(num4);
							flag3 = true;
						}
						else
						{
							num4--;
						}
					}
				}
				if (ZInput.GetButtonDown("JoyLStickLeft") || ZInput.GetButtonDown("JoyDPadLeft"))
				{
					isItemListFocused = true;
					SetSelectedEnchantment(null);
					if ((bool)selectedItemElement)
					{
						SetSelectedItem(selectedItemElement);
					}
				}
			}
			UpdateGamepadTooltipScroll();
		}
		else if (!isFirstChild || (bool)selectedItemElement)
		{
			transform.SetAsFirstSibling();
			isFirstChild = true;
			SetSelectedItem(null);
		}
	}

	private void UpdateGamepadTooltipScroll()
	{
		if (ZInput.GetButton("JoyRStickUp"))
		{
			if (ZInput.GetButton("JoyRTrigger"))
			{
				infoTooltip._scrollbar.value = Mathf.Clamp01(infoTooltip._scrollbar.value + 0.1f);
			}
			else
			{
				logTooltip._scrollbar.value = Mathf.Clamp01(logTooltip._scrollbar.value + 0.1f);
			}
		}
		if (ZInput.GetButton("JoyRStickDown"))
		{
			if (ZInput.GetButton("JoyRTrigger"))
			{
				infoTooltip._scrollbar.value = Mathf.Clamp01(infoTooltip._scrollbar.value - 0.1f);
			}
			else
			{
				logTooltip._scrollbar.value = Mathf.Clamp01(logTooltip._scrollbar.value - 0.1f);
			}
		}
	}

	public static void LoadFonts()
	{
		if (fontsLoaded)
		{
			return;
		}
		MagicFontManager.RetryFailedLookups();
		fontsLoaded = MagicFontManager.ApplyAll(EpicAssets.TemperPanel, (TMP_Text tmp) =>
		{
			if (tmp.name == "Title")
			{
				return MagicFontManager.TMP_FontOptions.NorseBoldOutline;
			}
			return (tmp.transform.parent.name == "gamepad_hint") ? MagicFontManager.TMP_FontOptions.AveriaSansLibre : MagicFontManager.TMP_FontOptions.AveriaSansLibreOutline;
		});
	}
}
