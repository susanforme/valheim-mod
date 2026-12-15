using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Blueprints;

internal class SelectionTools
{
	public static void Copy(Selection selection, bool captureCurrentSnapPoints, bool keepMarkers)
	{
		Blueprint blueprint = new Blueprint();
		blueprint.ID = NextClipboardID();
		blueprint.Creator = Player.m_localPlayer.GetPlayerName();
		blueprint.Name = blueprint.ID;
		blueprint.Category = "Clipboard";
		if (!blueprint.Capture(selection, captureCurrentSnapPoints, keepMarkers))
		{
			AllInOne.AllInOnePlugin.Log.LogWarning("Could not capture blueprint " + blueprint.ID);
			selection.Clear();
		}
		else
		{
			AddToClipboard(blueprint, select: true);
		}
	}

	internal static void AddToClipboard(Blueprint bp, bool select)
	{
		bp.CreatePiece();
		if (select)
		{
			bp.InstantiateGhost();
			bp.GhostActiveTime = Time.time;
		}
		bp.CreateThumbnail(0, flush: false);
		BlueprintManager.TemporaryBlueprints.Add(bp.ID, bp);
		Player.m_localPlayer.UpdateKnownRecipesList();
		Player.m_localPlayer.UpdateAvailablePiecesList();
		if (select)
		{
			if ((bool)bp.PiecePrefab && Player.m_localPlayer.SetSelectedPiece(bp.PiecePrefab))
			{
				Player.m_localPlayer.SetupPlacementGhost();
			}
			else
			{
				AllInOne.AllInOnePlugin.Log.LogWarning("Could not select blueprint " + bp.ID + " in the piece table");
			}
		}
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Temporary);
	}

	internal static string NextClipboardID()
	{
		int num = 0;
		foreach (string key in BlueprintManager.TemporaryBlueprints.Keys)
		{
			string text = (BlueprintMirror.IsMirroredID(key) ? BlueprintMirror.MirroredID(key) : key);
			if (text.StartsWith("__", StringComparison.Ordinal) && int.TryParse(text.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				num = Math.Max(num, result);
			}
		}
		return $"__{num + 1:000}";
	}

	public static void Cut(Selection selection, bool captureCurrentSnapPoints, bool keepMarkers)
	{
		AuthorizeEdit(selection, () =>
		{
			Copy(selection, captureCurrentSnapPoints, keepMarkers);
			DeleteOwned(selection);
		});
	}

	public static void Delete(Selection selection) => AuthorizeEdit(selection, () => DeleteOwned(selection));

	private static void AuthorizeEdit(Selection selection, Action action)
	{
		if (!PlanAuthority.Admin || !Player.m_localPlayer) return;
		var snapshot = selection.ToArray();
		PlanAuthority.Run(PlanAction.Rune | PlanAction.Admin, Player.m_localPlayer.transform.position, () =>
		{
			if (!PlanAuthority.Admin || !selection.SequenceEqual(snapshot)) return;
			action();
			selection.Clear();
		});
	}

	private static void DeleteOwned(Selection selection)
	{
		List<ZDO> list = new List<ZDO>();
		List<ZDOID> list2 = selection.ToList();
		foreach (ZDOID item in list2)
		{
			GameObject gameObject = ZNetScene.instance.FindInstance(item);
			if ((bool)gameObject && gameObject.TryGetComponent<ZNetView>(out var component))
			{
				if (!component.IsValid() || !PrivateArea.CheckAccess(gameObject.transform.position, 0, false)) continue;
				component.ClaimOwnership();
				if (!component.IsOwner()) continue;
				list.Add(component.m_zdo);
				ZNetScene.instance.Destroy(gameObject);
			}
		}
		if (list.Any())
		{
			UndoRemove action = new UndoRemove(list);
			BlueprintUndo.Add(action, PlanAction.Admin, Player.m_localPlayer.transform.position);
		}
	}

	public static void Save(Selection selection, string name, string category, string description, bool captureCurrentSnapPoints, bool keepMarkers)
	{
		if (string.IsNullOrEmpty(name))
		{
			return;
		}
		Blueprint blueprint = new Blueprint();
		if (blueprint.Capture(selection, captureCurrentSnapPoints, keepMarkers))
		{
			blueprint.ID = Blueprint.CreateIDString(name);
			blueprint.Name = name;
			blueprint.Creator = Player.m_localPlayer.GetPlayerName();
			blueprint.Category = (string.IsNullOrEmpty(category) ? "Blueprints" : category);
			blueprint.Description = description;
			blueprint.FileLocation = Path.Combine(Config.BlueprintSaveDirectoryConfig.Value, blueprint.ID + ".blueprint");
			blueprint.ThumbnailLocation = blueprint.FileLocation.Replace(".blueprint", ".png");
			if (BlueprintManager.LocalBlueprints.TryGetValue(blueprint.ID, out var value))
			{
				value.DestroyBlueprint();
				BlueprintManager.LocalBlueprints.Remove(blueprint.ID);
			}
			if (blueprint.ToFile() && blueprint.CreatePiece())
			{
				BlueprintManager.LocalBlueprints.Add(blueprint.ID, blueprint);
				blueprint.CreateThumbnail();
				BlueprintManager.RegisterKnownBlueprints();
				BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
			}
		}
	}

	public static void SaveWithGUI(Selection selection, bool captureCurrentSnapPoints, bool keepMarkers)
	{
		string bpname = $"blueprint{BlueprintManager.LocalBlueprints.Count + 1:000}";
		SelectionSaveGUI.Instance.Show(selection, bpname, delegate(string name, string category, string description)
		{
			Save(selection, name, category, description, captureCurrentSnapPoints, keepMarkers);
			selection.Clear();
		}, delegate
		{
			selection.Clear();
		});
	}
}
