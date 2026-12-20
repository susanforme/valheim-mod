using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot;

public class EnchantmentElement : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	public static readonly List<EnchantmentElement> elements = new List<EnchantmentElement>();

	public Button button;

	public Image selected;

	public Image background;

	public TextMeshProUGUI label;

	public UITooltip uiTooltip;

	[NonSerialized]
	public MagicItemEffect _effect;

	[NonSerialized]
	public MagicItemEffectDefinition _definition;

	[NonSerialized]
	public MagicItemEffectDefinition.ValueDef _values;

	[NonSerialized]
	public int index;

	private bool canBeTempered;

	public static implicit operator bool(EnchantmentElement e)
	{
		return e != null;
	}

	public void Awake()
	{
		elements.Add(this);
	}

	public void SetEffect(MagicItemEffect effect, MagicItem magicItem)
	{
		ItemRarity rarity = magicItem.Rarity;
		_effect = effect;
		_definition = MagicItemEffectDefinitions.Get(effect.EffectType);
		_values = TemperData.GetTemperRange(magicItem, effect);
		string effectTextGeneric = MagicItem.GetEffectTextGeneric(_definition, $"<b><color=yellow>{effect.EffectValue}</color></b>");
		canBeTempered = TemperData.IsTemperable(magicItem, effect);
		label.text = effectTextGeneric;
		if (!canBeTempered)
		{
			button.interactable = false;
			label.color = Color.gray;
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine($"$mod_epicloot_min: {_values.MinValue}");
		stringBuilder.AppendLine($"$mod_epicloot_max: {_values.MaxValue}");
		stringBuilder.AppendLine($"$mod_epicloot_increment: {_values.Increment}\n");
		uiTooltip.Set("<color=" + EpicLoot.GetRarityColor(rarity) + ">" + effectTextGeneric + "</color>", stringBuilder.ToString(), TemperPanel.Instance.tooltipAnchor);
	}

	public void OnDestroy()
	{
		elements.Remove(this);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (canBeTempered)
		{
			background.color = new Color(0.625f, 0.625f, 0.625f, 1f);
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (canBeTempered)
		{
			background.color = new Color(0.35f, 0.35f, 0.35f, 1f);
		}
	}
}
