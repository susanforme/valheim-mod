using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class DonorRig : MonoBehaviour
{
	private sealed class Pose
	{
		internal int Bone;

		internal Quaternion Turn;

		internal float Weight;
	}

	public Transform[] Bones;

	public Vector3[] LocalPos;

	public float[] Lengths;

	public float MotionScale = 1f;

	public bool[] TopBone;

	public bool GroundLock;

	public int[] FootBones;

	public float[] FootRest;

	private float snap;

	private float lowest;

	private Character owner;

	public Transform Node;

	public Vector3 NodePos;

	public SkinnedMeshRenderer Skin;

	public Animator Animator;

	public string Model;

	public float Stand;

	public bool Posture;

	public Quaternion[] Sculpt;

	[NonSerialized]
	internal Vector3 Offset;

	private Vector3[] last;

	private Vector3[] anim;

	private readonly Dictionary<string, int> index = new Dictionary<string, int>();

	private readonly List<Pose> poses = new List<Pose>();

	private Quaternion[] idleInverse;

	private Quaternion[] animRot;

	private Quaternion[] lastRot;

	private Vector3[] idlePos;

	private Vector3[] animPos;

	private Vector3[] lastPosition;

	internal string LockInfo()
	{
		if (!GroundLock)
		{
			return "ground lock off";
		}
		return "ground lock on: the body is shifted " + snap.ToString("0.00") + " m, the lowest foot is " + lowest.ToString("0.00") + " m above where it stands at rest";
	}

	private void KeepFeetOnGround()
	{
		if (!GroundLock || FootBones == null || FootBones.Length == 0 || Node == null)
		{
			return;
		}
		if (owner == null)
		{
			owner = GetComponent<Character>();
		}
		if (owner == null || owner.IsDead())
		{
			return;
		}
		float num = float.MaxValue;
		for (int i = 0; i < FootBones.Length; i++)
		{
			Transform transform = Bones[FootBones[i]];
			if (!(transform == null))
			{
				float num2 = base.transform.InverseTransformPoint(transform.position).y - FootRest[i];
				if (num2 < num)
				{
					num = num2;
				}
			}
		}
		if (num != float.MaxValue)
		{
			lowest = num;
			float deltaTime = Time.deltaTime;
			if (!owner.IsOnGround())
			{
				snap = Mathf.MoveTowards(snap, 0f, deltaTime * 2f);
			}
			else
			{
				float num3 = (owner.InAttack() ? 0.03f : 0.15f);
				float num4 = ((Mathf.Abs(num) <= num3) ? 0f : (num - Mathf.Sign(num) * num3));
				snap = Mathf.Clamp(snap - num4 * (1f - Mathf.Exp(-20f * deltaTime)), -3f, 1f);
			}
			Node.localPosition = NodePos + Offset + Vector3.up * snap;
		}
	}

	internal int Find(string bone)
	{
		if (index.Count == 0 && Bones != null)
		{
			for (int i = 0; i < Bones.Length; i++)
			{
				index[Bones[i].name] = i;
			}
		}
		if (!index.TryGetValue(bone, out var value))
		{
			return -1;
		}
		return value;
	}

	internal void Turn(string bone, Vector3 euler, float weight)
	{
		int num = Find(bone);
		if (num < 0)
		{
			return;
		}
		Pose pose = null;
		foreach (Pose pose2 in poses)
		{
			if (pose2.Bone == num)
			{
				pose = pose2;
				break;
			}
		}
		if (pose == null)
		{
			if (weight <= 0.001f)
			{
				return;
			}
			pose = new Pose
			{
				Bone = num
			};
			poses.Add(pose);
			poses.Sort((Pose a, Pose b) => a.Bone.CompareTo(b.Bone));
		}
		pose.Turn = Quaternion.Euler(euler);
		pose.Weight = Mathf.Clamp01(weight);
	}

	internal void ClearTurns()
	{
		poses.Clear();
	}

	private void LayPosture()
	{
		int num = Bones.Length;
		if (idleInverse == null)
		{
			idleInverse = new Quaternion[num];
			animRot = new Quaternion[num];
			lastRot = new Quaternion[num];
			idlePos = new Vector3[num];
			animPos = new Vector3[num];
			lastPosition = new Vector3[num];
			for (int i = 0; i < num; i++)
			{
				if (!(Bones[i] == null))
				{
					animRot[i] = Bones[i].localRotation;
					idleInverse[i] = Quaternion.Inverse(animRot[i]);
					lastRot[i] = Quaternion.identity;
					animPos[i] = (idlePos[i] = Bones[i].localPosition);
					lastPosition[i] = Vector3.zero;
				}
			}
		}
		for (int j = 0; j < num; j++)
		{
			Transform transform = Bones[j];
			if (!(transform == null))
			{
				Quaternion localRotation = transform.localRotation;
				if (Quaternion.Angle(localRotation, lastRot[j]) > 0.02f)
				{
					animRot[j] = localRotation;
				}
				Quaternion quaternion = (transform.localRotation = animRot[j] * idleInverse[j] * Sculpt[j]);
				lastRot[j] = quaternion;
				Vector3 localPosition = transform.localPosition;
				if ((localPosition - lastPosition[j]).sqrMagnitude > 1E-10f)
				{
					animPos[j] = localPosition;
				}
				Vector3 vector = (transform.localPosition = LocalPos[j] + (animPos[j] - idlePos[j]));
				lastPosition[j] = vector;
			}
		}
	}

	private void LateUpdate()
	{
		if (Bones == null)
		{
			return;
		}
		if (Posture && Sculpt != null && Sculpt.Length == Bones.Length)
		{
			LayPosture();
		}
		else
		{
			RigKit.Restore(Bones, LocalPos, Lengths, ref last, ref anim, TopBone, MotionScale);
		}
		if (Node != null)
		{
			Node.localPosition = NodePos + Offset + Vector3.up * snap;
		}
		KeepFeetOnGround();
		if (poses.Count == 0)
		{
			return;
		}
		Quaternion rotation = base.transform.rotation;
		Quaternion quaternion = Quaternion.Inverse(rotation);
		foreach (Pose pose in poses)
		{
			if (!(pose.Weight <= 0.001f))
			{
				Transform transform = Bones[pose.Bone];
				if (!(transform == null))
				{
					Quaternion quaternion2 = Quaternion.Slerp(Quaternion.identity, pose.Turn, pose.Weight);
					transform.rotation = rotation * quaternion2 * quaternion * transform.rotation;
				}
			}
		}
	}
}
