using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AllInOne.Sailing;

internal static class RowVisuals
{
	private sealed class Row
	{
		internal readonly ZDOID Ship;
		internal readonly PlayableGraph Graph;
		internal readonly AnimationPlayableOutput Output;
		internal readonly AnimationClipPlayable Playable;
		internal readonly float Length;
		internal readonly Transform Model;
		private readonly Quaternion modelRotation, visualRotation;
		private readonly Vector3 modelPosition, visualPosition;
		private readonly Vector3? originalScale;
		private readonly Transform handle, originalHand, visual, spine;
		private readonly Ship vessel;
		private readonly Player rower;
		private readonly bool lean;
		private Quaternion basePose, lastPose;
		private bool tilted;
		internal readonly float Joined;
		internal readonly bool Mirrored;
		internal float Started;
		internal int Gear;
		internal float LastPhase;

		internal Row(Ship ship, Player player, bool mirrored)
		{
			Ship = ship.m_nview.GetZDO().m_uid;
			Mirrored = mirrored;
			vessel = ship;
			rower = player;
			Joined = Time.unscaledTime;
			var avatar = player.GetVisual();
			var animator = avatar ? avatar.GetComponentInChildren<Animator>() : null;
			var clip = Oars.RowClip(mirrored);
			if (!animator || !animator.isHuman || !clip) return;
			visual = avatar.transform;
			visualPosition = visual.localPosition;
			visualRotation = visual.localRotation;
			bool holk = ShipyardHull.Enabled && ship.m_nview.IsValid() &&
				ShipyardHull.Find(ship.m_nview.GetZDO().GetPrefab())?.HighSides == true;
			lean = holk || Utils.GetPrefabName(ship.gameObject) is "VikingShip" or "VikingShip_Ashlands";
			if (lean) spine = animator.GetBoneTransform(HumanBodyBones.Spine);
			var equipment = player.m_visEquipment;
			if (equipment && equipment.m_rightItemInstance &&
				Oars.Matches(equipment.m_currentRightItemHash, ship.m_nview.GetZDO().GetPrefab()))
			{
				handle = equipment.m_rightItemInstance.transform;
				Model = handle.Find("model");
			}
			if (Model)
			{
				originalHand = handle.parent;
				if (mirrored && equipment.m_leftHand) handle.SetParent(equipment.m_leftHand, false);
				modelPosition = Model.localPosition;
				modelRotation = Model.localRotation;
				// Match the long oar's reach on the Holk. The splash marker scales with the blade.
				if (holk && Oars.IsStandard(equipment.m_currentRightItemHash))
				{
					var scale = Model.localScale;
					originalScale = scale;
					scale.z *= 5f / 3f;
					Model.localScale = scale;
				}
				Model.localPosition = new Vector3(0, 0, -.08f);
				Model.localRotation = Quaternion.Euler(0, 0, -90);
			}
			Length = clip.length;
			Graph = PlayableGraph.Create("AllInOne.Rowing");
			Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
			Output = AnimationPlayableOutput.Create(Graph, "Rowing", animator);
			Playable = AnimationClipPlayable.Create(Graph, clip);
			Playable.SetApplyFootIK(false);
			Playable.SetSpeed(0);
			Output.SetSourcePlayable(Playable);
			Graph.Play();
		}

		internal bool Gone => !vessel || !rower || rower.IsDead() ||
			(rower == Player.m_localPlayer && !Oars.TryGetSeat(rower, out _, out _));

		internal void Pose()
		{
			// Only move the visual child, never the networked player or chair.
			if (!visual || visual == rower.transform) return;
			var outward = vessel.transform.right * (Mirrored ? -1 : 1);
			var direction = Vector3.ProjectOnPlane(-vessel.transform.forward, rower.transform.up);
			if (direction.sqrMagnitude < .0001f) return;
			visual.rotation = Quaternion.LookRotation(direction, rower.transform.up);
			if (!lean) return;
			visual.position = rower.transform.position + outward * .2f;
			if (!spine) return;
			if (tilted && spine.localRotation == lastPose) spine.localRotation = basePose;
			basePose = spine.localRotation;
			spine.rotation = Quaternion.AngleAxis(15, Vector3.Cross(vessel.transform.up, outward)) * spine.rotation;
			lastPose = spine.localRotation;
			tilted = true;
		}

		internal void Dispose()
		{
			if (Graph.IsValid()) Graph.Destroy();
			if (tilted && spine && spine.localRotation == lastPose) spine.localRotation = basePose;
			if (Model)
			{
				Model.localRotation = modelRotation;
				Model.localPosition = modelPosition;
				if (originalScale is { } scale) Model.localScale = scale;
			}
			if (handle && originalHand && handle.parent != originalHand) handle.SetParent(originalHand, false);
			if (visual && rower && visual != rower.transform)
			{
				visual.localRotation = visualRotation;
				visual.localPosition = visualPosition;
			}
		}
	}

	private static readonly Dictionary<ZDOID, Row> Rows = new();
	private static readonly List<ZDOID> Expired = new();

	internal static void Reset()
	{
		foreach (var row in Rows.Values) row.Dispose();
		Rows.Clear();
		RowingCrew.Reset();
		Expired.Clear();
	}

	internal static void Stroke(ZDOID shipId, ZDOID actor, int gear)
	{
		if (!SailingModule.RowEnabled.Value || gear == 0 || gear < -1 || gear > 3 || Rows.Count >= 64 && !Rows.ContainsKey(actor)) return;
		var ship = ZNetScene.instance.FindInstance(shipId)?.GetComponent<Ship>();
		var player = ZNetScene.instance.FindInstance(actor)?.GetComponent<Player>();
		if (!ship || !player) return;
		bool mirrored = ship.transform.InverseTransformPoint(player.transform.position).x < 0;
		if (!Rows.TryGetValue(actor, out var row) || row.Ship != shipId || row.Mirrored != mirrored)
		{
			row?.Dispose();
			Rows.Remove(actor);
			row = new Row(ship, player, mirrored);
			Rows.Add(actor, row);
		}
		row.Started = Time.unscaledTime;
		if (row.Gear != gear) row.LastPhase = RowingCrew.Phase(gear);
		row.Gear = gear;
	}

	internal static void Tick()
	{
		foreach (var pair in Rows)
		{
			var row = pair.Value;
			float period = SailingModule.StrokeInterval(row.Gear);
			float elapsed = Time.unscaledTime - row.Started;
			if (!Settings.Ready || !SailingModule.RowEnabled.Value || !ZNet.instance || !ZNetScene.instance ||
				elapsed >= period + .15f || row.Gone || ShipPhysics.Anchored(ZDOMan.instance?.GetZDO(row.Ship)))
			{
				Expired.Add(pair.Key);
				continue;
			}
			RowingCrew.CollectSound(row.Ship, row.Gear);
			if (!row.Graph.IsValid()) continue;
			float progress = RowingCrew.Phase(row.Gear);
			row.Playable.SetTime((row.Gear < 0 ? 1 - progress : progress) * row.Length);
			row.Output.SetWeight(Mathf.Clamp01(Mathf.Min(Time.unscaledTime - row.Joined, period + .15f - elapsed) * 10));
			row.Graph.Evaluate(0);
			row.Pose();
			float catchPhase = row.Gear < 0 ? .55f : .45f;
			if (RowingCrew.Splash && row.LastPhase < catchPhase && progress >= catchPhase)
				Oars.Splash(row.Model, row.Ship);
			row.LastPhase = progress;
		}
		RowingCrew.PlaySounds();
		foreach (var id in Expired)
		{
			Rows[id].Dispose();
			Rows.Remove(id);
		}
		Expired.Clear();
	}

	internal static int Gear(Player player, ZDOID ship) => player.m_nview && player.m_nview.IsValid() &&
		Rows.TryGetValue(player.GetZDOID(), out var row) && row.Ship == ship ? row.Gear : 0;

	internal static int Count(Ship ship)
	{
		if (!ship.m_nview || !ship.m_nview.IsValid()) return 0;
		var id = ship.m_nview.GetZDO().m_uid;
		int count = 0;
		foreach (var row in Rows.Values)
			if (row.Ship == id) count++;
		return count;
	}
}
