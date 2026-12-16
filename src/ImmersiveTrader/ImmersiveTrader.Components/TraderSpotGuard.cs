using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class TraderSpotGuard
{
	internal sealed class State
	{
		public string Status = "not checked on this client";

		public Vector3 Where;

		public int Stage;

		public int Fixes;

		public DateTime At = DateTime.MinValue;

		public Vector3? SafeSpot;
	}

	internal static readonly Dictionary<string, State> States = new Dictionary<string, State>(StringComparer.OrdinalIgnoreCase);

	private static int _mask;

	private static bool _maskSet;

	private static int Mask
	{
		get
		{
			if (!_maskSet)
			{
				_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
				_maskSet = true;
			}
			return _mask;
		}
	}

	internal static State Of(string traderId)
	{
		if (!States.TryGetValue(traderId, out State value))
		{
			value = (States[traderId] = new State());
		}
		return value;
	}

	internal static Vector3? SafeSpot(string traderId)
	{
		if (!States.TryGetValue(traderId, out State value))
		{
			return null;
		}
		return value.SafeSpot;
	}

	private static void Shape(GameObject npc, out float radius, out float height)
	{
		radius = 0.38f;
		height = 1.8f;
		CapsuleCollider capsuleCollider = ((npc != null) ? npc.GetComponent<CapsuleCollider>() : null);
		if (!(capsuleCollider == null))
		{
			float num = Mathf.Max(0.1f, npc.transform.lossyScale.y);
			radius = Mathf.Clamp(capsuleCollider.radius * num * 0.9f, 0.25f, 1.2f);
			height = Mathf.Clamp(capsuleCollider.height * num, 1.2f, 4f);
		}
	}

	private static bool IsCampPiece(Transform t)
	{
		while (t != null)
		{
			if (t.name.StartsWith("ImmersiveTrader_", StringComparison.Ordinal))
			{
				return true;
			}
			t = t.parent;
		}
		return false;
	}

	private static bool Solid(Collider c, GameObject npc)
	{
		if (c == null || !c.enabled || c.isTrigger)
		{
			return false;
		}
		if (c.GetComponentInParent<Heightmap>() != null)
		{
			return false;
		}
		if (c.GetComponentInParent<Character>() != null)
		{
			return false;
		}
		if (npc != null && c.transform.IsChildOf(npc.transform))
		{
			return false;
		}
		if (c.GetComponentInParent<ItemDrop>() != null || c.GetComponentInParent<Pickable>() != null)
		{
			return false;
		}
		if (IsCampPiece(c.transform))
		{
			return false;
		}
		return true;
	}

	private static string Describe(Collider c)
	{
		string text = c.transform.name;
		Transform parent = c.transform.parent;
		while (parent != null && text.Length < 120)
		{
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return $"{c.GetType().Name} {c.bounds.size.x:0.#}x{c.bounds.size.y:0.#}x{c.bounds.size.z:0.#} m, layer {LayerMask.LayerToName(c.gameObject.layer)}: {text}";
	}

	internal static bool Blocked(GameObject npc, Vector3 feet, out string why, out List<Collider> by)
	{
		why = "";
		by = new List<Collider>();
		if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(feet, out var height) && feet.y < height - 0.4f)
		{
			why = $"{height - feet.y:0.0} m under the ground";
			return true;
		}
		Shape(npc, out var radius, out var height2);
		Vector3 point = feet + Vector3.up * (radius + 0.15f);
		Vector3 point2 = feet + Vector3.up * Mathf.Max(radius + 0.25f, height2 - radius);
		Collider[] array = Physics.OverlapCapsule(point, point2, radius, Mask, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (Solid(collider, npc))
			{
				by.Add(collider);
			}
		}
		if (by.Count == 0)
		{
			return false;
		}
		why = Describe(by[0]) + ((by.Count > 1) ? $" (+{by.Count - 1} more)" : "");
		return true;
	}

	private static bool Natural(GameObject go)
	{
		if (go == null || IsCampPiece(go.transform))
		{
			return false;
		}
		return NativeObjects.IsNaturalInstance(go, loosePickables: true);
	}

	private static int RemoveNatural(IEnumerable<Collider> colliders)
	{
		int num = 0;
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		foreach (Collider collider in colliders)
		{
			ZNetView zNetView = ((collider != null) ? collider.GetComponentInParent<ZNetView>() : null);
			if (!(zNetView == null) && zNetView.IsValid() && Natural(zNetView.gameObject) && hashSet.Add(zNetView.gameObject))
			{
				zNetView.ClaimOwnership();
				ZNetScene.instance.Destroy(zNetView.gameObject);
				num++;
			}
		}
		return num;
	}

	internal static Vector3? FindFree(GameObject npc, Vector3 home, float reach)
	{
		for (float num = 1.5f; num <= reach; num += 1.5f)
		{
			int num2 = Mathf.Max(8, Mathf.RoundToInt(num * 4f));
			for (int i = 0; i < num2; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)num2;
				Vector3 p = new Vector3(home.x + Mathf.Cos(f) * num, home.y, home.z + Mathf.Sin(f) * num);
				if (ZoneSystem.instance == null || !ZoneSystem.instance.GetGroundHeight(p, out var height))
				{
					continue;
				}
				Vector3 vector = new Vector3(p.x, height + 0.05f, p.z);
				try
				{
					if (Floating.GetLiquidLevel(vector) > height + 0.3f)
					{
						continue;
					}
				}
				catch (Exception)
				{
				}
				if (Blocked(npc, vector, out string _, out List<Collider> _))
				{
					continue;
				}
				int num3 = 0;
				for (int j = 0; j < 8; j++)
				{
					float f2 = (float)j * MathF.PI / 4f;
					if (!Physics.Raycast(direction: new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)), origin: vector + Vector3.up * 1f, maxDistance: 3f, layerMask: Mask, queryTriggerInteraction: QueryTriggerInteraction.Ignore))
					{
						num3++;
					}
				}
				if (num3 >= 3)
				{
					return vector;
				}
			}
		}
		return null;
	}

	internal static Vector3? Check(string traderId, GameObject npc, Vector3 home)
	{
		State state = Of(traderId);
		Vector3 vector = (state.Where = npc.transform.position);
		state.At = DateTime.Now;
		Physics.SyncTransforms();
		if (!Blocked(npc, vector, out string why, out List<Collider> by))
		{
			if (state.Stage != 0)
			{
				Plugin.Log.LogInfo($"Trader spot {traderId}: free now (after {state.Fixes} fix(es)).");
			}
			state.Status = ((state.Fixes == 0) ? "free" : $"free (fixed: {state.Fixes} time(s))");
			state.Stage = 0;
			return null;
		}
		state.Status = "BLOCKED: " + why;
		Plugin.Log.LogWarning($"Trader spot {traderId}: at {vector.x:0.0},{vector.y:0.0},{vector.z:0.0} he stands in {why} (step {state.Stage}).");
		switch (state.Stage)
		{
		case 0:
		{
			int num = RemoveNatural(by);
			state.Stage = ((num <= 0) ? 1 : 0);
			state.Fixes += ((num > 0) ? 1 : 0);
			if (num > 0)
			{
				Plugin.Log.LogWarning($"Trader spot {traderId}: {num} natural object(s) in his way taken out of the world.");
				state.Status = $"fixing: {num} natural object(s) removed";
				if (num > 0)
				{
					state.Stage = 1;
				}
				return null;
			}
			goto case 1;
		}
		case 1:
		{
			Vector3? vector3 = FindFree(npc, home, 12f);
			if (vector3.HasValue)
			{
				state.Stage = 0;
				state.Fixes++;
				state.SafeSpot = vector3;
				state.Status = "fixed: moved to the nearest free ground";
				Plugin.Log.LogWarning($"Trader spot {traderId}: moved to {vector3.Value.x:0.0},{vector3.Value.y:0.0},{vector3.Value.z:0.0} ({Vector3.Distance(vector3.Value, vector):0.0} m away).");
				return vector3;
			}
			state.Stage = 2;
			return null;
		}
		case 2:
		{
			Vector3 center = vector;
			if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(vector, out var height))
			{
				center.y = height;
			}
			int num2 = GroundTools.ClearAndLevel(center, 12f);
			state.Fixes++;
			state.Stage = 3;
			state.Status = $"fixing: 12 m of ground cleared and levelled ({num2} object(s) removed)";
			Plugin.Log.LogWarning($"Trader spot {traderId}: no free ground within 12 m: it was cleared and levelled ({num2} object(s) removed).");
			return null;
		}
		default:
		{
			Vector3? vector2 = FindFree(npc, home, 12f);
			if (vector2.HasValue)
			{
				state.Stage = 0;
				state.SafeSpot = vector2;
				state.Status = "fixed: moved after levelling";
				return vector2;
			}
			state.Stage = 1;
			state.Status = "BLOCKED and not fixed: " + why;
			Plugin.Log.LogError("Trader spot " + traderId + ": still shut in (" + why + ") and no free ground within 12 m; his camp needs another place (it camps force) - see 'it camps status'.");
			return null;
		}
		}
	}

	internal static IEnumerable<string> Lines()
	{
		yield return "Trader spots (checked on this client by the peer that owns each trader):";
		foreach (TraderDefinition item in TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary))
		{
			if (!States.TryGetValue(item.Id, out State value) || value.At == DateTime.MinValue)
			{
				yield return $"  {item.Id,-12} not loaded on this client";
				continue;
			}
			yield return $"  {item.Id,-12} {value.Status}  at {value.Where.x:0},{value.Where.y:0},{value.Where.z:0}  fixes {value.Fixes}  checked {value.At:HH:mm:ss}";
		}
	}

	internal static IEnumerable<string> Problems()
	{
		List<TraderDefinition> bad = TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary && States.TryGetValue(t.Id, out State value) && value.At != DateTime.MinValue && (value.Status.StartsWith("BLOCKED", StringComparison.Ordinal) || value.Status.StartsWith("fixing", StringComparison.Ordinal))).ToList();
		if (bad.Count == 0)
		{
			yield break;
		}
		yield return "Trader spots:";
		foreach (TraderDefinition item in bad)
		{
			yield return "  " + item.Name + ": " + States[item.Id].Status;
		}
	}

	internal static void Report(StringBuilder sb)
	{
		sb.AppendLine("--- Trader spots (Immersive Trader) ---");
		foreach (string item in Lines())
		{
			sb.AppendLine(item);
		}
		sb.AppendLine();
	}
}
