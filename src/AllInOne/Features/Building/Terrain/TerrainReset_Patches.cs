using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Voxels;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal class TerrainReset_Patches
{
	[HarmonyPatch(typeof(TerrainOp), "Awake")]
	private static class TerrainOp_Patch
	{
		// Resolve the selected radius before the cave patch converts the click to a voxel edit.
		[HarmonyPrefix, HarmonyPriority(Priority.High)]
		private static void AllInOne_PrepareHoeOperation(TerrainOp __instance)
		{
			if (TerrainOp.m_forceDisableTerrainOps || Settings.Dedicated || !LandscapeTools.Enabled || !TerrainOP_Registry_Patches.IsOurs(__instance))
			{
				return;
			}
			var source = __instance.m_settings;
			float delta = LandscapeTools.lastTotalDelta;
			bool reset = CheckKeyHeld(LandscapeTools.GetToolModKey());
			if (!reset && source.m_raise && source.m_raiseDelta > 0 && VoxelWorld.IsCarvedGroundAt(__instance.transform.position))
				delta = VoxelWorld.RaiseRadius(source.m_raiseRadius + delta) - source.m_raiseRadius;
			var settings = __instance.m_settings = Radius_Patches.WithDelta(source, delta);
			if (settings.m_level) settings.m_square = LandscapeSettings.toolShape.Value != LandscapeSettings.Shape.Circle;
			// Reset is handled in ApplyOperation. It must not first fill the cave.
			if (reset) settings.m_raise = false;
		}
	}

	[HarmonyPatch(typeof(TerrainComp), "ApplyOperation")]
	private static class Patch_TerrainComp_ApplyOperation
	{
		private static bool Prefix(TerrainComp __instance, TerrainOp modifier)
		{
			if (Settings.Dedicated || !LandscapeTools.Enabled || !TerrainOP_Registry_Patches.IsOurs(modifier))
			{
				return true;
			}
			if (CheckKeyHeld(LandscapeTools.GetToolModKey()))
			{
				ResetTerrain(modifier.transform.position, (LandscapeTools.GetToolRadius() > 0f) ? LandscapeTools.GetToolRadius() : modifier.GetRadius(), square: false, modifier);
				return false;
			}
			TerrainUndo.Record(modifier, __instance, modifier.transform.position, modifier.GetRadius());
			return true;
		}
	}

	[HarmonyPatch(typeof(TerrainOp), "OnPlaced")]
	private static class Patch_TerrainOp_OnPlaced
	{
		private static bool Prefix(TerrainOp __instance)
		{
			if (!Settings.Dedicated && LandscapeTools.Enabled && TerrainOP_Registry_Patches.IsOurs(__instance))
			{
				return !CheckKeyHeld(LandscapeTools.GetToolModKey());
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Player), "PlacePiece", new Type[]
	{
		typeof(Piece),
		typeof(Vector3),
		typeof(Quaternion),
		typeof(bool),
		typeof(bool)
	})]
	private static class Player_PlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, Piece piece, Vector3 pos)
		{
			if (!IsResetPiece(piece))
			{
				return true;
			}
			if (LandscapeTools.Enabled)
			{
				int num = ResetTerrain(pos, PieceRadius(piece), LandscapeSettings.resetShape.Value == LandscapeSettings.Shape.Square);
				__instance.Message(MessageHud.MessageType.TopLeft, Loc.T("MyDirtyHoeMod.Reset_terrain_changes", num));
				piece.m_placeEffect.Create(pos, Quaternion.identity);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, GameObject ___m_placementGhost, PieceTable ___m_buildPieces)
		{
			if (!(__instance != Player.m_localPlayer) && !(___m_placementGhost == null) && UsesConfigRadius(___m_buildPieces?.GetSelectedPiece()))
			{
				TerrainOp component = ___m_buildPieces.GetSelectedPiece().GetComponent<TerrainOp>();
				Transform transform = ___m_placementGhost.transform.Find("_GhostOnly");
				float num = ((component != null) ? component.GetRadius() : 0f);
				if (!(transform == null) && !(num <= 0f))
				{
					transform.localScale = Vector3.one * (LandscapeTools.GetToolRadius() / num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Terminal), "InitTerminal")]
	private static class Patch_Terminal_InitTerminal
	{
		private static bool Prepare() => !Settings.Dedicated;

		[HarmonyPriority(800)]
		private static void Prefix(out bool __state)
		{
			__state = (bool)AccessTools.Field(typeof(Terminal), "m_terminalInitialized").GetValue(null);
		}

		private static void Postfix(bool __state)
		{
			if (__state)
			{
				return;
			}
			AllInOnePlugin.Log.LogInfo("Adding Terminal Command \"resetterrain\".");
			try
			{
				new Terminal.ConsoleCommand("resetterrain", Loc.T("TerrainReset_Patches.radius"), delegate(Terminal.ConsoleEventArgs args)
				{
					float result;
					if (Player.m_localPlayer == null)
					{
						args.Context.AddString(Loc.T("TerrainReset_Patches.Enter_a_world_first"));
					}
					else if (args.Length < 2)
					{
						args.Context.AddString(Loc.T("TerrainReset_Patches.Usage_resetterrain_radius"));
					}
					else if (float.TryParse(args[1], out result))
					{
						var centre = Player.m_localPlayer.transform.position;
						HoeAuthority.Run(HoeAuthority.Operation.ResetCommand, centre, result, () =>
						{
							int count = ResetTerrain(centre, result);
							args.Context.AddString(Loc.T("MyDirtyHoeMod.Reset_terrain_changes", count));
						});
					}
					else
					{
						args.Context.AddString(Loc.T("TerrainReset_Patches.Enter_a_valid_radius"));
					}
				});
			}
			catch (Exception data)
			{
				AllInOnePlugin.Log.LogWarning("Error, could not add terminal command. This can happen when two mods add the same command. The rest of this mod should work as expected.");
				AllInOnePlugin.Log.LogWarning(data);
			}
		}
	}

	internal const string ResetPieceName = "mm_reset_terrain";

	private static readonly TerrainReset_Patches _instance = new TerrainReset_Patches();

	public static TerrainReset_Patches Instance => _instance;

	internal static bool IsResetPiece(Piece piece)
	{
		if (piece != null)
		{
			return Utils.GetPrefabName(piece.gameObject.name) == "mm_reset_terrain";
		}
		return false;
	}

	internal static float PieceRadius(Piece piece)
	{
		if (LandscapeTools.GetToolRadius() > 0f)
		{
			return LandscapeTools.GetToolRadius();
		}
		TerrainOp component = piece.GetComponent<TerrainOp>();
		return Mathf.Max(((component != null) ? component.GetRadius() : 0f) + LandscapeTools.lastTotalDelta, 0f);
	}

	internal static bool UsesConfigRadius(Piece piece)
	{
		if (LandscapeTools.GetToolRadius() > 0f)
		{
			return IsResetPiece(piece);
		}
		return false;
	}

	private TerrainReset_Patches()
	{
	}

	public static bool IgnoreKeyPresses()
	{
		if (!(ZNetScene.instance == null) && !(Player.m_localPlayer == null) && !Minimap.IsOpen() && !Console.IsVisible() && !TextInput.IsVisible() && !ZNet.instance.InPasswordDialog() && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !StoreGui.IsVisible() && !InventoryGui.IsVisible() && !Menu.IsVisible())
		{
			if (TextViewer.instance != null)
			{
				return TextViewer.instance.IsVisible();
			}
			return false;
		}
		return true;
	}

	public static bool CheckKeyDown(KeyCode value)
	{
		return ZInput.GetKeyDown(value);
	}

	public static bool CheckKeyHeld(KeyCode value)
	{
		return ZInput.GetKey(value);
	}

	public static bool CheckShortcutDown(KeyboardShortcut shortcut)
	{
		bool flag = false;
		foreach (KeyCode item in AllKeys(shortcut))
		{
			if (!ZInput.GetKey(item))
			{
				return false;
			}
			flag |= ZInput.GetKeyDown(item);
		}
		return flag;
	}

	private static IEnumerable<KeyCode> AllKeys(KeyboardShortcut shortcut)
	{
		yield return shortcut.MainKey;
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			yield return modifier;
		}
	}

	public static int ResetTerrain(Vector3 center, float radius, bool square = false, object undoSource = null)
	{
		if (!LandscapeTools.Enabled || !(radius > 0f && radius <= 256f) ||
			!PrivateArea.CheckAccess(center, square ? Mathf.Ceil(radius) * 1.4143f : radius, true)) return 0;
		if (square)
		{
			radius = Mathf.Ceil(radius);
		}
		undoSource = undoSource ?? new object();
		int num = 0;
		List<Heightmap> list = new List<Heightmap>();
		Heightmap.FindHeightmap(center, radius + 100f, list);
		foreach (TerrainModifier allInstance in TerrainModifier.GetAllInstances())
		{
			Vector3 position = allInstance.transform.position;
			ZNetView component = allInstance.GetComponent<ZNetView>();
			if (component == null || !component.IsValid() || !(CoordDistance(position.x, position.z, center.x, center.z, square) <= radius))
			{
				continue;
			}
			if (!component.IsOwner())
			{
				component.ClaimOwnership();
			}
			if (!component.IsValid() || !component.IsOwner()) continue;
			num++;
			foreach (Heightmap item in list)
			{
				if (item.TerrainVSModifier(allInstance))
				{
					item.Poke(1);
				}
			}
			component.Destroy();
		}
		using (List<Heightmap>.Enumerator enumerator3 = list.GetEnumerator())
		{
			while (enumerator3.MoveNext())
			{
				TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(enumerator3.Current.transform.position);
				if (!terrainComp || !Terrain_Comp.Initialized(terrainComp))
				{
					continue;
				}
				PondWater.TerrainGuard guard = PondWater.Guard(terrainComp);
				enumerator3.Current.WorldToVertex(center, out var x, out var y);
				enumerator3.Current.WorldToVertexMask(center, out var x2, out var y2);
				bool flag = false;
				int num2 = Terrain_Comp.Width(terrainComp) + 1;
				for (int i = 0; i < num2; i++)
				{
					for (int j = 0; j < num2; j++)
					{
						int num3 = i * num2 + j;
						if (CoordDistance(x, y, j, i, square) <= radius && Terrain_Comp.ModifiedHeight(terrainComp)[num3])
						{
							if (!flag)
							{
								if (!ClaimTerrain(terrainComp)) continue;
								TerrainUndo.Record(undoSource, terrainComp, center, radius);
							}
							num++;
							flag = true;
							Terrain_Comp.ModifiedHeight(terrainComp)[num3] = false;
							Terrain_Comp.LevelDelta(terrainComp)[num3] = 0f;
							Terrain_Comp.SmoothDelta(terrainComp)[num3] = 0f;
						}
						if (CoordDistance(x2, y2, j, i, square) <= radius && Terrain_Comp.ModifiedPaint(terrainComp)[num3])
						{
							if (!flag)
							{
								if (!ClaimTerrain(terrainComp)) continue;
								TerrainUndo.Record(undoSource, terrainComp, center, radius);
							}
							flag = true;
							Terrain_Comp.ModifiedPaint(terrainComp)[num3] = false;
							Terrain_Comp.PaintMask(terrainComp)[num3] = Color.clear;
						}
					}
				}
				if (PondWater.Restore(guard, out var restoredHeights))
				{
					num -= restoredHeights;
					PondWater.ShowProtected();
				}
				if (flag)
				{
					Terrain_Comp.Save(terrainComp);
					enumerator3.Current.Poke(1);
				}
			}
		}
		num += PebbleClear.RemoveIn(center, radius, square);
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(center, square ? (radius * 1.4143f) : radius);
		}
		return num;
	}

	private static bool ClaimTerrain(TerrainComp comp)
	{
		ZNetView zNetView = Terrain_Comp.NView(comp);
		if (zNetView != null && zNetView.IsValid() && !zNetView.IsOwner())
		{
			zNetView.ClaimOwnership();
		}
		return zNetView && zNetView.IsValid() && zNetView.IsOwner();
	}

	private static float CoordDistance(float x, float y, float rx, float ry, bool square)
	{
		float num = x - rx;
		float num2 = y - ry;
		if (square)
		{
			return Mathf.Max(Mathf.Abs(num), Mathf.Abs(num2));
		}
		return Mathf.Sqrt(num * num + num2 * num2);
	}
}
