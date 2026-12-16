using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevChains : MonoBehaviour
{
	private sealed class Moving
	{
		internal Vector3 Top;

		internal Vector3 Bottom;

		internal Vector3 Joint;

		internal Quaternion Lean;

		internal float Drop;

		internal readonly List<Transform> Links = new List<Transform>();
	}

	private const string Source = "Morkhalla_Drawbridge";

	private LevCastle castle;

	private int lever;

	private float seconds;

	private float shown = -1f;

	private readonly List<Moving> moving = new List<Moving>();

	private Mesh mesh;

	private Material[] materials;

	internal void Init(LevCastle owner, int number, float time)
	{
		castle = owner;
		lever = number;
		seconds = time;
		GameObject prefab = ZNetScene.instance.GetPrefab("Morkhalla_Drawbridge");
		if (prefab != null)
		{
			MeshFilter[] componentsInChildren = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if (!(component == null) && !(meshFilter.sharedMesh == null))
				{
					Vector3 size = meshFilter.sharedMesh.bounds.size;
					if (!(size.y < 7f) && !(size.x > 1f) && !(size.z > 1f))
					{
						mesh = meshFilter.sharedMesh;
						materials = component.sharedMaterials;
						break;
					}
				}
			}
		}
		if (mesh == null)
		{
			Host.Log.LogWarning("lev castle: the chain of Morkhalla_Drawbridge was not found, the cranes have no chains.");
		}
	}

	internal void Fixed(Vector3 bottom, Vector3 top)
	{
		List<Transform> links = new List<Transform>();
		Make(links, Vector3.Distance(bottom, top));
		Stretch(links, bottom, top);
	}

	internal void Hang(Vector3 top, Vector3 bottom, Vector3 joint, Quaternion lean, float drop)
	{
		Moving moving = new Moving
		{
			Top = top,
			Bottom = bottom,
			Joint = joint,
			Lean = lean,
			Drop = drop
		};
		Make(moving.Links, Vector3.Distance(bottom, top));
		Stretch(moving.Links, bottom, top);
		this.moving.Add(moving);
	}

	internal void Loose(List<Transform> links, int most)
	{
		if (mesh != null)
		{
			Make(links, (float)most * mesh.bounds.size.y);
		}
	}

	internal void Reach(List<Transform> links, Vector3 bottom, Vector3 top)
	{
		if (mesh == null || links.Count == 0)
		{
			return;
		}
		int num = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(bottom, top) / mesh.bounds.size.y), 1, links.Count);
		for (int i = 0; i < links.Count; i++)
		{
			if (links[i].gameObject.activeSelf != i < num)
			{
				links[i].gameObject.SetActive(i < num);
			}
		}
		Stretch(links.GetRange(0, num), bottom, top, shortOnes: false);
	}

	private void Make(List<Transform> links, float length)
	{
		if (!(mesh == null))
		{
			int num = Mathf.Max(1, Mathf.RoundToInt(length / mesh.bounds.size.y));
			for (int i = 0; i < num; i++)
			{
				Transform transform = new GameObject("chain").transform;
				transform.SetParent(base.transform, worldPositionStays: false);
				GameObject gameObject = new GameObject("model");
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				gameObject.transform.localPosition = -mesh.bounds.center;
				gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
				gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
				LevSteady.Apply(gameObject);
				links.Add(transform);
			}
		}
	}

	private void Stretch(List<Transform> links, Vector3 bottom, Vector3 top, bool shortOnes = true)
	{
		if (links.Count != 0)
		{
			Vector3 vector = top - bottom;
			float num = vector.magnitude / (float)links.Count;
			float num2 = num / mesh.bounds.size.y;
			Vector3 normalized = vector.normalized;
			for (int i = 0; i < links.Count; i++)
			{
				links[i].localPosition = bottom + normalized * (num * ((float)i + 0.5f));
				links[i].localRotation = Quaternion.FromToRotation(Vector3.up, normalized);
				links[i].localScale = (((vector.magnitude < 4f) & shortOnes) ? (Vector3.one * num2) : new Vector3(1f, num2, 1f));
			}
		}
	}

	private void Update()
	{
		if (castle == null || castle.Record == null)
		{
			return;
		}
		long num = castle.PulledAt(lever);
		float num2 = ((num != 0L) ? Mathf.SmoothStep(0f, 1f, LevCastle.Elapsed(num) / seconds) : 0f);
		if (num2 == shown)
		{
			return;
		}
		shown = num2;
		foreach (Moving item in moving)
		{
			Vector3 top = item.Joint + Quaternion.Slerp(Quaternion.identity, item.Lean, num2) * (item.Top - item.Joint);
			Stretch(item.Links, item.Bottom + Vector3.down * (item.Drop * num2), top);
		}
	}
}
