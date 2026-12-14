using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class TerrainUndo
{
	private sealed class Region
	{
		public Vector3 HeightmapPosition;

		public int Pitch;

		public int X0;

		public int Y0;

		public int X1;

		public int Y1;

		public bool[] ModifiedHeight;

		public float[] LevelDelta;

		public float[] SmoothDelta;

		public bool[] ModifiedPaint;

		public Color[] PaintMask;
	}

	private sealed class Change
	{
		public object Source;

		public Vector3 Center;

		public float Radius;

		public readonly List<Region> Regions = new List<Region>();
	}

	private const int Margin = 2;

	private static readonly LinkedList<Change> history = new LinkedList<Change>();

	internal static int Count => history.Count;

	internal static void Clear()
	{
		history.Clear();
	}

	internal static void Forget(Vector3 center, float radius)
	{
		LinkedListNode<Change> linkedListNode = history.First;
		while (linkedListNode != null)
		{
			LinkedListNode<Change>? next = linkedListNode.Next;
			Change value = linkedListNode.Value;
			if (new Vector2(value.Center.x - center.x, value.Center.z - center.z).magnitude <= (value.Radius + 2f) * 1.4143f + radius)
			{
				history.Remove(linkedListNode);
			}
			linkedListNode = next;
		}
	}

	internal static void Record(object source, TerrainComp comp, Vector3 center, float radius)
	{
		Region region = Snapshot(comp, center, radius);
		if (region == null)
		{
			return;
		}
		Change change = history.Last?.Value;
		if (change == null || source == null || change.Source != source)
		{
			change = new Change
			{
				Source = source,
				Center = center,
				Radius = radius
			};
			history.AddLast(change);
			while (history.Count > Math.Max(LandscapeSettings.undoSteps.Value, 1))
			{
				history.RemoveFirst();
			}
		}
		foreach (Region region2 in change.Regions)
		{
			if (region2.HeightmapPosition == region.HeightmapPosition)
			{
				return;
			}
		}
		change.Regions.Add(region);
	}

	private static Region Snapshot(TerrainComp comp, Vector3 center, float radius)
	{
		if (comp == null || !Terrain_Comp.Initialized(comp))
		{
			return null;
		}
		Heightmap heightmap = Terrain_Comp.Hmap(comp);
		if (heightmap == null)
		{
			return null;
		}
		int num = Terrain_Comp.Width(comp) + 1;
		int num2 = Mathf.CeilToInt(radius / heightmap.m_scale) + 2;
		heightmap.WorldToVertex(center, out var x, out var y);
		Region region = new Region
		{
			HeightmapPosition = heightmap.transform.position,
			Pitch = num,
			X0 = Mathf.Max(x - num2, 0),
			Y0 = Mathf.Max(y - num2, 0),
			X1 = Mathf.Min(x + num2, num - 1),
			Y1 = Mathf.Min(y + num2, num - 1)
		};
		if (region.X0 > region.X1 || region.Y0 > region.Y1)
		{
			return null;
		}
		int num3 = (region.X1 - region.X0 + 1) * (region.Y1 - region.Y0 + 1);
		region.ModifiedHeight = new bool[num3];
		region.LevelDelta = new float[num3];
		region.SmoothDelta = new float[num3];
		region.ModifiedPaint = new bool[num3];
		region.PaintMask = new Color[num3];
		Copy(comp, region, toTerrain: false);
		return region;
	}

	internal static void RequestUndo()
	{
		var change = history.Last?.Value;
		if (change == null) return;
		HoeAuthority.Run(HoeAuthority.Operation.Undo, change.Center, change.Radius, () =>
		{
			if (history.Last?.Value != change) return;
			var message = UndoLast() ? RampText.Get("hoe_undo_done", Count) : RampText.Get("hoe_undo_too_far");
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
		}, river: RiverSection.UndoId(change.Source));
	}

	private static bool UndoLast()
	{
		Change change = history.Last?.Value;
		if (change == null)
		{
			return false;
		}
		List<TerrainComp> list = new List<TerrainComp>();
		foreach (Region region in change.Regions)
		{
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(region.HeightmapPosition);
			ZNetView zNetView = ((terrainComp != null) ? Terrain_Comp.NView(terrainComp) : null);
			if (zNetView == null || !zNetView.IsValid() || !Terrain_Comp.Initialized(terrainComp) || Terrain_Comp.Width(terrainComp) + 1 != region.Pitch)
			{
				return false;
			}
			if (!zNetView.IsOwner()) zNetView.ClaimOwnership();
			if (!zNetView.IsValid() || !zNetView.IsOwner()) return false;
			list.Add(terrainComp);
		}
		history.RemoveLast();
		for (int i = 0; i < list.Count; i++)
		{
			TerrainComp terrainComp2 = list[i];
			PondWater.TerrainGuard guard = PondWater.Guard(terrainComp2);
			Copy(terrainComp2, change.Regions[i], toTerrain: true);
			if (PondWater.Restore(guard))
			{
				PondWater.ShowProtected();
			}
			Terrain_Comp.Save(terrainComp2);
			Terrain_Comp.Hmap(terrainComp2)?.Poke(1);
		}
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(change.Center, (change.Radius + 2f) * 1.4143f);
		}
		RiverSection.OnUndone(change.Source);
		return true;
	}

	private static void Copy(TerrainComp comp, Region region, bool toTerrain)
	{
		bool[] array = Terrain_Comp.ModifiedHeight(comp);
		float[] array2 = Terrain_Comp.LevelDelta(comp);
		float[] array3 = Terrain_Comp.SmoothDelta(comp);
		bool[] array4 = Terrain_Comp.ModifiedPaint(comp);
		Color[] array5 = Terrain_Comp.PaintMask(comp);
		int num = 0;
		for (int i = region.Y0; i <= region.Y1; i++)
		{
			int num2 = region.X0;
			while (num2 <= region.X1)
			{
				int num3 = i * region.Pitch + num2;
				if (toTerrain)
				{
					array[num3] = region.ModifiedHeight[num];
					array2[num3] = region.LevelDelta[num];
					array3[num3] = region.SmoothDelta[num];
				}
				else
				{
					region.ModifiedHeight[num] = array[num3];
					region.LevelDelta[num] = array2[num3];
					region.SmoothDelta[num] = array3[num3];
				}
				if (num3 < array5.Length)
				{
					if (toTerrain)
					{
						array4[num3] = region.ModifiedPaint[num];
						array5[num3] = region.PaintMask[num];
					}
					else
					{
						region.ModifiedPaint[num] = array4[num3];
						region.PaintMask[num] = array5[num3];
					}
				}
				num2++;
				num++;
			}
		}
	}
}
