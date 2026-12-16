using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class WyrmBody : MonoBehaviour
{
	internal enum Act
	{
		Swim,
		Dive,
		Rise,
		Roar,
		Leap,
		Fly,
		Plunge
	}

	public bool Air;

	public string Model = "wyrm";

	public float Wave = 1f;

	internal Act State;

	internal const string MouthName = "IT_WyrmMouth";

	private const float WingBeat = 9.5f;

	private WyrmModel model;

	private Transform host;

	private Character character;

	private Transform[] spine;

	private Transform[] wingL;

	private Transform[] wingR;

	private Transform mouth;

	private Vector3[] p;

	private Vector3[] shown;

	private Quaternion[] frame;

	private bool ready;

	private bool placed;

	private Vector3 lastHost;

	private Vector3 velocity;

	private Vector3 heading = Vector3.forward;

	private float basePitch;

	private float headPitch;

	private float spread;

	private float hide = 1f;

	private float tuck;

	private float flap;

	private float phase;

	private float lookYaw;

	private float lookPitch;

	private float lookTimer;

	private float strikeClock = 10f;

	private float breath;

	private bool wasAttacking;

	private Vector3 lookAt;

	private bool hasLook;

	private static Vector3[] handPositions;

	private static float handTime = -100f;

	internal Vector3 Snout
	{
		get
		{
			if (!ready || !placed)
			{
				return transform.position;
			}
			return shown[0];
		}
	}

	internal static WyrmBody Build(GameObject creature, Material material, float hostScale, bool air, int hitLayer, string modelName)
	{
		WyrmModel wyrmModel = WyrmModel.Load(modelName);
		GameObject gameObject = new GameObject("IT Bilewyrm body");
		gameObject.transform.SetParent(creature.transform, worldPositionStays: false);
		gameObject.transform.localScale = Vector3.one / hostScale;
		WyrmBody wyrmBody = gameObject.AddComponent<WyrmBody>();
		wyrmBody.Air = air;
		wyrmBody.Model = modelName;
		int num = wyrmModel.Names.Length;
		Transform[] array = new Transform[num];
		for (int i = 0; i < num; i++)
		{
			Transform transform = new GameObject(wyrmModel.Names[i]).transform;
			transform.SetParent((wyrmModel.Parents[i] < 0) ? gameObject.transform : array[wyrmModel.Parents[i]], worldPositionStays: false);
			transform.localPosition = wyrmModel.Position[i];
			transform.localRotation = wyrmModel.Rotation[i];
			array[i] = transform;
		}
		Matrix4x4[] array2 = new Matrix4x4[num];
		for (int j = 0; j < num; j++)
		{
			array2[j] = array[j].worldToLocalMatrix * gameObject.transform.localToWorldMatrix;
		}
		Mesh mesh = UnityEngine.Object.Instantiate(wyrmModel.Mesh);
		mesh.name = "IT " + modelName + " body";
		mesh.bindposes = array2;
		SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
		skinnedMeshRenderer.sharedMesh = mesh;
		skinnedMeshRenderer.bones = array;
		skinnedMeshRenderer.rootBone = array[0];
		skinnedMeshRenderer.sharedMaterial = material;
		skinnedMeshRenderer.updateWhenOffscreen = true;
		skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.On;
		skinnedMeshRenderer.receiveShadows = true;
		Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
		rigidbody.isKinematic = true;
		rigidbody.useGravity = false;
		for (int k = 0; k < wyrmModel.Spine; k++)
		{
			array[1 + k].gameObject.AddComponent<SphereCollider>().radius = Mathf.Max(wyrmModel.Radius[1 + k] * 1.25f, 0.3f);
			array[1 + k].gameObject.layer = hitLayer;
		}
		return wyrmBody;
	}

	private void Awake()
	{
		try
		{
			model = WyrmModel.Load(Model);
			host = base.transform.parent;
			character = (host ? host.GetComponent<Character>() : null);
			Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				dictionary[transform.name] = transform;
			}
			int num = model.Spine;
			spine = new Transform[num];
			for (int j = 0; j < num; j++)
			{
				spine[j] = dictionary["S" + j];
			}
			wingL = new Transform[model.WingBones];
			wingR = new Transform[model.WingBones];
			for (int k = 0; k < model.WingBones; k++)
			{
				wingL[k] = dictionary["WL" + k];
				wingR[k] = dictionary["WR" + k];
			}
			p = new Vector3[num];
			shown = new Vector3[num];
			frame = new Quaternion[num];
			Transform transform2 = (host ? host.Find("Visual") : null);
			if ((bool)transform2)
			{
				Transform transform3 = transform2.Find("IT_WyrmMouth");
				if ((bool)transform3)
				{
					mouth = transform3;
				}
			}
			State = (Air ? Act.Fly : Act.Swim);
			basePitch = (Air ? 26f : 20f);
			headPitch = (Air ? (-22f) : (-6f));
			ready = host;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Bilewyrm body: " + ex.Message);
		}
	}

	private void OnDestroy()
	{
		Remember();
	}

	internal void Remember()
	{
		if (ready && placed)
		{
			handPositions = (Vector3[])p.Clone();
			handTime = Time.time;
		}
	}

	private static float Smooth(float x)
	{
		x = Mathf.Clamp01(x);
		return x * x * (3f - 2f * x);
	}

	private void LateUpdate()
	{
		if (!ready)
		{
			return;
		}
		float num = Mathf.Min(Time.deltaTime, 0.05f);
		if (num <= 0f)
		{
			return;
		}
		int num2 = model.Spine;
		int shoulder = model.Shoulder;
		float segment = model.Segment;
		Vector3 position = host.position;
		Vector3 up = Vector3.up;
		Vector3 forward = host.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.0001f)
		{
			heading = forward.normalized;
		}
		forward = heading;
		Vector3 vector = Vector3.Cross(up, forward);
		if (!placed || (position - lastHost).sqrMagnitude > 900f)
		{
			lastHost = position;
			velocity = Vector3.zero;
		}
		velocity = Vector3.Lerp(velocity, (position - lastHost) / num, 1f - Mathf.Exp((0f - num) * 8f));
		lastHost = position;
		float magnitude = velocity.magnitude;
		float liquidLevel = Floating.GetLiquidLevel(position);
		float num3 = (Air ? Smooth(Mathf.InverseLerp(7f, 15f, Mathf.Abs(velocity.y))) : 0f);
		Vector3 vector2 = ((num3 > 0f) ? Vector3.Slerp(forward, velocity.normalized, num3).normalized : forward);
		Vector3 normalized = Vector3.Cross(vector2, vector).normalized;
		lookTimer -= num;
		if (lookTimer <= 0f)
		{
			lookTimer = 0.25f;
			Player closestPlayer = Player.GetClosestPlayer(position, 70f);
			hasLook = closestPlayer;
			if ((bool)closestPlayer)
			{
				lookAt = closestPlayer.GetCenterPoint();
			}
		}
		bool flag = (bool)character && character.InAttack();
		if (flag && !wasAttacking)
		{
			strikeClock = 0f;
		}
		wasAttacking = flag;
		strikeClock += num;
		float num4 = (Air ? 0.35f : 0.3f);
		float num5 = 0.12f;
		float num6 = (Air ? 1.1f : 0.35f);
		float num7 = Smooth(strikeClock / num4) * (1f - Smooth((strikeClock - num4) / num5));
		float num8 = Smooth((strikeClock - num4) / num5) * (1f - Smooth((strikeClock - num4 - num5 - num6) / 0.5f));
		breath += num * 0.9f;
		float num9 = 0f;
		float num10;
		float num11;
		switch (State)
		{
		case Act.Dive:
			num10 = -30f;
			num11 = -55f;
			break;
		case Act.Rise:
			num10 = 68f;
			num11 = 20f;
			break;
		case Act.Roar:
			num10 = 74f;
			num11 = 28f;
			break;
		case Act.Leap:
			num10 = 8f;
			num11 = -14f;
			break;
		case Act.Plunge:
			num10 = 4f;
			num11 = -6f;
			break;
		case Act.Fly:
			num10 = Mathf.Lerp(Mathf.Lerp(26f, 58f, num7), 6f, num8);
			num11 = Mathf.Lerp(Mathf.Lerp(-22f, 6f, num7), -30f, num8);
			num9 = -0.5f * num7 + 0.9f * num8;
			break;
		default:
			num10 = Mathf.Lerp(Mathf.Lerp(20f + 16f * Mathf.Sin(breath + 1f), 74f, num7), -10f, num8);
			num11 = Mathf.Lerp(Mathf.Lerp(-6f, 14f, num7), -34f, num8);
			num9 = -0.7f * num7 + 2.4f * num8;
			break;
		}
		if (Air)
		{
			num10 = Mathf.Lerp(num10, (State == Act.Plunge) ? 4f : 8f, num3);
			num11 = Mathf.Lerp(num11, (State == Act.Plunge) ? (-6f) : (-14f), num3);
		}
		float num12 = ((strikeClock < 2f) ? 650f : 160f);
		basePitch = Mathf.MoveTowards(basePitch, num10, num * num12);
		headPitch = Mathf.MoveTowards(headPitch, num11, num * num12);
		bool num13 = State == Act.Swim || State == Act.Fly || State == Act.Roar;
		float num14 = 0f;
		float num15 = 0f;
		if (num13 && hasLook)
		{
			Vector3 vector3 = lookAt - (position + up * (Air ? 1.6f : 1f));
			Vector3 to = new Vector3(vector3.x, 0f, vector3.z);
			if (to.sqrMagnitude > 1f)
			{
				num14 = Mathf.Clamp(Vector3.SignedAngle(forward, to, up), -80f, 80f);
				num15 = Mathf.Clamp(Mathf.Atan2(vector3.y, to.magnitude) * 57.29578f, Air ? (-60f) : (-15f), Air ? 25f : 20f) * (Air ? 1f : 0.5f);
			}
		}
		if (num13)
		{
			num14 += 10f * Mathf.Sin(breath * 0.8f);
			num15 += 5f * Mathf.Sin(breath * 1.3f + 1f);
		}
		lookYaw = Mathf.MoveTowards(lookYaw, num14 * (1f - num3), num * 150f);
		lookPitch = Mathf.MoveTowards(lookPitch, num15 * (1f - num3), num * 120f);
		p[shoulder] = Vector3.zero;
		for (int num16 = shoulder - 1; num16 >= 0; num16--)
		{
			float num17 = (float)(shoulder - num16) / (float)shoulder;
			float f = (basePitch + (headPitch - basePitch) * Smooth(Mathf.Pow(num17, 1.6f)) + lookPitch * num17 * num17) * (MathF.PI / 180f);
			Vector3 vector4 = vector2 * Mathf.Cos(f) + normalized * Mathf.Sin(f);
			p[num16] = p[num16 + 1] + Quaternion.AngleAxis(lookYaw * Smooth(num17), normalized) * vector4 * segment;
		}
		float magnitude2 = new Vector3(velocity.x, 0f, velocity.z).magnitude;
		Vector3 vector5;
		if (Air)
		{
			vector5 = position + up * (1.6f + Mathf.Sin(flap - 0.6f) * 0.35f * (1f - num3)) + forward * num9;
		}
		else
		{
			vector5 = position + forward * (1.4f + num9) - Vector3.Dot(p[0], forward) * forward;
			float num18 = 0.25f + Mathf.Max(0f, model.Radius[1 + shoulder] - 0.45f) * 0.9f;
			vector5.y = Mathf.Min(liquidLevel - num18 - 0.45f * (0.5f + 0.5f * Mathf.Sin(breath)) * (1f - Mathf.Max(num7, num8)), position.y + 1.1f);
		}
		for (int i = 0; i <= shoulder; i++)
		{
			p[i] += vector5;
		}
		float f2 = Mathf.Lerp(52f, 16f, Mathf.Clamp01(magnitude2 / 12f)) * (MathF.PI / 180f) * (1f - num3);
		Vector3 vector6 = (Air ? (-vector2 * Mathf.Cos(f2) - normalized * Mathf.Sin(f2)).normalized : (-forward + up * Mathf.Clamp((0f - velocity.y) * 0.12f, -0.8f, 0.8f)).normalized);
		if (!placed)
		{
			bool flag2 = handPositions != null && handPositions.Length == num2 && Time.time - handTime < 8f && (handPositions[shoulder] - vector5).sqrMagnitude < 900f;
			for (int j = shoulder + 1; j < num2; j++)
			{
				p[j] = (flag2 ? handPositions[j] : (p[j - 1] + vector6 * segment));
			}
			placed = true;
		}
		float a = (Air ? Mathf.Lerp(3.5f, 10f, num3) : 10f);
		float b = (Air ? Mathf.Lerp(11f, 16f, num3) : 16f);
		Vector3 vector7 = vector6;
		for (int k = shoulder + 1; k < num2; k++)
		{
			float num19 = (float)(k - shoulder) / (float)(num2 - 1 - shoulder);
			Vector3 vector8 = ((!Air) ? (up * ((Mathf.Min(liquidLevel - 0.3f - 0.5f * num19, vector5.y + 0.1f) - p[k].y) * 4f)) : (Vector3.down * 7f + forward * (10f * Mathf.Max(num19 - 0.45f, 0f) / 0.55f * (1f - num3))));
			Vector3 normalized2 = (p[k] + vector8 * num - p[k - 1]).normalized;
			float num20 = Mathf.Lerp(a, b, num19);
			if (Vector3.Angle(vector7, normalized2) > num20)
			{
				normalized2 = Vector3.RotateTowards(vector7, normalized2, num20 * (MathF.PI / 180f), 0f).normalized;
			}
			p[k] = p[k - 1] + normalized2 * segment;
			vector7 = normalized2;
		}
		phase += num * (Air ? 2.4f : ((1.6f + Mathf.Clamp(magnitude, 0f, 14f) * 0.3f) * 2.2f));
		bool flag3 = State == Act.Dive || State == Act.Rise;
		float num21 = (Air ? 0.75f : (1.3f * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(magnitude / 6f))));
		float num22;
		if (Air)
		{
			num22 = 0.9f;
		}
		else
		{
			num22 = (flag3 ? 0f : 0.5f);
		}
		float num23 = (Air ? 5f : 7f);
		num21 *= (1f - 0.6f * num3) * Wave;
		num22 *= (1f - 0.6f * num3) * Wave;
		float num24 = num21 * 0.3f;
		float num25 = (Air ? (num22 * 0.15f) : (num22 * 0.7f));
		for (int l = 0; l <= shoulder; l++)
		{
			float num26 = (float)(shoulder - l) / (float)shoulder;
			float num27 = 1f - 0.75f * num26;
			shown[l] = p[l] + vector * (num24 * num27 * Mathf.Sin(phase + 2.2f * num26)) + up * (num25 * (1f - num26) * Mathf.Sin(phase * 0.6f + 1.5f * num26));
		}
		for (int m = shoulder + 1; m < num2; m++)
		{
			float num28 = (float)(m - shoulder) / (float)(num2 - 1 - shoulder);
			Vector3 normalized3 = (p[m - 1] - p[m]).normalized;
			Vector3 vector9 = Vector3.Cross(up, normalized3);
			vector9 = ((vector9.sqrMagnitude > 0.04f) ? vector9.normalized : vector);
			Vector3 normalized4 = Vector3.Cross(normalized3, vector9).normalized;
			float num29 = num24 + (num21 - num24) * num28;
			float num30 = (Air ? (num22 * Smooth(num28 * 2.2f) * (0.35f + 0.65f * num28)) : (num25 + (num22 - num25) * Mathf.Sin(num28 * MathF.PI)));
			Vector3 vector10 = p[m] + vector9 * (num29 * Mathf.Sin(phase - num23 * num28)) + normalized4 * (num30 * Mathf.Sin(phase * 0.6f - num23 * 0.7f * num28));
			shown[m] = shown[m - 1] + (vector10 - shown[m - 1]).normalized * segment;
		}
		Vector3 vector11 = Tangent(shoulder, num2);
		Vector3 normalized5 = (vector - vector11 * Vector3.Dot(vector, vector11)).normalized;
		frame[shoulder] = Quaternion.LookRotation(vector11, Vector3.Cross(vector11, normalized5));
		for (int num31 = shoulder - 1; num31 >= 0; num31--)
		{
			frame[num31] = Quaternion.FromToRotation(Tangent(num31 + 1, num2), Tangent(num31, num2)) * frame[num31 + 1];
		}
		for (int n = shoulder + 1; n < num2; n++)
		{
			frame[n] = Quaternion.FromToRotation(Tangent(n - 1, num2), Tangent(n, num2)) * frame[n - 1];
		}
		for (int num32 = 0; num32 < num2; num32++)
		{
			spine[num32].SetPositionAndRotation(shown[num32], frame[num32]);
		}
		bool flag4 = shown[shoulder].y < liquidLevel + 0.5f;
		float target = ((Air && State != Act.Plunge) ? 1f : 0f);
		float target2 = ((Air && State == Act.Plunge) ? 1f : 0f);
		float target3;
		if (Air)
		{
			target3 = (((State == Act.Plunge) & flag4) ? 1f : 0f);
		}
		else
		{
			target3 = 1f;
		}
		spread = Mathf.MoveTowards(spread, target, num * 2f);
		tuck = Mathf.MoveTowards(tuck, target2, num * 3f);
		hide = Mathf.MoveTowards(hide, target3, num * 3.5f);
		if (Air && State != Act.Plunge)
		{
			flap += num * 9.5f;
		}
		float num33 = Mathf.Sin(flap);
		float num34 = Mathf.Sin(flap - 0.7f);
		float num35 = Mathf.Sin(flap - 1.3f);
		float num36 = Smooth(Mathf.Max(1f - spread, tuck * 0.85f));
		float num37 = Mathf.Max((1f - hide) * (1f - 0.25f * Smooth(tuck)), 0.001f);
		for (int num38 = 0; num38 < model.WingBones; num38++)
		{
			float num39 = 0f;
			float b2;
			float b3;
			float a2;
			float a3;
			switch (num38)
			{
			case 0:
				a2 = -30f + 44f * num33;
				a3 = -6f;
				num39 = 14f * Mathf.Cos(flap);
				b2 = -38f;
				b3 = 72f;
				break;
			case 1:
				a2 = -4f + 20f * num34;
				a3 = -4f;
				b2 = -8f;
				b3 = 6f;
				break;
			case 2:
				a2 = 2f + 26f * num35;
				a3 = -30f;
				b2 = 0f;
				b3 = -52f;
				break;
			default:
				a2 = 12f * num35;
				a3 = -6f;
				b2 = 0f;
				b3 = -6f;
				break;
			}
			a2 = Mathf.Lerp(a2, b2, num36);
			a3 = Mathf.Lerp(a3, b3, num36);
			num39 *= 1f - num36;
			if (num38 < wingR.Length && (bool)wingR[num38])
			{
				wingR[num38].localRotation = Quaternion.AngleAxis(a2, Vector3.forward) * Quaternion.AngleAxis(a3, Vector3.up) * Quaternion.AngleAxis(num39, Vector3.right);
			}
			if (num38 < wingL.Length && (bool)wingL[num38])
			{
				wingL[num38].localRotation = Quaternion.AngleAxis(0f - a2, Vector3.forward) * Quaternion.AngleAxis(0f - a3, Vector3.up) * Quaternion.AngleAxis(num39, Vector3.right);
			}
		}
		if (wingL.Length != 0 && (bool)wingL[0])
		{
			wingL[0].localScale = Vector3.one * num37;
		}
		if (wingR.Length != 0 && (bool)wingR[0])
		{
			wingR[0].localScale = Vector3.one * num37;
		}
		if ((bool)mouth)
		{
			mouth.SetPositionAndRotation(shown[0] + frame[0] * new Vector3(0f, -0.15f, 0.2f), frame[0]);
		}
	}

	private Vector3 Tangent(int i, int n)
	{
		return (shown[Mathf.Max(i - 1, 0)] - shown[Mathf.Min(i + 1, n - 1)]).normalized;
	}
}
