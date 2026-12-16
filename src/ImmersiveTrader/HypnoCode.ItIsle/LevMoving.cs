using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevMoving : MonoBehaviour
{
	private class Group
	{
		internal int Lever;

		internal float Seconds;

		internal Vector3 Middle;

		internal Func<string, Vector3, bool> Takes;

		internal Func<Vector3, float, KeyValuePair<Vector3, Quaternion>> Move;

		internal readonly List<ZDO> Parts = new List<ZDO>();

		internal float Shown = -1f;

		internal Vector3 Control;

		internal bool Silent;

		internal bool Moving;

		internal float NextSound;
	}

	private const string Grinding = "sfx_stonedoor_sliding_open";

	private const string Landing = "sfx_rock_destroyed";

	private static readonly Vector3 Along = new Vector3(0.981f, 0f, 0.192f);

	private static readonly Vector3 Across = new Vector3(-0.192f, 0f, 0.981f);

	private static readonly Vector3 GateMiddle = new Vector3(9.61f, 0f, 14.19f);

	private static readonly Vector3 GateRun = new Vector3(0.832f, 0f, -0.555f);

	private const float GateRise = 3.5f;

	internal bool Steady;

	private LevCastle castle;

	private readonly List<Group> groups = new List<Group>();

	private GameObject stopper;

	private float refresh;

	internal void Init(LevCastle owner, Vector3 puzzle, Vector3 bridgeLever)
	{
		castle = owner;
		groups.Add(new Group
		{
			Lever = 1,
			Seconds = 3f,
			Middle = GateMiddle + Vector3.up * 8f,
			Takes = (string name, Vector3 p) =>
			{
				switch (name)
				{
				case "wood_beam_1":
				case "wood_pole":
				case "wood_pole2":
					if (p.y > 5f && p.y < 12.6f && Mathf.Abs(Vector3.Dot(p - GateMiddle, new Vector3(0f - GateRun.z, 0f, GateRun.x))) < 0.35f)
					{
						return Mathf.Abs(Vector3.Dot(p - GateMiddle, GateRun)) < 1.9f;
					}
					break;
				}
				return false;
			},
			Move = (Vector3 p, float s) => new KeyValuePair<Vector3, Quaternion>(p + Vector3.up * (3.5f * s), Quaternion.identity)
		});
		groups.Add(Hanging(-6.79f, 9.9f, 20.11f, Along));
		groups.Add(Hanging(8.53f, 11.9f, 20.08f, -Along));
		groups[0].Control = puzzle;
		groups[1].Control = bridgeLever;
		groups[2].Silent = true;
		stopper = new GameObject("grate stopper");
		stopper.transform.SetParent(transform, worldPositionStays: false);
		stopper.transform.localPosition = new Vector3(GateMiddle.x, 4.8f + castle.Lift, GateMiddle.z);
		stopper.transform.localRotation = Quaternion.FromToRotation(Vector3.right, GateRun);
		int num = LayerMask.NameToLayer("piece");
		if (num >= 0)
		{
			stopper.layer = num;
		}
		stopper.AddComponent<BoxCollider>().size = new Vector3(3.4f, 2f, 0.25f);
	}

	internal void Sinking(LevCastle owner, int lever, Vector3 control, Vector3 middle, Func<string, Vector3, bool> takes, float depth, float seconds)
	{
		castle = owner;
		groups.Add(new Group
		{
			Lever = lever,
			Seconds = seconds,
			Middle = middle,
			Control = control,
			Takes = takes,
			Move = (Vector3 p, float s) => new KeyValuePair<Vector3, Quaternion>(p + Vector3.down * (depth * s), Quaternion.identity)
		});
	}

	internal void Part(LevCastle owner, int lever, Vector3 control, Vector3 middle, float seconds, bool silent, Func<string, Vector3, bool> takes, Func<Vector3, float, KeyValuePair<Vector3, Quaternion>> move)
	{
		castle = owner;
		groups.Add(new Group
		{
			Lever = lever,
			Seconds = seconds,
			Middle = middle,
			Control = control,
			Silent = silent,
			Takes = takes,
			Move = move
		});
	}

	private static Group Hanging(float along, float low, float hinge, Vector3 toward)
	{
		Vector3 pivot = Along * along + Vector3.up * hinge;
		Quaternion level = Quaternion.FromToRotation(Vector3.down, toward);
		return new Group
		{
			Lever = 2,
			Seconds = 4f,
			Middle = pivot,
			Takes = (string name, Vector3 p) => (name == "wood_floor" || name == "wood_pole2") && p.y > low && p.y < 19.9f && Mathf.Abs(Vector3.Dot(p, Along) - along) < 0.45f && Vector3.Dot(p, Across) > 16.4f && Vector3.Dot(p, Across) < 21.4f,
			Move = (Vector3 p, float s) =>
			{
				Quaternion quaternion = Quaternion.Slerp(Quaternion.identity, level, s);
				Vector3 vector = p - pivot;
				Vector3 vector2 = Across * Vector3.Dot(vector, Across);
				return new KeyValuePair<Vector3, Quaternion>(pivot + vector2 + quaternion * (vector - vector2), quaternion);
			}
		};
	}

	private void Find()
	{
		foreach (Group group in groups)
		{
			group.Parts.Clear();
		}
		ZDO record = castle.Record;
		if (record == null)
		{
			return;
		}
		Quaternion quaternion = Quaternion.Inverse(record.GetRotation());
		foreach (ZDO item in SeaPieces.Gather(record.GetPosition(), 150f))
		{
			if (!LevCastle.IsOf(item, castle.Site))
			{
				continue;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
			if (prefab == null)
			{
				continue;
			}
			Vector3 arg = quaternion * (item.GetPosition() - record.GetPosition()) - Vector3.up * castle.Lift;
			foreach (Group group2 in groups)
			{
				if (group2.Takes(prefab.name, arg))
				{
					group2.Parts.Add(item);
					break;
				}
			}
		}
		foreach (Group group3 in groups)
		{
			group3.Shown = -1f;
		}
		if (!Steady)
		{
			return;
		}
		foreach (Group group4 in groups)
		{
			foreach (ZDO part in group4.Parts)
			{
				ZNetView zNetView = ZNetScene.instance.FindInstance(part);
				if (zNetView != null)
				{
					LevSteady.Apply(zNetView.gameObject);
				}
			}
		}
	}

	private void Update()
	{
		if (castle == null || castle.Record == null)
		{
			return;
		}
		if (Time.time >= refresh)
		{
			bool flag = refresh == 0f;
			refresh = Time.time + 5f;
			Find();
			if (flag)
			{
				foreach (Group group in groups)
				{
					Host.Log.LogInfo("lev castle: lever " + group.Lever + " moves " + group.Parts.Count + " piece(s).");
				}
			}
		}
		foreach (Group group2 in groups)
		{
			long num = castle.PulledAt(group2.Lever);
			float num2 = ((num != 0L) ? LevCastle.Elapsed(num) : 0f);
			float num3 = ((num != 0L) ? Mathf.SmoothStep(0f, 1f, num2 / group2.Seconds) : 0f);
			if (num != 0L && !group2.Silent)
			{
				Hear(group2, num2);
			}
			if (num3 != group2.Shown && (num3 != 0f || !(group2.Shown < 0f)))
			{
				group2.Shown = num3;
				Place(group2, num3);
			}
		}
		if (stopper != null)
		{
			stopper.SetActive(groups[0].Shown < 0.5f);
		}
	}

	private void Hear(Group g, float since)
	{
		if (since < g.Seconds)
		{
			if (since < g.Seconds - 0.5f && Time.time >= g.NextSound)
			{
				Sounds(g, "sfx_stonedoor_sliding_open", g.Moving ? 0.1f : 0.15f);
				g.Moving = true;
				g.NextSound = Time.time + 2f;
			}
		}
		else if (g.Moving)
		{
			g.Moving = false;
			Sounds(g, "sfx_rock_destroyed", 0.12f);
		}
	}

	private void Sounds(Group g, string name, float shake)
	{
		Vector3[] array = new Vector3[2] { g.Middle, g.Control };
		foreach (Vector3 vector in array)
		{
			Vector3 vector2 = castle.transform.TransformPoint(vector + Vector3.up * castle.Lift);
			Fx.Play(name, vector2, Quaternion.identity);
			Fx.Shake(vector2, 35f, shake);
		}
	}

	private void Place(Group g, float s)
	{
		ZDO record = castle.Record;
		Quaternion rotation = record.GetRotation();
		Quaternion quaternion = Quaternion.Inverse(rotation);
		foreach (ZDO part in g.Parts)
		{
			if (part != null && part.IsValid())
			{
				ZNetView zNetView = ZNetScene.instance.FindInstance(part);
				if (!(zNetView == null))
				{
					Vector3 vector = Vector3.up * castle.Lift;
					Vector3 arg = quaternion * (part.GetPosition() - record.GetPosition()) - vector;
					KeyValuePair<Vector3, Quaternion> keyValuePair = g.Move(arg, s);
					zNetView.transform.SetPositionAndRotation(record.GetPosition() + rotation * (keyValuePair.Key + vector), rotation * keyValuePair.Value * quaternion * part.GetRotation());
				}
			}
		}
	}
}
