using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Weapons;

internal sealed class BjornPendulum : MonoBehaviour
{
	private enum Phase
	{
		Hang,
		Out,
		Back
	}

	public string Kind = "storm";

	public Vector3 TipLocal = new Vector3(0f, 0f, 1.18f);

	internal const float StickLength = 1.43f;

	internal const float ChainLength = 0.23833333f;

	internal const float TrophyScale = 0.285f;

	internal const float TrophyHang = 0.16f;

	private const int Segments = 6;

	private const float Damping = 0.965f;

	private const float SpeedCap = 3.5f;

	private const float ChainOverlap = 0.09f;

	private Transform tip;

	private Transform trophy;

	private Transform skull;

	private LineRenderer chain;

	private LineRenderer boltOuter;

	private LineRenderer boltCore;

	private ParticleSystem flightSparks;

	private Light lamp;

	private float lampRange;

	private float lampBase;

	private readonly Vector3[] p = new Vector3[7];

	private Vector3 sk;

	private Vector3 sko;

	private readonly List<Action<float>> ticks = new List<Action<float>>();

	private bool built;

	private bool init;

	private bool auraDone;

	private bool faceInit;

	private Vector3 lastAnchor;

	private Character owner;

	internal static readonly List<BjornPendulum> Active = new List<BjornPendulum>();

	private Phase phase;

	private Vector3 head;

	private Vector3 throwDir;

	private float flown;

	private float range;

	private float speedOut = 15f;

	private float speedBack = 22f;

	private float spin;

	internal Func<Vector3, Vector3, bool> ThrowStep;

	internal Action<Vector3> ThrowBack;

	private static Material chainMaterial;

	internal Vector3 TrophyPosition
	{
		get
		{
			if (!(trophy != null))
			{
				return transform.TransformPoint(TipLocal);
			}
			return trophy.position;
		}
	}

	internal Vector3 TipPosition
	{
		get
		{
			if (!(tip != null))
			{
				return transform.TransformPoint(TipLocal);
			}
			return tip.position;
		}
	}

	internal bool Throwing => phase != Phase.Hang;

	internal Character Owner => owner;

	internal static BjornPendulum Of(Character who)
	{
		foreach (BjornPendulum item in Active)
		{
			if (!(item == null) && item.isActiveAndEnabled)
			{
				item.Holder();
				if (item.owner == who)
				{
					return item;
				}
			}
		}
		return null;
	}

	private void OnEnable()
	{
		Active.Add(this);
		owner = GetComponentInParent<Character>();
		init = false;
		faceInit = false;
		phase = Phase.Hang;
	}

	private void Holder()
	{
		if (owner == null)
		{
			owner = GetComponentInParent<Character>();
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	private static Material ChainMaterial()
	{
		if (chainMaterial != null)
		{
			return chainMaterial;
		}
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("GrapplingPoint") : null);
		LineRenderer lineRenderer = ((gameObject != null) ? gameObject.GetComponent<LineRenderer>() : null);
		if (lineRenderer == null || lineRenderer.sharedMaterial == null)
		{
			return null;
		}
		chainMaterial = new Material(lineRenderer.sharedMaterial)
		{
			name = "TD bjorn chain"
		};
		chainMaterial.mainTextureScale = new Vector2(16f, 1f);
		return chainMaterial;
	}

	private static LineRenderer Bolt(Transform parent, string name, float width, Color color, Material material)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.positionCount = 9;
		lineRenderer.widthMultiplier = width;
		lineRenderer.numCapVertices = 2;
		lineRenderer.numCornerVertices = 2;
		lineRenderer.textureMode = LineTextureMode.Stretch;
		lineRenderer.alignment = LineAlignment.View;
		lineRenderer.sharedMaterial = material;
		lineRenderer.startColor = color;
		lineRenderer.endColor = color;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.enabled = false;
		return lineRenderer;
	}

	private void Build()
	{
		ObjectDB instance = ObjectDB.instance;
		GameObject gameObject = ((instance != null) ? instance.GetItemPrefab("TrophyBjornUndead") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("attach/default") : null);
		MeshFilter meshFilter = ((transform != null) ? transform.GetComponent<MeshFilter>() : null);
		MeshRenderer meshRenderer = ((transform != null) ? transform.GetComponent<MeshRenderer>() : null);
		if (meshFilter == null || meshFilter.sharedMesh == null || meshRenderer == null)
		{
			return;
		}
		Material material = ChainMaterial();
		if (material == null)
		{
			return;
		}
		tip = new GameObject("tip").transform;
		tip.SetParent(base.transform, worldPositionStays: false);
		tip.localPosition = TipLocal;
		trophy = new GameObject("TD bjorn trophy").transform;
		trophy.SetParent(base.transform, worldPositionStays: false);
		skull = new GameObject("skull").transform;
		skull.SetParent(trophy, worldPositionStays: false);
		Bounds bounds = meshFilter.sharedMesh.bounds;
		Vector3 vector = new Vector3(0f, bounds.max.y - 0.03f, bounds.center.z);
		skull.localScale = Vector3.one * 0.285f;
		skull.localPosition = -vector * 0.285f;
		skull.gameObject.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
		MeshRenderer meshRenderer2 = skull.gameObject.AddComponent<MeshRenderer>();
		meshRenderer2.sharedMaterial = meshRenderer.sharedMaterial;
		meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
		GameObject gameObject2 = new GameObject("TD bjorn chain");
		gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
		chain = gameObject2.AddComponent<LineRenderer>();
		chain.useWorldSpace = true;
		chain.positionCount = 7;
		chain.widthMultiplier = 0.03f;
		chain.textureMode = LineTextureMode.Tile;
		chain.alignment = LineAlignment.View;
		chain.sharedMaterial = material;
		chain.shadowCastingMode = ShadowCastingMode.Off;
		chain.receiveShadows = false;
		chain.numCapVertices = 0;
		chain.numCornerVertices = 0;
		if (Kind == "storm")
		{
			try
			{
				Material material2 = WeaponKit.Pixel();
				Material material3 = new Material(Shader.Find("Sprites/Default"))
				{
					name = "TD bjorn bolt"
				};
				boltOuter = Bolt(base.transform, "TD bjorn bolt", 0.16f, new Color(0.35f, 0.62f, 1f, 0.8f), material3);
				boltCore = Bolt(base.transform, "TD bjorn bolt core", 0.06f, new Color(0.95f, 0.98f, 1f, 1f), material3);
				flightSparks = Px.Emitter(trophy, "storm flight sparks", material2, ParticleSystemRenderMode.Billboard, 0.2f);
				Px.Configure(flightSparks, world: false, 0.15f, 0.4f, 0.6f, 3.2f, 0.03f, 0.08f, 0f, 400);
				ParticleSystem.ShapeModule shape = flightSparks.shape;
				shape.enabled = true;
				shape.shapeType = ParticleSystemShapeType.Sphere;
				shape.radius = 0.14f;
				shape.radiusThickness = 1f;
				flightSparks.transform.localPosition = new Vector3(0f, -0.1f, 0f);
				ParticleSystem.MainModule main = flightSparks.main;
				main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.75f, 1f, 1f), Color.white);
				Px.Fade(flightSparks, 0.05f, 0.5f);
				flightSparks.Play(withChildren: true);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Bjorn staff flight look: " + ex.Message);
			}
		}
		built = true;
	}

	private void LateUpdate()
	{
		if (!built)
		{
			Build();
			if (!built)
			{
				return;
			}
		}
		if (!auraDone && trophy != null)
		{
			auraDone = true;
			try
			{
				BjornFx.Aura(Kind, trophy, ticks);
				lamp = trophy.GetComponentInChildren<Light>(includeInactive: true);
				if (lamp != null)
				{
					lampRange = lamp.range;
					lampBase = lamp.intensity;
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Bjorn staff aura: " + ex.Message);
			}
		}
		float num = Mathf.Min(Time.deltaTime, 0.05f);
		if (!(num <= 0f))
		{
			Holder();
			Vector3 position = tip.position;
			if (!init || (position - lastAnchor).sqrMagnitude > 2.25f)
			{
				Hang(position);
			}
			lastAnchor = position;
			if (phase == Phase.Hang)
			{
				StepHang(num, position);
			}
			else
			{
				StepThrow(num, position);
			}
			Show(position, num);
			float time = Time.time;
			for (int i = 0; i < ticks.Count; i++)
			{
				ticks[i](time);
			}
			Flight(position, num);
		}
	}

	private void Hang(Vector3 anchor)
	{
		sk = anchor + Vector3.down * 0.23833333f;
		sko = sk;
		Chain(anchor);
		init = true;
	}

	private void StepHang(float dt, Vector3 anchor)
	{
		float num = 0.23833333f;
		Vector3 vector = Physics.gravity * 1.8f;
		int num2 = 3;
		float num3 = dt / (float)num2;
		for (int i = 0; i < num2; i++)
		{
			Vector3 vector2 = (sk - sko) * 0.965f;
			float num4 = 3.5f * num3;
			float magnitude = vector2.magnitude;
			if (magnitude > num4)
			{
				vector2 *= num4 / magnitude;
			}
			sko = sk;
			sk += vector2 + vector * (num3 * num3);
			Vector3 vector3 = sk - anchor;
			float magnitude2 = vector3.magnitude;
			if (magnitude2 > num)
			{
				Vector3 vector4 = vector3 / magnitude2;
				sk = anchor + vector4 * num;
				Vector3 vector5 = sk - sko;
				float num5 = Vector3.Dot(vector5, vector4);
				if (num5 > 0f)
				{
					sko = sk - (vector5 - vector4 * num5);
				}
			}
			Vector3 vector6 = sk - anchor;
			float num6 = 0f - vector6.y;
			float num7 = num * 0.26f;
			if (num6 < num7)
			{
				Vector3 vector7 = new Vector3(vector6.x, 0f, vector6.z);
				float magnitude3 = vector7.magnitude;
				Vector3 vector8 = ((magnitude3 > 0.0001f) ? (vector7 / magnitude3) : Vector3.forward);
				Vector3 vector9 = anchor + Vector3.down * num7 + vector8 * Mathf.Sqrt(Mathf.Max(0f, num * num - num7 * num7));
				sko = Vector3.Lerp(sko, sk, 0.5f) + (vector9 - sk);
				sk = vector9;
			}
			Collide();
		}
		Chain(anchor);
	}

	private void Collide()
	{
		float num = 0.16f;
		if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(sk, out var height) && sk.y < height + num)
		{
			sk.y = height + num;
			sko = Vector3.Lerp(sko, sk, 0.85f);
		}
	}

	private void Chain(Vector3 anchor)
	{
		float magnitude = (sk - anchor).magnitude;
		float num = ((magnitude < 0.23833333f) ? Mathf.Sqrt(0.375f * Mathf.Max(magnitude, 0.02f) * (0.23833333f - magnitude)) : 0f);
		for (int i = 0; i <= 6; i++)
		{
			float num2 = (float)i / 6f;
			p[i] = Vector3.Lerp(anchor, sk, num2) + Vector3.down * (num * 4f * num2 * (1f - num2));
		}
	}

	internal void Throw(Vector3 direction, float maxRange)
	{
		if (built && phase == Phase.Hang)
		{
			head = sk;
			throwDir = direction.normalized;
			range = maxRange;
			flown = 0f;
			phase = Phase.Out;
			spin = 0f;
		}
	}

	private void StepThrow(float dt, Vector3 anchor)
	{
		Vector3 arg = head;
		if (phase == Phase.Out)
		{
			float num = speedOut * dt;
			Vector3 arg2 = head + throwDir * num;
			flown += num;
			bool num2 = ThrowStep != null && ThrowStep(arg, arg2);
			head = arg2;
			if (num2 || flown >= range)
			{
				phase = Phase.Back;
				if (ThrowBack != null)
				{
					ThrowBack(head);
				}
			}
		}
		else
		{
			Vector3 vector = anchor + Vector3.down * 0.02f - head;
			float num3 = speedBack * dt;
			if (vector.magnitude <= num3 + 0.3f)
			{
				phase = Phase.Hang;
				init = false;
				Hang(anchor);
				return;
			}
			head += vector.normalized * num3;
		}
		spin += dt * 540f;
		sk = head;
		sko = head;
		float num4 = ((phase == Phase.Out) ? 0.04f : 0.12f);
		for (int i = 0; i <= 6; i++)
		{
			float num5 = (float)i / 6f;
			p[i] = Vector3.Lerp(anchor, head, num5) + Vector3.down * (num4 * Mathf.Sin(MathF.PI * num5));
		}
	}

	private void Show(Vector3 anchor, float dt)
	{
		Vector3 vector = sk - anchor;
		Vector3 vector2 = ((vector.sqrMagnitude > 1E-08f) ? vector.normalized : Vector3.down);
		for (int i = 0; i < 6; i++)
		{
			chain.SetPosition(i, p[i]);
		}
		chain.SetPosition(6, sk + vector2 * 0.09f);
		trophy.position = sk;
		Vector3 vector3 = Vector3.ProjectOnPlane((owner != null) ? (-owner.transform.forward) : (-transform.forward), vector2);
		if (vector3.sqrMagnitude < 0.0001f)
		{
			vector3 = Vector3.ProjectOnPlane(transform.right, vector2);
		}
		if (vector3.sqrMagnitude < 0.0001f)
		{
			vector3 = Vector3.right;
		}
		Quaternion quaternion = Quaternion.LookRotation(vector3.normalized, -vector2);
		if (phase != Phase.Hang)
		{
			quaternion = Quaternion.AngleAxis(spin, vector2) * quaternion;
			trophy.rotation = quaternion;
			faceInit = false;
		}
		else if (!faceInit)
		{
			trophy.rotation = quaternion;
			faceInit = true;
		}
		else
		{
			trophy.rotation = Quaternion.Slerp(trophy.rotation, quaternion, 1f - Mathf.Exp(-5f * dt));
		}
	}

	private void Flight(Vector3 anchor, float dt)
	{
		if (Kind != "storm")
		{
			return;
		}
		bool flag = phase != Phase.Hang;
		if (flightSparks != null)
		{
			ParticleSystem.EmissionModule emission = flightSparks.emission;
			emission.rateOverTime = (flag ? 220f : 0f);
		}
		if ((lamp != null) & flag)
		{
			lamp.range = lampRange * 1.8f;
			lamp.intensity = lampBase * 2.4f;
		}
		else if (lamp != null)
		{
			lamp.range = lampRange;
			lamp.intensity = lampBase;
		}
		if (boltOuter == null || boltCore == null)
		{
			return;
		}
		boltOuter.enabled = flag;
		boltCore.enabled = flag;
		if (!flag)
		{
			return;
		}
		Vector3 vector = p[6] + Vector3.up * 0f;
		Vector3 lhs = vector - anchor;
		float magnitude = lhs.magnitude;
		if (!(magnitude < 0.05f))
		{
			lhs /= magnitude;
			Vector3 vector2 = Vector3.Cross(lhs, Vector3.up);
			if (vector2.sqrMagnitude < 0.0001f)
			{
				vector2 = Vector3.right;
			}
			vector2.Normalize();
			Vector3 vector3 = Vector3.Cross(lhs, vector2);
			float num = Mathf.Floor(Time.time * 30f) * 7.31f;
			float num2 = Mathf.Clamp(magnitude * 0.16f, 0.08f, 0.5f);
			int positionCount = boltOuter.positionCount;
			for (int i = 0; i < positionCount; i++)
			{
				float num3 = (float)i / (float)(positionCount - 1);
				float num4 = Mathf.Sin(MathF.PI * num3);
				float num5 = (Mathf.PerlinNoise(num + (float)i * 1.7f, 0.3f) - 0.5f) * 2f;
				float num6 = (Mathf.PerlinNoise(num + 40f + (float)i * 1.3f, 1.9f) - 0.5f) * 2f;
				Vector3 position = Vector3.Lerp(anchor, vector, num3) + (vector2 * num5 + vector3 * num6) * (num2 * num4);
				boltOuter.SetPosition(i, position);
				boltCore.SetPosition(i, position);
			}
		}
	}
}
