using System;
using EpicLoot.Adventure.Feature;
using EpicLoot.Biomes;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

public class TreasureMapListElement : BaseMerchantPanelListElement<TreasureMapItemInfo>
{
	public Image Icon;

	public Text NameText;

	public GameObject PriceContainer;

	public GameObject PurchasedLabel;

	public Text CoinsCostText;

	public Button Button;

	public UITooltip Tooltip;

	public TreasureMapItemInfo ItemInfo;

	public bool CanAfford;

	public bool AlreadyPurchased;

	private Color _costTextColor = Color.white;

	public int Price => ItemInfo?.Cost ?? 0;

	public Heightmap.Biome Biome => ItemInfo?.Biome ?? Heightmap.Biome.None;

	public event Action<TreasureMapItemInfo> OnSelected;

	public void Awake()
	{
		Button = GetComponent<Button>();
		Tooltip = GetComponent<UITooltip>();
		SelectedBackground = transform.Find("Selected").gameObject;
		SelectedBackground.SetActive(value: false);
		Icon = transform.Find("Icon").GetComponent<Image>();
		NameText = transform.Find("Name").GetComponent<Text>();
		PriceContainer = transform.Find("Price").gameObject;
		PriceContainer.SetActive(value: true);
		PurchasedLabel = transform.Find("Purchased").gameObject;
		PurchasedLabel.SetActive(value: false);
		CoinsCostText = transform.Find("Price/PriceElementCoins/Amount").GetComponent<Text>();
		_costTextColor = CoinsCostText.color;
		Material material = InventoryGui.instance.m_dragItemPrefab.transform.Find("icon").GetComponent<Image>().material;
		if (material != null)
		{
			Icon.material = material;
		}
	}

	public void SetItem(TreasureMapItemInfo itemInfo, int currentCoins)
	{
		ItemInfo = itemInfo;
		AlreadyPurchased = itemInfo.AlreadyPurchased;
		string text = Localization.instance.Localize("$mod_epicloot_treasuremap_name", BiomeDataManager.GetLocalizationToken(Biome), (itemInfo.Interval + 1).ToString());
		NameText.text = Localization.instance.Localize(text);
		PriceContainer.SetActive(!AlreadyPurchased);
		PurchasedLabel.SetActive(AlreadyPurchased);
		CoinsCostText.text = Price.ToString();
		CoinsCostText.transform.parent.gameObject.SetActive(Price > 0);
		ApplyAffordability(currentCoins);
		Button.onClick.RemoveAllListeners();
		Button.onClick.AddListener(() =>
		{
			OnSelected?.Invoke(ItemInfo);
		});
		Tooltip.m_topic = Localization.instance.Localize(text);
		Tooltip.m_text = Localization.instance.Localize(GetTooltip());
	}

	public void ApplyAffordability(int currentCoins)
	{
		CanAfford = Price <= currentCoins || Player.m_localPlayer.NoCostCheat();
		bool flag = CanAfford && !AlreadyPurchased;
		Icon.color = (flag ? Color.white : new Color(1f, 0f, 1f, 0f));
		NameText.color = (flag ? Color.white : Color.gray);
		CoinsCostText.color = (CanAfford ? _costTextColor : Color.grey);
	}

	private string GetTooltip()
	{
		string localizationToken = BiomeDataManager.GetLocalizationToken(Biome);
		return Localization.instance.Localize("$mod_epicloot_treasuremap_tooltip", localizationToken);
	}
}
