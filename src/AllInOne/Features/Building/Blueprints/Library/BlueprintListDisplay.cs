using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintListDisplay
{
	public BlueprintLocation TabType { get; set; }

	private GameObject BlueprintCategoryPrefab { get; set; }

	private GameObject BlueprintEntryPrefab { get; set; }

	public Transform ScrollContentParent { get; set; }

	public UIConfirmationOverlay ConfirmationOverlay { get; set; } = new UIConfirmationOverlay();

	public List<GameObject> Categories { get; set; } = new List<GameObject>();

	public List<BlueprintDetailContent> Blueprints { get; set; } = new List<BlueprintDetailContent>();

	public void AddCategory(string name)
	{
		try
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(BlueprintCategoryPrefab, ScrollContentParent);
			gameObject.SetActive(value: true);
			gameObject.GetComponent<Text>().text = name;
			Categories.Add(gameObject);
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed to create new category: {arg}");
		}
	}

	public BlueprintDetailContent AddBlueprint(string id, Blueprint bp)
	{
		if (Blueprints.Any((BlueprintDetailContent i) => i.ID == id))
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Blueprint {id} already exists in {this}.");
			return null;
		}
		BlueprintDetailContent newBp = new BlueprintDetailContent();
		try
		{
			newBp.ContentHolder = UnityEngine.Object.Instantiate(BlueprintEntryPrefab, ScrollContentParent);
			newBp.ContentHolder.SetActive(value: true);
			newBp.Button = newBp.ContentHolder.GetComponent<Button>();
			newBp.Text = newBp.ContentHolder.transform.Find("Text").GetComponent<Text>();
			newBp.ID = bp.ID;
			newBp.Name = bp.Name;
			newBp.Category = bp.Category;
			newBp.Creator = bp.Creator;
			newBp.Count = bp.GetPieceCount().ToString();
			newBp.SnapPoints = bp.GetSnapPointCount().ToString();
			newBp.TerrainMods = bp.GetTerrainModCount().ToString();
			newBp.Description = bp.Description;
			newBp.Text.text = bp.ToGUIString();
			if (bp.Thumbnail != null)
			{
				newBp.Icon = Sprite.Create(bp.Thumbnail, new Rect(0f, 0f, bp.Thumbnail.width, bp.Thumbnail.height), Vector2.zero);
			}
			newBp.Button.onClick.AddListener(delegate
			{
				BlueprintGUI.Instance.ShowBlueprint(newBp, TabType);
			});
			newBp.AdditionalRotation = 0;
			Blueprints.Add(newBp);
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed to load new blueprint: {arg}");
		}
		return newBp;
	}

	public BlueprintDetailContent RemoveBlueprint(string id)
	{
		BlueprintDetailContent blueprintDetailContent = Blueprints.FirstOrDefault((BlueprintDetailContent i) => i.ID == id);
		if (blueprintDetailContent != null)
		{
			Blueprints.Remove(blueprintDetailContent);
			UnityEngine.Object.Destroy(blueprintDetailContent.ContentHolder);
			return blueprintDetailContent;
		}
		return null;
	}

	public void Register(Transform contentTransform, BlueprintLocation tabType)
	{
		TabType = tabType;
		try
		{
			BlueprintCategoryPrefab = contentTransform.Find("List/ListCategory").gameObject;
			BlueprintEntryPrefab = contentTransform.Find("List/ListEntry").gameObject;
			ScrollContentParent = contentTransform.Find("List/Viewport/Content");
			ConfirmationOverlay = new UIConfirmationOverlay();
			Transform overlayTransform = contentTransform.Find("ConfirmationOverlay");
			ConfirmationOverlay.Register(overlayTransform);
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in BlueprintListDisplay: {arg}");
		}
	}
}
