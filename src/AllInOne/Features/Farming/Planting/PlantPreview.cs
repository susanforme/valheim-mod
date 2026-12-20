using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Planting;

internal static class PlantPreview
{
	private static readonly Color Shortage = new Color(1f, 0.55f, 0f);

	internal static GameObject Clone(GameObject root)
	{
		bool disabled = ZNetView.m_forceDisableInit;
		try
		{
			ZNetView.m_forceDisableInit = true;
			return UnityEngine.Object.Instantiate(root);
		}
		finally { ZNetView.m_forceDisableInit = disabled; }
	}

	internal static Status WithBudget(Status status, int affordable, ref int spent) =>
		PlacementController.CanPlant(status) && spent++ >= affordable ? Status.LackResources : status;

	internal static void Apply(GameObject ghost, Status status, bool batch)
	{
		if (status == Status.LackResources)
			Tint(ghost, Shortage);
		else if (batch && status == Status.Healthy && ModContext.config.HighlightRootPlacementGhost)
			Tint(ghost, ModContext.config.RootGhostHighlightColor);
		else
			ghost.GetComponent<Piece>().SetInvalidPlacementHeightlight(status != Status.Healthy);
	}

	// Vanilla rewrites the root each frame. Only clones can retain their
	// tint between evaluations. Rebuilding/reactivating a pool discards it.
	internal sealed class Pool
	{
		private readonly List<Status> painted = new();
		private bool highlight, preventInvalid;
		private Color color;

		internal void Reset() => painted.Clear();

		internal bool Begin()
		{
			var config = ModContext.config;
			if (highlight == config.HighlightRootPlacementGhost && color == config.RootGhostHighlightColor &&
				preventInvalid == config.PreventInvalidPlanting) return painted.Count == 0;
			highlight = config.HighlightRootPlacementGhost;
			color = config.RootGhostHighlightColor;
			preventInvalid = config.PreventInvalidPlanting;
			Reset();
			return true;
		}

		internal void Paint(int index, GameObject ghost, Status status, bool batch)
		{
			if (index > 0)
			{
				if (index <= painted.Count)
				{
					if (painted[index - 1] == status) return;
					painted[index - 1] = status;
				}
				else if (index == painted.Count + 1) painted.Add(status);
			}
			Apply(ghost, status, batch);
		}
	}

	private static void Tint(GameObject ghost, Color color)
	{
		MaterialMan.instance.SetValue(ghost, ShaderProps._Color, color);
		MaterialMan.instance.SetValue(ghost, ShaderProps._EmissionColor, color * 0.7f);
	}
}
