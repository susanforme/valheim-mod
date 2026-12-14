// The batch-crafting icon and the building menu share one RecipePinner list and HUD.
using AllInOne.RecipePins;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.RecipeTracking;

[HarmonyPatch(typeof(InventoryGui), "Awake")]
internal static class InventoryGuiAwakePatch
{
	private static void Postfix(InventoryGui __instance)
	{
		var icon = __instance.m_recipeIcon;
		if (!icon || !__instance.m_craftButton) return;
		var button = Object.Instantiate(__instance.m_craftButton, icon.transform);
		button.name = "AddToRecipeTracker";
		button.interactable = true;
		var rect = button.GetComponent<RectTransform>();
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = rect.offsetMax = Vector2.zero;
		button.onClick = new Button.ButtonClickedEvent();
		button.onClick.AddListener(() => PinModule.TrackSelected(__instance, BatchCraftSettings.MinusKeybind.Value.IsKeyHeld()));
		icon.gameObject.AddComponent<RecipeButtonElement>().Initialize(button);
	}
}

internal sealed class RecipeButtonElement : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	private Button button;
	private TextMeshProUGUI label;
	private bool hovering;

	internal void Initialize(Button control)
	{
		button = control;
		label = control.GetComponentInChildren<TextMeshProUGUI>(true);
		button.gameObject.SetActive(false);
	}

	public void OnPointerEnter(PointerEventData _) => hovering = true;
	public void OnPointerExit(PointerEventData _) => hovering = false;
	private void OnDisable() => hovering = false;

	private void Update()
	{
		if (!button) return;
		bool show = hovering && PinModule.Enabled && !PinModule.DialogOpen;
		if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
		if (show && label) label.text = BatchCraftSettings.MinusKeybind.Value.IsKeyHeld() ? "−" : "+";
	}
}
