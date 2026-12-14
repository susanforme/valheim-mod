using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.TerrainTools;

internal sealed class ClutterBrushGhost : MonoBehaviour
{
	private const int RingSegments = 48;

	private static readonly Color PaintColor = new Color(0.2f, 1f, 0.2f, 0.9f);

	private static readonly Color EraseColor = new Color(1f, 0.25f, 0.25f, 0.9f);

	private readonly List<LineRenderer> _eraseLines = new List<LineRenderer>();

	private readonly List<ClutterPatch> _hits = new List<ClutterPatch>();

	private ClutterBrush _brush;

	private LineRenderer _ring;

	private Material _material;

	private bool _ringFailed;

	private bool _isGhost;

	private void Awake()
	{
		_brush = GetComponent<ClutterBrush>();
		_isGhost = ZNetView.m_forceDisableInit;
		if (_isGhost)
		{
			ClutterPatch.AddGhost();
		}
	}

	internal void Draw()
	{
		if (!(_brush == null) && _isGhost && (!(_ring == null) || CreateRing()))
		{
			float currentRadius = _brush.CurrentRadius;
			DrawRing(currentRadius);
			if (_brush.EraseMode)
			{
				DrawEraseLines(currentRadius);
			}
		}
	}

	private void OnDestroy()
	{
		if (_isGhost)
		{
			ClutterPatch.RemoveGhost();
		}
		if (_material != null)
		{
			UnityEngine.Object.Destroy(_material);
		}
	}

	private bool CreateRing()
	{
		if (_ringFailed)
		{
			return false;
		}
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			_ringFailed = true;
			return false;
		}
		_material = new Material(shader);
		Color color = ((_brush.EraseMode || _brush.ClearForestry) ? EraseColor : PaintColor);
		_ring = NewLine("_MDH_BrushRing", 48, 0.1f, color, color);
		_ring.loop = true;
		return true;
	}

	private LineRenderer NewLine(string lineName, int points, float width, Color start, Color end)
	{
		GameObject obj = new GameObject(lineName);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		LineRenderer lineRenderer = obj.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.positionCount = points;
		lineRenderer.widthMultiplier = width;
		lineRenderer.material = _material;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.startColor = start;
		lineRenderer.endColor = end;
		return lineRenderer;
	}

	private void DrawRing(float radius)
	{
		for (int i = 0; i < 48; i++)
		{
			float f = (float)i / 48f * (float)Math.PI * 2f;
			ClutterScatter.TryGetGround(base.transform.position + new Vector3(Mathf.Cos(f) * radius, 0f, Mathf.Sin(f) * radius), out var point, out var normal);
			_ring.SetPosition(i, point + normal * 0.05f);
		}
	}

	private void DrawEraseLines(float radius)
	{
		_hits.Clear();
		foreach (ClutterPatch item in ClutterPatch.All)
		{
			if (item != null && item.OverlapsCircle(base.transform.position, radius))
			{
				_hits.Add(item);
			}
		}
		while (_eraseLines.Count < _hits.Count)
		{
			_eraseLines.Add(NewLine("_MDH_EraseMark", 2, 0.05f, EraseColor, new Color(EraseColor.r, EraseColor.g, EraseColor.b, 0.1f)));
		}
		for (int i = 0; i < _eraseLines.Count; i++)
		{
			_eraseLines[i].enabled = i < _hits.Count;
			if (i < _hits.Count)
			{
				ClutterScatter.TryGetGround(_hits[i].transform.position, out var point, out var _);
				_eraseLines[i].SetPosition(0, point + Vector3.up * 0.05f);
				_eraseLines[i].SetPosition(1, point + Vector3.up * 1.2f);
			}
		}
	}
}
