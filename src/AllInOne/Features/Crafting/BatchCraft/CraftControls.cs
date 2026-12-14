// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System.Globalization;
using AzuAntiArthriticCrafting.Patches;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AzuAntiArthriticCrafting
{
	public class FavoriteStarHider : MonoBehaviour
	{
		private void Update()
		{
			if (!(InventoryGui.instance == null))
			{
				if (!InventoryGui.instance.InCraftTab() || BatchCraftSettings.FavoritingSystem.IsOff())
				{
					base.gameObject.SetActive(value: false);
				}
				else
				{
					base.gameObject.SetActive(value: true);
				}
			}
		}
	}
	public class MaxCraftAmount : MonoBehaviour
	{
		internal const string objectName = "AAAMaxCraftAmountText";

		private Recipe? _lastRecipe;

		private TextMeshProUGUI _maxCraftAmountText;

		public static bool InventoryChanged;

		private void Awake()
		{
			GameObject gameObject = base.gameObject;
			Transform transform = gameObject.transform.Find("Text");
			if (transform == null)
			{
				BatchCraftSettings.Log.LogWarning("Could not find 'Text' child object under " + gameObject.name);
				return;
			}
			TextMeshProUGUI component = transform.GetComponent<TextMeshProUGUI>();
			if (component == null)
			{
				BatchCraftSettings.Log.LogWarning("Could not find TextMeshProUGUI component on 'Text' child object under " + gameObject.name);
				return;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(component.gameObject, gameObject.transform, worldPositionStays: true);
			gameObject2.name = "AAAMaxCraftAmountText";
			_maxCraftAmountText = gameObject2.GetComponent<TextMeshProUGUI>();
			_maxCraftAmountText.text = string.Empty;
			_maxCraftAmountText.font = component.font;
			_maxCraftAmountText.fontSize = 20f;
			_maxCraftAmountText.fontSizeMax = 20f;
			_maxCraftAmountText.fontStyle = component.fontStyle;
			_maxCraftAmountText.color = component.color;
			_maxCraftAmountText.alignment = TextAlignmentOptions.Center;
			_maxCraftAmountText.rectTransform.sizeDelta = Vector2.zero;
			_maxCraftAmountText.rectTransform.anchoredPosition = new Vector2(0f, -35f);
			_lastRecipe = null;
		}

		private void Update()
		{
			if (BatchCraftSettings.ShowMaxCraftAmountToggle == null || BatchCraftSettings.ShowMaxCraftAmountToggle.IsOff())
			{
				if (_maxCraftAmountText != null && _maxCraftAmountText.gameObject.activeSelf)
				{
					_maxCraftAmountText.gameObject.SetActive(value: false);
				}
				return;
			}
			if (_maxCraftAmountText != null && !_maxCraftAmountText.gameObject.activeSelf)
			{
				_maxCraftAmountText.gameObject.SetActive(value: true);
			}
			if (InventoryGui.instance == null)
			{
				return;
			}
			if (!InventoryGui.instance.InCraftTab() && !InventoryGui.instance.InUpradeTab())
			{
				if (_maxCraftAmountText != null && _maxCraftAmountText.gameObject.activeSelf)
				{
					_maxCraftAmountText.gameObject.SetActive(value: false);
				}
				return;
			}
			Recipe recipe = InventoryGui.instance.m_selectedRecipe.Recipe;
			if (!(_lastRecipe != recipe) && !InventoryChanged)
			{
				return;
			}
			if (_maxCraftAmountText != null)
			{
				if (Player.m_localPlayer != null && Player.m_localPlayer.NoCostCheat())
				{
					_maxCraftAmountText.text = Localization.instance.Localize("$aaa_maxcraftamount: ∞");
				}
				else
				{
					int maxAmountCached = AAACraft.GetMaxAmountCached();
					_maxCraftAmountText.text = Localization.instance.Localize("$aaa_maxcraftamount: " + maxAmountCached.ToString(CultureInfo.InvariantCulture));
				}
			}
			_lastRecipe = recipe;
			InventoryChanged = false;
		}
	}
	[HarmonyPatch(typeof(Inventory), "Changed")]
	internal static class InventoryChangedPatch
	{
		private static void Postfix(Inventory __instance)
		{
			if (__instance.m_onChanged != null)
			{
				MaxCraftAmount.InventoryChanged = true;
			}
		}
	}
	public class NoCostReqHandler : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
	{
		private bool isHovering;

		internal Piece.Requirement m_requirement;

		public void OnPointerEnter(PointerEventData eventData)
		{
			isHovering = true;
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			isHovering = false;
		}

		public void OnPointerClick(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Right && isHovering)
			{
				AllInOne.BatchGrant.Request(m_requirement, AAACraft.SelectedAmount);
			}
		}
	}
	public class ScrollableInputField : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
	{
		public TMP_InputField inputField;

		public static ScrollableInputField instance;

		internal bool isHovering;

		private float gamepadScrollCooldown = 0.1f;

		private float lastGamepadScrollTime;

		private ButtonSfx? buttonSound;

		private void Awake()
		{
			instance = this;
			inputField = GetComponent<TMP_InputField>();
			if ((bool)InventoryGui.instance)
			{
				buttonSound = InventoryGui.instance.m_tabCraft.GetComponent<ButtonSfx>();
			}
		}

		private void Update()
		{
			if (InventoryGui.instance == null)
			{
				return;
			}
			InventoryGui.instance.m_multiCrafting = false;
			InventoryGui.instance.m_multiCraftAmount = 1;
			if (!isHovering || !inputField || !inputField.interactable)
			{
				return;
			}
			float time = Time.time;
			float num = Input.GetAxis("Mouse ScrollWheel");
			if (ZInput.IsGamepadActive() && time - lastGamepadScrollTime >= gamepadScrollCooldown)
			{
				if (ZInput.GetButton("JoyCamZoomIn") || ZInput.GetButton("Forward"))
				{
					num += 0.1f;
					lastGamepadScrollTime = time;
				}
				else if (ZInput.GetButton("JoyCamZoomOut") || ZInput.GetButton("Backward"))
				{
					num -= 0.1f;
					lastGamepadScrollTime = time;
				}
			}
			if (Mathf.Abs(num) < float.Epsilon)
			{
				return;
			}
			int maxAmountCached = AAACraft.GetMaxAmountCached();
			bool flag = (ZInput.IsGamepadActive() && ZInput.GetButton("JoyAltKeys") && !Hud.InRadial()) || BatchCraftSettings.IncrementalModifier.Value.IsKeyHeld();
			bool num2 = BatchCraftSettings.MaxCraftModifier.Value.IsKeyHeld() || (ZInput.IsGamepadActive() && ZInput.GetButton("JoyRStick") && !Hud.InRadial());
			int num3 = 1;
			if (!int.TryParse(inputField.text, out var result))
			{
				result = 1;
			}
			int num4 = (int)Mathf.Sign(num);
			if (num2)
			{
				result = ((num4 <= 0) ? 1 : maxAmountCached);
				result = Mathf.Clamp(result, 1, Mathf.Max(1, 100));
				if (buttonSound) buttonSound.OnClick();
				inputField.text = result.ToString(CultureInfo.InvariantCulture);
				return;
			}
			if (flag)
			{
				num3 = Mathf.Max(1, BatchCraftSettings.IncrementalAmount.Value);
				result = ((num4 <= 0) ? ((result <= num3) ? 1 : (result - num3)) : ((result == 1) ? num3 : (result + num3)));
			}
			else
			{
				result += num4;
			}
			result = Mathf.Clamp(result, 1, Mathf.Max(1, 100));
			if ((bool)InventoryGui.instance)
			{
				if (buttonSound) buttonSound.OnClick();
				ItemDrop.ItemData itemData = InventoryGui.instance.m_selectedRecipe.ItemData;
				if (itemData != null)
				{
					int maxQuality = itemData.m_shared.m_maxQuality;
					int quality = itemData.m_quality;
					if (maxQuality > 0)
					{
						result = Mathf.Clamp(result, 1, maxQuality - quality);
					}
				}
			}
			inputField.text = result.ToString(CultureInfo.InvariantCulture);
			Recipe recipe = InventoryGui.instance?.m_selectedRecipe.Recipe;
			if (recipe != null)
			{
				ItemDrop.ItemData itemData2 = InventoryGui.instance?.m_selectedRecipe.ItemData;
				int qualityLevel = ((itemData2 == null) ? 1 : (itemData2.m_quality + 1));
				if (Player.m_localPlayer != null && Player.m_localPlayer.HaveRequirementItems(recipe, false, qualityLevel, 1))
				{
					InventoryGui.instance.m_craftButton.interactable = true;
				}
			}
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			TurnOnHover();
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			TurnOffHover();
		}

		public void OnSelect(BaseEventData eventData)
		{
			TurnOnHover();
		}

		public void OnDeselect(BaseEventData eventData)
		{
			TurnOffHover();
		}

		public static void TurnOffHover()
		{
			instance.isHovering = false;
		}

		public static void TurnOnHover()
		{
			instance.isHovering = true;
		}

		internal int GetMaxCraftAmount()
		{
			return AzuAntiArthriticCrafting.Utilities.Utilities.CalculateMaxCraftAmount();
		}
	}
}
