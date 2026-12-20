using System;
using System.Linq;
using System.Text;
using Auga;
using EpicLoot.Adventure.Feature;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

public class BuyListElement : BaseMerchantPanelListElement<SecretStashItemInfo>
{
	public Image Icon;

	public Image MagicBG;

	public Text NameText;

	public Text CoinsCostText;

	public Text ForestTokenCostText;

	public Text IronBountyTokenCostText;

	public Text GoldBountyTokenCostText;

	public Button Button;

	public UITooltip Tooltip;

	public SecretStashItemInfo ItemInfo;

	private static readonly StringBuilder _sb = new StringBuilder();

	private Color _costTextColor = Color.white;

	public event Action<SecretStashItemInfo> OnSelected;

	public void Awake()
	{
		Button = GetComponent<Button>();
		Tooltip = GetComponent<UITooltip>();
		SelectedBackground = transform.Find("Selected").gameObject;
		SelectedBackground.SetActive(value: false);
		Icon = transform.Find("Icon").GetComponent<Image>();
		MagicBG = transform.Find("MagicBG").GetComponent<Image>();
		NameText = transform.Find("Name").GetComponent<Text>();
		CoinsCostText = transform.Find("Price/Coins/Amount").GetComponent<Text>();
		ForestTokenCostText = transform.Find("Price/ForestTokens/Amount").GetComponent<Text>();
		IronBountyTokenCostText = transform.Find("Price/IronBountyToken/Amount").GetComponent<Text>();
		GoldBountyTokenCostText = transform.Find("Price/GoldBountyToken/Amount").GetComponent<Text>();
		_costTextColor = CoinsCostText.color;
		Material material = InventoryGui.instance.m_dragItemPrefab.transform.Find("icon").GetComponent<Image>().material;
		if (material != null)
		{
			Icon.material = material;
			MagicBG.material = material;
		}
	}

	public bool CanAfford(Currencies currencies)
	{
		if (ItemInfo.Cost.Coins > currencies.Coins || ItemInfo.Cost.ForestTokens > currencies.ForestTokens || ItemInfo.Cost.IronBountyTokens > currencies.IronBountyTokens || ItemInfo.Cost.GoldBountyTokens > currencies.GoldBountyTokens)
		{
			return Player.m_localPlayer.NoCostCheat();
		}
		return true;
	}

	public void SetItem(SecretStashItemInfo itemInfo, Currencies currencies)
	{
		ItemInfo = itemInfo;
		Icon.sprite = ItemInfo.Item.GetIcon();
		CoinsCostText.text = ItemInfo.Cost.Coins.ToString();
		CoinsCostText.transform.parent.gameObject.SetActive(ItemInfo.Cost.Coins > 0);
		ForestTokenCostText.text = ItemInfo.Cost.ForestTokens.ToString();
		ForestTokenCostText.transform.parent.gameObject.SetActive(ItemInfo.Cost.ForestTokens > 0);
		IronBountyTokenCostText.text = ItemInfo.Cost.IronBountyTokens.ToString();
		IronBountyTokenCostText.transform.parent.gameObject.SetActive(ItemInfo.Cost.IronBountyTokens > 0);
		GoldBountyTokenCostText.text = ItemInfo.Cost.GoldBountyTokens.ToString();
		GoldBountyTokenCostText.transform.parent.gameObject.SetActive(ItemInfo.Cost.GoldBountyTokens > 0);
		MagicBG.enabled = itemInfo.GuaranteedRarity || ItemInfo.Item.UseMagicBackground();
		Button.onClick.RemoveAllListeners();
		Button.onClick.AddListener(() =>
		{
			OnSelected?.Invoke(ItemInfo);
		});
		if (ItemInfo.IsGamble)
		{
			if (EpicLoot.HasAuga)
			{
				Auga.API.Tooltip_MakeSimpleTooltip(gameObject);
			}
			Tooltip.m_topic = BuildGambleName(canAfford: true);
			Tooltip.m_text = GetGambleTooltip();
		}
		else
		{
			Tooltip.m_topic = Localization.instance.Localize(ItemInfo.Item.GetDecoratedName());
			if (EpicLoot.HasAuga)
			{
				Auga.API.Tooltip_MakeItemTooltip(gameObject, ItemInfo.Item);
			}
			else
			{
				Tooltip.m_text = Localization.instance.Localize(ItemInfo.Item.GetTooltip());
			}
		}
		ApplyAffordability(currencies);
	}

	public void ApplyAffordability(Currencies currencies)
	{
		bool flag = CanAfford(currencies);
		Color color = (flag ? _costTextColor : Color.grey);
		Icon.color = (flag ? Color.white : new Color(1f, 0f, 1f, 0f));
		CoinsCostText.color = color;
		ForestTokenCostText.color = color;
		IronBountyTokenCostText.color = color;
		GoldBountyTokenCostText.color = color;
		Image magicBG = MagicBG;
		Color color2;
		if (flag)
		{
			color2 = (ItemInfo.GuaranteedRarity ? EpicLoot.GetRarityColorARGB(ItemInfo.Rarity) : ItemInfo.Item.GetRarityColor());
		}
		else
		{
			color2 = new Color(1f, 0f, 1f, 0f);
		}
		magicBG.color = color2;
		NameText.text = (ItemInfo.IsGamble ? BuildGambleName(flag) : Localization.instance.Localize(ItemInfo.Item.GetDecoratedName(flag ? null : "#808080ff")));
	}

	private string BuildGambleName(bool canAfford)
	{
		string text;
		if (canAfford)
		{
			text = (ItemInfo.GuaranteedRarity ? EpicLoot.GetRarityColor(ItemInfo.Rarity) : "white");
		}
		else
		{
			text = "#808080ff";
		}
		string text2 = (ItemInfo.GuaranteedRarity ? EpicLoot.GetRarityDisplayName(ItemInfo.Rarity) : "$mod_epicloot_merchant_unknown");
		return Localization.instance.Localize("<color=" + text + ">" + text2 + " " + ItemInfo.Item.m_shared.m_name + "</color>");
	}

	private string GetGambleTooltip()
	{
		_sb.Clear();
		_sb.AppendLine(Localization.instance.Localize("$mod_epicloot_gamble_tooltip"));
		_sb.AppendLine();
		_sb.AppendLine(Localization.instance.Localize("$mod_epicloot_gamble_tooltip_chance"));
		float[] array = AdventureDataManager.Config.Gamble.GambleRarityChance;
		if (ItemInfo.GuaranteedRarity)
		{
			array = AdventureDataManager.Config.Gamble.GambleRarityChanceByRarity[(int)ItemInfo.Rarity];
		}
		string[] array2 = new string[1] { "$mod_epicloot_gamble_tooltip_nonmagic" }.Concat(Rarities.All.Select(EpicLoot.GetRarityDisplayName)).ToArray();
		float num = AdventureDataManager.Config.Gamble.GambleRarityChance.Sum();
		for (int i = 0; i < array2.Length; i++)
		{
			string arg = ((i == 0) ? "white" : EpicLoot.GetRarityColor((ItemRarity)(i - 1)));
			float num2 = ((i < array.Length) ? array[i] : 0f) / num * 100f;
			if ((double)num2 >= 0.01)
			{
				_sb.AppendLine($"<color={arg}>{array2[i]}: {num2:0.#}%</color>");
			}
		}
		return Localization.instance.Localize(_sb.ToString());
	}
}
