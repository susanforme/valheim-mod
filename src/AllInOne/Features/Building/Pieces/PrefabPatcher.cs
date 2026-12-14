// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Managers;
using BuildingPieces.Extensions;
using BuildingPieces.SnapPoints;
using BuildingPieces.Utils;
using UnityEngine;
using PackSettings = AllInOne.Settings;

namespace BuildingPieces.PrefabManagement
{
	internal static class PrefabPatcher
	{
		private static readonly string[] TrailerShipHullPaths = new string[3] { "hull_new/hull", "hull_worn/hull_worn", "hull_broken/hull" };

		private static Transform SnapPointTransform;

		private static List<Vector3> pts = new List<Vector3>();

		private static List<NamedSnapPoint> snapPoints = new List<NamedSnapPoint>();

		private static WearNTear wearNTearRef;

		internal static void PatchPrefabIfNeeded(GameObject prefab)
		{
			if (!prefab)
			{
				return;
			}
			if (pts.Count != 0)
			{
				pts.Clear();
			}
			if (snapPoints.Count != 0)
			{
				snapPoints.Clear();
			}
			switch (prefab.name)
			{
			case "ArmorStand_Male":
			case "ArmorStand_Female":
				SnapPointManager.AddSnapPointToOrigin(prefab);
				if (PackSettings.Dedicated) break;
				try
				{
					prefab.transform.Find("Player Pose").Find("Visual").Find("body")
						.gameObject.GetComponent<SkinnedMeshRenderer>().sharedMaterial = TextureManager.GetCustomArmorStandMaterial();
				}
				catch
				{
					Log.LogWarning("Failed to patch material for " + prefab.name);
				}
				break;
			case "Trailership":
			{
				if (!PackSettings.Dedicated)
				{
					GameObject prefab2 = ZNetScene.instance.GetPrefab("VikingShip");
					Transform transform = prefab2.transform.Find("ship/visual");
					Transform transform2 = prefab.transform.Find("ship/visual");
					string[] trailerShipHullPaths = TrailerShipHullPaths;
					foreach (string n2 in trailerShipHullPaths)
					{
						if (transform2.Find(n2).TryGetComponent<MeshFilter>(out var component) && transform.Find(n2).TryGetComponent<MeshFilter>(out var component2))
						{
							component.mesh = component2.mesh;
						}
					}
					Material material = ZNetScene.instance.GetPrefab("ShieldBanded").GetComponentInChildren<MeshRenderer>().material;
					Transform transform3 = transform2.Find("Customize/storage");
					if ((bool)material && (bool)transform3)
					{
						int childCount = transform3.childCount;
						for (int num13 = 0; num13 < childCount; num13++)
						{
							Transform child = transform3.GetChild(num13);
							if ((bool)child && child.name.StartsWith("Shield"))
							{
								child.GetComponent<MeshRenderer>().material = material;
							}
						}
					}
					Cloth component3 = GameObjectExtensions.FindDeepChild(prefab, "sail_full").GetComponent<Cloth>();
					Cloth component4 = GameObjectExtensions.FindDeepChild(prefab2, "sail_full").GetComponent<Cloth>();
					if ((bool)component3 && (bool)component4)
					{
						component3.coefficients = component4.coefficients;
					}
				}
				Ship component5 = prefab.GetComponent<Ship>();
				if ((bool)component5)
				{
					GameObject gameObject8 = new GameObject("ControlGui");
					gameObject8.transform.parent = prefab.transform;
					gameObject8.transform.localPosition = new Vector3(1f, 1.696f, -6.54f);
					component5.m_controlGuiPos = gameObject8.transform;
					component5.m_sailForceOffset = 2f;
					component5.m_sailForceFactor = 0.05f;
				}
				ShipControlls component6 = GameObjectExtensions.FindDeepChild(prefab, "rudder_button").GetComponent<ShipControlls>();
				Transform transform4 = prefab.transform.Find("sit locations/sit_box (4)/attachpoint");
				if ((bool)component6 && (bool)transform4)
				{
					component6.m_attachPoint = transform4.transform;
				}
				break;
			}
			case "TreasureChest_mountaincave":
			case "TreasureChest_trollcave":
				SnapPointManager.FixPieceLayers(prefab);
				SnapPointManager.AddSnapPointsToMeshCorners(prefab, "stonechest");
				break;
			case "TreasureChest_dvergrtower":
			case "TreasureChest_dvergrtown":
				SnapPointManager.FixPieceLayers(prefab);
				SnapPointManager.AddSnapPoints(prefab, new Vector3[9]
				{
					Vector3.zero,
					new Vector3(0.66f, 0f, 0.33f),
					new Vector3(0.66f, 0f, -0.33f),
					new Vector3(-0.66f, 0f, 0.33f),
					new Vector3(-0.66f, 0f, -0.33f),
					new Vector3(0.6f, 0.7f, 0.33f),
					new Vector3(0.6f, 0.7f, -0.33f),
					new Vector3(-0.6f, 0.7f, 0.33f),
					new Vector3(-0.6f, 0.7f, -0.33f)
				});
				break;
			case "TreasureChest_plains_stone":
			case "TreasureChest_sunkencrypt":
			case "TreasureChest_fCrypt":
				SnapPointManager.FixPieceLayers(prefab);
				SnapPointManager.AddSnapPoints(prefab, new Vector3[9]
				{
					new Vector3(0f, -0.01f, 0f),
					new Vector3(1f, -0.01f, 0.37f),
					new Vector3(1f, -0.01f, -0.37f),
					new Vector3(-1f, -0.01f, 0.37f),
					new Vector3(-1f, -0.01f, -0.37f),
					new Vector3(0.65f, 0.8f, 0.35f),
					new Vector3(0.65f, 0.8f, -0.35f),
					new Vector3(-0.65f, 0.8f, 0.35f),
					new Vector3(-0.65f, 0.8f, -0.35f)
				});
				break;
			case "blackmarble_column_3":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[20]
				{
					new Vector3(-1f, 4f, -1f),
					new Vector3(1f, 4f, 1f),
					new Vector3(-1f, 4f, 1f),
					new Vector3(1f, 4f, -1f),
					new Vector3(-1f, 2f, -1f),
					new Vector3(1f, 2f, 1f),
					new Vector3(-1f, 2f, 1f),
					new Vector3(1f, 2f, -1f),
					new Vector3(-1f, 0f, -1f),
					new Vector3(1f, 0f, 1f),
					new Vector3(-1f, 0f, 1f),
					new Vector3(1f, 0f, -1f),
					new Vector3(-1f, -2f, -1f),
					new Vector3(1f, -2f, 1f),
					new Vector3(-1f, -2f, 1f),
					new Vector3(1f, -2f, -1f),
					new Vector3(-1f, -4f, -1f),
					new Vector3(1f, -4f, 1f),
					new Vector3(-1f, -4f, 1f),
					new Vector3(1f, -4f, -1f)
				});
				break;
			case "blackmarble_creep_4x1x1":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[10]
				{
					new Vector3(-0.5f, 2f, -0.5f),
					new Vector3(0.5f, 2f, 0.5f),
					new Vector3(-0.5f, 2f, 0.5f),
					new Vector3(0.5f, 2f, -0.5f),
					new Vector3(-0.5f, -2f, -0.5f),
					new Vector3(0.5f, -2f, 0.5f),
					new Vector3(-0.5f, -2f, 0.5f),
					new Vector3(0.5f, -2f, -0.5f),
					new Vector3(0f, -2f, 0f),
					new Vector3(0f, 2f, 0f)
				});
				UnityEngine.Object.DestroyImmediate(prefab.transform.Find("new").gameObject.GetComponent<RandomPieceRotation>());
				break;
			case "blackmarble_creep_4x2x1":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[10]
				{
					new Vector3(1f, 2f, -0.5f),
					new Vector3(1f, 2f, 0.5f),
					new Vector3(-1f, 2f, -0.5f),
					new Vector3(-1f, 2f, 0.5f),
					new Vector3(1f, -2f, -0.5f),
					new Vector3(1f, -2f, 0.5f),
					new Vector3(-1f, -2f, -0.5f),
					new Vector3(-1f, -2f, 0.5f),
					new Vector3(0f, -2f, 0f),
					new Vector3(0f, 2f, 0f)
				});
				UnityEngine.Object.DestroyImmediate(prefab.transform.Find("new").gameObject.GetComponent<RandomPieceRotation>());
				break;
			case "blackmarble_creep_slope_inverted_1x1x2":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(-0.5f, 1f, -0.5f),
					new Vector3(0.5f, 1f, 0.5f),
					new Vector3(-0.5f, 1f, 0.5f),
					new Vector3(0.5f, 1f, -0.5f),
					new Vector3(0.5f, -1f, -0.5f),
					new Vector3(-0.5f, -1f, -0.5f)
				});
				break;
			case "blackmarble_creep_slope_inverted_2x2x1":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(-1f, 0.5f, -1f),
					new Vector3(1f, 0.5f, 1f),
					new Vector3(-1f, 0.5f, 1f),
					new Vector3(1f, 0.5f, -1f),
					new Vector3(-1f, -0.5f, -1f),
					new Vector3(1f, -0.5f, -1f)
				});
				break;
			case "blackmarble_creep_stair":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(-1f, 1f, -1f),
					new Vector3(1f, 1f, -1f),
					new Vector3(-1f, 0f, -1f),
					new Vector3(1f, 0f, -1f),
					new Vector3(-1f, 0f, 1f),
					new Vector3(1f, 0f, 1f)
				});
				break;
			case "blackmarble_floor_large":
			{
				int num8 = 1;
				int num9 = 1;
				for (int num10 = -1; num10 <= 1; num10 += 2)
				{
					for (int num11 = -4; num11 <= 4; num11 += 2)
					{
						for (int num12 = -4; num12 <= 4; num12 += 2)
						{
							if (Math.Abs(num12) == 4 && Math.Abs(num11) == 4)
							{
								snapPoints.Add(new NamedSnapPoint(num11, num10, num12, string.Format("{0} {1}", "$hud_snappoint_corner", num8)));
								num8++;
							}
							else
							{
								snapPoints.Add(new NamedSnapPoint(num11, num10, num12, string.Format("{0} {1}", "Extra", num9)));
								num8++;
							}
						}
					}
				}
				SnapPointManager.AddSnapPoints(prefab, snapPoints);
				break;
			}
			case "blackmarble_head_big01":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(-1f, 1f, -1f),
					new Vector3(1f, 1f, 1f),
					new Vector3(-1f, 1f, 1f),
					new Vector3(1f, 1f, -1f),
					new Vector3(1f, -1f, -1f),
					new Vector3(-1f, -1f, -1f)
				});
				break;
			case "blackmarble_head_big02":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(-1f, 1f, -1f),
					new Vector3(1f, 1f, 1f),
					new Vector3(-1f, 1f, 1f),
					new Vector3(1f, 1f, -1f),
					new Vector3(1f, -1f, -1f),
					new Vector3(-1f, -1f, -1f)
				});
				break;
			case "blackmarble_out_2":
				UnityEngine.Object.DestroyImmediate(prefab.GetComponent<MeshCollider>());
				SnapPointManager.FixPieceLayers(prefab);
				break;
			case "blackmarble_tile_floor_1x1":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.localPosition = new Vector3(0.5f, 0.1f, 0.5f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.localPosition = new Vector3(0.5f, 0.1f, -0.5f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 0.1f, 0.5f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 0.1f, -0.5f);
				break;
			case "blackmarble_tile_floor_2x2":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.localPosition = new Vector3(1f, 0.1f, 1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.localPosition = new Vector3(1f, 0.1f, -1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.localPosition = new Vector3(-1f, 0.1f, 1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.localPosition = new Vector3(-1f, 0.1f, -1f);
				break;
			case "blackmarble_tile_wall_1x1":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.localPosition = new Vector3(0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.localPosition = new Vector3(0.5f, 0.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 0.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (4)");
				SnapPointTransform.localPosition = new Vector3(0f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (5)");
				SnapPointTransform.localPosition = new Vector3(0.5f, 0.45f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (6)");
				SnapPointTransform.localPosition = new Vector3(0f, 0.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (7)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 0.45f, 0.1f);
				break;
			case "blackmarble_tile_wall_2x2":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.localPosition = new Vector3(1f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.localPosition = new Vector3(1f, 1.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.localPosition = new Vector3(-1f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.localPosition = new Vector3(-1f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (4)");
				SnapPointTransform.localPosition = new Vector3(0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (5)");
				SnapPointTransform.localPosition = new Vector3(0.5f, 0.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (6)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (7)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 0.95f, 0.1f);
				break;
			case "blackmarble_tile_wall_2x4":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.localPosition = new Vector3(1f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.localPosition = new Vector3(1f, 3.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.localPosition = new Vector3(-1f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.localPosition = new Vector3(-1f, 3.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (4)");
				SnapPointTransform.localPosition = new Vector3(0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (5)");
				SnapPointTransform.localPosition = new Vector3(0.5f, 1.95f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (6)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, -0.05f, 0.1f);
				SnapPointTransform = prefab.transform.Find("_snappoint (7)");
				SnapPointTransform.localPosition = new Vector3(-0.5f, 1.95f, 0.1f);
				break;
			case "dungeon_queen_door":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(2.5f, 0f, 0f),
					new Vector3(-2.5f, 0f, 0f)
				});
				break;
			case "dungeon_sunkencrypt_irongate":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(1f, -0.4f, 0f),
					new Vector3(-1f, -0.4f, 0f)
				});
				break;
			case "sunken_crypt_gate":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(1f, 0f, 0f),
					new Vector3(-1f, 0f, 0f)
				});
				break;
			case "dvergrprops_wood_beam":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(3f, 0f, 0f),
					new Vector3(-3f, 0f, 0f)
				});
				break;
			case "dvergrprops_wood_pole":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(0f, 2f, 0f),
					new Vector3(0f, -2f, 0f)
				});
				break;
			case "dvergrprops_wood_wall":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(2.2f, 2f, 0f),
					new Vector3(-2.2f, 2f, 0f),
					new Vector3(2.2f, -2f, 0f),
					new Vector3(-2.2f, -2f, 0f)
				});
				break;
			case "dvergrtown_arch":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[1]
				{
					new Vector3(1f, 0.5f, 0f)
				});
				break;
			case "dvergrtown_secretdoor":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(2f, 0f, 0f),
					new Vector3(-2f, 0f, 0f),
					new Vector3(2f, 4f, 0f),
					new Vector3(-2f, 4f, 0f)
				});
				break;
			case "dvergrtown_slidingdoor":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(2f, 0f, 0f),
					new Vector3(-2f, 0f, 0f),
					new Vector3(2f, 4f, 0f),
					new Vector3(-2f, 4f, 0f)
				});
				break;
			case "dvergrtown_stair_corner_wood_left":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[7]
				{
					new Vector3(0.25f, 0f, -0.25f),
					new Vector3(0.25f, 0f, 0.25f),
					new Vector3(0.25f, 1.1f, -0.25f),
					new Vector3(0.25f, 1.1f, 0.25f),
					new Vector3(0.25f, 0f, 2f),
					new Vector3(-0.25f, 1.1f, -0.25f),
					new Vector3(-2f, 1.1f, -0.25f)
				});
				break;
			case "dvergrprops_shelf":
			case "dvergrprops_table":
				if (prefab.TryGetComponent<WearNTear>(out wearNTearRef))
				{
					wearNTearRef.m_supports = true;
				}
				break;
			case "dvergrtown_wood_beam":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(3f, 0f, 0f),
					new Vector3(-3f, 0f, 0f)
				});
				break;
			case "dvergrtown_wood_pole":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(0f, -2f, 0f),
					new Vector3(0f, 2f, 0f)
				});
				break;
			case "dvergrtown_wood_stake":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[1] { Vector3.zero });
				break;
			case "dvergrtown_wood_crane":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[1]
				{
					new Vector3(0f, -3f, 0f)
				});
				break;
			case "dvergrtown_wood_support":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(-2f, 0f, 0f),
					new Vector3(2f, 0f, 0f)
				});
				break;
			case "dvergrtown_wood_wall01":
				prefab.transform.Find("wallcollider").transform.localPosition = Vector3.zero;
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(-3f, -2.7f, 0f),
					new Vector3(3f, -2.7f, 0f),
					new Vector3(-3f, 2.7f, 0f),
					new Vector3(3f, 2.7f, 0f)
				});
				break;
			case "dvergrtown_wood_wall02":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(-3f, -0.5f, 0f),
					new Vector3(3f, -0.5f, 0f),
					new Vector3(-3f, 4.5f, 0f),
					new Vector3(3f, 4.5f, 0f)
				});
				break;
			case "dvergrtown_wood_wall03":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[6]
				{
					new Vector3(1.1f, 0f, 0f),
					new Vector3(-1.1f, 0f, 0f),
					new Vector3(2f, 2f, 0f),
					new Vector3(-2f, 2f, 0f),
					new Vector3(1.1f, 4f, 0f),
					new Vector3(-1.1f, 4f, 0f)
				});
				break;
			case "goblin_roof_45d":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(1f, 0f, 1f),
					new Vector3(-1f, 0f, 1f),
					new Vector3(1f, 2f, -1f),
					new Vector3(-1f, 2f, -1f)
				});
				break;
			case "goblin_roof_45d_corner":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(-1f, 0f, -1f),
					new Vector3(1f, 0f, 1f)
				});
				break;
			case "goblin_woodwall_1m":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(-0.5f, 0f, 0f),
					new Vector3(0.5f, 0f, 0f),
					new Vector3(-0.5f, 2f, 0f),
					new Vector3(0.5f, 2f, 0f)
				});
				break;
			case "goblin_woodwall_2m":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[4]
				{
					new Vector3(-1f, 0f, 0f),
					new Vector3(1f, 0f, 0f),
					new Vector3(-1f, 2f, 0f),
					new Vector3(1f, 2f, 0f)
				});
				break;
			case "Ice_floor":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[8]
				{
					new Vector3(2f, 1f, 2f),
					new Vector3(-2f, 1f, -2f),
					new Vector3(2f, 1f, -2f),
					new Vector3(-2f, 1f, 2f),
					new Vector3(2f, -1f, 2f),
					new Vector3(-2f, -1f, -2f),
					new Vector3(2f, -1f, -2f),
					new Vector3(-2f, -1f, 2f)
				});
				break;
			case "turf_roof_top":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[2]
				{
					new NamedSnapPoint(1f, 0.5f, 0f, "$hud_snappoint_top 1"),
					new NamedSnapPoint(-1f, 0.5f, 0f, "$hud_snappoint_top 2")
				});
				break;
			case "metalbar_1x2":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[5]
				{
					new Vector3(0f, 0f, 0f),
					new Vector3(1f, -1f, 0f),
					new Vector3(1f, 0f, 0f),
					new Vector3(-1f, -1f, 0f),
					new Vector3(-1f, 0f, 0f)
				});
				break;
			case "stone_floor":
			{
				for (float num5 = -0.5f; num5 <= 0.5f; num5 += 1f)
				{
					for (int num6 = -2; num6 <= 2; num6++)
					{
						for (int num7 = -2; num7 <= 2; num7++)
						{
							if (Math.Abs(num6) != 2 || Mathf.Abs(num7) != 2)
							{
								pts.Add(new Vector3(num6, num5, num7));
							}
						}
					}
				}
				SnapPointManager.AddSnapPoints(prefab, pts);
				break;
			}
			case "stoneblock_fracture":
			{
				for (float num4 = -0.5f; num4 <= 0.5f; num4 += 1f)
				{
					for (int m = -1; m <= 1; m++)
					{
						for (int n = -1; n <= 1; n++)
						{
							pts.Add(new Vector3(m, num4, n));
						}
					}
				}
				SnapPointManager.FixPieceLayers(prefab);
				SnapPointManager.AddSnapPoints(prefab, pts);
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, Vector3.zero, new Vector3(2f, 1f, 2f));
				break;
			}
			case "blackmarble_post01":
			{
				SnapPointManager.FixPieceLayers(prefab);
				SnapPointManager.AddSnapPoints(prefab, new Vector3[10]
				{
					new Vector3(0f, 0f, 0f),
					new Vector3(1f, 0f, 1f),
					new Vector3(1f, 0f, -1f),
					new Vector3(-1f, 0f, -1f),
					new Vector3(-1f, 0f, 1f),
					new Vector3(1f, 1f, 1f),
					new Vector3(1f, 1f, -1f),
					new Vector3(-1f, 1f, -1f),
					new Vector3(-1f, 1f, 1f),
					new Vector3(0f, 3.5f, 0f)
				});
				BoxCollider[] componentsInChildren = prefab.GetComponentsInChildren<BoxCollider>();
				foreach (BoxCollider boxCollider8 in componentsInChildren)
				{
					if (boxCollider8.name == "collider")
					{
						boxCollider8.center += new Vector3(0f, 0.5f, 0f);
						boxCollider8.size += new Vector3(0f, -1f, 0f);
					}
				}
				break;
			}
			case "wood_ledge":
				SnapPointManager.AddSnapPoints(prefab, new Vector3[5]
				{
					new Vector3(0.5f, 0f, 0.25f),
					new Vector3(0f, 0f, 0.25f),
					new Vector3(-0.5f, 0f, 0.25f),
					new Vector3(-0.5f, 0f, -0.25f),
					new Vector3(0.5f, 0f, -0.25f)
				});
				break;
			case "dverger_demister":
				BuildingPieces.Utils.ColliderManager.RemoveColliders(prefab);
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, new Vector3(0f, -0.2f, 0f), new Vector3(0.2f, 1.1f, 0.2f));
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, Vector3.zero, new Vector3(1f, 0.1f, 1f));
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(0f, 0f, 0f),
					new Vector3(0f, -0.65f, 0f)
				});
				break;
			case "dverger_demister_large":
				BuildingPieces.Utils.ColliderManager.RemoveColliders(prefab);
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, new Vector3(0f, -0.25f, 0f), new Vector3(0.2f, 1.3f, 0.2f));
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, new Vector3(0f, -0.25f, 0f), new Vector3(1f, 0.1f, 1f));
				SnapPointManager.AddSnapPoints(prefab, new Vector3[2]
				{
					new Vector3(0f, 0f, 0f),
					new Vector3(0f, -0.9f, 0f)
				});
				break;
			case "dvergrprops_hooknchain":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[2]
				{
					new NamedSnapPoint(0f, 2.5f, 0f, "$hud_snappoint_top"),
					new NamedSnapPoint(0f, -2f, 0f, "Hook")
				});
				break;
			case "barrell":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[1]
				{
					new NamedSnapPoint(0f, -1f, 0f, "$hud_snappoint_bottom")
				});
				break;
			case "goblin_strawpile":
				BuildingPieces.Utils.ColliderManager.AddBoxCollider(prefab, Vector3.zero, new Vector3(1.5f, 0.02f, 1.5f));
				break;
			case "mountainkit_chair":
			{
				Chair chair3 = prefab.AddComponent<Chair>();
				GameObject gameObject7 = new GameObject("attachPoint");
				gameObject7.transform.parent = prefab.transform;
				gameObject7.transform.localPosition = Vector3.zero;
				chair3.m_attachPoint = gameObject7.transform;
				break;
			}
			case "dvergrprops_chair":
			{
				Chair chair2 = prefab.AddComponent<Chair>();
				GameObject gameObject6 = new GameObject("attachPoint");
				gameObject6.transform.parent = prefab.transform;
				gameObject6.transform.localPosition = new Vector3(0f, -0.15f, 0f);
				chair2.m_attachPoint = gameObject6.transform;
				break;
			}
			case "dvergrprops_stool":
			{
				Chair chair = prefab.AddComponent<Chair>();
				GameObject gameObject5 = new GameObject("attachPoint");
				gameObject5.transform.parent = prefab.transform;
				gameObject5.transform.localPosition = new Vector3(0f, -0.1f, 0f);
				chair.m_attachPoint = gameObject5.transform;
				break;
			}
			case "Ashland_Stair":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[6]
				{
					new NamedSnapPoint(2f, 0f, -2f, "$hud_snappoint_bottom 1"),
					new NamedSnapPoint(-2f, 0f, -2f, "$hud_snappoint_bottom 2"),
					new NamedSnapPoint(-2f, 0f, 2f, "$hud_snappoint_bottom 3"),
					new NamedSnapPoint(2f, 0f, 2f, "$hud_snappoint_bottom 4"),
					new NamedSnapPoint(2f, 2f, -2f, "$hud_snappoint_top 1"),
					new NamedSnapPoint(-2f, 2f, -2f, "$hud_snappoint_top 2")
				});
				break;
			case "Ashlands_Fortress_Floor":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[9]
				{
					new NamedSnapPoint(1f, -0.5f, -1f, "$hud_snappoint_bottom 1"),
					new NamedSnapPoint(-1f, -0.5f, -1f, "$hud_snappoint_bottom 2"),
					new NamedSnapPoint(-1f, -0.5f, 1f, "$hud_snappoint_bottom 3"),
					new NamedSnapPoint(1f, -0.5f, 1f, "$hud_snappoint_bottom 4"),
					new NamedSnapPoint(1f, 0.5f, -1f, "$hud_snappoint_top 1"),
					new NamedSnapPoint(-1f, 0.5f, -1f, "$hud_snappoint_top 2"),
					new NamedSnapPoint(-1f, 0.5f, 1f, "$hud_snappoint_top 3"),
					new NamedSnapPoint(1f, 0.5f, 1f, "$hud_snappoint_top 4"),
					new NamedSnapPoint(Vector3.zero, "$hud_snappoint_center")
				});
				break;
			case "Ashlands_Wall_2x2":
			case "Ashlands_Wall_2x2_edge2":
			case "Ashlands_Wall_2x2_top":
			case "Ashlands_Wall_2x2_edge2_top":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-1f, 0f, -0.5f, "$hud_snappoint_inner $hud_snappoint_bottom 1"),
					new NamedSnapPoint(1f, 0f, -0.5f, "$hud_snappoint_inner $hud_snappoint_bottom 2"),
					new NamedSnapPoint(-1f, 2f, -0.5f, "$hud_snappoint_inner $hud_snappoint_top 1"),
					new NamedSnapPoint(1f, 2f, -0.5f, "$hud_snappoint_inner $hud_snappoint_top 2"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "Outer $hud_snappoint_bottom 1"),
					new NamedSnapPoint(1f, 0f, 0.5f, "Outer $hud_snappoint_bottom 2"),
					new NamedSnapPoint(-1f, 2f, 0.5f, "Outer $hud_snappoint_top 1"),
					new NamedSnapPoint(1f, 2f, 0.5f, "Outer $hud_snappoint_top 2")
				});
				break;
			case "Ashlands_Wall_2x2_edge_top":
			case "Ashlands_Wall_2x2_edge":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(1f, 0f, 0.5f, "$hud_snappoint_inner $hud_snappoint_bottom 1"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "$hud_snappoint_inner $hud_snappoint_bottom 2"),
					new NamedSnapPoint(1f, 2f, 0.5f, "$hud_snappoint_inner $hud_snappoint_top 1"),
					new NamedSnapPoint(-1f, 2f, 0.5f, "$hud_snappoint_inner $hud_snappoint_top 2"),
					new NamedSnapPoint(1f, 0f, -0.5f, "Outer $hud_snappoint_bottom 1"),
					new NamedSnapPoint(-1f, 0f, -0.5f, "Outer $hud_snappoint_bottom 2"),
					new NamedSnapPoint(1f, 2f, -0.5f, "Outer $hud_snappoint_top 1"),
					new NamedSnapPoint(-1f, 2f, -0.5f, "Outer $hud_snappoint_top 2")
				});
				break;
			case "Ashlands_Wall_2x2_cornerR":
			case "Ashlands_Wall_2x2_cornerR_top":
			{
				float num3 = -0.25f;
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[12]
				{
					new NamedSnapPoint(num3 + 0f, 0f, -1f, "$hud_snappoint_inner $hud_snappoint_bottom 1"),
					new NamedSnapPoint(num3 + 0f, 0f, 0f, "$hud_snappoint_inner $hud_snappoint_bottom $hud_snappoint_corner"),
					new NamedSnapPoint(num3 + 1f, 0f, 0f, "$hud_snappoint_inner $hud_snappoint_bottom 2"),
					new NamedSnapPoint(num3 + 0f, 2f, -1f, "$hud_snappoint_inner $hud_snappoint_top 1"),
					new NamedSnapPoint(num3 + 0f, 2f, 0f, "$hud_snappoint_inner $hud_snappoint_top $hud_snappoint_corner"),
					new NamedSnapPoint(num3 + 1f, 2f, 0f, "$hud_snappoint_inner $hud_snappoint_top 2"),
					new NamedSnapPoint(num3 - 1f, 0f, -1f, "Outer $hud_snappoint_bottom 1"),
					new NamedSnapPoint(num3 - 1f, 0f, 1f, "Outer $hud_snappoint_bottom $hud_snappoint_corner"),
					new NamedSnapPoint(num3 + 1f, 0f, 1f, "Outer $hud_snappoint_bottom 2"),
					new NamedSnapPoint(num3 - 1f, 2f, -1f, "Outer $hud_snappoint_top 1"),
					new NamedSnapPoint(num3 - 1f, 2f, 1f, "Outer $hud_snappoint_top $hud_snappoint_corner"),
					new NamedSnapPoint(num3 + 1f, 2f, 1f, "Outer $hud_snappoint_top 2")
				});
				break;
			}
			case "Ashlands_Wall_2x2_cornerL":
			case "Ashlands_Wall_2x2_cornerL_top":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[12]
				{
					new NamedSnapPoint(0f, 0f, -1.25f, "$hud_snappoint_inner $hud_snappoint_bottom 1"),
					new NamedSnapPoint(0f, 0f, -0.5f, "$hud_snappoint_inner $hud_snappoint_bottom $hud_snappoint_corner"),
					new NamedSnapPoint(1.25f, 0f, -0.5f, "$hud_snappoint_inner $hud_snappoint_bottom 2"),
					new NamedSnapPoint(0f, 2f, -1.25f, "$hud_snappoint_inner $hud_snappoint_top 1"),
					new NamedSnapPoint(0f, 2f, -0.5f, "$hud_snappoint_inner $hud_snappoint_top $hud_snappoint_corner"),
					new NamedSnapPoint(1.25f, 2f, -0.5f, "$hud_snappoint_inner $hud_snappoint_top 2"),
					new NamedSnapPoint(-1f, 0f, -1.25f, "Outer $hud_snappoint_bottom 1"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "Outer $hud_snappoint_bottom $hud_snappoint_corner"),
					new NamedSnapPoint(1.25f, 0f, 0.5f, "Outer $hud_snappoint_bottom 2"),
					new NamedSnapPoint(-1f, 2f, -1.25f, "Outer $hud_snappoint_top 1"),
					new NamedSnapPoint(-1f, 2f, 0.5f, "Outer $hud_snappoint_top $hud_snappoint_corner"),
					new NamedSnapPoint(1.25f, 2f, 0.5f, "Outer $hud_snappoint_top 2")
				});
				break;
			case "Ashlands_Fortress_Wall_Spikes":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, 0f, -2f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0f, 0f, 2f, "$hud_snappoint_edge 2")
				});
				break;
			case "Ashlands_Arch1":
				prefab.transform.Find("_snappoint").name = "$hud_snappoint_top Outer $hud_snappoint_corner 1";
				prefab.transform.Find("_snappoint (1)").name = "$hud_snappoint_top Outer $hud_snappoint_corner 2";
				prefab.transform.Find("_snappoint (2)").name = "$hud_snappoint_bottom Outer $hud_snappoint_corner 1";
				prefab.transform.Find("_snappoint (3)").name = "$hud_snappoint_bottom Outer $hud_snappoint_corner 2";
				prefab.transform.Find("_snappoint (4)").name = "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1";
				prefab.transform.Find("_snappoint (5)").name = "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2";
				prefab.transform.Find("_snappoint (6)").name = "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1";
				prefab.transform.Find("_snappoint (7)").name = "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2";
				break;
			case "Ashlands_Arch2":
				SnapPointTransform = prefab.transform.Find("_snappoint");
				SnapPointTransform.name = "$hud_snappoint_top Outer $hud_snappoint_corner 1";
				SnapPointTransform.localPosition = new Vector3(0f, 5.58f, -0.9824929f);
				SnapPointTransform = prefab.transform.Find("_snappoint (1)");
				SnapPointTransform.name = "$hud_snappoint_top Outer $hud_snappoint_corner 2";
				SnapPointTransform.localPosition = new Vector3(0f, 5.58f, 0.9824929f);
				SnapPointTransform = prefab.transform.Find("_snappoint (2)");
				SnapPointTransform.name = "$hud_snappoint_bottom Outer $hud_snappoint_corner 1";
				SnapPointTransform.localPosition = new Vector3(4.151907f, 0.000425f, 0.982493f);
				SnapPointTransform = prefab.transform.Find("_snappoint (3)");
				SnapPointTransform.name = "$hud_snappoint_bottom Outer $hud_snappoint_corner 2";
				SnapPointTransform.localPosition = new Vector3(4.151907f, 0.000425f, -0.982493f);
				SnapPointTransform = prefab.transform.Find("_snappoint (4)");
				SnapPointTransform.name = "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1";
				SnapPointTransform.localPosition = new Vector3(0.000315f, 3.75085f, 0.459798f);
				SnapPointTransform = prefab.transform.Find("_snappoint (5)");
				SnapPointTransform.name = "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2";
				SnapPointTransform.localPosition = new Vector3(0.000315f, 3.75085f, -0.459798f);
				SnapPointTransform = prefab.transform.Find("_snappoint (6)");
				SnapPointTransform.name = "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1";
				SnapPointTransform.localPosition = new Vector3(2.79729f, 0.000425f, -0.459798f);
				SnapPointTransform = prefab.transform.Find("_snappoint (7)");
				SnapPointTransform.name = "$hud_snappoint_bottom Outer $hud_snappoint_corner 1";
				SnapPointTransform.localPosition = new Vector3(2.79729f, 0.000425f, 0.459798f);
				break;
			case "Ashlands_PillarBase3_double":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(-0.5f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Fortress_Gate":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2f, 0f, 0f, "$hud_snappoint_center $hud_snappoint_edge 1"),
					new NamedSnapPoint(-2f, 0f, 0f, "$hud_snappoint_center $hud_snappoint_edge 2"),
					new NamedSnapPoint(2f, 0f, 1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(-2f, 0f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, 0f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(2f, 0f, -1f, "$hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Fortress_Gate_Door":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2f, 0f, 0f, "$hud_snappoint_center $hud_snappoint_edge 1"),
					new NamedSnapPoint(-2f, 0f, 0f, "$hud_snappoint_center $hud_snappoint_edge 2"),
					new NamedSnapPoint(2f, 0f, 0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(-2f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(2f, 0f, -0.5f, "$hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_floor_large":
			case "Ashlands_floor_large_fractured":
			{
				int num = 1;
				int num2 = 1;
				for (int i = -1; i <= 1; i++)
				{
					for (int j = -5; j <= 5; j += 2)
					{
						for (int k = -5; k <= 5; k += 2)
						{
							if (Math.Abs(k) == 5 && Math.Abs(j) == 5)
							{
								snapPoints.Add(new NamedSnapPoint(j, i, k, string.Format("{0} {1}", "$hud_snappoint_corner", num)));
								num++;
							}
							else
							{
								snapPoints.Add(new NamedSnapPoint(j, i, k, string.Format("{0} {1}", "Extra", num2)));
								num2++;
							}
						}
					}
				}
				SnapPointManager.AddSnapPoints(prefab, snapPoints);
				break;
			}
			case "Ashlands_Fortress_Wall_Pillar":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_center"),
					new NamedSnapPoint(-2.275f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(2.275f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(0f, 0f, 4.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(-0.8f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.8f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(0f, 8f, 1.55f, "$hud_snappoint_top $hud_snappoint_corner 3")
				});
				break;
			case "Ashlands_Fortress_Wall_PillarTop":
			case "Ashlands_Fortress_Wall_PillarTop_frac":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[10]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_bottom"),
					new NamedSnapPoint(0.8f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, 1.55f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.8f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, -1.55f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 5f, 0f, "$hud_snappoint_top"),
					new NamedSnapPoint(0.8f, 5f, 0f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 5f, 1.55f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.8f, 5f, 0f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 5f, -1.55f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Fortress_Wall_PillarTopStone":
			case "Ashlands_Fortress_Wall_PillarTopStone_frac":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[14]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.8f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.8f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.8f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.8f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.8f, 1f, 0f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.8f, 1f, 0f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.8f, 1f, -1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.8f, 1f, -1f, "$hud_snappoint_top $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(-0.8f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.8f, 8f, 0f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(0f, 8f, 1.55f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, -4f, 0f, "$hud_snappoint_bottom")
				});
				break;
			case "Ashlands_Ruins_Floor_1point5x1point5":
			case "Ashlands_Ruins_Floor_1point5x1point5_broken":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-0.75f, -0.25f, 0.75f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.75f, -0.25f, 0.75f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.75f, -0.25f, -0.75f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.75f, -0.25f, -0.75f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-0.75f, 0.25f, 0.75f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.75f, 0.25f, 0.75f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.75f, 0.25f, -0.75f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.75f, 0.25f, -0.75f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Floor_3x3":
			case "Ashlands_Ruins_Floor_3x3_broken1":
			case "Ashlands_Ruins_Floor_3x3_broken2":
			case "Ashlands_Ruins_Floor_3x3_broken3":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-1.5f, -0.25f, 1.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(1.5f, -0.25f, 1.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, -0.25f, -1.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(1.5f, -0.25f, -1.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-1.5f, 0.25f, 1.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1.5f, 0.25f, 1.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0.25f, -1.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(1.5f, 0.25f, -1.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Floor_6x6":
			case "Ashlands_Ruins_Floor_6x6_broken1":
			case "Ashlands_Ruins_Floor_6x6_broken2":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-3f, -0.25f, 3f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, -0.25f, 3f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-3f, -0.25f, -3f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(3f, -0.25f, -3f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-1.5f, 0.25f, 1.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1.5f, 0.25f, 1.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0.25f, -1.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(1.5f, 0.25f, -1.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ramp":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[10]
				{
					new NamedSnapPoint(0.5f, 4f, 0f, "$hud_snappoint_top"),
					new NamedSnapPoint(0.5f, 0f, 0f, "$hud_snappoint_bottom"),
					new NamedSnapPoint(0f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Ramp":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Ramp_Upsidedown":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(3f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_twist_ArchBig":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[10]
				{
					new NamedSnapPoint(-1f, -2.5f, 0f, "$hud_snappoint_bottom"),
					new NamedSnapPoint(-1.5f, -2.5f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.5f, -2.5f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, -2.5f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, -2.5f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(2.5f, 1f, 0f, "$hud_snappoint_top"),
					new NamedSnapPoint(2.5f, 1.5f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(2.5f, 0.5f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(2.5f, 1.5f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(2.5f, 0.5f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_twist_PillarBaseSmall":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-0.5f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-0.5f, 2f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 2f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 2f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, 2f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Wall_4x6":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-3f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-3f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(3f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Wall_Broken3_4x6":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Broken4_4x6":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Broken5_4x6":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_Ruins_Wall_Top_wHole":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(-3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(3f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 4.365f, 0f, "$hud_snappoint_top"),
					new NamedSnapPoint(0f, 4.365f, 1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 4.365f, -1f, "$hud_snappoint_top $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Window_4x6_broken2":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-2f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Window_4x6_broken3":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-2f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Window_4x6_broken4":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[4]
				{
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Window_4x6_broken5":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[5]
				{
					new NamedSnapPoint(-3f, 4f, 1f, "$hud_snappoint_top 2"),
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_inner $hud_snappoint_corner 2")
				});
				break;
			case "Ashlands_Ruins_Wall_Window_4x6_broken6":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 4f, 1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, 4f, -1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_StairsBroad":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[16]
				{
					new NamedSnapPoint(-3f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_edge 1"),
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_edge 2"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_edge 3"),
					new NamedSnapPoint(3f, 0f, 0f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(3f, 0f, -2f, "$hud_snappoint_bottom $hud_snappoint_edge 4"),
					new NamedSnapPoint(3f, 0f, -2.25f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, -3.825f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(-3f, 0f, -2.25f, "$hud_snappoint_bottom $hud_snappoint_corner 5"),
					new NamedSnapPoint(-3f, 0f, -2f, "$hud_snappoint_bottom $hud_snappoint_edge 5"),
					new NamedSnapPoint(-1.5f, 1f, 0f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 1f, 0f, "$hud_snappoint_top $hud_snappoint_edge 1"),
					new NamedSnapPoint(1.5f, 1f, 0f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(1.5f, 1f, -1.45f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 1f, -2.1f, "$hud_snappoint_top $hud_snappoint_corner 4"),
					new NamedSnapPoint(-1.5f, 1f, -1.45f, "$hud_snappoint_top $hud_snappoint_corner 5")
				});
				break;
			case "Ashlands_WallBlock":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0.5f, -1f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.5f, -1f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, -1f, 1f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, -1f, -1f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.5f, 1f, -1f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.5f, 1f, -1f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 1f, 1f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, 1f, -1f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_WallBlock_1x2x2":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(0.5f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.5f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, -1f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.5f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(-0.5f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 1f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0.5f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "Ashlands_WallBlock_base":
				SnapPointManager.AddSnapPoints(prefab, new NamedSnapPoint[8]
				{
					new NamedSnapPoint(1f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, -1f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, -1f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 1f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				});
				break;
			case "portal":
				PatchDvergrPortal(prefab);
				break;
			case "Morkhalla_Stonepile":
				if (prefab.TryGetComponent<WearNTear>(out wearNTearRef))
				{
					wearNTearRef.m_new = wearNTearRef.m_worn;
				}
				break;
			case "tunnel_web":
			{
				bool activeSelf5 = prefab.activeSelf;
				prefab.SetActive(value: false);
				GameObject gameObject4 = new GameObject("collider");
				gameObject4.transform.parent = prefab.transform;
				gameObject4.transform.localPosition = Vector3.zero;
				gameObject4.transform.localEulerAngles = Vector3.zero;
				BoxCollider boxCollider7 = gameObject4.AddComponent<BoxCollider>();
				boxCollider7.enabled = true;
				boxCollider7.center = new Vector3(0f, 3f, 0f);
				boxCollider7.size = new Vector3(15f, 8f, 8f);
				SnapPointManager.FixPieceLayers(prefab, solid: false);
				prefab.SetActive(activeSelf5);
				break;
			}
			case "vertical_web":
			{
				bool activeSelf4 = prefab.activeSelf;
				prefab.SetActive(value: false);
				GameObject gameObject3 = new GameObject("collider");
				gameObject3.transform.parent = prefab.transform;
				gameObject3.transform.localPosition = Vector3.zero;
				gameObject3.transform.localEulerAngles = new Vector3(-15f, 45f, 0f);
				BoxCollider boxCollider3 = gameObject3.AddComponent<BoxCollider>();
				boxCollider3.enabled = true;
				boxCollider3.center = new Vector3(-1f, 45f, 0f);
				boxCollider3.size = new Vector3(6f, 30f, 1f);
				BoxCollider boxCollider4 = gameObject3.AddComponent<BoxCollider>();
				boxCollider4.enabled = true;
				boxCollider4.center = new Vector3(-1f, 5f, 0f);
				boxCollider4.size = new Vector3(30f, 10f, 1f);
				BoxCollider boxCollider5 = gameObject3.AddComponent<BoxCollider>();
				boxCollider5.enabled = true;
				boxCollider5.center = new Vector3(-1f, 15f, 0f);
				boxCollider5.size = new Vector3(20f, 10f, 1f);
				BoxCollider boxCollider6 = gameObject3.AddComponent<BoxCollider>();
				boxCollider6.enabled = true;
				boxCollider6.center = new Vector3(-1f, 25f, 0f);
				boxCollider6.size = new Vector3(11f, 10f, 1f);
				SnapPointManager.FixPieceLayers(prefab, solid: false);
				prefab.SetActive(activeSelf4);
				break;
			}
			case "FernFiddleHeadAshlands":
			{
				bool activeSelf3 = prefab.activeSelf;
				prefab.SetActive(value: false);
				GameObject gameObject2 = new GameObject("collider");
				gameObject2.transform.parent = prefab.transform;
				gameObject2.transform.localPosition = Vector3.zero;
				gameObject2.transform.localEulerAngles = Vector3.zero;
				BoxCollider boxCollider2 = gameObject2.AddComponent<BoxCollider>();
				boxCollider2.center = new Vector3(0f, 0.5f, 0f);
				boxCollider2.size = new Vector3(0.5f, 1f, 0.5f);
				SnapPointManager.FixPieceLayers(prefab, solid: false);
				prefab.SetActive(activeSelf3);
				break;
			}
			case "Morkhalla_Rug_stair":
			{
				bool activeSelf2 = prefab.activeSelf;
				prefab.SetActive(value: false);
				GameObject gameObject = new GameObject("collider");
				gameObject.transform.parent = prefab.transform;
				gameObject.transform.localPosition = Vector3.zero;
				gameObject.transform.localEulerAngles = new Vector3(-31.75905f, 0f, 0f);
				BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
				boxCollider.center = new Vector3(0f, 0.4f, 0f);
				boxCollider.size = new Vector3(2.4f, 0.2f, 5f);
				SnapPointManager.FixPieceLayers(prefab, solid: false);
				prefab.SetActive(activeSelf2);
				break;
			}
			case "Morkhalla_Rug_corner":
			case "Morkhalla_Rug_middle":
			case "Morkhalla_Rug_end1":
			case "Morkhalla_Rug_end2":
				SnapPointManager.FixPieceLayers(prefab, solid: false);
				break;
			case "Candle_resin_bogwitch":
			{
				bool activeSelf = prefab.activeSelf;
				prefab.SetActive(value: false);
				prefab.GetComponentInChildren<BoxCollider>().enabled = true;
				prefab.SetActive(activeSelf);
				break;
			}
			}
			}

		internal static void PatchDvergrPortal(GameObject prefab)
		{
			if (prefab.TryGetComponent<TeleportWorld>(out var component))
			{
				component.m_allowAllItems = true;
				if (prefab.TryGetComponent<Piece>(out var component2))
				{
					component2.m_description = "$piece_portal_stone_description";
				}
			}
		}

		internal static void ApplyComfortPatches(GameObject prefab)
		{
			if (!prefab.TryGetComponent<Piece>(out var component))
			{
				return;
			}
			string name = prefab.name;
			if (name == null)
			{
				return;
			}
			switch (name.Length)
			{
			case 17:
				switch (name[0])
				{
				default:
					return;
				case 'd':
					if (name == "dvergrprops_chair" || name == "dvergrprops_stool")
					{
						component.m_comfortGroup = Piece.ComfortGroup.Chair;
						component.m_comfort = 2;
					}
					return;
				case 'm':
					if (name == "mountainkit_chair")
					{
						component.m_comfortGroup = Piece.ComfortGroup.Chair;
						component.m_comfort = 1;
					}
					return;
				case 'A':
					break;
				}
				if (!(name == "ArmorStand_Female"))
				{
					return;
				}
				break;
			case 15:
				switch (name[0])
				{
				default:
					return;
				case 'd':
					if (name == "dvergrprops_bed")
					{
						component.m_comfortGroup = Piece.ComfortGroup.Bed;
						component.m_comfort = 2;
					}
					return;
				case 'A':
					break;
				}
				if (!(name == "ArmorStand_Male"))
				{
					return;
				}
				break;
			case 10:
				if (name == "goblin_bed")
				{
					component.m_comfortGroup = Piece.ComfortGroup.Bed;
					component.m_comfort = 1;
				}
				return;
			default:
				return;
			}
			component.m_comfortGroup = Piece.ComfortGroup.Display;
			component.m_comfort = 2;
		}
	}
	internal static class SeasonalPieces
	{
		private static bool HasInit = false;

		internal static readonly Dictionary<string, GameObject> SeasonalPiecePrefabMap = new Dictionary<string, GameObject>
		{
			{ "piece_maypole", null },
			{ "piece_jackoturnip", null },
			{ "piece_gift1", null },
			{ "piece_gift2", null },
			{ "piece_gift3", null },
			{ "piece_mistletoe", null },
			{ "piece_xmascrown", null },
			{ "piece_xmasgarland", null },
			{ "piece_xmastree", null }
		};

		public static void Initialize()
		{
			if (!HasInit)
			{
				InitSeasonalPiecePrefabs();
				HasInit = true;
			}
		}

		private static void InitSeasonalPiecePrefabs()
		{
			List<string> list = new List<string>();
			foreach (string item in SeasonalPiecePrefabMap.Keys.ToList())
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab(item);
				if ((bool)prefab && prefab.TryGetComponent<Piece>(out var component))
				{
					if (!component.m_enabled)
					{
						SeasonalPiecePrefabMap[item] = prefab;
						continue;
					}
					Log.LogInfo("Seasonal Piece: " + item + " already enabled", Log.InfoLevel.Medium);
					list.Add(item);
				}
				else
				{
					Log.LogWarning("Seasonal piece: " + item + " could not be found");
				}
			}
			foreach (string item2 in list)
			{
				SeasonalPiecePrefabMap.Remove(item2);
			}
		}

		public static void UpdateSeasonalPieces()
		{
			foreach (KeyValuePair<string, GameObject> item in SeasonalPiecePrefabMap)
			{
				if (!item.Value || !item.Value.TryGetComponent<Piece>(out var component))
				{
					Log.LogWarning("Invalid reference for seasonal piece " + item.Key);
				}
				else
				{
					component.m_enabled = PieceCatalog.SeasonalPiecePatchesEnabled;
				}
			}
		}
	}
	internal static class SfxManager
	{
		private static readonly Dictionary<string, EffectList.EffectData> PlacementSfx = new Dictionary<string, EffectList.EffectData>
		{
			{ "sfx_build_hammer_metal", null },
			{ "sfx_build_hammer_stone", null },
			{ "sfx_build_hammer_default", null }
		};

		private static readonly Dictionary<string, EffectList.EffectData> RemovalSfx = new Dictionary<string, EffectList.EffectData>
		{
			{ "sfx_rock_destroyed", null },
			{ "sfx_wood_destroyed", null },
			{ "sfx_treasurechest_destroyed", null },
			{ "sfx_ship_destroyed", null }
		};

		public static void Initialize()
		{
			InitSfx(PlacementSfx);
			InitSfx(RemovalSfx);
		}

		private static void InitSfx(Dictionary<string, EffectList.EffectData> sfxDict)
		{
			List<string> list = sfxDict.Keys.ToList();
			List<string> list2 = new List<string>();
			foreach (string item in list)
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab(item);
				if (prefab != null)
				{
					sfxDict[item] = CreateEffectData(prefab);
				}
				else
				{
					list2.Add(item);
				}
			}
			foreach (string item2 in list2)
			{
				Log.LogWarning("Sfx: " + item2 + " could not be found.");
				sfxDict.Remove(item2);
			}
		}

		private static EffectList.EffectData CreateEffectData(GameObject prefab)
		{
			return new EffectList.EffectData
			{
				m_prefab = prefab,
				m_enabled = true,
				m_variant = -1
			};
		}

		internal static void FixPlacementSfx(Piece piece)
		{
			EffectList obj = piece?.m_placeEffect;
			if (obj == null)
			{
				piece.m_placeEffect = new EffectList();
			}
			EffectList.EffectData[] array = obj?.m_effectPrefabs;
			if (array == null)
			{
				array = new EffectList.EffectData[0];
			}
			EffectList.EffectData[] array2 = array;
			foreach (EffectList.EffectData effectData in array2)
			{
				if (effectData?.m_prefab != null && effectData.m_prefab.name.Contains("sfx"))
				{
					if (!effectData.m_enabled)
					{
						effectData.m_enabled = true;
					}
					return;
				}
			}
			CraftingStation craftingStation = piece?.m_craftingStation;
			List<EffectList.EffectData> list = array.ToList();
			EffectList.EffectData value3;
			if (craftingStation == null || string.IsNullOrEmpty(craftingStation?.m_name) || craftingStation?.name == CraftingStations.Workbench || craftingStation?.name == CraftingStations.BlackForge)
			{
				if (PlacementSfx.TryGetValue("sfx_build_hammer_default", out var value))
				{
					list.Add(value);
				}
			}
			else if (craftingStation?.name == CraftingStations.Stonecutter)
			{
				if (PlacementSfx.TryGetValue("sfx_build_hammer_stone", out var value2))
				{
					list.Add(value2);
				}
			}
			else if (craftingStation?.name == CraftingStations.Forge && PlacementSfx.TryGetValue("sfx_build_hammer_metal", out value3))
			{
				list.Add(value3);
			}
			piece.m_placeEffect.m_effectPrefabs = list.ToArray();
		}

		internal static void CreateRemovalSfx(Piece piece)
		{
			FixRemovalSfx(piece).Create(piece.transform.position, piece.transform.rotation, piece.gameObject.transform);
		}

		internal static EffectList FixRemovalSfx(Piece piece)
		{
			return FixRemovalSfx(piece?.m_placeEffect, piece?.m_craftingStation);
		}

		internal static EffectList FixRemovalSfx(WearNTear wearNTear)
		{
			CraftingStation craftingStation = wearNTear?.gameObject?.GetComponent<Piece>()?.m_craftingStation;
			return FixRemovalSfx(wearNTear?.m_destroyedEffect, craftingStation);
		}

		internal static EffectList FixRemovalSfx(EffectList effectList, CraftingStation craftingStation)
		{
			List<EffectList.EffectData> list = (effectList?.m_effectPrefabs ?? new EffectList.EffectData[0]).ToList();
			EffectList.EffectData value2;
			if (craftingStation != null && craftingStation.name == CraftingStations.Stonecutter)
			{
				if (RemovalSfx.TryGetValue("sfx_rock_destroyed", out var value))
				{
					list.Add(value);
				}
			}
			else if (RemovalSfx.TryGetValue("sfx_wood_destroyed", out value2))
			{
				list.Add(value2);
			}
			return new EffectList
			{
				m_effectPrefabs = list.ToArray()
			};
		}

		internal static bool HasSfx(EffectList effectList)
		{
			EffectList.EffectData[] array = effectList?.m_effectPrefabs;
			if (array != null && array.Length != 0)
			{
				EffectList.EffectData[] array2 = array;
				foreach (EffectList.EffectData effectData in array2)
				{
					if (effectData != null && effectData.m_prefab.name.StartsWith("sfx_"))
					{
						return true;
					}
				}
			}
			return false;
		}
	}
}
