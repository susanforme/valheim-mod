using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class MireWraith : MonoBehaviour
{
	private sealed class Lance
	{
		internal Vector3 At;

		internal float Strike;

		internal LineRenderer Ring;

		internal LineRenderer Fill;

		internal bool Struck;
	}

	[HarmonyPatch(typeof(Character), "UpdateFlying")]
	internal static class FlightPatch
	{
		private static bool Prefix(Character __instance)
		{
			foreach (MireWraith item in Active)
			{
				if (item != null && item.character == __instance)
				{
					return !item.Scripted;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class AiPatch
	{
		private static bool Prefix(MonsterAI __instance, ref bool __result)
		{
			foreach (MireWraith item in Active)
			{
				if (!(item == null) && !(item.ai != __instance) && item.Scripted)
				{
					__result = true;
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	internal static class DamagePatch
	{
		private static void Postfix(Character __instance, HitData hit)
		{
			try
			{
				foreach (MireWraith item in Active)
				{
					if (item != null && item.character == __instance)
					{
						item.Damaged(hit);
						break;
					}
				}
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung wraith (damage): " + ex.Message);
			}
		}
	}

	internal const int Normal = 0;

	internal const int Vanish = 1;

	internal const int Away = 2;

	internal const int Charge = 3;

	internal const int Dash = 4;

	internal const int Recover = 5;

	internal const int Phantom = 6;

	internal const int Pop = 7;

	internal const int Hail = 8;

	internal const int Wail = 9;

	internal const int Sky = 10;

	internal const int Copies = 15;

	private const string SeedKey = "tw_seed";

	private const string WailAngleKey = "tw_w0";

	private const string WailSignKey = "tw_ws";

	private const string PhaseKey = "tw_ph";

	private const string TimeKey = "tw_t";

	private const string FromKey = "tw_from";

	private const string ToKey = "tw_to";

	private const string CentreKey = "tw_c";

	private const string RealKey = "tw_real";

	private const string MaskKey = "tw_mask";

	private const string DecoyRpc = "tw_decoy";

	private const float VanishTime = 0.6f;

	private const float AwayTime = 0.9f;

	private const float ChargeTime = 1.3f;

	private const float RecoverTime = 0.9f;

	private const float PopTime = 0.7f;

	private const float PhantomTime = 25f;

	private const float DashSpeed = 30f;

	private const float DashFrom = 12f;

	private const float DashPast = 3f;

	private const float DashRadius = 1.15f;

	private const float DashDamagePierce = 35f;

	private const float DashDamageSpirit = 55f;

	private const float DashPush = 70f;

	private const float HealPerPhantom = 0.02f;

	private const int HailLances = 9;

	private const float HailWind = 0.9f;

	private const float HailSpread = 2.7f;

	private const float HailWarn = 1f;

	private const float HailRadius = 6f;

	private const float HailBlast = 2.4f;

	private const float HailSpirit = 45f;

	private const float HailPierce = 15f;

	private const float HailLinger = 1f;

	private const float HailTick = 0.33f;

	private const float HailLingerShare = 0.35f;

	private const float WailWind = 0.9f;

	private const float WailTime = 5f;

	private const float WailSpeed = 55f;

	private const float WailHalf = 28f;

	private const float WailRange = 9f;

	private const float WailTick = 0.3f;

	private const float WailFrost = 20f;

	private const float SkyRise = 1.1f;

	private const float SkyHold = 5f;

	private const float SkyDown = 1.2f;

	private const float SkyCall = 1f;

	internal const float FrontYaw = 0f;

	private const float Hover = 0.35f;

	internal static GameObject PhantomPrefab;

	private Character character;

	private MonsterAI ai;

	private ZNetView nview;

	private Rigidbody body;

	private CapsuleCollider capsule;

	private Transform bodyRoot;

	private Renderer bodyRenderer;

	private Material material;

	private DonorRig donor;

	private ZSyncAnimation zanim;

	private float modelBottom;

	private float modelScale = 1f;

	private float alpha = 0.92f;

	private float lean;

	private float stretch = 1f;

	private Color tint = WraithLook.Normal;

	private float nextHide;

	private int seenPhase = -1;

	private LineRenderer telegraph;

	private float pRaise;

	private float pWide;

	private float pBack;

	private float pLean;

	private float nextAfterimage;

	private int phase;

	private float phaseStart;

	private float nextDash = -1f;

	private float nextPhantom = -1f;

	private float nextHail;

	private float nextWail;

	private float nextAny;

	private float nextSky;

	private int hailDone;

	private int hailSpiked;

	private float wailNextTick;

	private Vector3 dashFrom;

	private Vector3 dashTo;

	private Vector3 dashDir;

	private Vector3 dashLast;

	private float dashLength;

	private float dashTravelled;

	private readonly HashSet<Character> struck = new HashSet<Character>();

	private int realIndex;

	private int mask;

	private Vector3 ringCentre;

	private float skyHeight;

	private bool skyCalled;

	private readonly List<KeyValuePair<float, Action>> later = new List<KeyValuePair<float, Action>>();

	private static readonly List<MireWraith> Active = new List<MireWraith>();

	private static readonly FieldInfo currentVelocity = AccessTools.Field(typeof(Character), "m_currentVel");

	private static readonly int SolidMask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");

	private static readonly int CharacterMask = LayerMask.GetMask("character", "character_net", "character_ghost");

	private readonly List<Lance> lances = new List<Lance>();

	private long lancesFor;

	private GameObject breath;

	private readonly List<WraithDecoy> decoys = new List<WraithDecoy>();

	private long builtFor;

	private float wailAngle;

	private int wailSign = 1;

	internal bool Scripted => phase != 0;

	private void Awake()
	{
		character = GetComponent<Character>();
		ai = GetComponent<MonsterAI>();
		nview = GetComponent<ZNetView>();
		body = GetComponent<Rigidbody>();
		capsule = GetComponent<CapsuleCollider>();
		donor = GetComponent<DonorRig>();
		zanim = GetComponent<ZSyncAnimation>();
		Animator componentInChildren = GetComponentInChildren<Animator>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}
		SizeLikeAnElite();
		BuildBody();
		HideVanilla();
		if (nview != null && nview.IsValid())
		{
			nview.Register<int>("tw_decoy", RpcDecoy);
			Vfx.RegisterFx(nview);
		}
		Active.Add(this);
	}

	private void SizeLikeAnElite()
	{
		float num = Mathf.Max(0.01f, transform.lossyScale.y);
		float num2 = 2.4f;
		float num3 = 0.5f;
		Vector3 vector = new Vector3(0f, 1.2f, 0f);
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("Draugr_Elite") : null);
		CapsuleCollider capsuleCollider = ((gameObject != null) ? gameObject.GetComponent<CapsuleCollider>() : null);
		if (capsuleCollider != null)
		{
			float y = gameObject.transform.lossyScale.y;
			num2 = capsuleCollider.height * y;
			num3 = capsuleCollider.radius * y;
			vector = capsuleCollider.center * y;
		}
		if (donor != null)
		{
			num2 = donor.Stand;
			vector = new Vector3(0f, num2 / 2f, 0f);
		}
		if (capsule != null)
		{
			capsule.direction = 1;
			capsule.height = num2 / num;
			capsule.radius = num3 / num;
			capsule.center = vector / num;
			modelBottom = capsule.center.y - capsule.height / 2f;
			modelScale = capsule.height / 2f * 1f;
		}
		else
		{
			modelBottom = 0f;
			modelScale = num2 / num / 2f;
		}
	}

	private void BuildBody()
	{
		if (donor != null)
		{
			bodyRenderer = donor.Skin;
			bodyRenderer.shadowCastingMode = ShadowCastingMode.Off;
			bodyRenderer.receiveShadows = false;
			material = bodyRenderer.material;
			return;
		}
		Mesh mesh = Models.Mesh("ghost");
		GameObject gameObject = new GameObject(Host.Id("TD_WraithBody"));
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, modelBottom, 0f);
		gameObject.transform.localScale = Vector3.one * modelScale;
		gameObject.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
		bodyRoot = gameObject.transform;
		if (!(mesh == null))
		{
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			bodyRenderer = gameObject.AddComponent<MeshRenderer>();
			bodyRenderer.shadowCastingMode = ShadowCastingMode.Off;
			bodyRenderer.receiveShadows = false;
			material = WraithLook.NewMaterial();
			bodyRenderer.sharedMaterial = material;
		}
	}

	private void HideVanilla()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer != bodyRenderer && !(renderer is LineRenderer) && renderer.enabled)
			{
				renderer.enabled = false;
			}
		}
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid() || character == null)
		{
			return;
		}
		ZDO zDO = nview.GetZDO();
		int num = zDO.GetInt("tw_ph");
		if (Time.time > nextHide)
		{
			nextHide = Time.time + 2f;
			HideVanilla();
		}
		bool flag = character.IsDead();
		if (num != seenPhase)
		{
			OnPhaseSeen(num);
			seenPhase = num;
		}
		bool flag2 = !flag && num == 6;
		if (character.m_hideHud != flag2)
		{
			character.m_hideHud = flag2;
			if (flag2 && EnemyHud.instance != null)
			{
				EnemyHud.instance.RemoveCharacterHud(character);
			}
		}
		Look(flag ? (-1) : num, Age(zDO));
		Phantoms(zDO, (!flag) ? num : 0);
		Telegraph(zDO, num);
		HailLook(zDO, num);
		WailLook(zDO, num);
		SkyLook(num);
	}

	private void FixedUpdate()
	{
		if (!(nview == null) && nview.IsValid() && !(character == null) && nview.IsOwner())
		{
			RunLater();
			Think();
		}
	}

	private void After(float seconds, Action what)
	{
		later.Add(new KeyValuePair<float, Action>(Time.time + seconds, what));
	}

	private void RunLater()
	{
		for (int num = later.Count - 1; num >= 0; num--)
		{
			if (!(Time.time < later[num].Key))
			{
				Action value = later[num].Value;
				later.RemoveAt(num);
				try
				{
					value();
				}
				catch (Exception ex)
				{
					Host.Log.LogWarning("IT dung wraith (later): " + ex.Message);
				}
			}
		}
	}

	private static float Age(ZDO zdo)
	{
		long num = zdo.GetLong("tw_t", 0L);
		if (num == 0L || ZNet.instance == null)
		{
			return 0f;
		}
		return (float)((double)(ZNet.instance.GetTime().Ticks - num) / 10000000.0);
	}

	private void Play(string trigger)
	{
		if (!(zanim == null) && !(nview == null) && nview.IsValid() && nview.IsOwner())
		{
			zanim.SetTrigger(trigger);
		}
	}

	private void Look(int ph, float age)
	{
		float b = 0.92f;
		float num = 10f;
		Color b2 = WraithLook.Normal;
		float b3 = 0f;
		float b4 = 1f;
		float num6;
		switch (ph)
		{
		case -1:
			b = 0f;
			num = 5f;
			break;
		case 0:
			if (character.InAttack())
			{
				b3 = 12f;
				b4 = 1.18f;
			}
			break;
		case 1:
		case 2:
			num6 = 0f;
			goto IL_009f;
		case 7:
			num6 = 0.92f;
			goto IL_009f;
		case 3:
		{
			float num5 = Mathf.Clamp01(age / 1.3f);
			b = 0.95f;
			b2 = Color.Lerp(WraithLook.Normal, WraithLook.Glow, num5 * num5);
			b3 = -16f * num5;
			b4 = 1f + 0.18f * num5;
			num = 8f;
			break;
		}
		case 4:
			b = 1f;
			b2 = WraithLook.Glow;
			b4 = 1.4f;
			num = 30f;
			break;
		case 8:
		{
			float num4 = Mathf.Clamp01(age / 0.9f);
			b = 0.95f;
			b2 = Color.Lerp(WraithLook.Normal, WraithLook.Glow, num4);
			b3 = -12f * num4;
			b4 = 1f + 0.12f * num4;
			num = 8f;
			break;
		}
		case 9:
		{
			float num3 = Mathf.Clamp01(age / 0.9f);
			b = 0.95f;
			b2 = Color.Lerp(WraithLook.Normal, WraithLook.Frost, num3);
			b3 = 8f * num3;
			b4 = 1f + 0.12f * num3;
			num = 8f;
			break;
		}
		case 10:
		{
			float num2 = Mathf.Clamp01(age / 1.1f);
			b = 0.95f;
			b2 = Color.Lerp(WraithLook.Normal, WraithLook.Glow, 0.6f * num2);
			num = 8f;
			break;
		}
		case 6:
			{
				b = (0.5f + 0.08f * Mathf.Sin(Time.time * 2.4f)) * Mathf.Clamp01(age / 0.4f);
				b2 = WraithLook.Blue;
				num = 40f;
				break;
			}
			IL_009f:
			b = num6;
			num = 7f;
			break;
		}
		float t = 1f - Mathf.Exp((0f - num) * Time.deltaTime);
		alpha = Mathf.Lerp(alpha, b, t);
		tint = Color.Lerp(tint, b2, t);
		lean = Mathf.Lerp(lean, b3, t);
		stretch = Mathf.Lerp(stretch, b4, t);
		if (!(bodyRenderer == null))
		{
			bodyRenderer.enabled = alpha > 0.02f;
			Color color = tint;
			color.a = alpha;
			material.color = color;
			if (donor != null)
			{
				PoseArms(ph, age);
				return;
			}
			float num7 = 0.07f * Mathf.Sin(Time.time * 1.7f);
			bodyRoot.localPosition = new Vector3(0f, modelBottom + num7, 0f);
			bodyRoot.localRotation = Quaternion.Euler(lean, 0f, 0f) * Quaternion.Euler(0f, 0f, 0f);
			bodyRoot.localScale = new Vector3(modelScale / Mathf.Sqrt(stretch), modelScale / Mathf.Sqrt(stretch), modelScale * stretch);
		}
	}

	private void PoseArms(int ph, float age)
	{
		float b = 0f;
		float b2 = 0f;
		float b3 = 0f;
		float b4 = 0f;
		switch (ph)
		{
		case 3:
		{
			float num3 = Mathf.Clamp01(age / 1.3f);
			b3 = 0.85f * num3;
			b4 = 0.7f * num3;
			break;
		}
		case 4:
			b3 = 1f;
			b4 = 1f;
			break;
		case 8:
		{
			float num2 = Mathf.SmoothStep(0f, 1f, age / 0.9f);
			b = ((age > 4.6f) ? 0f : num2);
			break;
		}
		case 9:
		{
			float num = Mathf.SmoothStep(0f, 1f, age / 0.9f);
			b2 = 0.9f * num;
			b = 0.4f * num;
			break;
		}
		case 10:
			b = Mathf.SmoothStep(0f, 1f, age / 0.6f);
			break;
		case 6:
			b2 = 0.3f;
			break;
		}
		float t = 1f - Mathf.Exp(-9f * Time.deltaTime);
		pRaise = Mathf.Lerp(pRaise, b, t);
		pWide = Mathf.Lerp(pWide, b2, t);
		pBack = Mathf.Lerp(pBack, b3, t);
		pLean = Mathf.Lerp(pLean, b4, t);
		donor.Turn("r_arm1", new Vector3(-115f * pRaise + 75f * pBack, 0f, 80f * pWide), 1f);
		donor.Turn("l_arm1", new Vector3(-115f * pRaise + 75f * pBack, 0f, -80f * pWide), 1f);
		donor.Turn("r_arm2", new Vector3(-35f * pRaise, 0f, 0f), 1f);
		donor.Turn("l_arm2", new Vector3(-35f * pRaise, 0f, 0f), 1f);
		donor.Turn("spine2", new Vector3(18f * pLean - 8f * pRaise, 0f, 0f), 1f);
		donor.Turn("head", new Vector3(-14f * pRaise, 0f, 0f), 1f);
	}

	private void OnPhaseSeen(int ph)
	{
		Vector3 position = transform.position + Vector3.up * 1.2f;
		switch (ph)
		{
		case 1:
			Fx.Play("vfx_ghost_spawn", position, Quaternion.identity, 3f, 1.4f);
			Fx.Play("sfx_ghost_idle", position, Quaternion.identity, 3f);
			break;
		case 3:
			Fx.Play("sfx_ghost_alert", position, Quaternion.identity, 4f);
			Fx.Play("sfx_frozenking_charge_start", position, Quaternion.identity, 4f, 0.8f);
			break;
		case 4:
			Fx.Play("sfx_frozenking_charge_whoosh", position, Quaternion.identity, 3f);
			break;
		case 6:
			Fx.Play("sfx_frozenking_spirit_summon", position, Quaternion.identity, 4f);
			break;
		case 8:
			Fx.Play("sfx_ghost_alert", position, Quaternion.identity, 4f);
			Fx.Play("sfx_frozenking_spirit_summon", position, Quaternion.identity, 4f, 0.8f);
			break;
		case 9:
			Fx.Play("sfx_dragon_coldbreath_start", position, Quaternion.identity, 4f, 0.9f);
			break;
		case 10:
			Fx.Play("sfx_ghost_alert", position, Quaternion.identity, 4f, 0.9f);
			Fx.Play("vfx_ghost_spawn", position, Quaternion.identity, 3f, 1.1f);
			break;
		case 2:
		case 5:
		case 7:
			break;
		}
	}

	private void SkyLook(int ph)
	{
		if (ph == 10 && !(Time.time < nextAfterimage))
		{
			nextAfterimage = Time.time + 0.7f;
			if (Player.m_localPlayer != null && Vector3.Distance(Player.m_localPlayer.transform.position, transform.position) < 45f)
			{
				Fx.Play("vfx_ghost_hit", transform.position + Vector3.up * 1f, Quaternion.identity, 2f, 0.9f);
			}
		}
	}

	private void Telegraph(ZDO zdo, int ph)
	{
		if (ph != 3 && (ph != 9 || !(Age(zdo) < 0.9f)))
		{
			if (telegraph != null)
			{
				telegraph.enabled = false;
			}
			return;
		}
		if (telegraph == null)
		{
			GameObject gameObject = new GameObject(Host.Id("TD_WraithTelegraph"));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			telegraph = gameObject.AddComponent<LineRenderer>();
			telegraph.useWorldSpace = true;
			telegraph.positionCount = 2;
			telegraph.numCapVertices = 4;
			telegraph.material = WraithLook.LineMaterial();
			telegraph.shadowCastingMode = ShadowCastingMode.Off;
		}
		Vector3 vec = zdo.GetVec3("tw_from", transform.position);
		Vector3 vec2 = zdo.GetVec3("tw_to", transform.position);
		float num = Mathf.Clamp01(Age(zdo) / ((ph == 9) ? 0.9f : 1.3f));
		telegraph.enabled = true;
		telegraph.startWidth = 0.1f + 0.3f * num;
		telegraph.endWidth = telegraph.startWidth * 0.4f;
		Color startColor = new Color(0.45f, 0.8f, 1f, 0.18f + 0.4f * num);
		telegraph.startColor = startColor;
		telegraph.endColor = new Color(startColor.r, startColor.g, startColor.b, startColor.a * 0.3f);
		telegraph.SetPosition(0, vec);
		telegraph.SetPosition(1, vec2);
	}

	private static float Ground(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 10f, SolidMask))
		{
			return p.y;
		}
		return hitInfo.point.y;
	}

	private static float FreeHeight(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 1f, Vector3.up, out var hitInfo, 20f, SolidMask))
		{
			return 20f;
		}
		return hitInfo.distance;
	}

	internal static Vector3 LanceSpot(Vector3 centre, int seed, int i)
	{
		System.Random random = new System.Random(seed * 31 + i * 7919);
		float f = (float)(random.NextDouble() * Math.PI * 2.0);
		float num = ((i < 3) ? 1.2f : 6f) * Mathf.Sqrt((float)random.NextDouble());
		Vector3 vector = centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
		vector.y = Ground(vector);
		return vector;
	}

	internal static float LanceTime(int i)
	{
		return 0.9f + (float)i * 0.3375f;
	}

	private static LineRenderer Loop(Transform parent, int segments, float width)
	{
		GameObject gameObject = new GameObject(Host.Id("TD_WraithMark"));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.loop = true;
		lineRenderer.positionCount = segments;
		lineRenderer.startWidth = width;
		lineRenderer.endWidth = width;
		lineRenderer.material = WraithLook.LineMaterial();
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.enabled = false;
		return lineRenderer;
	}

	private static void Circle(LineRenderer lr, Vector3 at, float radius)
	{
		int positionCount = lr.positionCount;
		for (int i = 0; i < positionCount; i++)
		{
			float f = (float)i * 2f * MathF.PI / (float)positionCount;
			lr.SetPosition(i, at + new Vector3(Mathf.Cos(f), 0.12f, Mathf.Sin(f)) * radius);
		}
	}

	private void HailLook(ZDO zdo, int ph)
	{
		if (ph != 8)
		{
			if (lances.Count > 0)
			{
				ClearLances();
			}
			lancesFor = 0L;
			return;
		}
		long num = zdo.GetLong("tw_t", 0L);
		if (lancesFor != num)
		{
			ClearLances();
			lancesFor = num;
			Vector3 vec = zdo.GetVec3("tw_c", transform.position);
			int seed = zdo.GetInt("tw_seed", 1);
			for (int i = 0; i < 9; i++)
			{
				Lance lance = new Lance
				{
					At = LanceSpot(vec, seed, i),
					Strike = LanceTime(i) + 1f
				};
				lance.Ring = Loop(transform, 28, 0.1f);
				lance.Fill = Loop(transform, 28, 0.08f);
				lances.Add(lance);
			}
		}
		float num2 = Age(zdo);
		foreach (Lance lance2 in lances)
		{
			float num3 = (num2 - (lance2.Strike - 1f)) / 1f;
			bool flag = num2 >= lance2.Strike && num2 < lance2.Strike + 1f;
			if (num3 < 0f || num3 >= 1f)
			{
				lance2.Fill.enabled = false;
				if (num3 >= 1f && !lance2.Struck)
				{
					lance2.Struck = true;
					Strike(lance2);
				}
				if (flag)
				{
					float num4 = 1f - (num2 - lance2.Strike) / 1f;
					Color color = new Color(0.55f, 0.85f, 1f, 0.15f + 0.5f * num4);
					lance2.Ring.enabled = true;
					lance2.Ring.startColor = color;
					lance2.Ring.endColor = color;
					Circle(lance2.Ring, lance2.At, 2.4f);
				}
				else
				{
					lance2.Ring.enabled = false;
				}
			}
			else
			{
				Color color2 = new Color(0.45f, 0.8f, 1f, 0.3f + 0.5f * num3);
				lance2.Ring.enabled = true;
				lance2.Ring.startColor = color2;
				lance2.Ring.endColor = color2;
				Circle(lance2.Ring, lance2.At, 2.4f);
				lance2.Fill.enabled = true;
				lance2.Fill.startColor = color2;
				lance2.Fill.endColor = color2;
				Circle(lance2.Fill, lance2.At, 2.4f * num3);
			}
		}
	}

	private void Strike(Lance l)
	{
		Fx.Play("sfx_frozenking_spikerain_explosion", l.At, Quaternion.identity, 3f, 0.7f);
	}

	private void ClearLances()
	{
		foreach (Lance lance in lances)
		{
			if (lance.Ring != null)
			{
				UnityEngine.Object.Destroy(lance.Ring.gameObject);
			}
			if (lance.Fill != null)
			{
				UnityEngine.Object.Destroy(lance.Fill.gameObject);
			}
		}
		lances.Clear();
	}

	internal static Vector3 WailDirection(float degrees)
	{
		float f = degrees * (MathF.PI / 180f);
		return new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
	}

	private void WailLook(ZDO zdo, int ph)
	{
		float num = ((ph == 9) ? Age(zdo) : 0f);
		if (ph != 9 || !(num >= 0.9f) || !(num < 5.9f))
		{
			if (breath != null)
			{
				UnityEngine.Object.Destroy(breath);
				breath = null;
			}
			return;
		}
		Vector3 vector = WailDirection(zdo.GetFloat("tw_w0") + (float)zdo.GetInt("tw_ws", 1) * 55f * (num - 0.9f));
		Vector3 position = transform.position + Vector3.up * 1.3f + vector * 0.9f;
		if (breath == null)
		{
			breath = Fx.Play("vfx_dragon_coldbreath", position, Quaternion.LookRotation(vector), 6f, 0.8f);
		}
		if (breath != null)
		{
			breath.transform.position = position;
			breath.transform.rotation = Quaternion.LookRotation(vector);
		}
	}

	internal static List<Vector3> Spots(Vector3 centre, int seed)
	{
		List<Vector3> list = new List<Vector3>();
		System.Random random = new System.Random(seed * 17 + 3);
		int num = 0;
		while (list.Count < 15 && num < 700)
		{
			num++;
			float f = (float)(random.NextDouble() * Math.PI * 2.0);
			float num2 = 3.5f + 9.5f * Mathf.Sqrt((float)random.NextDouble());
			Vector3 vector = centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num2;
			vector.y = Ground(vector) + 0.35f;
			bool flag = true;
			foreach (Vector3 item in list)
			{
				if ((item - vector).sqrMagnitude < 6.7599993f)
				{
					flag = false;
					break;
				}
			}
			if (flag && !Physics.CheckSphere(vector + Vector3.up * 1.2f, 0.6f, SolidMask) && (num >= 500 || !Physics.Linecast(centre + Vector3.up * 1.2f, vector + Vector3.up * 1.2f, SolidMask)))
			{
				list.Add(vector);
			}
		}
		for (int i = list.Count; i < 15; i++)
		{
			float f2 = (float)i * 2.399f;
			list.Add(centre + new Vector3(Mathf.Cos(f2), 0.35f, Mathf.Sin(f2)) * (3.5f + (float)(i % 4) * 2.2f));
		}
		return list;
	}

	private void Phantoms(ZDO zdo, int ph)
	{
		long num = zdo.GetLong("tw_t", 0L);
		if (ph != 6)
		{
			if (decoys.Count > 0)
			{
				ClearDecoys(ph == 7);
			}
			builtFor = 0L;
			return;
		}
		if (builtFor != num)
		{
			ClearDecoys(withEffect: false);
			builtFor = num;
			Vector3 vec = zdo.GetVec3("tw_c", transform.position);
			int seed = zdo.GetInt("tw_seed", 1);
			int num2 = zdo.GetInt("tw_real");
			List<Vector3> list = Spots(vec, seed);
			for (int i = 0; i < 15; i++)
			{
				if (i != num2)
				{
					WraithDecoy item = WraithDecoy.Make(this, i, list[i], vec, (capsule != null) ? (capsule.radius * transform.lossyScale.y) : 0.5f, (capsule != null) ? (capsule.height * transform.lossyScale.y) : 2.4f);
					decoys.Add(item);
				}
			}
		}
		int num3 = zdo.GetInt("tw_mask");
		foreach (WraithDecoy decoy in decoys)
		{
			if (decoy != null && (num3 & (1 << decoy.Index)) != 0 && !decoy.Gone)
			{
				decoy.Vanish();
			}
		}
	}

	private void ClearDecoys(bool withEffect)
	{
		foreach (WraithDecoy decoy in decoys)
		{
			if (!(decoy == null))
			{
				if (withEffect && !decoy.Gone)
				{
					decoy.Vanish();
				}
				else
				{
					decoy.Remove();
				}
			}
		}
		decoys.Clear();
	}

	private void OnDestroy()
	{
		Active.Remove(this);
		ClearDecoys(withEffect: false);
		ClearLances();
		if (character != null)
		{
			character.m_hideHud = false;
		}
	}

	internal void PhantomStruck(int index)
	{
		if (!(nview == null) && nview.IsValid())
		{
			nview.InvokeRPC("tw_decoy", index);
		}
	}

	private void RpcDecoy(long sender, int index)
	{
		if (nview.IsOwner() && phase == 6 && index >= 0 && index < 15 && index != realIndex && (mask & (1 << index)) == 0 && !character.IsDead())
		{
			mask |= 1 << index;
			nview.GetZDO().Set("tw_mask", mask);
			character.Heal(character.GetMaxHealth() * 0.02f);
		}
	}

	private void Begin(int p)
	{
		phase = p;
		phaseStart = Time.time;
		ZDO zDO = nview.GetZDO();
		zDO.Set("tw_ph", p);
		zDO.Set("tw_t", (ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 1);
		if (capsule != null)
		{
			capsule.isTrigger = p == 4;
		}
		if (p == 0 && currentVelocity != null)
		{
			currentVelocity.SetValue(character, Vector3.zero);
		}
		if (p == 0)
		{
			nextAny = Time.time + 2.5f;
		}
	}

	private Character Target()
	{
		Character character = ((ai != null) ? ai.GetTargetCreature() : null);
		if (character == null || character.IsDead())
		{
			character = Player.GetClosestPlayer(transform.position, 28f);
		}
		if (!(character != null) || character.IsDead())
		{
			return null;
		}
		return character;
	}

	private void Hold()
	{
		body.linearVelocity = Vector3.zero;
		body.angularVelocity = Vector3.zero;
		body.useGravity = false;
		if (character != null)
		{
			character.SetMoveDir(Vector3.zero);
		}
	}

	private void Think()
	{
		if (this.character.IsDead())
		{
			later.Clear();
			if (phase != 0)
			{
				phase = 0;
				nview.GetZDO().Set("tw_ph", 0);
				if (capsule != null)
				{
					capsule.isTrigger = false;
				}
			}
			return;
		}
		int num = nview.GetZDO().GetInt("tw_ph");
		if (phase == 0 && num != 0)
		{
			Begin(0);
		}
		float num2 = Time.time - phaseStart;
		Character character = Target();
		switch (phase)
		{
		case 0:
		{
			if (character == null)
			{
				break;
			}
			if (nextDash < 0f)
			{
				float time = Time.time;
				nextDash = time + 7f;
				nextHail = time + 9f;
				nextWail = time + 18f;
				nextPhantom = time + 22f;
				nextSky = time + 14f;
				nextAny = time + 2f;
			}
			if (this.character.InAttack() || Time.time < nextAny)
			{
				break;
			}
			float num3 = Vector3.Distance(transform.position, character.transform.position);
			if ((Time.time > nextPhantom && StartPhantom(character)) || (Time.time > nextSky && num3 < 30f && StartSky(character)))
			{
				break;
			}
			if (Time.time > nextWail && num3 < 8f)
			{
				StartWail(character);
				break;
			}
			if (Time.time > nextDash)
			{
				if (num3 > 3f && num3 < 32f)
				{
					Begin(1);
					break;
				}
				nextDash = Time.time + 2f;
			}
			if (Time.time > nextHail && num3 < 30f)
			{
				StartHail(character);
			}
			break;
		}
		case 1:
			Hold();
			if (num2 >= 0.6f)
			{
				if (!PlaceForDash(character))
				{
					Begin(0);
					nextDash = Time.time + 4f;
				}
				else
				{
					Begin(2);
				}
			}
			break;
		case 2:
			Hold();
			if (character != null)
			{
				FaceDirection(character.transform.position - transform.position);
			}
			if (num2 >= 0.9f)
			{
				Begin(3);
			}
			break;
		case 3:
			Hold();
			if (character != null)
			{
				if (num2 < MathF.PI * 113f / 355f)
				{
					AimDash(character);
				}
				FaceDirection(dashDir);
			}
			if (num2 >= 1.3f)
			{
				StartDash();
			}
			break;
		case 4:
			DashStep(num2);
			break;
		case 5:
			Hold();
			if (num2 >= 0.9f)
			{
				Begin(0);
			}
			break;
		case 8:
			Hold();
			if (character != null)
			{
				FaceDirection(character.transform.position - transform.position);
			}
			HailStep(num2);
			break;
		case 9:
			WailStep(num2);
			break;
		case 10:
			SkyStep(num2, character);
			break;
		case 6:
			Hold();
			FaceDirection(ringCentre - transform.position);
			if (num2 >= 25f)
			{
				EndPhantom();
			}
			break;
		case 7:
			Hold();
			if (num2 >= 0.7f)
			{
				Begin(0);
				nextPhantom = Time.time + UnityEngine.Random.Range(35f, 45f);
				nextDash = Math.Min(nextDash, Time.time + 6f);
			}
			break;
		}
	}

	private void FaceDirection(Vector3 dir)
	{
		dir.y = 0f;
		if (!(dir.sqrMagnitude < 0.01f))
		{
			Quaternion b = Quaternion.LookRotation(dir.normalized, Vector3.up);
			SetRotation(Quaternion.Slerp(transform.rotation, b, 0.2f));
		}
	}

	private void SetRotation(Quaternion q)
	{
		transform.rotation = q;
		if (body != null)
		{
			body.rotation = q;
		}
	}

	private bool PlaceForDash(Character target)
	{
		if (target == null)
		{
			return false;
		}
		Vector3 vector = target.transform.position + Vector3.up * 0.35f;
		float num = UnityEngine.Random.Range(0f, 360f);
		for (int i = 0; i < 12; i++)
		{
			float f = (num + (float)i * 30f) * (MathF.PI / 180f);
			Vector3 vector2 = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 origin = vector + Vector3.up * 1f;
			if (!Physics.SphereCast(origin, 0.7f, vector2, out var hitInfo, 12.7f, SolidMask) && !Physics.SphereCast(origin, 0.7f, -vector2, out hitInfo, 3.7f, SolidMask))
			{
				Vector3 position = vector + vector2 * 12f;
				body.position = position;
				transform.position = position;
				Hold();
				dashFrom = position;
				AimDash(target);
				return true;
			}
		}
		return false;
	}

	private void AimDash(Character target)
	{
		Vector3 vector = target.transform.position + Vector3.up * 0.35f;
		Vector3 vector2 = vector - transform.position;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.01f)
		{
			vector2 = transform.forward;
		}
		dashDir = vector2.normalized;
		dashFrom = transform.position;
		dashTo = new Vector3(vector.x, dashFrom.y, vector.z) + dashDir * 3f;
		ZDO zDO = nview.GetZDO();
		zDO.Set("tw_from", dashFrom);
		zDO.Set("tw_to", dashTo);
	}

	private void StartDash()
	{
		dashFrom = transform.position;
		dashLength = Vector3.Distance(dashFrom, dashTo);
		dashDir = (dashTo - dashFrom).normalized;
		dashTravelled = 0f;
		dashLast = transform.position;
		struck.Clear();
		Begin(4);
		Play("attack");
	}

	private void DashStep(float t)
	{
		body.useGravity = false;
		body.angularVelocity = Vector3.zero;
		body.linearVelocity = dashDir * 30f;
		SetRotation(Quaternion.LookRotation((new Vector3(dashDir.x, 0f, dashDir.z).sqrMagnitude > 0.01f) ? new Vector3(dashDir.x, 0f, dashDir.z) : transform.forward, Vector3.up));
		Vector3 position = transform.position;
		Strike(dashLast, position);
		dashTravelled += (position - dashLast).magnitude;
		dashLast = position;
		if (Time.time >= nextAfterimage)
		{
			nextAfterimage = Time.time + 0.07f;
			Vfx.Everywhere(nview, "vfx_ghost_spawn", position + Vector3.up * 1f, 0.55f);
		}
		if (dashTravelled >= dashLength || t > dashLength / 30f + 0.6f)
		{
			Hold();
			nextDash = Time.time + UnityEngine.Random.Range(12f, 16f);
			Begin(5);
		}
	}

	private void Strike(Vector3 from, Vector3 to)
	{
		Collider[] array = Physics.OverlapCapsule(from, to, 1.15f, CharacterMask);
		for (int i = 0; i < array.Length; i++)
		{
			Character componentInParent = array[i].GetComponentInParent<Character>();
			if (!(componentInParent == null) && !(componentInParent == character) && !componentInParent.IsDead() && BaseAI.IsEnemy(character, componentInParent) && struck.Add(componentInParent))
			{
				HitData hitData = new HitData();
				hitData.m_damage.m_pierce = 35f;
				hitData.m_damage.m_spirit = 55f;
				hitData.m_point = componentInParent.GetCenterPoint();
				hitData.m_dir = dashDir;
				hitData.m_pushForce = 70f;
				hitData.m_staggerMultiplier = 1f;
				hitData.m_dodgeable = true;
				hitData.m_blockable = false;
				hitData.SetAttacker(character);
				componentInParent.Damage(hitData);
			}
		}
	}

	private void StartHail(Character target)
	{
		nextHail = Time.time + UnityEngine.Random.Range(10f, 14f);
		ZDO zDO = nview.GetZDO();
		Vector3 position = target.transform.position;
		zDO.Set("tw_c", position);
		zDO.Set("tw_seed", UnityEngine.Random.Range(1, 100000));
		hailDone = 0;
		hailSpiked = 0;
		Hold();
		Begin(8);
	}

	private float DropSpike(Vector3 spot)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("projectile_spikes_frozenking") : null);
		float num = Mathf.Clamp(FreeHeight(spot) - 0.6f, 3f, 13f);
		float result = (-8f + Mathf.Sqrt(64f + 30f * num)) / 15f;
		if (gameObject == null)
		{
			return result;
		}
		Vector3 position = spot + Vector3.up * num;
		Vector3 vector = Vector3.down * 8f;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, position, Quaternion.LookRotation(vector));
		HitData hitData = new HitData
		{
			m_blockable = false,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		hitData.SetAttacker(character);
		Projectile component = gameObject2.GetComponent<Projectile>();
		if (component != null)
		{
			component.Setup(character, vector, -1f, hitData, null, null);
		}
		return result;
	}

	private void HailStep(float t)
	{
		ZDO zDO = nview.GetZDO();
		Vector3 vec = zDO.GetVec3("tw_c", transform.position);
		int seed = zDO.GetInt("tw_seed", 1);
		for (int i = 0; i < 9; i++)
		{
			float num = LanceTime(i) + 1f;
			Vector3 vector = LanceSpot(vec, seed, i);
			if ((hailSpiked & (1 << i)) == 0)
			{
				float num2 = Mathf.Clamp(FreeHeight(vector) - 0.6f, 3f, 13f);
				float num3 = (-8f + Mathf.Sqrt(64f + 30f * num2)) / 15f;
				if (t >= num - num3)
				{
					hailSpiked |= 1 << i;
					DropSpike(vector);
				}
			}
			if ((hailDone & (1 << i)) != 0 || t < num)
			{
				continue;
			}
			hailDone |= 1 << i;
			Blast(vector, 2.4f, 45f, 15f, 0f, 40f);
			for (float num4 = 0.33f; num4 <= 1.01f; num4 += 0.33f)
			{
				Vector3 at = vector;
				After(num4, () =>
				{
					Blast(at, 2.4f, 15.75f, 5.25f, 0f, 6f);
				});
			}
		}
		if (t >= 5.9f)
		{
			Begin(5);
		}
	}

	private void Blast(Vector3 at, float radius, float spirit, float pierce, float frost, float push)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					HitData hitData = new HitData();
					hitData.m_damage.m_spirit = spirit;
					hitData.m_damage.m_pierce = pierce;
					hitData.m_damage.m_frost = frost;
					hitData.m_point = allPlayer.GetCenterPoint();
					hitData.m_dir = ((new Vector3(vector.x, 0f, vector.z).sqrMagnitude > 0.001f) ? new Vector3(vector.x, 0f, vector.z).normalized : transform.forward);
					hitData.m_pushForce = push;
					hitData.m_staggerMultiplier = 1f;
					hitData.m_dodgeable = true;
					hitData.m_blockable = false;
					hitData.SetAttacker(character);
					allPlayer.Damage(hitData);
				}
			}
		}
	}

	private void StartWail(Character target)
	{
		nextWail = Time.time + UnityEngine.Random.Range(20f, 26f);
		Vector3 vector = target.transform.position - transform.position;
		vector.y = 0f;
		wailAngle = Mathf.Atan2(vector.z, vector.x) * 57.29578f;
		wailSign = ((!(UnityEngine.Random.value < 0.5f)) ? 1 : (-1));
		wailNextTick = 0f;
		ZDO zDO = nview.GetZDO();
		zDO.Set("tw_w0", wailAngle);
		zDO.Set("tw_ws", wailSign);
		zDO.Set("tw_from", transform.position);
		zDO.Set("tw_to", transform.position + WailDirection(wailAngle) * 9f);
		Hold();
		Begin(9);
	}

	private void WailStep(float t)
	{
		Hold();
		Vector3 vector = WailDirection(wailAngle + (float)wailSign * 55f * Mathf.Max(0f, t - 0.9f));
		SetRotation(Quaternion.LookRotation(vector, Vector3.up));
		if (t >= 5.9f)
		{
			Begin(5);
		}
		else
		{
			if (t < 0.9f || Time.time < wailNextTick)
			{
				return;
			}
			wailNextTick = Time.time + 0.3f;
			foreach (Player allPlayer in Player.GetAllPlayers())
			{
				if (allPlayer == null || allPlayer.IsDead() || !BaseAI.IsEnemy(character, allPlayer))
				{
					continue;
				}
				Vector3 vector2 = allPlayer.transform.position - transform.position;
				if (!(Mathf.Abs(vector2.y) > 3f))
				{
					Vector3 to = new Vector3(vector2.x, 0f, vector2.z);
					if (!(to.magnitude > 9f) && !(Vector3.Angle(vector, to) > 28f))
					{
						HitData hitData = new HitData();
						hitData.m_damage.m_frost = 20f;
						hitData.m_point = allPlayer.GetCenterPoint();
						hitData.m_dir = to.normalized;
						hitData.m_pushForce = 8f;
						hitData.m_staggerMultiplier = 0f;
						hitData.m_dodgeable = true;
						hitData.m_blockable = false;
						hitData.SetAttacker(character);
						allPlayer.Damage(hitData);
					}
				}
			}
		}
	}

	private bool StartSky(Character target)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab(Vfx.SkeletonSword) == null)
		{
			nextSky = Time.time + 60f;
			return false;
		}
		float num = FreeHeight(target.transform.position);
		if (num < 7.5f)
		{
			nextSky = Time.time + 12f;
			return false;
		}
		int num2 = 0;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (allCharacter != null && !allCharacter.IsDead() && allCharacter.name.StartsWith(Host.Id("TD_Skeleton"), StringComparison.Ordinal) && Vector3.Distance(allCharacter.transform.position, target.transform.position) < 60f)
			{
				num2++;
			}
		}
		if (num2 >= 4)
		{
			nextSky = Time.time + 10f;
			return false;
		}
		skyHeight = Mathf.Min(UnityEngine.Random.Range(10f, 15f), num - 1.6f);
		skyCalled = false;
		nextSky = Time.time + UnityEngine.Random.Range(34f, 44f);
		Hold();
		Begin(10);
		return true;
	}

	private void SkyStep(float t, Character target)
	{
		body.useGravity = false;
		body.angularVelocity = Vector3.zero;
		Vector3 vector = ((target != null) ? target.transform.position : transform.position);
		if (t < 6.1f)
		{
			Vector3 vector2 = new Vector3(vector.x, vector.y + skyHeight, vector.z) - transform.position;
			float num = Mathf.Min(14f, vector2.magnitude * 3f + 1f);
			body.linearVelocity = ((vector2.sqrMagnitude > 0.05f) ? (vector2.normalized * num) : Vector3.zero);
			if (target != null)
			{
				FaceDirection(vector - transform.position);
			}
			if (!skyCalled && t >= 1f)
			{
				skyCalled = true;
				CallSkeletons(target);
				Play("attack");
			}
			return;
		}
		Vector3 vector3 = transform.position - new Vector3(vector.x, transform.position.y, vector.z);
		vector3.y = 0f;
		if (vector3.sqrMagnitude < 0.5f)
		{
			vector3 = -((target != null) ? target.transform.forward : transform.forward);
		}
		Vector3 vector4 = vector + vector3.normalized * 3.5f + Vector3.up * 1.25f - transform.position;
		if (vector4.magnitude < 1.4f || t > 8.1f)
		{
			Hold();
			Begin(5);
			return;
		}
		body.linearVelocity = vector4.normalized * Mathf.Min(16f, vector4.magnitude / 1.2f * 1.4f + 3f);
		if (target != null)
		{
			FaceDirection(vector - transform.position);
		}
	}

	private void CallSkeletons(Character target)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || target == null)
		{
			return;
		}
		string[] array = new string[5]
		{
			Vfx.SkeletonSword,
			Vfx.SkeletonSword,
			Vfx.SkeletonSword,
			Vfx.SkeletonArcher,
			Vfx.SkeletonArcher
		};
		float num = UnityEngine.Random.Range(0f, 360f);
		int num2 = 0;
		for (int i = 0; i < array.Length; i++)
		{
			GameObject prefab = instance.GetPrefab(array[i]);
			if (prefab == null)
			{
				continue;
			}
			Vector3 vector = target.transform.position;
			bool flag = false;
			for (int j = 0; j < 8; j++)
			{
				if (flag)
				{
					break;
				}
				float f = (num + (float)i * 72f + (float)j * 25f) * (MathF.PI / 180f);
				float num3 = ((array[i] == Vfx.SkeletonArcher) ? UnityEngine.Random.Range(6f, 9f) : UnityEngine.Random.Range(3.5f, 6f));
				vector = target.transform.position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num3;
				vector.y = Ground(vector) + 0.2f;
				if (!Physics.CheckSphere(vector + Vector3.up * 1f, 0.5f, SolidMask))
				{
					flag = true;
				}
			}
			if (flag)
			{
				UnityEngine.Object.Instantiate(prefab, vector, Quaternion.LookRotation(target.transform.position - vector));
				Vfx.Everywhere(nview, "vfx_ghost_spawn", vector + Vector3.up * 0.8f);
				num2++;
			}
		}
		Host.Log.LogInfo("IT dung wraith: " + num2 + " skeleton(s) called down.");
	}

	private bool StartPhantom(Character target)
	{
		Vector3 position = target.transform.position;
		int num = UnityEngine.Random.Range(1, 100000);
		realIndex = UnityEngine.Random.Range(0, 15);
		mask = 0;
		ringCentre = position + Vector3.up * 0.35f;
		List<Vector3> list = Spots(position, num);
		ZDO zDO = nview.GetZDO();
		zDO.Set("tw_c", position);
		zDO.Set("tw_seed", num);
		zDO.Set("tw_real", realIndex);
		zDO.Set("tw_mask", 0);
		Vector3 position2 = list[realIndex];
		body.position = position2;
		transform.position = position2;
		Hold();
		Begin(6);
		return true;
	}

	private void EndPhantom()
	{
		Hold();
		Begin(7);
	}

	internal void Damaged(HitData hit)
	{
		if (!(nview == null) && nview.IsValid() && nview.IsOwner() && phase == 6 && !(Time.time - phaseStart < 0.7f))
		{
			Character character = hit?.GetAttacker();
			if (!(character == null) && character.IsPlayer() && !(hit.GetTotalDamage() < 0.5f))
			{
				EndPhantom();
			}
		}
	}

	internal static string SpawnAhead(Player player, int level)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(Items.Wraith) : null);
		if (gameObject == null || player == null)
		{
			return "The Mire Wraith is not made (the game's Wraith or its trophy is missing).";
		}
		level = Mathf.Clamp(level, 1, 4);
		Vector3 vector = player.transform.position + player.transform.forward * 14f;
		vector.y = ((ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(vector, out var height, 50)) ? (height + 1.6f) : (player.transform.position.y + 1.6f));
		Character component = UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.LookRotation(-player.transform.forward)).GetComponent<Character>();
		if (component == null)
		{
			return "Spawned, but it has no Character.";
		}
		int num = Difficulty.BossStars(level);
		if (num > 0)
		{
			component.SetLevel(num + 1);
		}
		Difficulty.Empower(component, Difficulty.BossPower(level));
		return "The Mire Wraith (level " + level + ", " + num + " star(s), power x" + Difficulty.BossPower(level).ToString("0.00") + ", health " + component.GetMaxHealth().ToString("0") + ") is 14 m ahead.";
	}
}
