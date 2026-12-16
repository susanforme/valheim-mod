using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.AfkTraining;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using ImmersiveTrader.Patches;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderLocationRegistry
{
	private static bool _registered;

	public static void Register()
	{
		if (_registered)
		{
			return;
		}
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (trader.IsLegendary)
			{
				continue;
			}
			GameObject gameObject = ZoneManager.Instance.CreateLocationContainer("ImmersiveTrader_Location_" + trader.Id);
			CampLayout.Plan plan = CampLayout.PlanFor(trader.Id);
			bool flag = plan != null && plan.Buildings.Count > 0;
			bool indoor = plan?.Indoor ?? false;
			GameObject gameObject2 = new GameObject("ImmersiveTrader_Anchor_" + trader.Id);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = plan?.TraderPosition ?? Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.Euler(0f, plan?.TraderRotationY ?? 0f, 0f);
			bool flag2 = HaldorShieldBuilder.Build(gameObject.transform);
			TraderSafeZone traderSafeZone = gameObject2.AddComponent<TraderSafeZone>();
			traderSafeZone.Radius = (flag2 ? HaldorShieldBuilder.LastRadius : 11f);
			TraderLocationAnchor traderLocationAnchor = gameObject2.AddComponent<TraderLocationAnchor>();
			traderLocationAnchor.TraderId = trader.Id;
			traderLocationAnchor.Indoor = indoor;
			traderLocationAnchor.HasHouse = flag;
			traderLocationAnchor.FindFloor = plan?.FindFloor ?? false;
			traderLocationAnchor.SeatPrefab = plan?.Seat;
			traderLocationAnchor.SeatPull = plan?.SeatPull ?? 0f;
			if (!flag)
			{
				TraderCampBuilder.Build(trader.Id, gameObject.transform);
			}
			GameObject gameObject3 = new GameObject("ImmersiveTrader_NoticeBoard_" + trader.Id);
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			TraderNoticeBoard traderNoticeBoard = gameObject3.AddComponent<TraderNoticeBoard>();
			traderNoticeBoard.TraderId = trader.Id;
			if ((object)plan != null && plan.BoardPosition.HasValue)
			{
				traderNoticeBoard.HasCustomSpot = true;
				traderNoticeBoard.CustomOffset = plan.BoardPosition.Value;
				traderNoticeBoard.CustomRotationY = plan.BoardRotationY;
				traderNoticeBoard.ExactHeight = plan.BoardExact;
			}
			gameObject3.transform.localPosition = (traderNoticeBoard.HasCustomSpot ? traderNoticeBoard.CustomOffset : NoticeBoardConfig.Offset);
			gameObject3.transform.localRotation = Quaternion.Euler(0f, traderNoticeBoard.HasCustomSpot ? traderNoticeBoard.CustomRotationY : NoticeBoardConfig.RotationY, 0f);
			if (((object)plan == null || !plan.DependsOnWater) && trader.Id != "mokra_dzika")
			{
				AddDirt(gameObject.transform, gameObject3.transform.localPosition + gameObject3.transform.localRotation * new Vector3(0f, 0f, 0.8f), 3.2f);
			}
			GameObject gameObject4 = new GameObject("ImmersiveTrader_Caravan_" + trader.Id);
			gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
			TraderCaravan traderCaravan = gameObject4.AddComponent<TraderCaravan>();
			traderCaravan.TraderId = trader.Id;
			gameObject4.transform.localPosition = plan?.CaravanPosition ?? (gameObject3.transform.localPosition + gameObject3.transform.localRotation * new Vector3(-5.5f, 0f, 0.5f));
			gameObject4.transform.localRotation = Quaternion.Euler(0f, ((object)plan != null && plan.CaravanPosition.HasValue) ? plan.CaravanRotationY : (gameObject3.transform.localEulerAngles.y + 90f), 0f);
			GameObject gameObject5 = new GameObject("ImmersiveTrader_Wagon_" + trader.Id);
			gameObject5.transform.SetParent(gameObject.transform, worldPositionStays: false);
			TraderWagon traderWagon = gameObject5.AddComponent<TraderWagon>();
			traderWagon.TraderId = trader.Id;
			if ((object)plan != null && plan.WagonPosition.HasValue)
			{
				gameObject5.transform.localPosition = plan.WagonPosition.Value;
				gameObject5.transform.localRotation = Quaternion.Euler(0f, plan.WagonRotationY, 0f);
				traderWagon.HasSpot = true;
			}
			GameObject gameObject6 = new GameObject("ImmersiveTrader_Dummy_" + trader.Id);
			gameObject6.transform.SetParent(gameObject.transform, worldPositionStays: false);
			DummySpot dummySpot = gameObject6.AddComponent<DummySpot>();
			dummySpot.TraderId = trader.Id;
			dummySpot.IsDefault = (object)plan == null || !plan.DummyPosition.HasValue;
			gameObject6.transform.localPosition = plan?.DummyPosition ?? (gameObject3.transform.localPosition + gameObject3.transform.localRotation * new Vector3(5.5f, 0f, 0.5f));
			gameObject6.transform.localRotation = Quaternion.Euler(0f, ((object)plan != null && plan.DummyPosition.HasValue) ? plan.DummyRotationY : gameObject3.transform.localEulerAngles.y, 0f);
			float num = 14f;
			float num2 = traderSafeZone.Radius;
			List<Vector4> list = new List<Vector4>();
			List<Vector4> list2 = new List<Vector4>();
			float num3 = 0f;
			bool flag3 = !CoastalCampPlacement.IsWaterCamp(trader.Id);
			foreach (CampLayout.Placement item in plan?.Buildings ?? Array.Empty<CampLayout.Placement>())
			{
				float radius = item.Radius;
				Vector3 localPosition = (item.Building.FaceWater ? Vector3.zero : item.Position);
				float num4 = (item.Building.FaceWater ? (item.Position.magnitude + radius) : radius);
				if (item.Building.Levels)
				{
					float num5 = num4 + item.Building.LevelMargin;
					float num6 = num5 + Mathf.Max(14f, num5 * 0.6f);
					list.Add(new Vector4(localPosition.x, localPosition.z, num5, 0f));
					num3 = Mathf.Max(num3, new Vector2(localPosition.x, localPosition.z).magnitude + num5);
					if (item.Building.PavedPaths)
					{
						AddLeveling(gameObject.transform, localPosition, num5, flag3 ? 0f : num6, 0f);
						AddVillageGround(gameObject.transform, item, plan.TraderPosition);
					}
					else
					{
						AddLeveling(gameObject.transform, localPosition, num5, flag3 ? 0f : num6, 0f);
						if (!item.Building.FaceWater)
						{
							AddBuildingDirt(gameObject.transform, item);
						}
					}
					num = Mathf.Max(num, localPosition.magnitude + num6);
				}
				else
				{
					if (item.Building.PavedPaths)
					{
						AddVillageGround(gameObject.transform, item, plan.TraderPosition);
					}
					else if (!item.Building.FaceWater)
					{
						AddBuildingDirt(gameObject.transform, item);
					}
					num = Mathf.Max(num, localPosition.magnitude + num4 + 2f);
				}
				num2 = Mathf.Max(num2, localPosition.magnitude + num4 + 4f);
				if (trader.Id == "cmok" && item.Building.Blueprint == "gjall-hunter-keep")
				{
					Vector3 vector = new Vector3(-18.5f, -6.7f, -7.5f);
					Vector3 localPosition2 = item.Position + Quaternion.Euler(0f, item.RotationY, 0f) * (vector - item.Blueprint.Origin);
					AddLeveling(gameObject.transform, localPosition2, 8.5f, 13f, 0f, 5);
					list2.Add(new Vector4(localPosition2.x, localPosition2.z, 13f, 0f));
				}
			}
			if (flag)
			{
				GameObject gameObject7 = new GameObject("ImmersiveTrader_CampBlueprints_" + trader.Id);
				gameObject7.transform.SetParent(gameObject.transform, worldPositionStays: false);
				TraderCampBlueprint traderCampBlueprint = gameObject7.AddComponent<TraderCampBlueprint>();
				traderCampBlueprint.TraderId = trader.Id;
				traderCampBlueprint.Anchor = traderLocationAnchor;
				traderCampBlueprint.Board = traderNoticeBoard;
				traderCampBlueprint.Caravan = traderCaravan;
				traderCampBlueprint.Wagon = traderWagon;
				traderCampBlueprint.Dummy = dummySpot;
				ExtendProtection(gameObject.transform, traderSafeZone, num2, removeBubble: false);
			}
			CampDome.Apply(gameObject.transform, trader, traderSafeZone.Radius);
			if (!flag2)
			{
				Plugin.Log.LogWarning("Vanilla trader shield unavailable for " + trader.Id + "; using the previous protection.");
				gameObject2.AddComponent<TraderSanctuary>();
			}
			bool flag4 = trader.Id == "midka" || trader.Id == "troldad";
			(float, float) tuple = (flag4 ? (250f, 1000f) : GetDistanceRange(trader.Biome));
			LocationConfig locationConfig = new LocationConfig
			{
				Biome = ToBiome(trader.Biome),
				Quantity = 1,
				Unique = true,
				Priotized = true,
				CenterFirst = false,
				ClearArea = ((object)plan == null || !plan.Buildings.Any((CampLayout.Placement p) => p.Building.FaceWater && !p.Building.Levels)),
				ExteriorRadius = num,
				MinAltitude = 3f,
				MinDistance = tuple.Item1,
				MaxDistance = tuple.Item2,
				MinDistanceFromSimilar = (flag4 ? 1000f : 900f),
				Group = (flag4 ? "ImmersiveTrader_MeadowsStarters" : ("ImmersiveTrader_" + trader.Id)),
				IconPlaced = false,
				IconAlways = false
			};
			bool flag5 = (list.Count > 0) & flag3;
			locationConfig.MaxTerrainDelta = (flag5 ? Mathf.Clamp(2f * (3f + num / 15f), 8f, 24f) : Mathf.Clamp(3f + num / 15f, 4f, 12f));
			if ((object)plan != null && plan.DependsOnWater)
			{
				locationConfig.MinAltitude = 1f;
				locationConfig.MaxAltitude = 8f;
			}
			CampBlueprintConfig.Altitude altitude = CampBlueprintConfig.AltitudeFor(trader.Id);
			if (altitude != null)
			{
				locationConfig.MinAltitude = altitude.Min;
				locationConfig.MaxAltitude = altitude.Max;
			}
			Heightmap.BiomeArea? biomeArea = CampBlueprintConfig.AreaFor(trader.Id);
			if (biomeArea.HasValue)
			{
				locationConfig.BiomeArea = biomeArea.Value;
			}
			if (CoastalCampPlacement.IsWaterCamp(trader.Id))
			{
				locationConfig.SnapToWater = true;
				locationConfig.MinAltitude = -6f;
				locationConfig.MaxAltitude = -1.2f;
				locationConfig.MaxTerrainDelta = 30f;
				locationConfig.BiomeArea = Heightmap.BiomeArea.Everything;
				if (trader.Id == "mokra_dzika")
				{
					locationConfig.Biome = Heightmap.Biome.Swamp | Heightmap.Biome.Ocean;
					locationConfig.MinDistance = 1800f;
					locationConfig.MaxDistance = 6000f;
				}
			}
			float num7 = 12f;
			if (plan != null)
			{
				foreach (CampLayout.Placement building in plan.Buildings)
				{
					num7 = Mathf.Max(num7, new Vector2(building.Position.x, building.Position.z).magnitude + building.Radius);
				}
				Vector3?[] array = new Vector3?[5] { plan.TraderPosition, plan.BoardPosition, plan.CaravanPosition, plan.WagonPosition, plan.DummyPosition };
				for (int num8 = 0; num8 < array.Length; num8++)
				{
					Vector3? vector2 = array[num8];
					if (vector2.HasValue)
					{
						num7 = Mathf.Max(num7, new Vector2(vector2.Value.x, vector2.Value.z).magnitude + 4f);
					}
				}
			}
			TraderCampSpacingPatch.Register(locationConfig.Group, "ImmersiveTrader_Location_" + trader.Id, num, trader.Biome, num7);
			if (flag5)
			{
				CampSlopes campSlopes = gameObject.AddComponent<CampSlopes>();
				campSlopes.Discs = list.ToArray();
				campSlopes.Keep = list2.ToArray();
				CampLayout.Placement placement = ((plan.Buildings.Count > 0) ? plan.Buildings[0] : null);
				CampLayout.Entrance entrance = ((placement != null && !placement.Building.FaceWater) ? CampLayout.FindEntrance(placement.Building, placement.Blueprint) : null);
				Vector3 vector3 = new Vector3(gameObject3.transform.localPosition.x, 0f, gameObject3.transform.localPosition.z);
				if (entrance != null)
				{
					Quaternion quaternion = Quaternion.Euler(0f, placement.RotationY, 0f);
					campSlopes.Ramp = true;
					campSlopes.RampFrom = placement.Position + quaternion * new Vector3(entrance.Position.x, 0f, entrance.Position.z);
					campSlopes.RampOut = quaternion * new Vector3(entrance.Outward.x, 0f, entrance.Outward.z);
				}
				else if (!plan.DependsOnWater && vector3.sqrMagnitude > 1f)
				{
					campSlopes.Ramp = true;
					campSlopes.RampFrom = Vector3.zero;
					campSlopes.RampOut = vector3.normalized;
				}
				CampMidHeight.Register("ImmersiveTrader_Location_" + trader.Id, num3);
			}
			if (trader.Biome == "Ashlands")
			{
				AshlandsCampPlacement.Register(locationConfig.Group, num7);
			}
			if (!CoastalCampPlacement.IsWaterCamp(trader.Id))
			{
				GameObject gameObject8 = new GameObject("ImmersiveTrader_RoughGround_" + trader.Id);
				gameObject8.transform.SetParent(gameObject.transform, worldPositionStays: false);
				RoughGroundLeveling roughGroundLeveling = gameObject8.AddComponent<RoughGroundLeveling>();
				roughGroundLeveling.Radius = Mathf.Min(num7, 30f);
				roughGroundLeveling.MaxDelta = locationConfig.MaxTerrainDelta + 3f;
			}
			GameObject gameObject9 = new GameObject("ImmersiveTrader_VegetationClearing_" + trader.Id);
			gameObject9.transform.SetParent(gameObject.transform, worldPositionStays: false);
			CampVegetationClearing campVegetationClearing = gameObject9.AddComponent<CampVegetationClearing>();
			campVegetationClearing.TraderId = trader.Id;
			campVegetationClearing.Radius = num;
			CustomLocation customLocation = new CustomLocation(gameObject, fixReference: false, locationConfig);
			Location component = gameObject.GetComponent<Location>();
			if (component != null)
			{
				component.m_noBuild = true;
				component.m_noBuildRadiusOverride = num;
			}
			ZoneManager.Instance.AddCustomLocation(customLocation);
		}
		_registered = true;
	}

	private static void AddLeveling(Transform parent, Vector3 localPosition, float radius, float smoothRadius, float dirtRadius, int sortOrder = 0)
	{
		GameObject gameObject = new GameObject("ImmersiveTrader_Leveling");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		TerrainModifier terrainModifier = gameObject.AddComponent<TerrainModifier>();
		terrainModifier.m_sortOrder = sortOrder;
		terrainModifier.m_level = true;
		terrainModifier.m_levelRadius = radius;
		terrainModifier.m_square = false;
		terrainModifier.m_smooth = smoothRadius > 0f;
		terrainModifier.m_smoothRadius = smoothRadius;
		terrainModifier.m_paintCleared = dirtRadius > 0f;
		terrainModifier.m_paintType = TerrainModifier.PaintType.Dirt;
		terrainModifier.m_paintRadius = dirtRadius;
		terrainModifier.m_paintHeightCheck = false;
	}

	private static void AddBuildingDirt(Transform parent, CampLayout.Placement placement)
	{
		Quaternion quaternion = Quaternion.Euler(0f, placement.RotationY, 0f);
		float num = ((placement.Blueprint.Size.magnitude > 80f) ? 4f : 3f);
		foreach (Vector3 item in BlueprintLibrary.GroundCells(placement.Blueprint, num))
		{
			AddDirt(parent, placement.Position + quaternion * item, num * 0.7f);
		}
	}

	private static void AddVillageGround(Transform parent, CampLayout.Placement placement, Vector3 square)
	{
		Quaternion turn = Quaternion.Euler(0f, placement.RotationY, 0f);
		Vector3 origin = placement.Blueprint.Origin;
		Vector3 squareFile = origin + Quaternion.Inverse(turn) * (square - placement.Position);
		AddBuildingDirt(parent, placement);
		int num = 0;
		foreach (var item3 in BlueprintLibrary.VillagePaths(placement.Blueprint, squareFile))
		{
			Vector3 item = item3.A;
			Vector3 item2 = item3.B;
			Vector3 vector = ToCamp(item);
			Vector3 vector2 = ToCamp(item2);
			int num2 = Mathf.CeilToInt((vector2 - vector).magnitude / 2.2f);
			int num3 = 0;
			while (num3 <= num2 && num < 600)
			{
				AddPaint(parent, Vector3.Lerp(vector, vector2, (float)num3 / (float)Mathf.Max(1, num2)), 1.5f, TerrainModifier.PaintType.Paved);
				num3++;
				num++;
			}
		}
		Plugin.Log.LogDebug($"Village ground {placement.Building.TraderId}: {num} paved path spots.");
		Vector3 ToCamp(Vector3 file)
		{
			return placement.Position + turn * new Vector3(file.x - origin.x, 0f, file.z - origin.z);
		}
	}

	private static void AddPaint(Transform parent, Vector3 localPosition, float radius, TerrainModifier.PaintType paint)
	{
		GameObject gameObject = new GameObject("ImmersiveTrader_Path");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		TerrainModifier terrainModifier = gameObject.AddComponent<TerrainModifier>();
		terrainModifier.m_level = false;
		terrainModifier.m_smooth = false;
		terrainModifier.m_paintCleared = true;
		terrainModifier.m_paintType = paint;
		terrainModifier.m_paintRadius = radius;
		terrainModifier.m_paintHeightCheck = false;
	}

	private static void AddDirt(Transform parent, Vector3 localPosition, float radius)
	{
		GameObject gameObject = new GameObject("ImmersiveTrader_Dirt");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		TerrainModifier terrainModifier = gameObject.AddComponent<TerrainModifier>();
		terrainModifier.m_level = false;
		terrainModifier.m_smooth = false;
		terrainModifier.m_paintCleared = true;
		terrainModifier.m_paintType = TerrainModifier.PaintType.Dirt;
		terrainModifier.m_paintRadius = radius;
		terrainModifier.m_paintHeightCheck = false;
	}

	private static void ExtendProtection(Transform container, TraderSafeZone safeZone, float radius, bool removeBubble)
	{
		if (removeBubble)
		{
			Transform transform = container.Find("ImmersiveTrader_HaldorForceField");
			if (transform != null)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
		}
		if (!(radius <= safeZone.Radius))
		{
			float num = radius / Mathf.Max(0.1f, safeZone.Radius);
			EffectArea[] componentsInChildren = container.GetComponentsInChildren<EffectArea>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].transform.localScale *= num;
			}
			safeZone.Radius = radius;
		}
	}

	private static (float min, float max) GetDistanceRange(string biome)
	{
		return biome switch
		{
			"Meadows" => (min: 500f, max: 2000f),
			"Black Forest" => (min: 1000f, max: 3000f),
			"Swamp" => (min: 2000f, max: 4500f),
			"Mountains" => (min: 3000f, max: 6000f),
			"Plains" => (min: 4000f, max: 7000f),
			"Mistlands" => (min: 5000f, max: 8500f),
			"Ashlands" => (min: 7000f, max: 10000f),
			_ => (min: 500f, max: 10000f),
		};
	}

	private static Heightmap.Biome ToBiome(string biome)
	{
		return biome switch
		{
			"Meadows" => Heightmap.Biome.Meadows,
			"Black Forest" => Heightmap.Biome.BlackForest,
			"Swamp" => Heightmap.Biome.Swamp,
			"Mountains" => Heightmap.Biome.Mountain,
			"Plains" => Heightmap.Biome.Plains,
			"Mistlands" => Heightmap.Biome.Mistlands,
			"Ashlands" => Heightmap.Biome.AshLands,
			_ => Heightmap.Biome.Meadows,
		};
	}
}
