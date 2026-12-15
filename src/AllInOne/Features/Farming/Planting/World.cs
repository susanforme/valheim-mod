// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

internal static class ModContext
{
	internal static ModConfig config;
	internal static void Dbgl(string message)
	{
		if (AllInOnePlugin.Log.DebugEnabled) AllInOnePlugin.Log.LogDebug("[Planting] " + message);
	}
}

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ModInitPatches
{
	[HarmonyPriority(Priority.Last)]
	private static void Postfix(ZNetScene __instance)
	{
		Harvest.Register();
		ModContext.config.ResetInput();
		PlacementState.LastSelectedPlantName = null;
		ReplantDB.Registry.Clear();
		foreach (GameObject prefab in __instance.m_prefabs)
		{
			if (!prefab || !prefab.TryGetComponent<Plant>(out var plant) ||
				plant.m_grownPrefabs == null || plant.m_grownPrefabs.Length == 0 ||
				!prefab.TryGetComponent<Piece>(out var piece)) continue;
			foreach (GameObject grown in plant.m_grownPrefabs)
			{
				if (!grown || !grown.TryGetComponent<Pickable>(out var pickable) ||
					grown.GetComponent<Vine>() || grown.GetComponent<TreeBase>() ||
					pickable.m_respawnTimeMinutes > 0 || pickable.m_hideWhenPicked) continue;
				var entry = new ReplantDB(piece, pickable);
				ReplantDB.Registry[prefab.name] = ReplantDB.Registry[grown.name] = entry;
			}
		}
		if (!GhostGrid.DirectionRenderer) InitLineRenderers();
		ModContext.Dbgl(Loc.T("World.Registered_crops_and_saplings", ReplantDB.Registry.Count));
	}
	private static void InitLineRenderers()
	{
		Material material = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault((Material m) => m.name == "Default-Line");
		GhostGrid.DirectionRenderer = new GameObject();
		GhostGrid.DirectionRenderer.SetActive(false);
		GhostGrid.LineRenderers.Clear();
		for (int num = 0; num < 3; num++)
		{
			GameObject gameObject = new GameObject();
			gameObject.transform.SetParent(GhostGrid.DirectionRenderer.transform);
			GhostGrid.LineRenderers.Add(gameObject.AddComponent<LineRenderer>());
			if (material) GhostGrid.LineRenderers[num].material = material;
			GhostGrid.LineRenderers[num].widthMultiplier = 0.025f;
		}
		ConfigEventHandlers.GridColorChanged(null, null);
	}
}

[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
internal static class ResetWorld
{
	private static void Prefix()
	{
		Harvest.Clear();
		ReplantDB.Registry.Clear();
		PlacementController.Reset();
		GhostGrid.Reset();
		ModContext.config.ResetInput();
	}
}

internal sealed class ReplantDB
{
	internal static readonly Dictionary<string, ReplantDB> Registry = new Dictionary<string, ReplantDB>();
	internal readonly Piece Piece;
	internal readonly Pickable Pickable;

	internal ReplantDB(Piece piece, Pickable pickable)
	{
		Piece = piece;
		Pickable = pickable;
	}
}
