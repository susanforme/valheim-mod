using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Voxels;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class FlattenGridGhost : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		[HarmonyPostfix]
		private static void AllInOne_DrawHoePreview(Player __instance, GameObject ___m_placementGhost, PieceTable ___m_buildPieces)
		{
			if (__instance != Player.m_localPlayer || ___m_placementGhost == null || !___m_placementGhost.activeInHierarchy)
			{
				return;
			}
			FlattenGridGhost flattenGridGhost = ___m_placementGhost.GetComponent<FlattenGridGhost>();
			bool square;
			float num = Outline(___m_buildPieces, out square);
			if (num < 0f)
			{
				flattenGridGhost?.Hide();
				return;
			}
			if (flattenGridGhost == null)
			{
				flattenGridGhost = ___m_placementGhost.AddComponent<FlattenGridGhost>();
			}
			// Heightmap samples here would put the entire outline on the roof of the cave.
			var point = ___m_placementGhost.transform.position;
			flattenGridGhost.caveFloor = ___m_buildPieces.GetSelectedPiece().name == LandscapeTools.RaisePiece &&
				VoxelWorld.IsCarvedGroundAt(point) ? point.y : null;
			if (flattenGridGhost.caveFloor.HasValue) num = VoxelWorld.RaiseRadius(num);
			if (square)
			{
				flattenGridGhost.Draw(num);
			}
			else
			{
				flattenGridGhost.DrawCircle(num);
			}
		}

		private static float Outline(PieceTable buildPieces, out bool square)
		{
			square = false;
			if (!LandscapeTools.Enabled || buildPieces == null)
			{
				return -1f;
			}
			Piece selectedPiece = buildPieces.GetSelectedPiece();
			TerrainOp terrainOp = ((selectedPiece != null) ? selectedPiece.GetComponent<TerrainOp>() : null);
			if (!TerrainOP_Registry_Patches.IsOurs(terrainOp) || terrainOp.m_settings == null)
			{
				return -1f;
			}
			if (TerrainReset_Patches.IsResetPiece(selectedPiece))
			{
				square = LandscapeSettings.resetShape.Value == LandscapeSettings.Shape.Square;
				return TerrainReset_Patches.PieceRadius(selectedPiece);
			}
			TerrainOp.Settings settings = terrainOp.m_settings;
			if (settings.m_level && LandscapeSettings.toolShape.Value != LandscapeSettings.Shape.Circle)
			{
				square = true;
				return Mathf.Max(settings.m_levelRadius + LandscapeTools.lastTotalDelta, 0f);
			}
			if (settings.m_raise && settings.m_square)
			{
				square = true;
				return Mathf.Max(settings.m_raiseRadius + LandscapeTools.lastTotalDelta, 0f);
			}
			return Mathf.Max(terrainOp.GetRadius() + LandscapeTools.lastTotalDelta, 0f);
		}
	}

	private const float Lift = 0.05f;

	private const float LineWidth = 0.06f;

	private const float RingSegmentLength = 0.25f;

	private static readonly Color LineColor = new Color(0.65f, 0.85f, 1f, 0.6f);

	private readonly List<LineRenderer> _gridLines = new List<LineRenderer>();

	private readonly List<Renderer> _hiddenCircles = new List<Renderer>();

	private GameObject _holder;

	private LineRenderer _border;

	private Material _material;

	private bool _failed;

	private float[] _heights = new float[0];
	private float? caveFloor;

	internal void Draw(float radius)
	{
		if (_failed || (_holder == null && !Create()))
		{
			return;
		}
		Vector3 position = base.transform.position;
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap == null || radius <= 0f)
		{
			_holder.SetActive(value: false);
			return;
		}
		_holder.SetActive(value: true);
		SetCirclesHidden(hidden: true);
		float scale = heightmap.m_scale;
		heightmap.WorldToVertex(position, out var x, out var y);
		int num = heightmap.m_width / 2;
		Vector3 position2 = heightmap.transform.position;
		float num2 = position2.x + (float)(x - num) * scale;
		float num3 = position2.z + (float)(y - num) * scale;
		int num4 = Mathf.CeilToInt(radius / scale);
		int num5 = num4 * 2 + 1;
		if (!caveFloor.HasValue) SampleHeights(num2 - (float)num4 * scale, num3 - (float)num4 * scale, scale, num5, position.y);
		int num6 = num5 - 2;
		EnsureGridLines(num6 * 2, num5);
		for (int i = 0; i < num6; i++)
		{
			LineRenderer lineRenderer = _gridLines[i];
			LineRenderer lineRenderer2 = _gridLines[num6 + i];
			for (int j = 0; j < num5; j++)
			{
				lineRenderer.SetPosition(j, Point(num2, num3, scale, num4, j, i + 1, num5));
				lineRenderer2.SetPosition(j, Point(num2, num3, scale, num4, i + 1, j, num5));
			}
		}
		int num7 = num5 - 1;
		_border.positionCount = num7 * 4;
		for (int k = 0; k < num7; k++)
		{
			_border.SetPosition(k, Point(num2, num3, scale, num4, k, 0, num5));
			_border.SetPosition(num7 + k, Point(num2, num3, scale, num4, num7, k, num5));
			_border.SetPosition(num7 * 2 + k, Point(num2, num3, scale, num4, num7 - k, num7, num5));
			_border.SetPosition(num7 * 3 + k, Point(num2, num3, scale, num4, 0, num7 - k, num5));
		}
	}

	internal void DrawCircle(float radius)
	{
		if (_failed || (_holder == null && !Create()))
		{
			return;
		}
		if (radius <= 0f || Heightmap.FindHeightmap(base.transform.position) == null)
		{
			_holder.SetActive(value: false);
			return;
		}
		_holder.SetActive(value: true);
		SetCirclesHidden(hidden: true);
		EnsureGridLines(0, 0);
		Vector3 position = base.transform.position;
		int num = Mathf.Clamp(Mathf.CeilToInt(radius * (float)Math.PI * 2f / 0.25f), 24, 512);
		_border.positionCount = num;
		Heightmap heightmap = null;
		for (int i = 0; i < num; i++)
		{
			float f = (float)i * (float)Math.PI * 2f / (float)num;
			Vector3 vector = new Vector3(position.x + Mathf.Cos(f) * radius, 0f, position.z + Mathf.Sin(f) * radius);
			float height = position.y;
			if (!caveFloor.HasValue && (heightmap == null || !heightmap.GetWorldHeight(vector, out height)))
			{
				heightmap = Heightmap.FindHeightmap(vector);
				if (heightmap == null || !heightmap.GetWorldHeight(vector, out height))
				{
					height = position.y;
				}
			}
			vector.y = height + 0.05f;
			_border.SetPosition(i, vector);
		}
	}

	internal void Hide()
	{
		if (_holder != null)
		{
			_holder.SetActive(value: false);
		}
		SetCirclesHidden(hidden: false);
	}

	private void OnDestroy()
	{
		if (_material != null)
		{
			UnityEngine.Object.Destroy(_material);
		}
	}

	private bool Create()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			_failed = true;
			return false;
		}
		_material = new Material(shader);
		_holder = new GameObject("_MDH_FlattenGrid");
		_holder.transform.SetParent(base.transform, worldPositionStays: false);
		_border = NewLine("_MDH_FlattenBorder", 0.06f, LineColor);
		_border.loop = true;
		_hiddenCircles.AddRange(GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true));
		return true;
	}

	private LineRenderer NewLine(string lineName, float width, Color color)
	{
		GameObject obj = new GameObject(lineName);
		obj.transform.SetParent(_holder.transform, worldPositionStays: false);
		LineRenderer lineRenderer = obj.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.widthMultiplier = width;
		lineRenderer.material = _material;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.startColor = color;
		lineRenderer.endColor = color;
		return lineRenderer;
	}

	private void EnsureGridLines(int count, int points)
	{
		while (_gridLines.Count < count)
		{
			_gridLines.Add(NewLine("_MDH_FlattenGridLine", 0.06f, LineColor));
		}
		for (int i = 0; i < _gridLines.Count; i++)
		{
			_gridLines[i].enabled = i < count;
			if (i < count)
			{
				_gridLines[i].positionCount = points;
			}
		}
	}

	private void SetCirclesHidden(bool hidden)
	{
		foreach (Renderer hiddenCircle in _hiddenCircles)
		{
			if (hiddenCircle != null)
			{
				hiddenCircle.enabled = !hidden;
			}
		}
	}

	private void SampleHeights(float startX, float startZ, float scale, int size, float fallback)
	{
		if (_heights.Length < size * size)
		{
			_heights = new float[size * size];
		}
		Heightmap heightmap = null;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				Vector3 vector = new Vector3(startX + (float)j * scale, 0f, startZ + (float)i * scale);
				if (heightmap == null || !heightmap.GetWorldHeight(vector, out var height))
				{
					heightmap = Heightmap.FindHeightmap(vector);
					if (heightmap == null || !heightmap.GetWorldHeight(vector, out height))
					{
						height = fallback;
					}
				}
				_heights[i * size + j] = height;
			}
		}
	}

	private Vector3 Point(float midX, float midZ, float scale, int reach, int x, int y, int size)
	{
		float height = caveFloor ?? _heights[y * size + x];
		return new Vector3(midX + (float)(x - reach) * scale, height + Lift, midZ + (float)(y - reach) * scale);
	}
}
