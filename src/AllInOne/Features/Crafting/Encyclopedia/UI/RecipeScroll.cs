using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public class RecipeScroll : MonoBehaviour
{
	[SerializeField]
	private ScrollRect scrollRect = null;

	[SerializeField]
	private Text title = null;

	private List<RecipeInfo> recipes = new List<RecipeInfo>();

	[NonSerialized]
	private readonly Dictionary<RecipeInfo, RectTransform> rows = new Dictionary<RecipeInfo, RectTransform>();

	private const float RowHeight = 70f;

	private BaseUI baseUI;

	public void Init(BaseUI baseUI)
	{
		this.baseUI = baseUI;
		scrollRect.onValueChanged.AddListener(delegate
		{
			UpdateHidden();
		});
	}

	public void Clear()
	{
		foreach (RectTransform value in rows.Values)
		{
			UnityEngine.Object.Destroy(value.gameObject);
		}
		rows.Clear();
		recipes.Clear();
	}

	public void SetRecipes(Item targetItem, IEnumerable<RecipeInfo> newRecipes)
	{
		recipes = (from r in newRecipes
			where !r.IsUpgrade(out var item) || item == targetItem
			orderby r.Stations.Sum((Part s) => s.quality)
			select r).Distinct().ToList();
		float num = 0f;
		float num2 = 0f;
		foreach (RecipeInfo activeRecipe in GetActiveRecipes())
		{
			num = Mathf.Max(num, activeRecipe.Width);
			num2 += 70f;
		}
		scrollRect.content.sizeDelta = new Vector2(num, num2 + 5f);
		UpdateHidden();
	}

	public void UpdateHidden()
	{
		Rect rect = ((RectTransform)scrollRect.transform).rect;
		Vector2 anchoredPosition = scrollRect.content.anchoredPosition;
		float num = -35f;
		foreach (RecipeInfo activeRecipe in GetActiveRecipes())
		{
			bool flag = num > 0f - anchoredPosition.y + 40f || num < 0f - anchoredPosition.y - rect.height - 40f;
			if (flag && rows.ContainsKey(activeRecipe))
			{
				UnityEngine.Object.Destroy(rows[activeRecipe].gameObject);
				rows.Remove(activeRecipe);
			}
			else if (!flag && !rows.ContainsKey(activeRecipe))
			{
				RectTransform rectTransform = SpawnRecipe(activeRecipe, scrollRect.content, num);
				rectTransform.gameObject.SetActive(value: true);
				rows.Add(activeRecipe, rectTransform);
			}
			num -= 70f;
		}
	}

	public RectTransform SpawnRecipe(RecipeInfo recipe, RectTransform root, float posY)
	{
		RectTransform rectTransform = (RectTransform)UnityEngine.Object.Instantiate(baseUI.rowPrefab, root).transform;
		rectTransform.anchoredPosition = new Vector2(25f, posY);
		float posX = 25f;
		float deltaX = 0f;
		foreach (KeyValuePair<Amount, List<Part>> ingredient in recipe.Ingredients)
		{
			if (recipe.Ingredients.Count > 1 || ingredient.Key.min != 1 || ingredient.Key.max != 1 || Math.Abs(ingredient.Key.chance - 1f) > 0.01f)
			{
				RectTransform rectTransform2 = SpawnRowElement(baseUI.recipeDroppedTextPrefab, rectTransform, new Vector2(0f, -25f), ref posX, out deltaX);
				Text component = rectTransform2.GetComponent<Text>();
				component.text = ingredient.Key.ToString();
				Styling.ApplyText(component, GUIManager.Instance.AveriaSerif, Color.white, 14);
			}
			foreach (Part item in ingredient.Value)
			{
				SpawnItem(item, rectTransform, new Vector2(0f, -25f), ref posX, out deltaX);
			}
		}
		if (recipe.Stations.Count == 0)
		{
			SpawnRowElement(baseUI.arrowPrefab, rectTransform, new Vector2(-15f, -25f), ref posX, out deltaX);
		}
		else
		{
			float posX2 = posX;
			SpawnRowElement(baseUI.arrowPrefab, rectTransform, new Vector2(-5f, -15f), ref posX2, out var deltaX2);
			foreach (Part station in recipe.Stations)
			{
				RectTransform rectTransform3 = SpawnRowElement(baseUI.itemPrefab, rectTransform, new Vector2(-5f, -40f), ref posX, out deltaX2);
				posX -= 15f;
				rectTransform3.sizeDelta = new Vector2(30f, 30f);
				DisplayItem component2 = rectTransform3.GetComponent<DisplayItem>();
				component2.Init(baseUI);
				component2.SetItem(station.item, station.quality);
			}
			posX += 5f;
		}
		foreach (KeyValuePair<Amount, List<Part>> result in recipe.Results)
		{
			if (recipe.Results.Count > 1 || result.Key.min != 1 || result.Key.max != 1 || Math.Abs(result.Key.chance - 1f) > 0.01f)
			{
				RectTransform rectTransform4 = SpawnRowElement(baseUI.recipeDroppedTextPrefab, rectTransform, new Vector2(0f, -25f), ref posX, out deltaX);
				Text component3 = rectTransform4.GetComponent<Text>();
				component3.text = result.Key.ToString();
				Styling.ApplyText(component3, GUIManager.Instance.AveriaSerif, Color.white, 14);
			}
			foreach (Part item2 in result.Value)
			{
				SpawnItem(item2, rectTransform, new Vector2(0f, -25f), ref posX, out deltaX);
			}
		}
		return rectTransform;
	}

	private void SpawnItem(Part part, Transform root, Vector2 relPos, ref float posX, out float deltaX)
	{
		RectTransform rectTransform = SpawnRowElement(baseUI.itemPrefab, root, relPos, ref posX, out deltaX);
		DisplayItem component = rectTransform.GetComponent<DisplayItem>();
		component.Init(baseUI);
		component.SetItem(part.item, part.quality);
		component.SetCount(part.amount.ToString());
	}

	private static RectTransform SpawnRowElement(GameObject prefab, Transform parent, Vector2 relPos, ref float posX, out float deltaX)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, parent);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchoredPosition = relPos + new Vector2(posX, 0f);
		deltaX = rectTransform.sizeDelta.x;
		posX += deltaX;
		return rectTransform;
	}

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
		scrollRect.scrollSensitivity = 2500f;
	}

	public void SetTitle(string titleText)
	{
		title.text = Localization.instance.Localize(titleText);
	}

	private List<RecipeInfo> GetActiveRecipes()
	{
		if (Plugin.useBlacklist.Value)
		{
			return recipes.Where((RecipeInfo recipe) => !recipe.IsOnBlacklist).ToList();
		}
		return recipes;
	}
}
