// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class BlueprintPreview
{
	private static readonly List<Piece> Highlighted = new List<Piece>();

	private static float _nextHighlight;
	internal static (int Count, int Containers, float Farthest) Selection { get; private set; }

	internal static void Reset()
	{
		Highlighted.Clear();
		Selection = default;
		_nextHighlight = 0;
		HideBox();
	}

	private static GameObject _boxRoot;

	private static readonly List<LineRenderer> Lines = new List<LineRenderer>();

	internal static void HighlightSelection(Vector3 anchor, float radius, float up, float down)
	{
		if (Time.time < _nextHighlight)
		{
			return;
		}
		_nextHighlight = Time.time + 0.25f;
		Blueprint.FindPieces(anchor, radius, up, down, Highlighted, out int containers, out float farthest);
		Selection = (Highlighted.Count, containers, farthest);
		for (int i = 0; i < Highlighted.Count; i++)
		{
			WearNTear component = Highlighted[i].GetComponent<WearNTear>();
			if (component != null)
			{
				component.Highlight();
			}
		}
		Highlighted.Clear();
	}

	internal static void GetBounds(Blueprint bp, out Vector3 min, out Vector3 max)
	{
		min = Vector3.zero;
		max = Vector3.zero;
		if (bp != null && bp.Entries.Count != 0)
		{
			min = bp.Entries[0].Position;
			max = min;
			for (int i = 1; i < bp.Entries.Count; i++)
			{
				Vector3 position = bp.Entries[i].Position;
				min = Vector3.Min(min, position);
				max = Vector3.Max(max, position);
			}
		}
	}

	internal static void ShowBox(Blueprint bp, Vector3 anchor, float yaw)
	{
		GetBounds(bp, out var min, out var max);
		EnsureBox();
		Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
		Vector3[] array = new Vector3[8]
		{
			new Vector3(min.x, min.y, min.z),
			new Vector3(max.x, min.y, min.z),
			new Vector3(max.x, min.y, max.z),
			new Vector3(min.x, min.y, max.z),
			new Vector3(min.x, max.y, min.z),
			new Vector3(max.x, max.y, min.z),
			new Vector3(max.x, max.y, max.z),
			new Vector3(min.x, max.y, max.z)
		};
		for (int i = 0; i < 8; i++)
		{
			array[i] = anchor + quaternion * array[i];
		}
		int[,] array2 = new int[12, 2]
		{
			{ 0, 1 },
			{ 1, 2 },
			{ 2, 3 },
			{ 3, 0 },
			{ 4, 5 },
			{ 5, 6 },
			{ 6, 7 },
			{ 7, 4 },
			{ 0, 4 },
			{ 1, 5 },
			{ 2, 6 },
			{ 3, 7 }
		};
		for (int j = 0; j < 12; j++)
		{
			LineRenderer lineRenderer = Lines[j];
			lineRenderer.SetPosition(0, array[array2[j, 0]]);
			lineRenderer.SetPosition(1, array[array2[j, 1]]);
			lineRenderer.enabled = true;
		}
		_boxRoot.SetActive(value: true);
	}

	internal static void HideBox()
	{
		if (_boxRoot != null)
		{
			_boxRoot.SetActive(value: false);
		}
	}

	private static void EnsureBox()
	{
		if (_boxRoot != null)
		{
			return;
		}
		_boxRoot = new GameObject("AllInOne.Blueprint.Box");
		UnityEngine.Object.DontDestroyOnLoad(_boxRoot);
		Shader shader = Shader.Find("Sprites/Default");
		for (int i = 0; i < 12; i++)
		{
			GameObject gameObject = new GameObject("edge" + i);
			gameObject.transform.SetParent(_boxRoot.transform);
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.positionCount = 2;
			lineRenderer.useWorldSpace = true;
			lineRenderer.startWidth = 0.12f;
			lineRenderer.endWidth = 0.12f;
			if (shader != null)
			{
				lineRenderer.material = new Material(shader);
			}
			lineRenderer.startColor = new Color(0.35f, 0.8f, 1f, 0.9f);
			lineRenderer.endColor = new Color(0.35f, 0.8f, 1f, 0.9f);
			lineRenderer.enabled = false;
			Lines.Add(lineRenderer);
		}
	}
}
