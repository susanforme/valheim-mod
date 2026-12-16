using System;
using System.Collections.Generic;
using System.Globalization;
using HypnoCode.Crafting;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Depots;

internal static class Depot
{
	internal const string ItemName = "IT_Depot";

	internal const string PieceName = "IT_DepotPiece";

	internal const string Name = "Depot";

	internal const int MinReputation = 2;

	internal const int CoresPerDepot = 2;

	private const string OwnerKey = "it_depot_owner";

	private const string TraderKey = "it_depot_trader";

	private static readonly string[] Biomes = new string[7] { "Meadows", "BlackForest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands" };

	private static GameObject? storage;

	internal static void Start()
	{
		ItemKit.Declare("IT_Depot", ItemRole.Loot);
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	internal static bool Is(ItemDrop.ItemData? item)
	{
		if (item != null && item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name == "IT_Depot";
		}
		return false;
	}

	internal static bool IsPiece(GameObject? piece)
	{
		if (piece != null)
		{
			return piece.name.StartsWith("IT_DepotPiece", StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool IsRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return recipe.m_item.gameObject.name == "IT_Depot";
		}
		return false;
	}

	internal static long Owner(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("it_depot_owner", out var value) || !long.TryParse(value, out var result))
		{
			return 0L;
		}
		return result;
	}

	internal static string Trader(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("it_depot_trader", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	internal static void Mark(ItemDrop.ItemData item, long owner, string trader)
	{
		item.m_customData["it_depot_owner"] = owner.ToString(CultureInfo.InvariantCulture);
		item.m_customData["it_depot_trader"] = trader;
	}

	internal static IEnumerable<RecipeDef> Recipes(ObjectDB db)
	{
		ItemDrop result = db.GetItemPrefab("IT_Depot")?.GetComponent<ItemDrop>();
		if (result == null)
		{
			yield break;
		}
		for (int i = 0; i < Biomes.Length; i++)
		{
			ItemDrop itemDrop = db.GetItemPrefab("IT_" + Biomes[i] + "Core")?.GetComponent<ItemDrop>();
			if (!(itemDrop == null))
			{
				int tier = i;
				yield return new RecipeDef
				{
					Key = "Depot_" + Biomes[i],
					Result = result,
					Costs = new KeyValuePair<ItemDrop, int>[1]
					{
						new KeyValuePair<ItemDrop, int>(itemDrop, 2)
					},
					Known = true,
					MinLevel = 2,
					Allowed = (Player player) => TraderTable.ArmorBiomeAllowed(player, tier)
				};
			}
		}
	}

	private static void Register()
	{
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("piece_chest_blackmetal");
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("Hoe");
			GameObject prefab3 = PrefabManager.Instance.GetPrefab("Hammer");
			PieceTable pieceTable = ((!(prefab2 != null)) ? null : prefab2.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces);
			if (prefab == null || prefab2 == null || prefab3 == null || pieceTable == null)
			{
				Plugin.Log.LogWarning("The Depot was not made: the game's chest, hoe or hammer is missing.");
				return;
			}
			string description = Tr.T("Your own chest. Hold it from the hotbar and place it, as with the hammer, inside the dome of the trader who sold it. Only you can open it, or take it back with the hammer when it is empty.");
			Sprite sprite = Icon(prefab.GetComponent<Piece>()?.m_icon, prefab3.GetComponent<ItemDrop>()?.m_itemData.GetIcon());
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_DepotPiece", prefab);
			WearNTear component = gameObject.GetComponent<WearNTear>();
			if (component != null)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			Piece component2 = gameObject.GetComponent<Piece>();
			component2.m_name = "Depot";
			component2.m_description = description;
			component2.m_resources = Array.Empty<Piece.Requirement>();
			component2.m_craftingStation = null;
			component2.m_canBeRemoved = true;
			Piece piece = ((pieceTable.m_pieces.Count > 0) ? pieceTable.m_pieces[0].GetComponent<Piece>() : null);
			if (piece != null)
			{
				component2.m_category = piece.m_category;
			}
			if (sprite != null)
			{
				component2.m_icon = sprite;
			}
			Container component3 = gameObject.GetComponent<Container>();
			component3.m_name = "Depot";
			component3.m_width = 6;
			component3.m_height = 4;
			component3.m_privacy = Container.PrivacySetting.Private;
			component3.m_checkGuardStone = true;
			component3.m_autoDestroyEmpty = false;
			gameObject.AddComponent<DepotChest>();
			PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
			if (storage == null)
			{
				storage = new GameObject("IT_DepotParts");
				storage.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(storage);
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(pieceTable.gameObject, storage.transform, worldPositionStays: false);
			gameObject2.name = "IT_DepotPieceTable";
			PieceTable component4 = gameObject2.GetComponent<PieceTable>();
			component4.m_pieces = new List<GameObject> { gameObject };
			component4.m_canRemovePieces = false;
			GameObject gameObject3 = PrefabManager.Instance.CreateClonedPrefab("IT_Depot", prefab2);
			ItemDrop component5 = gameObject3.GetComponent<ItemDrop>();
			ItemDrop.ItemData.SharedData shared = component5.m_itemData.m_shared;
			shared.m_name = "Depot";
			shared.m_description = description;
			shared.m_itemType = ItemDrop.ItemData.ItemType.Tool;
			shared.m_buildPieces = component4;
			shared.m_maxStackSize = 1;
			shared.m_maxQuality = 1;
			shared.m_weight = 5f;
			shared.m_value = 0;
			shared.m_teleportable = false;
			shared.m_useDurability = false;
			if (sprite != null)
			{
				shared.m_icons = new Sprite[1] { sprite };
			}
			component5.m_autoDestroy = false;
			Renderer[] componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			Transform transform = prefab.transform.Find("New");
			if (transform != null)
			{
				GameObject gameObject4 = UnityEngine.Object.Instantiate(transform.gameObject, gameObject3.transform, worldPositionStays: false);
				gameObject4.name = "depot_look";
				gameObject4.transform.localScale = transform.localScale * 0.3f;
				Collider[] componentsInChildren2 = gameObject4.GetComponentsInChildren<Collider>(includeInactive: true);
				for (int i = 0; i < componentsInChildren2.Length; i++)
				{
					UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
				}
				componentsInChildren = gameObject4.GetComponentsInChildren<Renderer>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].enabled = true;
				}
			}
			ItemManager.Instance.AddItem(new CustomItem(gameObject3, fixReference: false));
			Plugin.Log.LogInfo("The Depot is made.");
			PrefabManager.OnVanillaPrefabsAvailable -= Register;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The Depot was not made: " + ex);
		}
	}

	private static Sprite? Icon(Sprite? chest, Sprite? hammer)
	{
		if (chest == null || hammer == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return chest;
		}
		try
		{
			Color[] array = Pixels(chest, 64, 64);
			Color[] array2 = Pixels(hammer, 32, 32);
			for (int i = 0; i < 32; i++)
			{
				for (int j = 0; j < 32; j++)
				{
					int num = i * 64 + (32 + j);
					Color color = array2[i * 32 + j];
					Color color2 = array[num];
					float num2 = color.a + color2.a * (1f - color.a);
					array[num] = ((num2 <= 0f) ? Color.clear : new Color((color.r * color.a + color2.r * color2.a * (1f - color.a)) / num2, (color.g * color.a + color2.g * color2.a * (1f - color.a)) / num2, (color.b * color.a + color2.b * color2.a * (1f - color.a)) / num2, num2));
				}
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "IT_DepotIcon";
			texture2D.filterMode = FilterMode.Bilinear;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.SetPixels(array);
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The Depot's picture could not be put together: " + ex.Message);
			return chest;
		}
	}

	private static Color[] Pixels(Sprite sprite, int width, int height)
	{
		Texture2D texture = sprite.texture;
		Rect textureRect = sprite.textureRect;
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		try
		{
			Graphics.Blit(texture, temporary, new Vector2(textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), new Vector2(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height));
			RenderTexture.active = temporary;
			Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
			texture2D.Apply();
			Color[] pixels = texture2D.GetPixels();
			UnityEngine.Object.Destroy(texture2D);
			return pixels;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}
}
