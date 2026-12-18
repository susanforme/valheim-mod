// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne.Flora;

internal static class PluginUtils
{
	internal static bool HoldingCultivator => Player.m_localPlayer?.GetRightItem()?.m_shared.m_name == "$item_cultivator";

	internal static AssetBundle LoadAssetBundle(string fileName)
	{
		return AssetBundle.LoadFromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("AllInOne.Flora." + fileName));
	}

	internal static GameObject CreatePrefab(string name)
	{
		GameObject gameObject = StaticMembers.assetBundle.LoadAsset<GameObject>(name);
		gameObject.SetActive(value: true);
		return gameObject;
	}

	internal static Piece GetOrAddPieceComponent(GameObject go)
	{
		return go.GetComponent<Piece>() ?? go.AddComponent<Piece>();
	}

	internal static string GetPrefabName(Component c)
	{
		return c.transform.root.name.Replace("(Clone)", "");
	}

	internal static bool IsModdedPrefab(Component c)
	{
		if ((bool)c)
		{
			return StaticMembers.prefabRefs.ContainsKey(GetPrefabName(c));
		}
		return false;
	}

	internal static bool IsModdedPrefabOrSapling(string s)
	{
		if (string.IsNullOrEmpty(s)) return false;
		if (!s.StartsWith("$pe"))
		{
			return s.EndsWith("_sapling");
		}
		return true;
	}

	internal static PieceTable CultivatorTable()
	{
		var tool = ObjectDB.instance.GetItemPrefab("Cultivator");
		return tool ? tool.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_buildPieces : null;
	}

	internal static void RemoveFromCultivator(List<PrefabDB> prefabs)
	{
		if (HoldingCultivator)
		{
			SheatheCultivator();
		}
		PieceTable pieceTable = CultivatorTable();
		prefabs.ForEach(delegate(PrefabDB x)
		{
			pieceTable.m_pieces.Remove(x.Prefab);
		});
	}

	internal static void SheatheCultivator()
	{
		StaticMembers.Dbgl("Cultivator updated through config change, unequipping cultivator.", forceLog: true);
		if (!ZNet.instance.HaveStopped)
		{
			Player.m_localPlayer.HideHandItems();
		}
	}

	internal static Piece CreatePiece(PieceDB pdb)
	{
		Piece orAddPieceComponent = GetOrAddPieceComponent(StaticMembers.prefabRefs[pdb.key]);
		orAddPieceComponent.m_name = (pdb.extraResource ? pdb.pieceName : ("$pe" + pdb.Name + "Name"));
		orAddPieceComponent.m_description = (pdb.extraResource ? pdb.pieceDescription : ("$pe" + pdb.Name + "Description"));
		orAddPieceComponent.m_category = Piece.PieceCategory.Misc;
		orAddPieceComponent.m_cultivatedGroundOnly = (pdb.key.Contains("berryBush") || pdb.key.Contains("Pickable")) && StaticMembers.config.RequireCultivation;
		bool num = pdb.isGrounded ?? (!StaticMembers.config.PlaceAnywhere);
		bool groundOnly = num;
		orAddPieceComponent.m_groundPiece = num;
		orAddPieceComponent.m_groundOnly = groundOnly;
		orAddPieceComponent.m_canBeRemoved = pdb.canBeRemoved ?? true;
		orAddPieceComponent.m_targetNonPlayerBuilt = false;
		orAddPieceComponent.m_randomTarget = StaticMembers.config.EnemiesTargetPieces;
		return orAddPieceComponent;
	}

	internal static Sprite CreateSprite(string fileName, Rect spriteSection)
	{
		try
		{
			Texture2D texture2D = LoadTexture(fileName);
			Sprite sprite;
			if (StaticMembers.cachedSprites.ContainsKey(texture2D))
			{
				sprite = StaticMembers.cachedSprites[texture2D];
			}
			else
			{
				sprite = Sprite.Create(texture2D, spriteSection, Vector2.zero);
				StaticMembers.cachedSprites.Add(texture2D, sprite);
			}
			return sprite;
		}
		catch
		{
			StaticMembers.Dbgl("Unable to load texture", forceLog: true, LogLevel.Error);
		}
		return null;
	}

	private static Texture2D LoadTexture(string fileName)
	{
		Texture2D texture2D;
		if (StaticMembers.cachedTextures.ContainsKey(fileName))
		{
			texture2D = StaticMembers.cachedTextures[fileName];
		}
		else
		{
			texture2D = StaticMembers.assetBundle.LoadAsset<Texture2D>(fileName);
			StaticMembers.cachedTextures.Add(fileName, texture2D);
		}
		return texture2D;
	}

	internal static Heightmap.Biome GetBiomeMask(Heightmap.Biome[] biomes)
	{
		Heightmap.Biome biome = Heightmap.Biome.None;
		foreach (Heightmap.Biome biome2 in biomes)
		{
			biome |= biome2;
		}
		return biome;
	}

	internal static string SetupConfigDirectory()
	{
		string text = Path.Combine(Paths.ConfigPath, "AllInOne", "Flora");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		return text;
	}
}
