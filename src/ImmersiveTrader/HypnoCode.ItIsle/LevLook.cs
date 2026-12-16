using System;
using System.Collections.Generic;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevLook
{
	private const string Banner = "it_banner";

	private const string HypnoBanner = "it_bannerhypno";

	private const string Wood = "piece_groundtorch_wood";

	private const string Iron = "piece_groundtorch";

	private const string Green = "piece_groundtorch_green";

	private const string Blue = "piece_groundtorch_blue";

	private const string Wisp = "piece_groundtorch_mist";

	private const string Dvergr = "piece_dvergr_lantern_pole";

	internal const string CastleTorch = "CastleKit_groundtorch";

	private const string Fence = "wood_fence";

	private static void Lights(Heightmap.Biome biome, out string castle, out string outside)
	{
		switch (biome)
		{
		case Heightmap.Biome.Swamp:
			castle = "piece_groundtorch_green";
			outside = "piece_groundtorch";
			break;
		case Heightmap.Biome.Mountain:
			castle = "piece_groundtorch_blue";
			outside = "piece_groundtorch_blue";
			break;
		case Heightmap.Biome.Plains:
			castle = "piece_groundtorch_wood";
			outside = "bonfire";
			break;
		case Heightmap.Biome.AshLands:
			castle = "CastleKit_groundtorch";
			outside = "bonfire";
			break;
		case Heightmap.Biome.Mistlands:
			castle = "piece_groundtorch_mist";
			outside = "piece_dvergr_lantern_pole";
			break;
		default:
			castle = "piece_groundtorch_wood";
			outside = SeaNames.Torch;
			break;
		}
	}

	private static string BannerOf(Heightmap.Biome biome)
	{
		return biome switch
		{
			Heightmap.Biome.BlackForest => "bf",
			Heightmap.Biome.Swamp => "swamp",
			Heightmap.Biome.Mountain => "mountains",
			Heightmap.Biome.Plains => "plains",
			Heightmap.Biome.Mistlands => "mistlands",
			Heightmap.Biome.AshLands => "ashlands",
			_ => "meadows",
		};
	}

	private static bool Standing(string prefab)
	{
		switch (prefab)
		{
		default:
			if (!(prefab == SeaNames.Torch))
			{
				return prefab == SeaNames.TorchGreen;
			}
			break;
		case "piece_groundtorch_wood":
		case "piece_groundtorch":
		case "piece_groundtorch_green":
		case "piece_groundtorch_blue":
		case "piece_groundtorch_mist":
		case "piece_dvergr_lantern_pole":
			break;
		}
		return true;
	}

	internal static string For(string prefab, Heightmap.Biome biome, bool inBuilding)
	{
		if (prefab.StartsWith("it_banner", StringComparison.Ordinal) && prefab != "it_bannerhypno")
		{
			return "it_banner" + BannerOf(biome);
		}
		if (prefab.StartsWith("piece_banner", StringComparison.Ordinal))
		{
			if (!(ZNetScene.instance != null) || !(ZNetScene.instance.GetPrefab("it_banner" + BannerOf(biome)) != null))
			{
				return prefab;
			}
			return "it_banner" + BannerOf(biome);
		}
		if (biome == Heightmap.Biome.Mistlands && prefab == "piece_groundtorch_mist")
		{
			return "piece_groundtorch_mist";
		}
		if (!Standing(prefab))
		{
			return prefab;
		}
		Lights(biome, out var castle, out var outside);
		if (!inBuilding)
		{
			return outside;
		}
		return castle;
	}

	internal static bool Wild(string prefab)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
		if (gameObject == null)
		{
			return prefab.StartsWith("IT_Crop", StringComparison.Ordinal);
		}
		if (gameObject.GetComponent<TreeBase>() != null || gameObject.GetComponent<TreeLog>() != null || gameObject.GetComponent<Pickable>() != null || gameObject.GetComponent<MineRock>() != null || gameObject.GetComponent<MineRock5>() != null)
		{
			return true;
		}
		if (gameObject.GetComponent<Destructible>() != null && gameObject.GetComponent<Piece>() == null)
		{
			return gameObject.GetComponent<WearNTear>() == null;
		}
		return false;
	}

	internal static List<Vector3> Fences(IEnumerable<StampPiece> pieces)
	{
		List<Vector3> list = new List<Vector3>();
		foreach (StampPiece piece in pieces)
		{
			if (piece.Prefab == "wood_fence")
			{
				list.Add(piece.Position);
			}
		}
		return list;
	}

	internal static bool IsFence(string prefab)
	{
		return prefab == "wood_fence";
	}

	internal static bool InGarden(Vector3 local, List<Vector3> fences)
	{
		int num = 0;
		foreach (Vector3 fence in fences)
		{
			float num2 = fence.x - local.x;
			float num3 = fence.z - local.z;
			if (num2 * num2 + num3 * num3 < 20.25f && Mathf.Abs(fence.y - local.y) < 2f)
			{
				num++;
			}
		}
		return num >= 2;
	}
}
