using System;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintDetailDisplay
{
	public Button CreateThumbnailButton;

	public Button RotateLeftButton;

	public Button RotateRightButton;

	public BlueprintLocation TabType { get; set; }

	private string TabName => Localization.instance.Localize(TabType switch
	{
		BlueprintLocation.Temporary => "$gui_bpmarket_clipboardblueprints",
		BlueprintLocation.Server => "$gui_bpmarket_serverblueprints",
		_ => "$gui_bpmarket_localblueprints"
	});

	public BlueprintDetailContent SelectedBlueprintDetail { get; set; }

	public Text ID { get; set; }

	public Text Creator { get; set; }

	public Text Count { get; set; }

	public Text SnapPoints { get; set; }

	public Text TerrainMods { get; set; }

	public Image Icon { get; set; }

	public InputField Name { get; set; }

	public InputField Category { get; set; }

	public InputField Description { get; set; }

	public Button ReloadButton { get; set; }

	public Button SaveButton { get; set; }

	public Button TransferButton { get; set; }

	public Button DeleteButton { get; set; }

	public UIConfirmationOverlay ConfirmationOverlay { get; set; } = new UIConfirmationOverlay();

	public void SetActive(BlueprintDetailContent blueprint)
	{
		if (ConfirmationOverlay.IsVisible())
		{
			return;
		}
		SelectedBlueprintDetail = blueprint;
		Name.onEndEdit.RemoveAllListeners();
		Category.onEndEdit.RemoveAllListeners();
		Description.onEndEdit.RemoveAllListeners();
		ID.text = blueprint.ID;
		Creator.text = blueprint.Creator;
		Count.text = blueprint.Count;
		SnapPoints.text = blueprint.SnapPoints;
		TerrainMods.text = blueprint.TerrainMods;
		if (blueprint.Icon == null)
		{
			Icon.gameObject.SetActive(value: false);
			Icon.sprite = null;
		}
		else
		{
			Icon.gameObject.SetActive(value: true);
			Icon.sprite = blueprint.Icon;
		}
		Name.text = blueprint.Name;
		Category.text = blueprint.Category;
		Description.text = blueprint.Description;
		Name.onEndEdit.AddListener(delegate(string text)
		{
			blueprint.Name = text;
		});
		Category.onEndEdit.AddListener(delegate(string text)
		{
			blueprint.Category = text;
		});
		Description.onEndEdit.AddListener(delegate(string text)
		{
			blueprint.Description = text;
		});
		CreateThumbnailButton.onClick.RemoveAllListeners();
		RotateLeftButton.onClick.RemoveAllListeners();
		RotateRightButton.onClick.RemoveAllListeners();
		if (blueprint.Icon == null)
		{
			CreateThumbnailButton.gameObject.SetActive(value: true);
			RotateLeftButton.gameObject.SetActive(value: false);
			RotateRightButton.gameObject.SetActive(value: false);
			CreateThumbnailButton.onClick.AddListener(delegate
			{
				BlueprintGUI.Instance.CreateThumbnail(blueprint, TabType);
			});
		}
		else
		{
			CreateThumbnailButton.gameObject.SetActive(value: false);
			RotateLeftButton.gameObject.SetActive(value: true);
			RotateRightButton.gameObject.SetActive(value: true);
			RotateLeftButton.onClick.AddListener(delegate
			{
				blueprint.AdditionalRotation -= 45;
				BlueprintGUI.Instance.CreateThumbnail(blueprint, TabType);
			});
			RotateRightButton.onClick.AddListener(delegate
			{
				blueprint.AdditionalRotation += 45;
				BlueprintGUI.Instance.CreateThumbnail(blueprint, TabType);
			});
		}
		SaveButton.onClick.RemoveAllListeners();
		TransferButton.onClick.RemoveAllListeners();
		DeleteButton.onClick.RemoveAllListeners();
		SaveButton.onClick.AddListener(delegate
		{
			ConfirmationOverlay.Show(Localization.instance.Localize("$gui_bpmarket_savebp", TabName, Name.text), delegate
			{
				BlueprintGUI.Instance.SaveBlueprint(blueprint, TabType);
			});
		});
		TransferButton.onClick.AddListener(delegate
		{
			ConfirmationOverlay.Show(Localization.instance.Localize("$gui_bpmarket_transferbp", TabName, Name.text), delegate
			{
				BlueprintGUI.Instance.TransferBlueprint(blueprint, TabType);
			});
		});
		DeleteButton.onClick.AddListener(delegate
		{
			ConfirmationOverlay.Show(Localization.instance.Localize("$gui_bpmarket_deletebp", TabName, Name.text), delegate
			{
				BlueprintGUI.Instance.DeleteBlueprint(blueprint, TabType);
			});
		});
	}

	public void Clear()
	{
		Name.onEndEdit.RemoveAllListeners();
		Category.onEndEdit.RemoveAllListeners();
		Description.onEndEdit.RemoveAllListeners();
		CreateThumbnailButton.onClick.RemoveAllListeners();
		RotateLeftButton.onClick.RemoveAllListeners();
		RotateRightButton.onClick.RemoveAllListeners();
		SaveButton.onClick.RemoveAllListeners();
		TransferButton.onClick.RemoveAllListeners();
		DeleteButton.onClick.RemoveAllListeners();
		ID.text = "ID";
		Creator.text = null;
		Count.text = null;
		SnapPoints.text = null;
		TerrainMods.text = null;
		Icon.sprite = null;
		Icon.gameObject.SetActive(value: false);
		CreateThumbnailButton.gameObject.SetActive(value: false);
		RotateLeftButton.gameObject.SetActive(value: false);
		RotateRightButton.gameObject.SetActive(value: false);
		Name.text = null;
		Category.text = null;
		Description.text = null;
	}

	public void Register(Transform contentTransform, BlueprintLocation tabType)
	{
		TabType = tabType;
		try
		{
			ConfirmationOverlay = new UIConfirmationOverlay();
			Transform overlayTransform = contentTransform.Find("ConfirmationOverlay");
			ConfirmationOverlay.Register(overlayTransform);
			Transform transform = contentTransform.Find("Detail");
			ID = transform.Find("ID").GetComponent<Text>();
			Creator = transform.Find("Creator").GetComponent<Text>();
			Count = transform.Find("Count").GetComponent<Text>();
			SnapPoints = transform.Find("SnapPoints").GetComponent<Text>();
			TerrainMods = transform.Find("TerrainMods").GetComponent<Text>();
			Icon = transform.Find("Thumbnail").GetComponent<Image>();
			Icon.gameObject.SetActive(value: false);
			Name = transform.Find("Name").GetComponent<InputField>();
			Category = transform.Find("Category").GetComponent<InputField>();
			Description = transform.Find("Description").GetComponent<InputField>();
			CreateThumbnailButton = transform.Find("CreateThumbnail").GetComponent<Button>();
			RotateLeftButton = transform.Find("RotateLeft").GetComponent<Button>();
			RotateRightButton = transform.Find("RotateRight").GetComponent<Button>();
			ReloadButton = transform.Find("RefreshButton").GetComponent<Button>();
			SaveButton = transform.Find("SaveButton").GetComponent<Button>();
			TransferButton = transform.Find("TransferButton").GetComponent<Button>();
			DeleteButton = transform.Find("DeleteButton").GetComponent<Button>();
			if (tabType == BlueprintLocation.Local)
			{
				TransferButton.GetComponentInChildren<Text>().text = "$gui_bpmarket_upload";
			}
			if (tabType == BlueprintLocation.Temporary)
			{
				ReloadButton.gameObject.SetActive(value: false);
				TransferButton.gameObject.SetActive(value: false);
			}
			if (tabType == BlueprintLocation.Server)
			{
				TransferButton.GetComponentInChildren<Text>().text = "$gui_bpmarket_download";
			}
			Image component = ReloadButton.transform.Find("Image").GetComponent<Image>();
			component.sprite = GUIManager.Instance.GetSprite("refresh_icon");
			Outline outline = component.gameObject.AddComponent<Outline>();
			outline.effectColor = Color.black;
			ReloadButton.onClick.AddListener(delegate
			{
				BlueprintGUI.Instance.ReloadBlueprints(TabType);
			});
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in BlueprintDetailDisplay: {arg}");
		}
	}
}
