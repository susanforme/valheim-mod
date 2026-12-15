using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Sailing;

[HarmonyPatch(typeof(Ship), nameof(Ship.CustomFixedUpdate))]
internal static class ShipPhysics
{
	private enum AnchorState { Legacy, Set, Raised }
	private readonly record struct Stroke(ZDOID Actor, int Gear, int Side, float Expires);
	private sealed class Crew(uint revision)
	{
		internal readonly uint Revision = revision;
		internal readonly List<Stroke> Strokes = new();
		internal float Power, Turn, ExpireAt;
	}
	private static readonly Dictionary<ZDOID, Crew> Crews = new();
	private static readonly List<ZDOID> Expired = new();

	internal static bool Anchored(ZDO record) => SailingModule.AnchorEnabled?.Value == true && HasAnchor(record);

	private static bool HasAnchor(ZDO record) => record != null && (AnchorState)record.GetInt(SaveKeys.ShipAnchor) switch
	{
		AnchorState.Set => true,
		AnchorState.Legacy => record.GetBool(SaveKeys.LegacyShipAnchor),
		_ => false
	};

	internal static void SetAnchor(ZDOID id, uint revision, bool anchored)
	{
		var view = ZNetScene.instance?.FindInstance(id)?.GetComponent<Ship>()?.m_nview;
		if (!view || !view.IsValid() || !view.IsOwner() || SailingModule.AnchorEnabled?.Value != true) return;
		var record = view.GetZDO();
		if (record.OwnerRevision != revision || HasAnchor(record) == anchored) return;
		if (anchored) record.Set(SaveKeys.ShipAnchorPosition, view.transform.position);
		record.Set(SaveKeys.ShipAnchor, (int)(anchored ? AnchorState.Set : AnchorState.Raised));
		ZDOMan.instance.ForceSendZDO(id);
	}

	internal static void QueuePush(ZDOID ship, uint revision, int gear, ZDOID actor, int side)
	{
		if (!SailingModule.RowEnabled.Value) return;
		if (!Crews.TryGetValue(ship, out var crew) || crew.Revision != revision)
			Crews[ship] = crew = new Crew(revision);
		// At most one paid interval per player. Renewals replace rather than sum.
		float expires = Time.unscaledTime + RowingCrew.Interval(gear);
		var next = new Stroke(actor, gear, side, expires);
		int index = crew.Strokes.FindIndex(entry => entry.Actor == actor);
		if (index >= 0) crew.Strokes[index] = next;
		else crew.Strokes.Add(next);
		crew.ExpireAt = Mathf.Max(crew.ExpireAt, expires + RowingCrew.Ramp.Value + .5f);
	}

	internal static void Prune()
	{
		foreach (var pair in Crews)
			if (!SailingModule.RowEnabled.Value || pair.Value.ExpireAt < Time.unscaledTime) Expired.Add(pair.Key);
		foreach (var id in Expired) Crews.Remove(id);
		Expired.Clear();
	}

	internal static void Reset() => Crews.Clear();

	// Apply geometric falloff in descending thrust order. Share each tied group's
	// weight equally so two rowers in the same gear on opposite sides cancel yaw.
	private static void UpdatePower(Crew crew)
	{
		var strokes = crew.Strokes;
		strokes.RemoveAll(entry => entry.Expires <= Time.unscaledTime);
		strokes.Sort((a, b) => Mathf.Abs(RowingCrew.Weight(b.Gear)).CompareTo(Mathf.Abs(RowingCrew.Weight(a.Gear))));
		float power = 0, turn = 0, next = RowingCrew.Power.Value;
		for (int i = 0; i < strokes.Count;)
		{
			int first = i;
			float scale = 0, magnitude = Mathf.Abs(RowingCrew.Weight(strokes[i].Gear));
			do
			{
				scale += next;
				next *= 1 - RowingCrew.Falloff.Value;
				i++;
			} while (i < strokes.Count && Mathf.Abs(RowingCrew.Weight(strokes[i].Gear)) == magnitude);
			scale /= i - first;
			for (int j = first; j < i; j++)
			{
				float weight = RowingCrew.Weight(strokes[j].Gear) * scale;
				power += weight;
				turn += weight * strokes[j].Side;
			}
		}
		float limit = RowingCrew.Limit.Value;
		float step = limit * Time.fixedDeltaTime / Mathf.Max(.01f, RowingCrew.Ramp.Value);
		crew.Power = Mathf.Clamp(Mathf.MoveTowards(crew.Power, Mathf.Clamp(power, -limit, limit), step), -limit, limit);
		crew.Turn = Mathf.Clamp(Mathf.MoveTowards(crew.Turn, Mathf.Clamp(turn, -limit, limit), step), -limit, limit);
	}

	private static void Postfix(Ship __instance)
	{
		if (!Settings.Ready || !__instance.m_nview || !__instance.m_nview.IsValid() ||
			!__instance.m_nview.IsOwner() || !__instance.m_body || __instance.m_body.isKinematic) return;
		var record = __instance.m_nview.GetZDO();
		var body = __instance.m_body;
		if (HasAnchor(record))
		{
			if (SailingModule.AnchorEnabled.Value)
			{
				var position = body.position;
				if (!record.GetVec3(SaveKeys.ShipAnchorPosition, out Vector3 anchor))
				{
					anchor = position;
					record.Set(SaveKeys.ShipAnchorPosition, anchor);
					record.Set(SaveKeys.ShipAnchor, (int)AnchorState.Set);
				}
				if (Mathf.Abs(position.x - anchor.x) > .01f || Mathf.Abs(position.z - anchor.z) > .01f)
					body.position = new Vector3(anchor.x, position.y, anchor.z);
				var velocity = body.linearVelocity;
				if (velocity.x != 0 || velocity.z != 0) body.linearVelocity = new Vector3(0, velocity.y, 0);
				var rotation = body.angularVelocity;
				if (rotation.y != 0) body.angularVelocity = new Vector3(rotation.x, 0, rotation.z);
				Crews.Remove(record.m_uid);
				return;
			}
			// Disabling raises each loaded anchor, so re-enabling cannot snap a moved boat back.
			record.Set(SaveKeys.ShipAnchor, (int)AnchorState.Raised);
		}
		if (!Crews.TryGetValue(record.m_uid, out var crew)) return;
		if (!SailingModule.RowEnabled.Value || crew.Revision != record.OwnerRevision)
		{
			Crews.Remove(record.m_uid);
			return;
		}
		UpdatePower(crew);
		if (crew.Strokes.Count == 0 && crew.Power == 0 && crew.Turn == 0)
		{
			Crews.Remove(record.m_uid);
			return;
		}
		Vector3 center = body.worldCenterOfMass;
		float water = Floating.GetLiquidLevel(center, 1f, LiquidType.Water);
		if (!(center.y - water - __instance.m_waterLevelOffset <= __instance.m_disableLevel)) return;
		var forward = Vector3.ProjectOnPlane(body.transform.forward, Vector3.up).normalized;
		float currentSpeed = Vector3.Dot(body.linearVelocity, forward);
		// ShipSpeed's prefix has already scaled both fields. The finalizer restores them after this push.
		float change = RowingSpeed.LimitPush(crew.Power * __instance.m_sailForceFactor, currentSpeed,
			SailingModule.MaxRowSpeedRatio.Value, __instance.m_sailForceFactor, __instance.m_dampingForward,
			__instance.m_lastDepth, __instance.m_forceDistance);
		body.AddForce(forward * change, ForceMode.VelocityChange);
		float yaw = -crew.Turn * __instance.m_sailForceFactor * RowingCrew.Steering.Value;
		if (yaw != 0) body.AddTorque(Vector3.up * yaw, ForceMode.VelocityChange);
	}
}
