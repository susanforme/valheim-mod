using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderWagon : MonoBehaviour
{
	public string TraderId = string.Empty;

	public bool HasSpot;

	private GameObject? _visual;

	private GameObject? _pad;

	private static readonly List<TraderWagon> Active = new List<TraderWagon>();

	private const string BlueprintName = "trader-wagon";

	private static readonly string[] CrateProps = new string[4] { "piece_chest_barrel", "dvergrprops_barrel", "dvergrprops_crate", "CastleKit_braided_box01" };

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	internal static TraderWagon? Nearest(Vector3 point, float range)
	{
		return (from c in Active
			where c != null
			orderby (c.transform.position - point).sqrMagnitude
			select c).FirstOrDefault((TraderWagon c) => Vector3.Distance(c.transform.position, point) <= range);
	}

	private IEnumerator Start()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			yield return CampGroundPad.WaitForGround(transform);
			if (HasSpot)
			{
				Build();
			}
		}
	}

	internal void Relocate(Vector3 localPosition, float rotationY)
	{
		transform.localPosition = localPosition;
		transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
		HasSpot = true;
		StartCoroutine(BuildOnceGroundIsThere());
	}

	private IEnumerator BuildOnceGroundIsThere()
	{
		yield return CampGroundPad.WaitForGround(transform);
		Build();
	}

	private void Build()
	{
		if (_visual != null)
		{
			UnityEngine.Object.Destroy(_visual);
		}
		Vector3 vector = transform.position;
		if (TraderId != "mokra_dzika")
		{
			CampGroundPad.RepairPit(vector, 10f);
		}
		Vector3? vector2 = ((TraderId == "mokra_dzika") ? ((Vector3?)null) : CampGroundPad.NearestLevelSpot(vector, transform.localPosition.y));
		if (vector2.HasValue)
		{
			vector = vector2.Value;
			transform.position = vector;
		}
		float? num = ((TraderId == "mokra_dzika") ? ((float?)null) : (CampGroundPad.GroundSpot(vector, transform.localPosition.y) ?? CampGroundPad.TerraceSpot(vector, transform.localPosition.y)));
		if (num.HasValue)
		{
			_pad = CampGroundPad.Level(transform, _pad, vector, num.Value, 5f, 0f);
		}
		else
		{
			StandOnSurface();
		}
		BuildVisual();
	}

	private void StandOnSurface()
	{
		Vector3 vector = transform.position;
		if (TraderId == "mokra_dzika")
		{
			MokraGround mokraGround = MokraGround.Of(gameObject);
			if (mokraGround.Empty)
			{
				mokraGround.Heap(Vector3.zero, 4f, 2.5f);
			}
			vector.y = MokraGround.Stand(vector);
			transform.position = vector;
			return;
		}
		float fromY = vector.y + 3f;
		float num = TraderNoticeBoard.SurfaceBelow(vector, fromY, transform);
		float num2 = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : float.MinValue);
		if (num < num2 + 0.3f && transform.parent != null)
		{
			Vector3 vector2 = transform.parent.position - vector;
			vector2.y = 0f;
			if (vector2.sqrMagnitude > 0.01f)
			{
				vector2.Normalize();
				Vector3 vector3 = vector;
				for (float num3 = 1f; num3 <= 25f; num3++)
				{
					if (!(num < num2 + 0.3f))
					{
						break;
					}
					vector = vector3 + vector2 * num3;
					num = TraderNoticeBoard.SurfaceBelow(vector, fromY, transform);
				}
			}
		}
		vector.y = num;
		transform.position = vector;
		_pad = ((TraderId == "mokra_dzika") ? null : CampGroundPad.Level(transform, _pad, vector, vector, 4.5f));
	}

	private void BuildVisual()
	{
		GameObject gameObject = BlueprintLibrary.Instantiate("trader-wagon", transform, out string report);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Wagon " + TraderId + ": 'trader-wagon' not built - " + report);
			return;
		}
		_visual = gameObject;
		gameObject.name = "ImmersiveTrader_WagonVisual";
		StartCoroutine(SnapAndSettle(gameObject));
		Plugin.Log.LogDebug("Wagon " + TraderId + ": built (" + report + ").");
	}

	private IEnumerator SnapAndSettle(GameObject visual)
	{
		yield return new WaitForSeconds(1f);
		if (!(visual == null))
		{
			Physics.SyncTransforms();
			SnapToGround(visual);
			yield return SettleCrates(visual);
		}
	}

	private void SnapToGround(GameObject visual)
	{
		if (ZoneSystem.instance == null)
		{
			return;
		}
		List<Renderer> list = (from r in visual.GetComponentsInChildren<Renderer>()
			where r.enabled && !(r is ParticleSystemRenderer)
			select r).ToList();
		if (list.Count == 0)
		{
			return;
		}
		Bounds bounds = list[0].bounds;
		foreach (Renderer item in list)
		{
			bounds.Encapsulate(item.bounds);
		}
		List<float> list2 = new List<float>();
		for (int num = -2; num <= 2; num++)
		{
			for (int num2 = -2; num2 <= 2; num2++)
			{
				if (CampGroundPad.TryGround(new Vector3(bounds.center.x + (float)num * bounds.extents.x * 0.4f, 0f, bounds.center.z + (float)num2 * bounds.extents.z * 0.4f), out var height))
				{
					list2.Add(height);
				}
			}
		}
		if (list2.Count >= 9)
		{
			list2.Sort();
			float num3 = list2[Mathf.FloorToInt((float)list2.Count * 0.3f)] - bounds.min.y;
			if (!(Mathf.Abs(num3) < 0.25f) && !(Mathf.Abs(num3) > 2f))
			{
				visual.transform.position += Vector3.up * num3;
				Plugin.Log.LogDebug($"Wagon {TraderId}: stood {0f - num3:+0.00;-0.00} m off the ground, moved onto it.");
			}
		}
	}

	private IEnumerator SettleCrates(GameObject visual)
	{
		yield return null;
		if (visual == null)
		{
			yield break;
		}
		Physics.SyncTransforms();
		int num = 0;
		foreach (Transform item in visual.transform)
		{
			string text = item.name;
			if (!text.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
			{
				continue;
			}
			string prefab = text.Substring("ImmersiveTrader_Board_".Length);
			if (!CrateProps.Any((string g) => prefab.StartsWith(g, StringComparison.OrdinalIgnoreCase)))
			{
				continue;
			}
			Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>();
			if (componentsInChildren.Length != 0)
			{
				Bounds bounds = componentsInChildren[0].bounds;
				Renderer[] array = componentsInChildren;
				foreach (Renderer renderer in array)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				float num3 = TraderNoticeBoard.SurfaceBelow(bounds.center, bounds.max.y + 1f, item);
				item.position += Vector3.up * (num3 - bounds.min.y);
				num++;
			}
		}
		if (num > 0)
		{
			Plugin.Log.LogDebug($"Wagon {TraderId}: {num} crate/barrel piece(s) settled onto the ground.");
		}
	}
}
