using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevBasket : MonoBehaviour
{
	private struct Pose
	{
		internal float Bearing;

		internal float Out;

		internal float Floor;

		internal Pose(float bearing, float outward, float floor)
		{
			Bearing = bearing;
			Out = outward;
			Floor = floor;
		}
	}

	private const float Leg = 10f;

	private const float Wait = 5f;

	internal const float Cycle = 40f;

	private const float High = 35f;

	private const float NearBearing = 330f;

	private const float NearOut = 15.5f;

	private const float LoadOut = 12.1f;

	private const float LoadFloor = 17.9f;

	private const float LoadYaw = -10f;

	private const float TopBearing = 196.3f;

	private const float TopOut = 15.54f;

	private const float TopFloor = 33f;

	private LevCastle castle;

	private int lever;

	private Vector3 foot;

	private Vector3 joint;

	private Vector3 top;

	private float homeBearing;

	private float homeOut;

	private float homeFloor;

	private float arm;

	private float rise0;

	private float hang;

	private Func<Vector3, bool> isArm;

	private Func<Vector3, bool> isCage;

	private Pose[][] legs;

	private Rigidbody body;

	private Transform frame;

	private LevChains chains;

	private readonly List<Transform> links = new List<Transform>();

	private readonly List<ZDO> armParts = new List<ZDO>();

	private readonly List<ZDO> cageParts = new List<ZDO>();

	private float refresh;

	private bool told;

	private bool rested;

	internal Vector3 LoadPlace => CageAt(new Pose(330f, 12.1f, 17.9f));

	internal bool Busy
	{
		get
		{
			long num = ((castle != null) ? castle.PulledAt(lever) : 0);
			if (num != 0L)
			{
				return LevCastle.Elapsed(num) < 40f;
			}
			return false;
		}
	}

	internal void Init(LevCastle owner, int number, Vector3 craneFoot, Vector3 chain, float floor, float low, float high, Func<Vector3, bool> armPiece, Func<Vector3, bool> cagePiece)
	{
		castle = owner;
		lever = number;
		foot = craneFoot;
		isArm = armPiece;
		isCage = cagePiece;
		float num = chain.x - foot.x;
		float num2 = chain.z - foot.z;
		homeBearing = Mathf.Atan2(num2, num) * 57.29578f;
		homeOut = Mathf.Sqrt(num * num + num2 * num2);
		homeFloor = floor;
		hang = low - floor;
		Vector3 blueprint = foot + Vector3.up * 2.13f;
		joint = owner.Kept(blueprint);
		top = owner.Kept(new Vector3(chain.x, high, chain.z));
		float num3 = high - blueprint.y;
		arm = Mathf.Sqrt(homeOut * homeOut + num3 * num3);
		rise0 = Mathf.Atan2(num3, homeOut);
		Pose pose = new Pose(homeBearing, homeOut, homeFloor);
		Pose pose2 = new Pose(330f, 12.1f, 17.9f);
		Pose pose3 = new Pose(196.3f, 15.54f, 33f);
		legs = new Pose[3][]
		{
			new Pose[5]
			{
				pose,
				new Pose(homeBearing, homeOut, 35f),
				new Pose(330f, 15.5f, 35f),
				new Pose(330f, 15.5f, 17.9f),
				pose2
			},
			new Pose[5]
			{
				pose2,
				new Pose(330f, 15.5f, 17.9f),
				new Pose(330f, 15.5f, 35f),
				new Pose(196.3f, 15.54f, 35f),
				pose3
			},
			new Pose[4]
			{
				pose3,
				new Pose(196.3f, 15.54f, 35f),
				new Pose(homeBearing, homeOut, 35f),
				pose
			}
		};
		GameObject gameObject = new GameObject("basket frame");
		frame = gameObject.transform;
		frame.SetParent(transform, worldPositionStays: false);
		int num4 = LayerMask.NameToLayer("piece");
		if (num4 >= 0)
		{
			gameObject.layer = num4;
		}
		frame.localPosition = CageAt(pose);
		frame.localRotation = castle.BlueprintTurn;
		Box(new Vector3(0f, -0.07f, 0f), new Vector3(3.9f, 0.3f, 3.9f));
		float[] array = new float[2] { -2.25f, 2.25f };
		foreach (float x in array)
		{
			Box(new Vector3(x, 1.75f, 0f), new Vector3(0.3f, 3.5f, 3f));
		}
		array = new float[2] { -2.35f, 2.35f };
		foreach (float z in array)
		{
			Box(new Vector3(0f, 0.25f, z), new Vector3(2.4f, 0.5f, 0.25f));
			Box(new Vector3(0f, 3f, z), new Vector3(2.4f, 1f, 0.25f));
		}
		body = gameObject.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;
		body.interpolation = RigidbodyInterpolation.Interpolate;
		chains = GetComponent<LevChains>();
		if (chains != null)
		{
			chains.Loose(links, 8);
		}
	}

	private void Box(Vector3 centre, Vector3 size)
	{
		BoxCollider boxCollider = frame.gameObject.AddComponent<BoxCollider>();
		boxCollider.center = centre;
		boxCollider.size = size;
	}

	private Vector3 CageAt(Pose p)
	{
		float f = p.Bearing * (MathF.PI / 180f);
		return castle.Kept(new Vector3(foot.x + Mathf.Cos(f) * p.Out, p.Floor, foot.z + Mathf.Sin(f) * p.Out));
	}

	private Quaternion ArmTurn(Pose p)
	{
		float f = homeBearing * (MathF.PI / 180f);
		float f2 = Mathf.Acos(Mathf.Clamp(p.Out / arm, -1f, 1f));
		Vector3 vector = castle.BlueprintTurn * new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
		Quaternion quaternion = Quaternion.FromToRotation(vector * Mathf.Cos(rise0) + Vector3.up * Mathf.Sin(rise0), vector * Mathf.Cos(f2) + Vector3.up * Mathf.Sin(f2));
		return Quaternion.AngleAxis(0f - (p.Bearing - homeBearing), Vector3.up) * quaternion;
	}

	private Pose Now(out float yaw)
	{
		long num = castle.PulledAt(lever);
		float num2 = ((num != 0L) ? LevCastle.Elapsed(num) : 40f);
		yaw = 0f;
		if (num2 >= 40f)
		{
			return legs[0][0];
		}
		if (num2 < 10f)
		{
			float num3 = Mathf.SmoothStep(0f, 1f, num2 / 10f);
			yaw = -10f * num3;
			return Along(legs[0], num3);
		}
		num2 -= 10f;
		if (num2 < 5f)
		{
			yaw = -10f;
			return legs[1][0];
		}
		num2 -= 5f;
		if (num2 < 10f)
		{
			yaw = -10f;
			return Along(legs[1], Mathf.SmoothStep(0f, 1f, num2 / 10f));
		}
		num2 -= 10f;
		if (num2 < 5f)
		{
			yaw = -10f;
			return legs[2][0];
		}
		num2 -= 5f;
		float num4 = Mathf.SmoothStep(0f, 1f, num2 / 10f);
		yaw = -10f * (1f - num4);
		return Along(legs[2], num4);
	}

	private static float Length(Pose a, Pose b)
	{
		return Mathf.Abs(b.Floor - a.Floor) + Mathf.Abs(b.Out - a.Out) + Mathf.Abs(b.Bearing - a.Bearing) * (MathF.PI / 180f) * (a.Out + b.Out) * 0.5f;
	}

	private static Pose Along(Pose[] way, float share)
	{
		float num = 0f;
		for (int i = 1; i < way.Length; i++)
		{
			num += Length(way[i - 1], way[i]);
		}
		float num2 = num * Mathf.Clamp01(share);
		for (int j = 1; j < way.Length; j++)
		{
			float num3 = Length(way[j - 1], way[j]);
			if (num2 <= num3 || j == way.Length - 1)
			{
				float t = ((num3 > 0f) ? Mathf.Clamp01(num2 / num3) : 1f);
				return new Pose(Mathf.Lerp(way[j - 1].Bearing, way[j].Bearing, t), Mathf.Lerp(way[j - 1].Out, way[j].Out, t), Mathf.Lerp(way[j - 1].Floor, way[j].Floor, t));
			}
			num2 -= num3;
		}
		return way[^1];
	}

	private void Find()
	{
		armParts.Clear();
		cageParts.Clear();
		ZDO record = castle.Record;
		if (record == null)
		{
			return;
		}
		Quaternion quaternion = Quaternion.Inverse(record.GetRotation());
		foreach (ZDO item in SeaPieces.Gather(record.GetPosition(), 150f))
		{
			if (LevCastle.IsOf(item, castle.Site))
			{
				Vector3 arg = quaternion * (item.GetPosition() - record.GetPosition()) - Vector3.up * castle.Lift;
				if (isCage(arg))
				{
					cageParts.Add(item);
				}
				else if (isArm(arg))
				{
					armParts.Add(item);
				}
			}
		}
		List<ZDO>[] array = new List<ZDO>[2] { armParts, cageParts };
		foreach (List<ZDO> list in array)
		{
			foreach (ZDO item2 in list)
			{
				ZNetView zNetView = ZNetScene.instance.FindInstance(item2);
				if (zNetView == null)
				{
					continue;
				}
				LevSteady.Apply(zNetView.gameObject);
				if (list == cageParts)
				{
					Collider[] componentsInChildren = zNetView.GetComponentsInChildren<Collider>(includeInactive: true);
					for (int j = 0; j < componentsInChildren.Length; j++)
					{
						componentsInChildren[j].enabled = false;
					}
				}
			}
		}
		rested = false;
		if (!told)
		{
			told = true;
			Host.Log.LogInfo("lev castle: lever " + lever + " moves the cage " + cageParts.Count + " piece(s) and its arm " + armParts.Count + ".");
		}
	}

	private void FixedUpdate()
	{
		if (!(body == null) && !(castle == null) && castle.Record != null)
		{
			Pose p = Now(out var yaw);
			body.MovePosition(transform.TransformPoint(CageAt(p)));
			body.MoveRotation(transform.rotation * castle.BlueprintTurn * Quaternion.Euler(0f, yaw, 0f));
		}
	}

	private void LateUpdate()
	{
		if (body == null || castle == null || castle.Record == null)
		{
			return;
		}
		if (Time.time >= refresh)
		{
			refresh = Time.time + 5f;
			Find();
		}
		bool busy = Busy;
		if (!busy && rested)
		{
			return;
		}
		rested = !busy;
		ZDO record = castle.Record;
		Quaternion rotation = record.GetRotation();
		Quaternion quaternion = Quaternion.Inverse(rotation);
		Pose p = Now(out var _);
		Quaternion quaternion2 = ArmTurn(p);
		Vector3 vector = CageAt(legs[0][0]);
		Quaternion quaternion3 = Quaternion.Inverse(castle.BlueprintTurn);
		foreach (ZDO cagePart in cageParts)
		{
			ZNetView zNetView = ((cagePart != null && cagePart.IsValid()) ? ZNetScene.instance.FindInstance(cagePart) : null);
			if (!(zNetView == null))
			{
				Vector3 vector2 = quaternion * (cagePart.GetPosition() - record.GetPosition());
				zNetView.transform.SetPositionAndRotation(frame.TransformPoint(quaternion3 * (vector2 - vector)), frame.rotation * quaternion3 * (quaternion * cagePart.GetRotation()));
			}
		}
		foreach (ZDO armPart in armParts)
		{
			ZNetView zNetView2 = ((armPart != null && armPart.IsValid()) ? ZNetScene.instance.FindInstance(armPart) : null);
			if (!(zNetView2 == null))
			{
				Vector3 vector3 = quaternion * (armPart.GetPosition() - record.GetPosition());
				zNetView2.transform.SetPositionAndRotation(record.GetPosition() + rotation * (joint + quaternion2 * (vector3 - joint)), rotation * quaternion2 * quaternion * armPart.GetRotation());
			}
		}
		if (chains != null)
		{
			chains.Reach(links, transform.InverseTransformPoint(frame.position) + Vector3.up * hang, joint + quaternion2 * (top - joint));
		}
	}
}
