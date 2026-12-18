// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.Planting;

internal enum Status
{
	Healthy,
	LackResources,
	NotCultivated,
	WrongBiome,
	NoSpace,
	NoSun,
	Invalid,
	NoAttachPiece,
	TooHot,
	TooCold
}
internal static class ModUtils
{
	private static readonly int PlantCollisionMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

	internal static bool HoldingCultivator => Player.m_localPlayer?.GetRightItem()?.m_shared.m_name == "$item_cultivator";

	internal static bool IsPlantOrPickable(GameObject go)
	{
		if (!go.GetComponent<Plant>())
		{
			return go.GetComponent<Pickable>();
		}
		return true;
	}

	internal static bool HasGrowSpace(Plant plant, Vector3 position)
	{
		return !Physics.CheckSphere(position, plant.m_growRadius, PlantCollisionMask, QueryTriggerInteraction.Ignore);
	}

	internal static bool PositionHasCollisions(Vector3 position)
	{
		return Physics.CheckCapsule(position, position + Vector3.up * 0.1f, Mathf.Epsilon, PlantCollisionMask, QueryTriggerInteraction.Ignore);
	}

	internal static float GetPieceSpacing(GameObject ghost)
	{
		var config = ModContext.config;
		if (!ghost.TryGetComponent<Plant>(out var plant))
			return config.Spacing(Utils.GetPrefabName(ghost));

		var grown = plant.m_grownPrefabs;
		if (ghost.GetComponent<TreeBase>() || (grown != null && grown.Any(prefab => prefab && prefab.GetComponent<TreeBase>())))
			return Mathf.Max(0.01f, plant.m_growRadius * 2.2f + config.ExtraSaplingSpacing);

		float spacing = plant.m_growRadius * 2f;
		if (config.MinimizeGridSpacing)
		{
			float widest = 0f;
			void Measure(GameObject prefab)
			{
				if (!prefab) return;
				foreach (var capsule in prefab.GetComponentsInChildren<CapsuleCollider>())
					widest = Mathf.Max(widest, capsule.radius);
			}
			Measure(ghost);
			if (grown != null) foreach (var prefab in grown) Measure(prefab);
			spacing = plant.m_growRadius * 1.1f + widest;
		}
		return Mathf.Max(0.01f, spacing + config.ExtraCropSpacing);
	}

	internal static HashSet<Interactable> FindResourcesInRadius(GameObject rootInteractable)
	{
		var found = new HashSet<Interactable>();
		Transform root = rootInteractable.transform.root;
		bool sameKind = ModContext.config.HarvestStyle == HarvestStyle.LikeResources;
		foreach (var collider in Physics.OverlapSphere(root.position, ModContext.config.HarvestRadius, CollisionScanner.CollisionMask))
		{
			Component target = collider.GetComponentInParent<Pickable>();
			if (!target)
			{
				var hive = collider.GetComponentInParent<Beehive>();
				if (!hive || hive.GetHoneyLevel() < 1) continue;
				target = hive;
			}
			var other = target.transform.root;
			if (other == root || (sameKind && other.name != root.name)) continue;
			found.Add((Interactable)target);
		}
		return found;
	}

	internal static string GetReplantPrefabKey(Pickable pickable)
	{
		string prefabName = Utils.GetPrefabName(pickable.gameObject);
		if (ModContext.config.ReplantStyle == ReplantStyle.HarvestedCrop)
		{
			return prefabName;
		}
		return PlacementState.LastSelectedPlantName ?? prefabName;
	}
}
