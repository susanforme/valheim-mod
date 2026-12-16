using System;
using HypnoCode.Dungeons;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Meals
{
	private sealed class Meal
	{
		internal readonly string Id;

		internal readonly string Asset;

		internal readonly string ModelBase;

		internal readonly string FoodBase;

		internal readonly string Name;

		internal readonly string Description;

		internal readonly int StationLevel;

		internal readonly float Health;

		internal readonly float Stamina;

		internal readonly float Eitr;

		internal readonly RequirementConfig[] Ingredients;

		internal Meal(string id, string asset, string modelBase, string foodBase, string name, string description, int stationLevel, float health, float stamina, float eitr, params RequirementConfig[] ingredients)
		{
			Id = id;
			Asset = asset;
			ModelBase = modelBase;
			FoodBase = foodBase;
			Name = name;
			Description = description;
			StationLevel = stationLevel;
			Health = health;
			Stamina = stamina;
			Eitr = eitr;
			Ingredients = ingredients;
		}
	}

	private const float Lift = 0.06f;

	private static readonly Meal[] Dishes = new Meal[3]
	{
		new Meal("IT_FishWithVegetables", "meal_fish", "HoneyGlazedChicken", "FishWraps", "Fish with Vegetables", Tr.N("Cooked serpent meat with rowan berries and onions."), 3, 19f, 23f, 55f, Ingredient("IT_RowanBunch", 5), Ingredient("SerpentMeatCooked", 2), Ingredient("Onion", 2)),
		new Meal("IT_WolfMushroomOnionStew", "meal_stew", "SerpentStew", "SerpentStew", "Meat in Mushroom and Onion Sauce", Tr.N("Tender wolf meat in a mountain mushroom and onion sauce."), 3, 20f, 20f, 50f, Ingredient("IT_MushroomBlue", 2), Ingredient("Onion", 3), Ingredient("WolfMeat", 2)),
		new Meal("IT_Khachapuri", "meal_khachapuri", "HoneyGlazedChicken", "LoxPie", "Khachapuri", Tr.N("Barley flatbread baked with lox meat, eggs and Plains mushrooms."), 4, 26f, 20f, 60f, Ingredient("IT_MushroomGreen", 2), Ingredient("CookedLoxMeat", 2), Ingredient("ChickenEgg", 2))
	};

	internal static readonly string[] Names = new string[3]
	{
		Tr.N("Fish with Vegetables"),
		Tr.N("Meat in Mushroom and Onion Sauce"),
		Tr.N("Khachapuri")
	};

	internal static readonly string[] Descriptions = new string[3]
	{
		Tr.N("Cooked serpent meat with rowan berries and onions."),
		Tr.N("Tender wolf meat in a mountain mushroom and onion sauce."),
		Tr.N("Barley flatbread baked with lox meat, eggs and Plains mushrooms.")
	};

	private static RequirementConfig Ingredient(string item, int count)
	{
		return new RequirementConfig(item, count);
	}

	internal static void Register(Action<string> error)
	{
		Meal[] dishes = Dishes;
		foreach (Meal meal in dishes)
		{
			string name = "Recipe_" + meal.Id;
			try
			{
				RegisterDish(meal);
				RecipeConfig recipeConfig = new RecipeConfig
				{
					Name = name,
					Item = meal.Id,
					CraftingStation = "piece_cauldron",
					MinStationLevel = meal.StationLevel,
					Amount = 1,
					Requirements = meal.Ingredients
				};
				WorldCheck.RecipeTried(name, meal.Id);
				if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
				{
					WorldCheck.RecipeRejected(name, "the game rejected it");
					throw new InvalidOperationException("Jotunn rejected the recipe");
				}
				RootsModule.Log("Registered meal and recipe: " + meal.Id);
			}
			catch (Exception ex)
			{
				error("Failed to register " + meal.Id + ": " + ex);
			}
		}
	}

	private static void RegisterDish(Meal meal)
	{
		PrefabManager instance = PrefabManager.Instance;
		GameObject prefab = instance.GetPrefab(meal.ModelBase);
		GameObject prefab2 = instance.GetPrefab(meal.FoodBase);
		Mesh mesh = HypnoCode.Dungeons.Models.Mesh(meal.Asset);
		Texture2D texture2D = WildKit.Texture(meal.Asset + "_color.png");
		Sprite sprite = WildKit.Icon(meal.Asset + "_icon.png");
		if (!prefab || !prefab2 || !mesh || !texture2D || !sprite)
		{
			throw new InvalidOperationException("Missing base prefab or meal assets");
		}
		GameObject gameObject = RootsModule.Clone(meal.Id, prefab);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData itemData = component.m_itemData.Clone();
		itemData.m_shared = WildKit.Copy(prefab2.GetComponent<ItemDrop>().m_itemData.m_shared);
		itemData.m_shared.m_name = meal.Name;
		itemData.m_shared.m_description = Tr.T(meal.Description);
		itemData.m_shared.m_food = meal.Health;
		itemData.m_shared.m_foodStamina = meal.Stamina;
		itemData.m_shared.m_foodEitr = meal.Eitr;
		itemData.m_shared.m_icons = new Sprite[1] { sprite };
		ItemKit.Apply(itemData.m_shared, meal.Id, ItemRole.Loot);
		itemData.m_dropPrefab = gameObject;
		component.m_itemData = itemData;
		Transform transform = gameObject.transform.Find("attach");
		Material material = new Material(transform.GetComponent<MeshRenderer>().sharedMaterial)
		{
			name = meal.Id,
			color = Color.white,
			mainTexture = texture2D
		};
		material.mainTextureScale = Vector2.one;
		material.mainTextureOffset = Vector2.zero;
		material.SetTexture("_BumpMap", null);
		material.DisableKeyword("_NORMALMAP");
		material.DisableKeyword("_EMISSION");
		material.SetFloat("_Glossiness", 0.1f);
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			meshFilter.transform.localScale = Vector3.one;
			if (meshFilter.transform == transform)
			{
				meshFilter.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			}
			meshFilter.sharedMesh = mesh;
			meshFilter.GetComponent<MeshRenderer>().sharedMaterial = material;
			float num = ((meshFilter.transform == transform) ? 0.06f : 0f);
			BoxCollider boxCollider = meshFilter.GetComponent<BoxCollider>();
			if (meshFilter.TryGetComponent<MeshCollider>(out var component2))
			{
				UnityEngine.Object.DestroyImmediate(component2);
				boxCollider = meshFilter.gameObject.AddComponent<BoxCollider>();
			}
			if ((bool)boxCollider)
			{
				boxCollider.center = mesh.bounds.center - new Vector3(0f, num * 0.5f, 0f);
				boxCollider.size = mesh.bounds.size + new Vector3(0f, num, 0f);
			}
			if (meshFilter.TryGetComponent<LODGroup>(out var component3))
			{
				component3.RecalculateBounds();
			}
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected the item");
		}
	}
}
