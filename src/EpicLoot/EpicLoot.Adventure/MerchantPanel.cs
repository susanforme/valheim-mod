using System;
using System.Collections.Generic;
using Auga;
using EpicLoot.Adventure.Feature;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using EpicLoot_UnityLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

public class MerchantPanel : MonoBehaviour
{
	public readonly List<IMerchantListPanel> Panels = new List<IMerchantListPanel>();

	public CraftSuccessDialog GambleSuccessDialog;

	public GameObject InputBlocker;

	public AbandonBountyDialog AbandonBountyDialog;

	public Text CoinsCount;

	public Text ForestTokensCount;

	public Text IronBountyTokensCount;

	public Text GoldBountyTokensCount;

	private readonly Currencies _currencies = new Currencies(-1);

	private static Component _acceptBountyLabel;

	private static MerchantPanel _instance;

	private AudioSource _audioSource;

	private RectTransform _rt;

	private readonly HashSet<int> _failedPanels = new HashSet<int>();

	private const float PollSeconds = 0.25f;

	private float _nextPoll;

	private static string _coinsName;

	private static string _forestTokenName;

	private static string _ironBountyTokenName;

	private static string _goldBountyTokenName;

	public MerchantPanelGamepad Gamepad { get; private set; }

	public static MerchantPanel Instance => _instance;

	public void Awake()
	{
		_instance = this;
		StoreGui component = base.transform.parent.GetComponent<StoreGui>();
		gameObject.name = "MerchantPanel";
		_audioSource = gameObject.GetComponent<AudioSource>();
		if (_audioSource == null)
		{
			_audioSource = gameObject.AddComponent<AudioSource>();
			_audioSource.playOnAwake = false;
		}
		EnchantingUIController.SetupUIAudioSource(_audioSource);
		if (GambleSuccessDialog == null)
		{
			GambleSuccessDialog = (EpicLoot.HasAuga ? CraftSuccessDialog.CreateAuga(base.transform) : null);
			if (GambleSuccessDialog == null)
			{
				GambleSuccessDialog = CraftSuccessDialog.Create(base.transform);
				GambleSuccessDialog.Frame.anchoredPosition = new Vector2(-700f, -300f);
			}
		}
		if (AbandonBountyDialog == null)
		{
			if (EpicLoot.HasAuga)
			{
				EpicLootAuga.ReplaceButton(base.transform.Find("AbandonBountyDialog/YesButton").GetComponent<Button>());
				EpicLootAuga.ReplaceButton(base.transform.Find("AbandonBountyDialog/NoButton").GetComponent<Button>());
			}
			AbandonBountyDialog = base.transform.Find("AbandonBountyDialog").gameObject.AddComponent<AbandonBountyDialog>();
			AbandonBountyDialog.gameObject.SetActive(value: false);
		}
		Transform transform = component.m_rootPanel.transform.Find("border (1)");
		if (transform != null)
		{
			Image component2 = transform.GetComponent<Image>();
			GetComponent<Image>().material = component2.material;
		}
		ScrollRect[] componentsInChildren = GetComponentsInChildren<ScrollRect>(includeInactive: true);
		foreach (ScrollRect scrollRect in componentsInChildren)
		{
			scrollRect.verticalScrollbar.size = 0.4f;
			scrollRect.onValueChanged.AddListener((Vector2 _) =>
			{
				scrollRect.verticalScrollbar.size = 0.4f;
			});
			scrollRect.normalizedPosition = new Vector2(0f, 1f);
		}
		GameObject tooltipPrefab = component.m_buyButton.GetComponent<UITooltip>().m_tooltipPrefab;
		GameObject tooltipPrefab2 = component.m_listElement.GetComponent<UITooltip>().m_tooltipPrefab;
		UITooltip[] componentsInChildren2 = GetComponentsInChildren<UITooltip>(includeInactive: true);
		foreach (UITooltip uITooltip in componentsInChildren2)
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
		InputBlocker = base.transform.Find("InputBlocker").gameObject;
		InputBlocker.SetActive(value: false);
		string refreshTimeTooltip = GetRefreshTimeTooltip(AdventureDataManager.SecretStash.RefreshInterval);
		string refreshTimeTooltip2 = GetRefreshTimeTooltip(AdventureDataManager.Gamble.RefreshInterval);
		string refreshTimeTooltip3 = GetRefreshTimeTooltip(AdventureDataManager.TreasureMaps.RefreshInterval);
		string refreshTimeTooltip4 = GetRefreshTimeTooltip(AdventureDataManager.Bounties.RefreshInterval);
		UITooltip component3 = base.transform.Find("Sundial").GetComponent<UITooltip>();
		if (EpicLoot.HasAuga)
		{
			Auga.API.Tooltip_MakeSimpleTooltip(component3.gameObject);
			RectTransform rectTransform = (RectTransform)component3.transform;
			rectTransform.anchoredPosition = new Vector2(20f, -20f);
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 40f);
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 40f);
		}
		component3.m_text = "$mod_epicloot_merchant_secretstash: " + refreshTimeTooltip + "\n$mod_epicloot_merchant_gamble: " + refreshTimeTooltip2 + "\n$mod_epicloot_merchant_treasuremaps: " + refreshTimeTooltip3 + "\n$mod_epicloot_merchant_bounties: " + refreshTimeTooltip4 + "\n\n<color=#c0c0c0ff>$mod_epicloot_merchant_rollovertime</color>";
		BuyListElement buyListElement = base.transform.Find("SecretStash/Panel/ItemElement").gameObject.AddComponent<BuyListElement>();
		buyListElement.gameObject.SetActive(value: false);
		TreasureMapListElement treasureMapListElement = base.transform.Find("TreasureMap/Panel/ItemElement").gameObject.AddComponent<TreasureMapListElement>();
		treasureMapListElement.gameObject.SetActive(value: false);
		BountyListElement bountyListElement = base.transform.Find("Bounties/AvailableBountiesPanel/ItemElement").gameObject.AddComponent<BountyListElement>();
		bountyListElement.gameObject.SetActive(value: false);
		BountyListElement bountyListElement2 = base.transform.Find("Bounties/ClaimableBountiesPanel/ItemElement").gameObject.AddComponent<BountyListElement>();
		bountyListElement2.gameObject.SetActive(value: false);
		if (EpicLoot.HasAuga)
		{
			EpicLootAuga.ReplaceButton(base.transform.Find("SecretStash/SecretStashBuyButton").GetComponent<Button>());
			EpicLootAuga.ReplaceButton(base.transform.Find("Gamble/GambleBuyButton").GetComponent<Button>());
			EpicLootAuga.ReplaceButton(base.transform.Find("TreasureMap/TreasureMapBuyButton").GetComponent<Button>());
			EpicLootAuga.ReplaceButton(base.transform.Find("Bounties/AcceptBountyButton").GetComponent<Button>());
			EpicLootAuga.ReplaceButton(base.transform.Find("Bounties/ClaimBountyButton").GetComponent<Button>());
			EpicLootAuga.ReplaceButton(base.transform.Find("Bounties/AbandonBountyButton").GetComponent<Button>(), icon: true);
		}
		Transform transform2 = base.transform.Find("Bounties/AcceptBountyButton");
		_acceptBountyLabel = (Component)((transform2 == null) ? null : (((object)transform2.GetComponentInChildren<TMP_Text>(includeInactive: true)) ?? ((object)transform2.GetComponentInChildren<Text>(includeInactive: true))));
		Panels.Add(new SecretStashListPanel(this, buyListElement));
		Panels.Add(new GambleListPanel(this, buyListElement));
		Panels.Add(new TreasureMapListPanel(this, treasureMapListElement));
		Panels.Add(new AvailableBountiesListPanel(this, bountyListElement));
		Panels.Add(new ClaimableBountiesListPanel(this, bountyListElement2));
		CoinsCount = base.transform.Find("Currencies/CoinsCount").GetComponent<Text>();
		ForestTokensCount = base.transform.Find("Currencies/ForestTokensCount").GetComponent<Text>();
		IronBountyTokensCount = base.transform.Find("Currencies/BountyTokensIronCount").GetComponent<Text>();
		GoldBountyTokensCount = base.transform.Find("Currencies/BountyTokensGoldCount").GetComponent<Text>();
		WorldBiomeIndex.EnsureBuilt();
		if (EpicLoot.HasAuga)
		{
			EpicLootAuga.ReplaceBackground(gameObject, withCornerDecoration: true);
			EpicLootAuga.ReplaceBackground(AbandonBountyDialog.gameObject, withCornerDecoration: false);
			EpicLootAuga.FixItemBG(buyListElement.gameObject);
			EpicLootAuga.FixItemBG(treasureMapListElement.gameObject);
			EpicLootAuga.FixItemBG(bountyListElement.gameObject);
			EpicLootAuga.FixItemBG(bountyListElement2.gameObject);
			EpicLootAuga.FixItemBG(AbandonBountyDialog.BountyDisplay.gameObject);
			EpicLootAuga.FixListElementColors(buyListElement.gameObject);
			EpicLootAuga.FixListElementColors(treasureMapListElement.gameObject);
			EpicLootAuga.FixListElementColors(bountyListElement.gameObject);
			EpicLootAuga.FixListElementColors(bountyListElement2.gameObject);
			EpicLootAuga.FixListElementColors(AbandonBountyDialog.BountyDisplay.gameObject);
			EpicLootAuga.FixFonts(gameObject);
			EpicLootAuga.MakeSimpleTooltip(treasureMapListElement.gameObject);
			EpicLootAuga.MakeSimpleTooltip(bountyListElement.gameObject);
			EpicLootAuga.MakeSimpleTooltip(bountyListElement2.gameObject);
			Scrollbar[] componentsInChildren3 = GetComponentsInChildren<Scrollbar>();
			for (int i = 0; i < componentsInChildren3.Length; i++)
			{
				EpicLootAuga.FixupScrollbar(componentsInChildren3[i]);
			}
		}
		_rt = (RectTransform)base.transform;
		Image component4 = GetComponent<Image>();
		if (component4 != null)
		{
			component4.raycastTarget = true;
		}
		ApplyConfiguredPosition();
		TraderPanelDrag.Attach(_rt, (Vector2 position) =>
		{
			ELConfig.TraderPanelPositionX.Value = position.x;
			ELConfig.TraderPanelPositionY.Value = position.y;
		});
		Gamepad = new MerchantPanelGamepad(this, Panels);
	}

	public static void SetAcceptBountyLabel(string label)
	{
		if (_acceptBountyLabel != null)
		{
			EpicLootAuga.SetLabel(_acceptBountyLabel, label);
		}
	}

	public void OnEnable()
	{
		Gamepad?.Release();
		_failedPanels.Clear();
		UpdateCurrencies();
		ForEachPanel("RefreshItems", (IMerchantListPanel panel) =>
		{
			panel.RefreshItems(_currencies);
		});
		if (InputBlocker != null)
		{
			InputBlocker.SetActive(value: false);
		}
	}

	private void ForEachPanel(string step, Action<IMerchantListPanel> action)
	{
		for (int i = 0; i < Panels.Count; i++)
		{
			if (!_failedPanels.Contains(i))
			{
				try
				{
					action(Panels[i]);
				}
				catch (Exception arg)
				{
					_failedPanels.Add(i);
					EpicLoot.LogErrorForce("[MerchantPanel] " + Panels[i].GetType().Name + "." + step + " failed. " + $"That section stays as it is until the merchant window is reopened.\n{arg}");
				}
			}
		}
	}

	public void OnDisable()
	{
		Gamepad?.Release();
		if (GambleSuccessDialog != null)
		{
			GambleSuccessDialog.Close();
		}
		if (AbandonBountyDialog != null)
		{
			AbandonBountyDialog.Close();
		}
	}

	public void OnDestroy()
	{
		_instance = null;
	}

	public void ApplyConfiguredPosition()
	{
		if (!(_rt == null))
		{
			_rt.anchoredPosition = new Vector2(ELConfig.TraderPanelPositionX.Value, ELConfig.TraderPanelPositionY.Value);
		}
	}

	public Currencies GetPlayerCurrencies()
	{
		return _currencies;
	}

	public bool BuyItem(Player player, BuyListElement listItem)
	{
		ItemDrop.ItemData itemData;
		if (listItem.ItemInfo.IsGamble)
		{
			itemData = AdventureDataManager.Gamble.GenerateGambleItem(listItem.ItemInfo);
		}
		else
		{
			ItemDrop itemDrop = AdventureFeature.CreateItemDrop(listItem.ItemInfo.ItemID);
			itemData = itemDrop.m_itemData.Clone();
			ZNetScene.instance.Destroy(itemDrop.gameObject);
		}
		if (itemData == null || !InventoryManagement.Instance.GiveItem(itemData))
		{
			EpicLoot.LogWarning("Could not buy item " + listItem.ItemInfo.Item.m_shared.m_name);
			return false;
		}
		if (listItem.ItemInfo.IsGamble)
		{
			GambleSuccessDialog.Show(itemData);
		}
		if (listItem.ItemInfo.Cost.Coins > 0)
		{
			InventoryManagement.Instance.RemoveItem(GetCoinsName(), listItem.ItemInfo.Cost.Coins);
		}
		if (listItem.ItemInfo.Cost.ForestTokens > 0)
		{
			InventoryManagement.Instance.RemoveItem(GetForestTokenName(), listItem.ItemInfo.Cost.ForestTokens);
		}
		if (listItem.ItemInfo.Cost.IronBountyTokens > 0)
		{
			InventoryManagement.Instance.RemoveItem(GetIronBountyTokenName(), listItem.ItemInfo.Cost.IronBountyTokens);
		}
		if (listItem.ItemInfo.Cost.GoldBountyTokens > 0)
		{
			InventoryManagement.Instance.RemoveItem(GetGoldBountyTokenName(), listItem.ItemInfo.Cost.GoldBountyTokens);
		}
		_nextPoll = 0f;
		StoreGui.instance.m_trader.OnBought(new Trader.TradeItem
		{
			m_price = 0
		});
		StoreGui.instance.m_buyEffects.Create(player.transform.position, Quaternion.identity);
		return true;
	}

	private static string GetRefreshTimeTooltip(int refreshInterval)
	{
		string text = ((refreshInterval > 1) ? Localization.instance.Localize("$mod_epicloot_merchant_refreshdays", refreshInterval.ToString()) : "$mod_epicloot_merchant_refreshday");
		return "<color=#add8e6ff>" + text + "</color>";
	}

	public static void RefreshCurrenciesSoon()
	{
		if (_instance != null)
		{
			_instance._nextPoll = 0f;
		}
	}

	public void Update()
	{
		bool currenciesChanged = false;
		if (Time.unscaledTime >= _nextPoll)
		{
			_nextPoll = Time.unscaledTime + 0.25f;
			UpdateRefreshTime();
			currenciesChanged = UpdateCurrencies();
		}
		ForEachPanel("RefreshItems", (IMerchantListPanel panel) =>
		{
			if (panel.NeedsRefresh())
			{
				panel.RefreshItems(_currencies);
			}
			else if (currenciesChanged)
			{
				panel.UpdateAffordability(_currencies);
			}
		});
		RefreshBuyButtons();
		Gamepad?.Update();
	}

	public void RefreshAll()
	{
		ForEachPanel("RefreshAll", (IMerchantListPanel panel) =>
		{
			panel.RefreshItems(_currencies);
			panel.RefreshButton(_currencies);
		});
	}

	private void RefreshBuyButtons()
	{
		ForEachPanel("RefreshButton", (IMerchantListPanel panel) =>
		{
			panel.RefreshButton(_currencies);
		});
	}

	private void UpdateRefreshTime()
	{
		ForEachPanel("UpdateRefreshTime", (IMerchantListPanel panel) =>
		{
			panel.UpdateRefreshTime();
		});
	}

	private bool UpdateCurrencies()
	{
		bool result = false;
		int num = InventoryManagement.Instance.CountItem(GetCoinsName());
		if (_currencies.Coins != num)
		{
			_currencies.Coins = num;
			CoinsCount.text = _currencies.Coins.ToString();
			result = true;
		}
		int num2 = InventoryManagement.Instance.CountItem(GetForestTokenName());
		if (_currencies.ForestTokens != num2)
		{
			_currencies.ForestTokens = num2;
			ForestTokensCount.text = _currencies.ForestTokens.ToString();
			result = true;
		}
		int num3 = InventoryManagement.Instance.CountItem(GetIronBountyTokenName());
		if (num3 != _currencies.IronBountyTokens)
		{
			_currencies.IronBountyTokens = num3;
			IronBountyTokensCount.text = _currencies.IronBountyTokens.ToString();
			result = true;
		}
		int num4 = InventoryManagement.Instance.CountItem(GetGoldBountyTokenName());
		if (num4 != _currencies.GoldBountyTokens)
		{
			_currencies.GoldBountyTokens = num4;
			GoldBountyTokensCount.text = _currencies.GoldBountyTokens.ToString();
			result = true;
		}
		return result;
	}

	private static string SharedName(string prefabName, ref string cached)
	{
		return cached ?? (cached = ObjectDB.instance.GetItemPrefab(prefabName).GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
	}

	public static string GetCoinsName()
	{
		return SharedName("Coins", ref _coinsName);
	}

	public static string GetForestTokenName()
	{
		return SharedName("ForestToken", ref _forestTokenName);
	}

	public static string GetIronBountyTokenName()
	{
		return SharedName("IronBountyToken", ref _ironBountyTokenName);
	}

	public static string GetGoldBountyTokenName()
	{
		return SharedName("GoldBountyToken", ref _goldBountyTokenName);
	}

	public static void ShowInputBlocker(bool show)
	{
		if (_instance != null && _instance.gameObject.activeSelf)
		{
			_instance.InputBlocker.SetActive(show);
		}
	}

	public void OnAbandonBounty()
	{
		RefreshAll();
		if (_audioSource != null)
		{
			_audioSource.PlayOneShot(EpicAssets.AbandonBountySFX);
		}
	}
}
