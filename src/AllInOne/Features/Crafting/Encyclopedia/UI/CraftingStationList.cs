using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public class CraftingStationList : MonoBehaviour
{
	public List<CraftingStationElement> stationElements = new List<CraftingStationElement>();

	private int currentPage;

	private float elementXSpace = 5f;

	[SerializeField]
	private Item activeStation;

	public Item ActiveStation
	{
		get
		{
			return activeStation;
		}
		private set
		{
			activeStation = value;
			UpdateButtons();
			this.OnStationChange?.Invoke();
		}
	}

	public event Action OnStationChange;

	public void SetStations(List<Item> stations)
	{
		ActiveStation = (stations.Contains(ActiveStation) ? ActiveStation : stations.FirstOrDefault());
		ClearStations();
		float num = ((RectTransform)Plugin.Instance.craftingStationTemplate.transform).sizeDelta.x + elementXSpace;
		float width = ((RectTransform)base.transform).rect.width;
		int stationsPerPage = GetStationsPerPage();
		float num2 = (width - num * (float)stationsPerPage + num) / 2f;
		for (int i = 0; i < stations.Count; i++)
		{
			Item station = stations[i];
			CraftingStationElement component = UnityEngine.Object.Instantiate(Plugin.Instance.craftingStationTemplate, base.transform).GetComponent<CraftingStationElement>();
			stationElements.Add(component);
			component.name = station.internalName;
			component.Station = station;
			component.UpdateIconAndTooltip();
			component.gameObject.SetActive(i >= currentPage * stationsPerPage && i < (currentPage + 1) * stationsPerPage);
			RectTransform rectTransform = (RectTransform)component.transform;
			float x = num2 + num * (float)(i % stationsPerPage);
			rectTransform.anchoredPosition = new Vector2(x, rectTransform.anchoredPosition.y);
			component.button.onClick.AddListener(delegate
			{
				ActiveStation = station;
			});
		}
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		int stationsPerPage = GetStationsPerPage();
		for (int i = 0; i < stationElements.Count; i++)
		{
			CraftingStationElement craftingStationElement = stationElements[i];
			ColorBlock colors = craftingStationElement.button.colors;
			colors.normalColor = ((ActiveStation == craftingStationElement.Station) ? Color.white : Color.gray);
			colors.highlightedColor = Color.white;
			colors.pressedColor = Color.white;
			colors.selectedColor = Color.white;
			craftingStationElement.button.colors = colors;
			craftingStationElement.icon.color = ((ActiveStation == craftingStationElement.Station) ? Color.white : Color.gray);
			craftingStationElement.gameObject.SetActive(i >= currentPage * stationsPerPage && i < (currentPage + 1) * stationsPerPage);
		}
	}

	private void ClearStations()
	{
		foreach (CraftingStationElement stationElement in stationElements)
		{
			UnityEngine.Object.Destroy(stationElement.gameObject);
		}
		stationElements.Clear();
		currentPage = 0;
	}

	public IEnumerable<RecipeInfo> FilterRecipes(IEnumerable<RecipeInfo> recipes)
	{
		if (ActiveStation == Plugin.Instance.allStations)
		{
			return recipes;
		}
		if (ActiveStation == Plugin.Instance.noStation)
		{
			return recipes.Where((RecipeInfo r) => r.Stations.Count == 0 || r.Stations.All((Part s) => s.item == null));
		}
		return recipes.Where((RecipeInfo r) => r.Stations.Count >= 1 && r.Stations[0].item == ActiveStation);
	}

	private int GetPageCount()
	{
		float num = ((RectTransform)Plugin.Instance.craftingStationTemplate.transform).sizeDelta.x + elementXSpace;
		float width = ((RectTransform)base.transform).rect.width;
		return Mathf.CeilToInt(num * (float)stationElements.Count / width);
	}

	private int GetStationsPerPage()
	{
		float num = ((RectTransform)Plugin.Instance.craftingStationTemplate.transform).sizeDelta.x + elementXSpace;
		float width = ((RectTransform)base.transform).rect.width;
		return Mathf.Max(1, Mathf.FloorToInt(width / num));
	}

	public void PrevPage()
	{
		currentPage = Mathf.Max(currentPage - 1, 0);
		UpdateButtons();
	}

	public void NextPage()
	{
		currentPage = Mathf.Min(currentPage + 1, GetPageCount());
		UpdateButtons();
	}

	public void PrevElement()
	{
		if (stationElements.Count != 0)
		{
			int num = stationElements.FindIndex((CraftingStationElement s) => s.Station == ActiveStation) - 1;
			if (num < 0)
			{
				num = stationElements.Count - 1;
			}
			currentPage = Mathf.FloorToInt((float)num / (float)GetStationsPerPage());
			ActiveStation = stationElements[num].Station;
		}
	}

	public void NextElement()
	{
		if (stationElements.Count != 0)
		{
			int num = stationElements.FindIndex((CraftingStationElement s) => s.Station == ActiveStation) + 1;
			if (num >= stationElements.Count)
			{
				num = 0;
			}
			currentPage = Mathf.FloorToInt((float)num / (float)GetStationsPerPage());
			ActiveStation = stationElements[num].Station;
		}
	}
}
