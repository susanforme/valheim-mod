using System;
using System.Collections.Generic;
using Auga;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Crafting;

public class AugmentChoiceDialog : MonoBehaviour
{
	public TMP_Text NameText;

	public TMP_Text Description;

	public Image Icon;

	public Image MagicBG;

	public List<Button> EffectChoiceButtons = new List<Button>();

	public bool IsAugaPanel;

	private AudioSource _audioSource;

	private int _choiceIndex;

	[UsedImplicitly]
	public void Awake()
	{
		_audioSource = transform.parent.GetComponent<AudioSource>();
		if (_audioSource == null)
		{
			_audioSource = transform.parent.gameObject.AddComponent<AudioSource>();
			_audioSource.playOnAwake = false;
		}
		EnchantingUIController.SetupUIAudioSource(_audioSource);
	}

	[UsedImplicitly]
	public void Update()
	{
		if (ZInput.IsGamepadActive())
		{
			if (_choiceIndex > 0 && ZInput.GetButtonDown("JoyLStickUp"))
			{
				_choiceIndex--;
				ZInput.ResetButtonStatus("JoyLStickUp");
			}
			else if (_choiceIndex < EffectChoiceButtons.Count - 1 && ZInput.GetButtonDown("JoyLStickDown"))
			{
				_choiceIndex++;
				ZInput.ResetButtonStatus("JoyLStickDown");
			}
			else if (ZInput.GetButtonDown("JoyLStickLeft"))
			{
				ZInput.ResetButtonStatus("JoyLStickLeft");
			}
			else if (ZInput.GetButtonDown("JoyLStickRight"))
			{
				ZInput.ResetButtonStatus("JoyLStickRight");
			}
			if (_choiceIndex >= 0 && _choiceIndex < EffectChoiceButtons.Count && ZInput.GetButton("JoyButtonA"))
			{
				EffectChoiceButtons[_choiceIndex].OnSubmit(null);
				ZInput.ResetButtonStatus("JoyButtonA");
			}
			GamepadScroll.ApplyRightStickY(GetComponentInChildren<Scrollbar>());
		}
		for (int i = 0; i < EffectChoiceButtons.Count; i++)
		{
			Transform transform = EffectChoiceButtons[i].transform.Find("ButtonFocus");
			if (transform != null)
			{
				transform.gameObject.SetActive(ZInput.IsGamepadActive() && i == _choiceIndex);
			}
		}
		if (ZInput.GetButtonDown("Inventory") || ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape))
		{
			EffectChoiceButtons[0].onClick.Invoke();
		}
		if (ZInput.IsGamepadActive() && ZInput.GetButtonDown("JoyButtonA"))
		{
			EffectChoiceButtons[_choiceIndex].onClick.Invoke();
		}
	}

	public void Show(ItemDrop.ItemData fromItem, int effectIndex, Action<ItemDrop.ItemData, int, MagicItemEffect> onCompleteCallback)
	{
		gameObject.SetActive(value: true);
		_audioSource.loop = true;
		_audioSource.clip = EpicAssets.ItemLoopSFX;
		_audioSource.Play();
		ItemRarity rarity = fromItem.GetRarity();
		MagicItem magicItem = fromItem.GetMagicItem();
		Color rarityColor = fromItem.GetRarityColor();
		if (MagicBG != null)
		{
			MagicBG.enabled = fromItem.IsMagic();
			MagicBG.color = rarityColor;
		}
		if (IsAugaPanel)
		{
			Auga.API.ComplexTooltip_SetItem(gameObject, fromItem);
		}
		if (NameText != null)
		{
			NameText.text = Localization.instance.Localize(fromItem.GetDecoratedName());
		}
		if (Description != null)
		{
			Description.text = Localization.instance.Localize(fromItem.GetTooltip());
			MagicTextShimmer.Ensure(Description);
		}
		if (Icon != null)
		{
			Icon.sprite = fromItem.GetIcon();
		}
		foreach (Button effectChoiceButton in EffectChoiceButtons)
		{
			effectChoiceButton.gameObject.SetActive(value: false);
		}
		List<MagicItemEffect> list = LootRoller.RollAugmentEffects(fromItem, magicItem, effectIndex);
		for (int i = 0; i < list.Count; i++)
		{
			MagicItemEffect effect = list[i];
			Button button = EffectChoiceButtons[i];
			button.gameObject.SetActive(value: true);
			TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
			string legendaryID = ((i == 0) ? magicItem.LegendaryID : null);
			componentInChildren.text = Localization.instance.Localize(((i == 0) ? "<color=white>($mod_epicloot_augment_keep)</color> " : "") + MagicEffectRarity.Decorate(effect.EffectType, MagicItem.GetEffectText(effect, rarity, showRange: true, legendaryID), allowAnimation: true));
			componentInChildren.color = rarityColor;
			if (IsAugaPanel)
			{
				Auga.API.Button_SetTextColors(button, Color.white, Color.white, Color.white, Color.white, Color.white, rarityColor);
			}
			ButtonTextColor component = button.GetComponent<ButtonTextColor>();
			if (component != null)
			{
				component.m_defaultColor = rarityColor;
			}
			button.onClick.RemoveAllListeners();
			if (EnchantCostsHelper.EffectIsDeprecated(effect.EffectType))
			{
				if (componentInChildren != null)
				{
					componentInChildren.color = new Color(componentInChildren.color.r, componentInChildren.color.g, componentInChildren.color.b, 0.5f);
				}
				button.interactable = false;
			}
			else
			{
				button.onClick.AddListener(() =>
				{
					onCompleteCallback(fromItem, effectIndex, effect);
					OnClose();
				});
			}
		}
	}

	public void OnClose()
	{
		_audioSource.loop = false;
		_audioSource.Stop();
		_audioSource.PlayOneShot(EpicAssets.AugmentItemSFX);
		gameObject.SetActive(value: false);
	}
}
