using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot;
using EpicLoot.CraftingV2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public abstract class EnchantingTableUIPanelBase : MonoBehaviour
{
	public const float CountdownTime = 0.8f;

	public const string MainActionButton = "JoyButtonX";

	public MultiSelectItemList AvailableItems;

	public Button MainButton;

	public GameObject LevelDisplay;

	public GuiBar ProgressBar;

	public AudioSource Audio;

	public AudioClip ProgressLoopSFX;

	public AudioClip CompleteSFX;

	public AudioClip MainActionSFX;

	protected bool _inProgress;

	protected float _countdown;

	protected TMP_Text _buttonLabel;

	protected string _defaultButtonLabelText;

	protected bool _locked;

	protected bool _awaitingPayment;

	private GameObject _mainButtonGamepadHint;

	protected virtual string MainActionInput => "JoyButtonX";

	protected abstract void DoMainAction();

	protected abstract void OnSelectedItemsChanged();

	public virtual void Awake()
	{
		if (AvailableItems != null)
		{
			AvailableItems.OnSelectedItemsChanged += OnSelectedItemsChanged;
			AvailableItems.GiveFocus(focused: true, 0);
		}
		if (MainButton != null)
		{
			MainButton.onClick.AddListener(OnMainButtonClicked);
			_buttonLabel = FindButtonLabel(MainButton);
			_defaultButtonLabelText = _buttonLabel.text;
			_mainButtonGamepadHint = FindGamepadHint(MainButton.transform);
		}
		EnchantingUIController.SetupUIAudioSource(Audio);
		EnchantingUIController.SetupUIAudioSources(gameObject);
	}

	public void ReplaceMainButton(Button button)
	{
		MainButton = button;
		_buttonLabel = FindButtonLabel(button) ?? _buttonLabel;
		_mainButtonGamepadHint = FindGamepadHint(button.transform);
	}

	private static TMP_Text FindButtonLabel(Button button)
	{
		TMP_Text[] componentsInChildren = button.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			if (tMP_Text.GetComponent<GamepadGlyph>() == null)
			{
				return tMP_Text;
			}
		}
		return null;
	}

	protected static GameObject FindGamepadHint(Transform button)
	{
		for (int i = 0; i < button.childCount; i++)
		{
			Transform child = button.GetChild(i);
			if (child.name.StartsWith("Hint", StringComparison.Ordinal))
			{
				return child.gameObject;
			}
		}
		return null;
	}

	private void UpdateMainButtonGamepadInput()
	{
		if (!(MainButton == null))
		{
			bool flag = ZInput.IsGamepadActive() && (_inProgress || !_locked) && MainButton.IsInteractable();
			if (_mainButtonGamepadHint != null && _mainButtonGamepadHint.activeSelf != flag)
			{
				_mainButtonGamepadHint.SetActive(flag);
			}
			if (flag && ZInput.GetButtonDown(MainActionInput))
			{
				ZInput.ResetButtonStatus(MainActionInput);
				OnMainButtonClicked();
			}
		}
	}

	private void UpdateDPadHorizontalInput()
	{
		if (!ZInput.IsGamepadActive())
		{
			return;
		}
		int direction;
		if (ZInput.GetButtonDown("JoyDPadLeft"))
		{
			direction = -1;
			ZInput.ResetButtonStatus("JoyDPadLeft");
		}
		else
		{
			if (!ZInput.GetButtonDown("JoyDPadRight"))
			{
				return;
			}
			direction = 1;
			ZInput.ResetButtonStatus("JoyDPadRight");
		}
		OnDPadHorizontal(direction);
	}

	protected virtual void OnDPadHorizontal(int direction)
	{
	}

	protected virtual void OnMainButtonClicked()
	{
		if (!_awaitingPayment)
		{
			if (MainActionSFX != null)
			{
				Audio.PlayOneShot(MainActionSFX);
			}
			if (_inProgress)
			{
				Cancel();
			}
			else
			{
				StartProgress();
			}
		}
	}

	public virtual void DeselectAll()
	{
		AvailableItems?.DeselectAll();
	}

	public virtual void Update()
	{
		UpdateMainButtonGamepadInput();
		UpdateDPadHorizontalInput();
		if (ProgressBar != null)
		{
			ProgressBar.gameObject.SetActive(_inProgress);
		}
		if (LevelDisplay != null)
		{
			LevelDisplay.gameObject.SetActive(!_inProgress);
		}
		if (!_inProgress)
		{
			return;
		}
		if (ProgressBar != null)
		{
			ProgressBar.SetValue(0.8f - _countdown);
		}
		_countdown -= Time.deltaTime;
		if (_countdown < 0f)
		{
			_inProgress = false;
			_countdown = 0f;
			if (Audio != null)
			{
				Audio.loop = false;
				Audio.Stop();
			}
			DoMainAction();
			PlayCompleteSFX();
		}
	}

	private void PlayCompleteSFX()
	{
		AudioClip completeAudioClip = GetCompleteAudioClip();
		if (Audio != null && completeAudioClip != null)
		{
			Audio.PlayOneShot(completeAudioClip);
		}
	}

	protected virtual AudioClip GetCompleteAudioClip()
	{
		return CompleteSFX;
	}

	public virtual void StartProgress()
	{
		_buttonLabel.text = Localization.instance.Localize("$menu_cancel");
		_inProgress = true;
		_countdown = 0.8f;
		if (ProgressBar != null)
		{
			ProgressBar.SetMaxValue(0.8f);
		}
		if (Audio != null)
		{
			Audio.loop = true;
			Audio.clip = ProgressLoopSFX;
			Audio.Play();
		}
		Lock();
	}

	public virtual bool CanCancel()
	{
		return _inProgress;
	}

	public virtual void Cancel()
	{
		_buttonLabel.text = Localization.instance.Localize(_defaultButtonLabelText);
		_inProgress = false;
		_countdown = 0f;
		if (Audio != null)
		{
			Audio.loop = false;
			Audio.Stop();
		}
		Unlock();
	}

	public virtual void Lock()
	{
		_locked = true;
		MultiSelectItemList[] componentsInChildren = GetComponentsInChildren<MultiSelectItemList>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].Lock();
		}
		EnchantingTableUI.instance.LockTabs();
	}

	public virtual void Unlock()
	{
		_locked = false;
		MultiSelectItemList[] componentsInChildren = GetComponentsInChildren<MultiSelectItemList>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].Unlock();
		}
		EnchantingTableUI.instance.UnlockTabs();
	}

	protected void PayThen(InventoryManagement.Payment payment, Action<InventoryManagement.Receipt> onPaid, Action onFailed)
	{
		_awaitingPayment = true;
		Lock();
		InventoryManagement.Instance.Pay(payment, (InventoryManagement.Receipt receipt) =>
		{
			_awaitingPayment = false;
			Unlock();
			if (receipt == null)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
				onFailed?.Invoke();
			}
			else
			{
				onPaid(receipt);
			}
		});
	}

	protected internal static bool LocalPlayerCanAffordCost(List<InventoryItemListElement> cost)
	{
		if (Player.m_localPlayer.NoCostCheat())
		{
			return true;
		}
		foreach (InventoryItemListElement item2 in cost)
		{
			ItemDrop.ItemData item = item2.GetItem();
			if (!InventoryManagement.Instance.HasItem(item))
			{
				return false;
			}
		}
		return true;
	}

	protected static bool LocalPlayerCanAffordCostOrNone(List<InventoryItemListElement> cost)
	{
		if (cost == null || cost.Count == 0)
		{
			return true;
		}
		if (Player.m_localPlayer != null)
		{
			return LocalPlayerCanAffordCost(cost);
		}
		return false;
	}

	protected static float GetCostReduction(float value)
	{
		if (value != 0f && !float.IsNaN(value))
		{
			return 1f - value / 100f;
		}
		return 1f;
	}

	protected static float GetPowerModifier(float value)
	{
		if (!float.IsNaN(value))
		{
			return value / 100f;
		}
		return 1f;
	}

	protected internal static void NotifyItemsUnavailable(params ItemDrop.ItemData[] items)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && items != null)
		{
			string text = string.Join(", ", (from x in items
				where x?.m_shared != null
				select Localization.instance.Localize(x.GetDecoratedName())).Distinct());
			if (text.Length != 0)
			{
				localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_item_unavailable", text));
			}
		}
	}

	protected static void GiveItemsToPlayer(List<InventoryItemListElement> sacrificeProducts)
	{
		foreach (InventoryItemListElement sacrificeProduct in sacrificeProducts)
		{
			ItemDrop.ItemData item = sacrificeProduct.GetItem();
			InventoryManagement.Instance.GiveItem(item);
		}
	}
}
