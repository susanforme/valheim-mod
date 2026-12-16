using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CargoPresentation
{
	private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

	private static Texture2D? finalCargo;

	private static readonly Dictionary<string, int> FinalCargoArt = new Dictionary<string, int>
	{
		["field_medicine"] = 0,
		["healing_honey"] = 1,
		["bandages"] = 2,
		["corewood"] = 3,
		["copper"] = 4,
		["thistle"] = 5,
		["entrails"] = 6,
		["scrap_iron"] = 7,
		["silver"] = 8,
		["frost_mead"] = 9,
		["cloudberries"] = 10,
		["blackmetal"] = 11,
		["sap"] = 12,
		["eitr"] = 13,
		["flametal"] = 14,
		["fortification"] = 15
	};

	private static readonly Dictionary<string, string> Resources = new Dictionary<string, string>
	{
		["field_medicine"] = "HealthPotion",
		["healing_honey"] = "Honey",
		["bandages"] = "LinenThread",
		["herbs"] = "Dandelion",
		["resin"] = "Resin",
		["corewood"] = "RoundLog",
		["hides"] = "TrollHide",
		["meat"] = "RawMeat",
		["wood"] = "Wood",
		["amber"] = "Amber",
		["copper"] = "Copper",
		["tin"] = "Tin",
		["cores"] = "SurtlingCore",
		["arrows"] = "ArrowWood",
		["rubies"] = "Ruby",
		["thistle"] = "Thistle",
		["entrails"] = "Entrails",
		["scrap_iron"] = "IronScrap",
		["iron"] = "Iron",
		["roots"] = "Root",
		["bloodbags"] = "Bloodbag",
		["guck"] = "Guck",
		["chains"] = "Chain",
		["sausages"] = "Sausages",
		["bark"] = "ElderBark",
		["obsidian"] = "Obsidian",
		["silver"] = "Silver",
		["wolf_meat"] = "WolfMeat",
		["crystal"] = "Crystal",
		["pelts"] = "WolfPelt",
		["onions"] = "Onion",
		["seeds"] = "OnionSeeds",
		["frost_mead"] = "MeadFrostResist",
		["barley"] = "Barley",
		["flour"] = "BarleyFlour",
		["flax"] = "Flax",
		["cloudberries"] = "Cloudberry",
		["blackmetal"] = "BlackMetal",
		["coins"] = "Coins",
		["lox_meat"] = "LoxMeat",
		["puffs"] = "MushroomJotunPuffs",
		["softtissue"] = "Softtissue",
		["yggwood"] = "YggdrasilWood",
		["marble"] = "BlackMarble",
		["sap"] = "Sap",
		["magecaps"] = "MushroomMagecap",
		["eitr"] = "Eitr",
		["jelly"] = "RoyalJelly",
		["grausten"] = "Grausten",
		["ashwood"] = "Blackwood",
		["flametal"] = "FlametalNew",
		["smoke"] = "BombSmoke",
		["fortification"] = "Grausten",
		["spicy_food"] = "MorgenHeart",
		["fire_medicine"] = "MeadFireResist"
	};

	private const int PlateCell = 5;

	private static Texture2D? containers;

	private static bool containersLoaded;

	internal static Sprite? IconFor(string id, string displayName)
	{
		if (Icons.TryGetValue(id, out Sprite value))
		{
			return value;
		}
		Sprite sprite = FinalIcon(id);
		if (sprite != null)
		{
			return Icons[id] = sprite;
		}
		Sprite[] array = ResourcePrefab(id)?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_icons;
		Sprite sprite3 = ((array != null && array.Length != 0) ? array[0] : null);
		Sprite sprite4 = ContainerSprite(ContainerFor(displayName));
		Sprite sprite5 = ContainerSprite(5);
		Sprite sprite6 = sprite4;
		if (sprite6 == null)
		{
			Sprite[] array2 = PrefabManager.Instance.GetPrefab(HildirChestFor(id))?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_icons;
			sprite6 = ((array2 != null && array2.Length != 0) ? array2[0] : null);
		}
		if (sprite6 == null)
		{
			return sprite3;
		}
		RenderTexture temporary = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		try
		{
			RenderTexture.active = temporary;
			GL.Clear(clearDepth: true, clearColor: true, Color.clear);
			GL.PushMatrix();
			try
			{
				GL.LoadPixelMatrix(0f, 128f, 128f, 0f);
				if (sprite4 != null)
				{
					Draw(sprite6, new Rect(2f, 2f, 108f, 108f));
					if (sprite3 != null)
					{
						if (sprite5 != null)
						{
							Draw(sprite5, new Rect(74f, 74f, 52f, 52f));
						}
						Draw(sprite3, new Rect(83f, 83f, 34f, 34f));
					}
				}
				else
				{
					Draw(sprite6, new Rect(8f, 8f, 112f, 112f));
					if (sprite3 != null)
					{
						Draw(sprite3, new Rect(76f, 72f, 46f, 46f));
					}
				}
			}
			finally
			{
				GL.PopMatrix();
			}
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
			texture2D.ReadPixels(new Rect(0f, 0f, 128f, 128f), 0, 0);
			texture2D.Apply(updateMipmaps: true);
			Sprite sprite7 = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			sprite7.name = "ImmersiveTrader_Cargo_" + id;
			return Icons[id] = sprite7;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	private static int ContainerFor(string displayName)
	{
		string text = displayName.ToLowerInvariant();
		if (text.Contains("basket"))
		{
			return 4;
		}
		if (text.Contains("barrel") || text.Contains("container"))
		{
			return 1;
		}
		if (text.Contains("sack"))
		{
			return 2;
		}
		if (text.Contains("bundle") || text.Contains("provisions"))
		{
			return 3;
		}
		return 0;
	}

	internal static Sprite? ContainerSprite(int cell)
	{
		if (!containersLoaded)
		{
			containers = EmbeddedAssets.LoadTexture("ImmersiveTrader.Assets.CargoContainers.png");
			containersLoaded = true;
		}
		if (containers == null || containers.width < (cell + 1) * 128)
		{
			return null;
		}
		Sprite sprite = Sprite.Create(containers, new Rect(cell * 128, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = "ImmersiveTrader_CargoContainer_" + cell;
		return sprite;
	}

	private static Sprite? FinalIcon(string id)
	{
		string text = null;
		int num = -1;
		foreach (KeyValuePair<string, int> item in FinalCargoArt)
		{
			if (id.EndsWith("_" + item.Key, StringComparison.Ordinal) && (text == null || item.Key.Length > text.Length))
			{
				text = item.Key;
				num = item.Value;
			}
		}
		if (num < 0)
		{
			return null;
		}
		if ((object)finalCargo == null)
		{
			finalCargo = EmbeddedAssets.LoadTexture("ImmersiveTrader.Assets.CargoFinalIcons.png");
		}
		if (finalCargo == null)
		{
			return null;
		}
		if (finalCargo.width < (num + 1) * 128)
		{
			return null;
		}
		int num2 = num * 128;
		int num3 = 128;
		int num4 = 128;
		int num5 = -1;
		int num6 = -1;
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				if (finalCargo.GetPixel(num2 + j, i).a > 0.08f)
				{
					num3 = Math.Min(num3, j);
					num4 = Math.Min(num4, i);
					num5 = Math.Max(num5, j);
					num6 = Math.Max(num6, i);
				}
			}
		}
		if (num5 < num3)
		{
			return null;
		}
		int num7 = num5 - num3 + 1;
		int num8 = num6 - num4 + 1;
		Sprite sprite = Sprite.Create(finalCargo, new Rect(num2 + num3, num4, num7, num8), new Vector2(0.5f, 0.5f));
		RenderTexture temporary = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		try
		{
			RenderTexture.active = temporary;
			GL.Clear(clearDepth: true, clearColor: true, Color.clear);
			GL.PushMatrix();
			try
			{
				GL.LoadPixelMatrix(0f, 128f, 128f, 0f);
				float num9 = Math.Min(112f / (float)num7, 112f / (float)num8);
				float num10 = (float)num7 * num9;
				float num11 = (float)num8 * num9;
				Draw(sprite, new Rect((128f - num10) / 2f, (128f - num11) / 2f, num10, num11));
			}
			finally
			{
				GL.PopMatrix();
			}
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
			texture2D.ReadPixels(new Rect(0f, 0f, 128f, 128f), 0, 0);
			texture2D.Apply(updateMipmaps: true);
			Sprite sprite2 = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			sprite2.name = "ImmersiveTrader_FinalCargo_" + id;
			return sprite2;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	private static GameObject? ResourcePrefab(string id)
	{
		string text = null;
		foreach (string key in Resources.Keys)
		{
			if (id.EndsWith("_" + key, StringComparison.Ordinal) && (text == null || key.Length > text.Length))
			{
				text = key;
			}
		}
		if (text != null)
		{
			return PrefabManager.Instance.GetPrefab(Resources[text]);
		}
		return null;
	}

	private static string HildirChestFor(string id)
	{
		if (id.StartsWith("midka_") || id.StartsWith("troldad_") || id.StartsWith("grimvald_") || id.StartsWith("rudy_"))
		{
			return "chest_hildir1";
		}
		if (id.StartsWith("mokra_") || id.StartsWith("encek_") || id.StartsWith("hrothgar_") || id.StartsWith("ylva_"))
		{
			return "chest_hildir2";
		}
		return "chest_hildir3";
	}

	private static void Draw(Sprite sprite, Rect destination)
	{
		Rect textureRect = sprite.textureRect;
		Texture2D texture = sprite.texture;
		Graphics.DrawTexture(destination, texture, new Rect(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height, textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), 0, 0, 0, 0);
	}

	internal static void AttachWorldCrate(GameObject item, string id)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(HildirChestFor(id));
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Hildir cargo model missing for " + id);
			return;
		}
		if (item.GetComponent<Rigidbody>() == null)
		{
			Rigidbody rigidbody = item.AddComponent<Rigidbody>();
			rigidbody.mass = 8f;
			rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
		}
		Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_HildirCargo");
		gameObject.transform.SetParent(item.transform, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		int num = 0;
		MeshRenderer[] componentsInChildren2 = prefab.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren2)
		{
			MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
			if (!(component == null) && !(component.sharedMesh == null))
			{
				GameObject gameObject2 = new GameObject("HildirChestMesh");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = prefab.transform.InverseTransformPoint(meshRenderer.transform.position);
				gameObject2.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * meshRenderer.transform.rotation;
				gameObject2.transform.localScale = meshRenderer.transform.lossyScale;
				gameObject2.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
				gameObject2.AddComponent<MeshRenderer>().sharedMaterials = meshRenderer.sharedMaterials;
				num++;
			}
		}
		if (num == 0)
		{
			componentsInChildren = item.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = true;
			}
			UnityEngine.Object.Destroy(gameObject);
			Plugin.Log.LogWarning("Hildir cargo mesh unavailable for " + id);
		}
	}
}
