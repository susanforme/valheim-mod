using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.HumanBodyBones;

namespace AllInOne;

// Pose only the rendered skeleton after the animator. The player transform,
// collision, look direction and network object stay under vanilla control.
internal static class RescueMotion
{
	private static readonly Dictionary<Player, Rig> Rigs = new();
	private static readonly List<Player> Finished = new();
	internal static bool Active => Rigs.Count != 0;
	internal static bool Supported(Player p) => p.m_animator && p.m_animator.isHuman;
	internal static Vector3 Up(Player p) => p.m_lastGroundNormal.y > .65f ? p.m_lastGroundNormal.normalized : Vector3.up;

	internal static void Show(Player p, bool prone, Vector3 target)
	{
		if (!Supported(p) || !p.m_nview || !p.m_nview.IsValid() || p.IsDead()) return;
		if (!Rigs.TryGetValue(p, out var rig) || rig.Animator != p.m_animator)
			Rigs[p] = rig = new Rig(p);
		rig.Prone = prone;
		rig.Target = target;
		rig.Frame = Time.frameCount;
	}

	internal static void Restore()
	{
		foreach (var rig in Rigs.Values) rig.Restore();
	}

	internal static void Animate()
	{
		foreach (var pair in Rigs)
			if (!pair.Value.Draw()) Finished.Add(pair.Key);
		foreach (var p in Finished) Rigs.Remove(p);
		Finished.Clear();
	}

	internal static void Reset()
	{
		Restore();
		Rigs.Clear();
		Finished.Clear();
	}

	private sealed class Rig
	{
		internal readonly Animator Animator;
		internal int Frame;
		internal bool Prone;
		internal Vector3 Target;
		private readonly Player player;
		private readonly Transform[] bones = new Transform[(int)LastBone];
		private readonly Quaternion[] original = new Quaternion[(int)LastBone];
		private readonly Quaternion[] drawn = new Quaternion[(int)LastBone];
		private Vector3 lastPosition, hipsBefore, hipsAfter, facing;
		private float weight, stride, moving;
		private bool applied;
		private Transform Bone(HumanBodyBones bone) => bones[(int)bone];

		internal Rig(Player p)
		{
			player = p;
			Animator = p.m_animator;
			lastPosition = p.transform.position;
			facing = p.transform.forward;
			foreach (var bone in Driven) bones[(int)bone] = Animator.GetBoneTransform(bone);
		}

		private static readonly HumanBodyBones[] Driven =
		{
			Hips, Spine, Chest, Head, LeftUpperArm, LeftLowerArm, LeftHand, RightUpperArm, RightLowerArm, RightHand,
			LeftUpperLeg, LeftLowerLeg, LeftFoot, RightUpperLeg, RightLowerLeg, RightFoot
		};

		internal void Restore()
		{
			if (!applied) return;
			applied = false;
			foreach (var bone in Driven)
			{
				var t = Bone(bone);
				if (t && t.localRotation == drawn[(int)bone]) t.localRotation = original[(int)bone];
			}
			if (Bone(Hips) && Bone(Hips).localPosition == hipsAfter) Bone(Hips).localPosition = hipsBefore;
		}

		internal bool Draw()
		{
			if (!player || !Animator || !player.m_nview || !player.m_nview.IsValid() || player.IsDead()) return false;
			float dt = Mathf.Min(Time.deltaTime, .1f);
			bool active = Frame == Time.frameCount;
			weight = Mathf.MoveTowards(weight, active ? 1 : 0, dt / (active ? .32f : .48f));
			if (weight <= 0) return false;
			var hips = Bone(Hips);
			if (!hips || !Bone(Spine) || !Bone(LeftUpperLeg) || !Bone(RightUpperLeg)) return false;
			foreach (var bone in Driven)
				if (Bone(bone)) original[(int)bone] = Bone(bone).localRotation;
			hipsBefore = hips.localPosition;

			Vector3 position = player.transform.position;
			var up = Up(player);
			var direction = Vector3.ProjectOnPlane(Prone ? player.transform.forward : Target - position, up);
			if (direction.sqrMagnitude > .001f)
				facing = Vector3.RotateTowards(facing, direction.normalized, 10 * dt, 1);
			var right = Vector3.Cross(up, facing).normalized;
			var forward = Vector3.Cross(right, up);
			float travelled = Vector3.ProjectOnPlane(position - lastPosition, up).magnitude;
			lastPosition = position;
			stride += Mathf.Min(travelled, .15f) * (Mathf.PI * 2 / .88f);
			moving = Mathf.MoveTowards(moving, travelled > dt * .06f ? 1 : 0, dt * 6);
			float stroke = Mathf.Sin(stride) * moving;
			float breath = Mathf.Sin(Time.time * 3.1f);
			float reach = Mathf.Sin(Time.time * 5.6f);
			var side = (Bone(RightUpperLeg).position - Bone(LeftUpperLeg).position).normalized;
			var axis = (Bone(Spine).position - hips.position).normalized;
			// Derive the body frame from the mesh instead of assuming bone-local axes.
			var body = Quaternion.LookRotation(Vector3.Cross(side, axis), axis);
			var basis = Quaternion.LookRotation(forward, up);
			float pitch = Prone ? 86f : 12f;
			hips.rotation = basis * Quaternion.Euler(pitch, 0, Prone ? stroke * 6 : 0) *
				Quaternion.Inverse(body) * hips.rotation;
			hips.position = position + up * (Prone ? .22f + breath * .012f : .52f) - forward * (Prone ? .06f : .08f);
			Bone(Spine).rotation = Quaternion.AngleAxis(Prone ? -14f : 21f + reach * 3, right) * Bone(Spine).rotation;
			if (Bone(Head)) Bone(Head).rotation = Quaternion.AngleAxis(Prone ? -28f : 12f, right) * Bone(Head).rotation;

			for (int sign = -1; sign <= 1; sign += 2)
			{
				bool left = sign < 0;
				var arm = left ? LeftUpperArm : RightUpperArm;
				var elbow = left ? LeftLowerArm : RightLowerArm;
				var hand = left ? LeftHand : RightHand;
				var thigh = left ? LeftUpperLeg : RightUpperLeg;
				var knee = left ? LeftLowerLeg : RightLowerLeg;
				var foot = left ? LeftFoot : RightFoot;
				var outward = right * sign;
				float cycle = sign * stroke;
				if (Prone)
				{
					Aim(arm, elbow, outward * .52f - up * .77f + forward * (.1f + cycle * .57f));
					Aim(elbow, hand, forward - outward * .29f - up * (.26f - .25f * Mathf.Max(0, cycle)));
					Aim(thigh, knee, -forward + outward * (.28f - cycle * .24f) - up * .21f);
					Aim(knee, foot, -forward - outward * .12f + up * (.16f - cycle * .17f));
				}
				else
				{
					Aim(thigh, knee, left ? forward + outward * .48f : forward * .25f - up);
					Aim(knee, foot, left ? -up : -forward);
					Aim(arm, elbow, forward * .42f + outward * .21f - up);
					Aim(elbow, hand, forward * (.62f + reach * .13f) - up - outward * .34f);
				}
			}

			float t = Mathf.SmoothStep(0, 1, weight);
			hipsAfter = hips.localPosition = Vector3.Lerp(hipsBefore, hips.localPosition, t);
			foreach (var bone in Driven)
			{
				var b = Bone(bone);
				if (b) drawn[(int)bone] = b.localRotation = Quaternion.Slerp(original[(int)bone], b.localRotation, t);
			}
			applied = true;
			return true;
		}

		private void Aim(HumanBodyBones start, HumanBodyBones end, Vector3 direction)
		{
			var a = Bone(start);
			var b = Bone(end);
			if (a && b) a.rotation = Quaternion.FromToRotation(b.position - a.position, direction) * a.rotation;
		}
	}
}
