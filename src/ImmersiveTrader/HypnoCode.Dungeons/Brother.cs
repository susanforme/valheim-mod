using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public abstract class Brother : MonoBehaviour
{
	[HarmonyPatch(typeof(Character), "UpdateMotion")]
	internal static class MotionPatch
	{
		private static bool Prefix(Character __instance)
		{
			foreach (Brother item in Active)
			{
				if (item != null && item.character == __instance)
				{
					return !item.SkipMotion;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(CharacterAnimEvent), "Hit")]
	internal static class HitEventPatch
	{
		private static void Postfix(CharacterAnimEvent __instance)
		{
			NoteHit(__instance);
		}
	}

	[HarmonyPatch(typeof(CharacterAnimEvent), "OnAttackTrigger")]
	internal static class AttackEventPatch
	{
		private static void Postfix(CharacterAnimEvent __instance)
		{
			NoteHit(__instance);
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class AiPatch
	{
		private static bool Prefix(MonsterAI __instance, ref bool __result)
		{
			foreach (Brother item in Active)
			{
				if (!(item == null) && !(item.character == null) && !(item.character.gameObject != __instance.gameObject))
				{
					__result = true;
					return false;
				}
			}
			return true;
		}
	}

	internal const int Idle = 0;

	internal const int Wind = 1;

	internal const int Swing = 2;

	internal const int Rite = 7;

	internal const int Stagger = 8;

	internal const int Recover = 9;

	internal const float RiteSide = 10f;

	internal const float RiteHeal = 0.02f;

	internal const float RiteHealEvery = 3f;

	internal const float RiteBelow = 0.3f;

	internal const float StaggerTime = 2f;

	internal const float FrontYaw = 0f;

	internal static readonly List<Brother> Active = new List<Brother>();

	protected const string PhaseKey = "br_ph";

	protected const string TimeKey = "br_t";

	protected const string GroupKey = "br_g";

	protected const string CentreKey = "br_c";

	protected const string IndexKey = "br_i";

	protected const string DoneKey = "br_done";

	protected const string AimKey = "br_a";

	protected const string AimBKey = "br_b";

	protected const string RiteRpc = "br_rite";

	protected const string StunRpc = "br_stun";

	protected Character character;

	internal ZNetView nview;

	protected Rigidbody body;

	protected CapsuleCollider capsule;

	private Transform bodyRoot;

	private Renderer bodyRenderer;

	private Material material;

	private float modelBottom;

	private float modelScale = 1f;

	private float height = 2f;

	private Light glow;

	private LimbRig rig;

	protected DonorRig donor;

	protected ZSyncAnimation zanim;

	internal bool animHit;

	private float walkPhase;

	private float pLL;

	private float pLR;

	private float pAL;

	private float pAR;

	private float pBl;

	private float lean;

	private float squash = 1f;

	private float sink;

	private float nextHide;

	private LineRenderer beam;

	private LineRenderer spark;

	protected int phase;

	protected float phaseStart;

	protected Character target;

	private float stuckTime;

	private float sidestepUntil;

	private float lastCheck;

	private Vector3 lastPos;

	private Vector3 sidestepDir;

	protected static readonly int SolidMask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");

	private static readonly FieldInfo currentVelocity = AccessTools.Field(typeof(Character), "m_currentVel");

	protected float rigDrop;

	protected float nextClaw;

	private readonly List<KeyValuePair<float, Action>> later = new List<KeyValuePair<float, Action>>();

	private readonly List<GameObject> links = new List<GameObject>();

	private float errorAt;

	private static readonly Dictionary<int, float> riteStarted = new Dictionary<int, float>();

	private float nextRiteAnim;

	internal abstract string MeshName { get; }

	internal abstract float HeightFactor { get; }

	internal abstract float Radius { get; }

	internal abstract Color GlowColor { get; }

	internal virtual float TargetHeight => MidHeight() * HeightFactor;

	internal virtual bool Quadruped => false;

	internal virtual float WalkAmplitude => 26f;

	internal virtual bool HasRite => true;

	internal virtual float ClawRange => 2.3f;

	internal virtual float ClawHalfAngle => 55f;

	internal virtual float ClawWind => 0.5f;

	internal virtual float ClawGap => 1.7f;

	internal virtual float ClawSlash => 38f;

	internal virtual bool SkipMotion => false;

	protected virtual string ClawTrigger => "attack";

	protected virtual float ClawTimeout => 1.7f;

	protected virtual float ClawRecover => 0.9f;

	protected virtual string RiteTrigger => null;

	internal int Group
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return 0;
			}
			return nview.GetZDO().GetInt("br_g");
		}
	}

	internal bool Alive
	{
		get
		{
			if (character != null)
			{
				return !character.IsDead();
			}
			return false;
		}
	}

	internal Character Self => character;

	internal int Phase => phase;

	protected virtual int WeaponArm()
	{
		if (((nview.GetZDO().GetLong("br_t", 0L) / 10000000) & 1) != 0L)
		{
			return 3;
		}
		return 2;
	}

	protected virtual void KindPose(int ph, float age, ref float legL, ref float legR, ref float armL, ref float armR, ref float blade)
	{
	}

	protected virtual string KindAnim(int ph)
	{
		return null;
	}

	protected virtual void RigPose(int ph, float age)
	{
	}

	protected virtual float AnimSpeed(int ph)
	{
		return 1f;
	}

	private string AnimFor(int ph)
	{
		return ph switch
		{
			1 => ClawTrigger,
			8 => "stagger",
			7 => RiteTrigger,
			_ => KindAnim(ph),
		};
	}

	protected void Play(string trigger, float speed = 1f)
	{
		if (!(zanim == null) && !(nview == null) && nview.IsValid() && nview.IsOwner() && !string.IsNullOrEmpty(trigger))
		{
			zanim.SetSpeed(speed);
			zanim.SetTrigger(trigger);
		}
	}

	protected void After(float seconds, Action what)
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
					Host.Log.LogWarning("IT dung brother (later): " + ex.Message);
				}
			}
		}
	}

	protected Vector3 HandPoint(string bone)
	{
		if (donor != null)
		{
			int num = donor.Find(bone);
			if (num >= 0 && donor.Bones[num] != null)
			{
				return donor.Bones[num].position;
			}
		}
		return transform.position + Vector3.up * height * 0.75f + transform.forward * 0.7f;
	}

	private void Awake()
	{
		character = GetComponent<Character>();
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
		Size();
		BuildBody();
		HideVanilla();
		if (nview != null && nview.IsValid())
		{
			nview.Register<Vector3, int>("br_rite", RpcRite);
			nview.Register("br_stun", RpcStun);
			Vfx.RegisterFx(nview);
		}
		Active.Add(this);
		lastPos = transform.position;
	}

	private void OnDestroy()
	{
		Active.Remove(this);
		ClearLinks();
		if (rig != null)
		{
			rig.Destroy();
		}
		if (beam != null)
		{
			UnityEngine.Object.Destroy(beam.gameObject);
		}
		if (spark != null)
		{
			UnityEngine.Object.Destroy(spark.gameObject);
		}
	}

	private static float CapsuleHeight(string prefab, float fallback)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefab) : null);
		CapsuleCollider capsuleCollider = ((gameObject != null) ? gameObject.GetComponent<CapsuleCollider>() : null);
		if (!(capsuleCollider != null))
		{
			return fallback;
		}
		return capsuleCollider.height * gameObject.transform.lossyScale.y;
	}

	internal static float MidHeight()
	{
		return (CapsuleHeight("Goblin", 1.7f) + CapsuleHeight("Draugr_Elite", 2.4f)) / 2f;
	}

	private void Size()
	{
		float num = Mathf.Max(0.01f, transform.lossyScale.y);
		height = ((donor != null) ? donor.Stand : TargetHeight);
		if (capsule != null)
		{
			capsule.direction = 1;
			capsule.height = height / num;
			capsule.radius = Radius / num;
			capsule.center = new Vector3(0f, height / num / 2f, 0f);
			modelBottom = 0f;
		}
		modelScale = height / num / 2f;
	}

	private void BuildBody()
	{
		if (donor != null)
		{
			bodyRenderer = donor.Skin;
			GameObject gameObject = new GameObject(Host.Id("TD_BrotherGlow"));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, height * 0.6f, 0f);
			glow = gameObject.AddComponent<Light>();
			glow.type = LightType.Point;
			glow.color = GlowColor;
			glow.range = 6f;
			glow.intensity = 0f;
			glow.shadows = LightShadows.None;
			return;
		}
		Mesh mesh = Models.Mesh(MeshName);
		GameObject gameObject2 = new GameObject(Host.Id("TD_BrotherBody"));
		gameObject2.transform.SetParent(transform, worldPositionStays: false);
		gameObject2.transform.localScale = Vector3.one * modelScale;
		gameObject2.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
		bodyRoot = gameObject2.transform;
		GameObject gameObject3 = new GameObject(Host.Id("TD_BrotherGlow"));
		gameObject3.transform.SetParent(transform, worldPositionStays: false);
		gameObject3.transform.localPosition = new Vector3(0f, height * 0.6f, 0f);
		glow = gameObject3.AddComponent<Light>();
		glow.type = LightType.Point;
		glow.color = GlowColor;
		glow.range = 6f;
		glow.intensity = 0f;
		glow.shadows = LightShadows.None;
		if (!(mesh == null))
		{
			rig = LimbRig.Make(MeshName, mesh);
			gameObject2.AddComponent<MeshFilter>().sharedMesh = ((rig != null) ? rig.Mesh : mesh);
			bodyRenderer = gameObject2.AddComponent<MeshRenderer>();
			material = BrotherLook.NewMaterial(MeshName);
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

	internal void SetGroup(int group, Vector3 centre)
	{
		if (!(nview == null) && nview.IsValid())
		{
			nview.GetZDO().Set("br_g", group);
			nview.GetZDO().Set("br_c", centre);
		}
	}

	private void Update()
	{
		if (!(nview == null) && nview.IsValid() && !(character == null))
		{
			ZDO zDO = nview.GetZDO();
			int ph = (character.IsDead() ? (-1) : zDO.GetInt("br_ph"));
			float age = Age(zDO);
			if (Time.time > nextHide)
			{
				nextHide = Time.time + 2f;
				HideVanilla();
			}
			Look(ph, age);
			Beams(zDO, ph);
			KindEffects(ph, age);
		}
	}

	protected static float Age(ZDO zdo)
	{
		long num = zdo.GetLong("br_t", 0L);
		if (num == 0L || ZNet.instance == null)
		{
			return 0f;
		}
		return (float)((double)(ZNet.instance.GetTime().Ticks - num) / 10000000.0);
	}

	protected virtual void KindLook(int ph, float age, ref float leanTo, ref float squashTo, ref float sinkTo, ref float glowTo)
	{
	}

	protected virtual void KindEffects(int ph, float age)
	{
	}

	protected virtual bool Invisible(int ph)
	{
		return false;
	}

	private void Look(int ph, float age)
	{
		if (bodyRenderer == null)
		{
			return;
		}
		float leanTo = 0f;
		float squashTo = 1f;
		float sinkTo = 0f;
		float glowTo = 0f;
		Vector3 velocity = character.GetVelocity();
		velocity.y = 0f;
		float magnitude = velocity.magnitude;
		float f = Time.time * (4.5f + magnitude * 1.6f);
		float num = ((ph == 0) ? (Mathf.Abs(Mathf.Sin(f)) * Mathf.Clamp01(magnitude / 4f) * 0.09f) : 0f);
		if (magnitude > 0.5f && ph == 0)
		{
			leanTo = 5f;
		}
		switch (ph)
		{
		case -1:
			sinkTo = 0.4f;
			squashTo = 0.9f;
			break;
		case 1:
			leanTo = 22f * Mathf.Clamp01(age / ClawWind);
			squashTo = 1f - 0.08f * Mathf.Clamp01(age / ClawWind);
			break;
		case 2:
			leanTo = -8f;
			break;
		case 7:
			glowTo = 1.2f;
			squashTo = 1f + 0.04f * Mathf.Sin(Time.time * 6f);
			break;
		case 8:
			leanTo = -22f;
			squashTo = 0.92f;
			break;
		default:
			KindLook(ph, age, ref leanTo, ref squashTo, ref sinkTo, ref glowTo);
			break;
		}
		float t = 1f - Mathf.Exp(-12f * Time.deltaTime);
		lean = Mathf.Lerp(lean, leanTo, t);
		squash = Mathf.Lerp(squash, squashTo, t);
		sink = Mathf.Lerp(sink, sinkTo, t);
		if (rig != null)
		{
			PoseLimbs(ph, age, (ph == 0) ? magnitude : 0f);
		}
		bool flag = Invisible(ph) || sink > height * 0.9f;
		bodyRenderer.enabled = !flag;
		if (donor != null)
		{
			RigPose(ph, age);
			donor.Offset = new Vector3(0f, 0f - sink - rigDrop, 0f);
			if (glow != null)
			{
				glow.intensity = Mathf.Lerp(glow.intensity, glowTo, t);
			}
			return;
		}
		bodyRoot.localPosition = new Vector3(0f, modelBottom + num - sink, 0f);
		bodyRoot.localRotation = Quaternion.Euler(lean, 0f, 0f) * Quaternion.Euler(0f, 0f, 0f);
		bodyRoot.localScale = new Vector3(modelScale, modelScale * squash, modelScale);
		if (glow != null)
		{
			glow.intensity = Mathf.Lerp(glow.intensity, glowTo, t);
		}
	}

	private void PoseLimbs(int ph, float age, float speed)
	{
		walkPhase += speed * Time.deltaTime * 1.5f;
		float num = Mathf.Clamp01(speed / 4f) * WalkAmplitude;
		float num2 = Mathf.Sin(walkPhase);
		float legL = num * num2;
		float legR = (0f - num) * num2;
		float blade = 0f;
		float armL;
		float armR;
		if (Quadruped)
		{
			armL = (0f - num) * num2;
			armR = num * num2;
		}
		else
		{
			armL = -0.7f * num * num2;
			armR = 0.7f * num * num2;
		}
		float num3;
		float num4;
		switch (ph)
		{
		case 2:
			num3 = Mathf.Lerp(-28f, 0f, Mathf.Clamp01(age / 0.35f));
			goto IL_00f2;
		case 1:
			num3 = 105f * Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.1f, ClawWind));
			goto IL_00f2;
		case 7:
			armL = 62f + 8f * Mathf.Sin(Time.time * 5f);
			armR = armL;
			break;
		case 8:
			armL = -20f;
			armR = -20f;
			break;
		default:
			KindPose(ph, age, ref legL, ref legR, ref armL, ref armR, ref blade);
			break;
		case -1:
		case 0:
			break;
			IL_00f2:
			num4 = num3;
			if (WeaponArm() == 2)
			{
				armL = num4;
			}
			else
			{
				armR = num4;
			}
			break;
		}
		float t = 1f - Mathf.Exp(-16f * Time.deltaTime);
		pLL = Mathf.Lerp(pLL, legL, t);
		pLR = Mathf.Lerp(pLR, legR, t);
		pAL = Mathf.Lerp(pAL, armL, t);
		pAR = Mathf.Lerp(pAR, armR, t);
		pBl = Mathf.Lerp(pBl, blade, t);
		rig.Pose(pLL, pLR, pAL, pAR, pBl);
	}

	private void ClearLinks()
	{
		foreach (GameObject link in links)
		{
			if (link != null)
			{
				UnityEngine.Object.Destroy(link);
			}
		}
		links.Clear();
	}

	private void Beams(ZDO zdo, int ph)
	{
		Brother brother = null;
		if (ph == 7)
		{
			brother = NextInRite();
		}
		if (brother == null || brother.nview == null || brother == this)
		{
			ClearLinks();
			if (beam != null)
			{
				beam.enabled = false;
			}
			if (spark != null)
			{
				spark.enabled = false;
			}
			return;
		}
		if (links.Count == 0)
		{
			for (int i = 0; i < 4; i++)
			{
				GameObject gameObject = Vfx.Visual("staff_greenroots_projectile", transform.position, 1.3f);
				if (gameObject != null)
				{
					links.Add(gameObject);
				}
			}
			if (links.Count == 0)
			{
				if (beam == null)
				{
					beam = BrotherLook.Line(Host.Id("TD_RiteBeam"), 0.16f);
					spark = BrotherLook.Line(Host.Id("TD_RiteSpark"), 0.42f);
				}
				Vector3 position = transform.position + Vector3.up * height * 0.65f;
				Vector3 position2 = brother.transform.position + Vector3.up * height * 0.65f;
				beam.enabled = true;
				beam.SetPosition(0, position);
				beam.SetPosition(1, position2);
				return;
			}
		}
		Vector3 vector = transform.position + Vector3.up * height * 0.65f;
		Vector3 vector2 = brother.transform.position + Vector3.up * height * 0.65f;
		Vector3 forward = vector2 - vector;
		for (int j = 0; j < links.Count; j++)
		{
			GameObject gameObject2 = links[j];
			if (!(gameObject2 == null))
			{
				float num = Mathf.Repeat(Time.time * 0.7f + (float)j / (float)links.Count, 1f);
				gameObject2.transform.position = Vector3.Lerp(vector, vector2, num) + Vector3.up * (Mathf.Sin(num * MathF.PI) * 0.9f);
				if (forward.sqrMagnitude > 0.01f)
				{
					gameObject2.transform.rotation = Quaternion.LookRotation(forward);
				}
			}
		}
	}

	private Brother NextInRite()
	{
		int num = Group;
		List<Brother> list = new List<Brother>();
		foreach (Brother item in Active)
		{
			if (item != null && item.Alive && item.Group == num && item.nview != null && item.nview.IsValid() && item.nview.GetZDO().GetInt("br_ph") == 7)
			{
				list.Add(item);
			}
		}
		if (list.Count < 2)
		{
			return null;
		}
		list.Sort((Brother x, Brother y) => x.nview.GetZDO().m_uid.GetHashCode().CompareTo(y.nview.GetZDO().m_uid.GetHashCode()));
		int num2 = list.IndexOf(this);
		if (num2 < 0)
		{
			return null;
		}
		Brother result = list[(num2 + 1) % list.Count];
		if (list.Count == 2 && num2 == 1)
		{
			return null;
		}
		return result;
	}

	protected void Begin(int p)
	{
		phase = p;
		phaseStart = Time.time;
		animHit = false;
		ZDO zDO = nview.GetZDO();
		zDO.Set("br_ph", p);
		zDO.Set("br_t", (ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 1);
		if (donor != null)
		{
			string text = AnimFor(p);
			if (text != null)
			{
				Play(text, AnimSpeed(p));
			}
			else if (p == 0 && zanim != null)
			{
				zanim.SetSpeed(1f);
			}
		}
		if (p == 0 && currentVelocity != null)
		{
			currentVelocity.SetValue(character, Vector3.zero);
		}
		if (p == 0 || p == 7 || p == 8 || p == 9)
		{
			Restore();
		}
	}

	protected void Restore()
	{
		if (capsule != null)
		{
			capsule.enabled = true;
			capsule.isTrigger = false;
		}
		if (body != null)
		{
			body.useGravity = true;
		}
	}

	private void FixedUpdate()
	{
		if (nview == null || !nview.IsValid() || character == null || !nview.IsOwner())
		{
			return;
		}
		try
		{
			Tick();
		}
		catch (Exception ex)
		{
			if (Time.time > errorAt)
			{
				errorAt = Time.time + 5f;
				Host.Log.LogWarning("IT dung brother " + name + ": " + ex);
			}
		}
	}

	protected virtual void Hold()
	{
		if (character != null)
		{
			character.SetMoveDir(Vector3.zero);
		}
	}

	private void Tick()
	{
		if (character.IsDead())
		{
			later.Clear();
			return;
		}
		if (later.Count > 0)
		{
			RunLater();
		}
		int num = nview.GetZDO().GetInt("br_ph");
		if (phase == 0 && num != 0 && num != 7 && num != 8)
		{
			Begin(0);
		}
		float num2 = Time.time - phaseStart;
		switch (phase)
		{
		case 0:
			IdleThink();
			break;
		case 1:
		{
			Hold();
			if (target != null)
			{
				Face(target.transform.position - transform.position);
			}
			bool num3;
			if (!(donor != null))
			{
				num3 = num2 >= ClawWind;
			}
			else
			{
				if (animHit && num2 >= 0.15f)
				{
					goto IL_0123;
				}
				num3 = num2 >= ClawTimeout;
			}
			if (!num3)
			{
				break;
			}
			goto IL_0123;
		}
		case 2:
			Hold();
			if (num2 >= ((donor != null) ? ClawRecover : 0.35f))
			{
				Begin(0);
			}
			break;
		case 9:
			Hold();
			if (num2 >= 0.9f)
			{
				Begin(0);
			}
			break;
		case 7:
			RiteStep(num2);
			break;
		case 8:
			Hold();
			if (num2 >= 2f)
			{
				Begin(0);
			}
			break;
		default:
			{
				if (!KindPhase(phase, num2))
				{
					Begin(0);
				}
				break;
			}
			IL_0123:
			Claw(ClawRange, ClawHalfAngle, ClawSlash, 0f, 12f);
			nextClaw = Time.time + ClawGap;
			Begin(2);
			break;
		}
	}

	protected virtual bool KindPhase(int ph, float t)
	{
		return false;
	}

	private void IdleThink()
	{
		target = FindTarget();
		if (target == null)
		{
			Hold();
		}
		else if (!HasRite || nview.GetZDO().GetBool("br_done") || !IsLeader() || !AnyBelow() || !TriggerRite())
		{
			float d = Vector3.Distance(transform.position, target.transform.position);
			Think(target, d);
		}
	}

	protected virtual void Think(Character t, float d)
	{
		if (d <= ClawRange * 0.8f || (d <= ClawRange + 0.4f && Time.time >= nextClaw))
		{
			Hold();
			Face(t.transform.position - transform.position);
			if (Time.time >= nextClaw && !(d > ClawRange + 0.4f))
			{
				Begin(1);
			}
		}
		else
		{
			Walk(t.transform.position, ClawRange * 0.7f);
		}
	}

	private Character FindTarget()
	{
		Player result = null;
		float num = 38f;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead())
			{
				float num2 = Vector3.Distance(allPlayer.transform.position, transform.position);
				if (target != null && allPlayer == target && num2 < 45f)
				{
					num2 -= 5f;
				}
				if (num2 < num)
				{
					num = num2;
					result = allPlayer;
				}
			}
		}
		return result;
	}

	protected void Walk(Vector3 to, float stopAt, bool run = true)
	{
		Vector3 vector = to - transform.position;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (magnitude <= stopAt)
		{
			character.SetMoveDir(Vector3.zero);
			return;
		}
		Vector3 vector2 = vector / magnitude;
		if (Time.time - lastCheck > 1f)
		{
			float magnitude2 = (transform.position - lastPos).magnitude;
			lastCheck = Time.time;
			lastPos = transform.position;
			if (magnitude2 < 0.35f)
			{
				stuckTime++;
				if (stuckTime >= 2f)
				{
					sidestepUntil = Time.time + 1.2f;
					sidestepDir = Quaternion.Euler(0f, (UnityEngine.Random.value < 0.5f) ? 70f : (-70f), 0f) * vector2;
					stuckTime = 0f;
				}
			}
			else
			{
				stuckTime = 0f;
			}
		}
		if (Time.time < sidestepUntil)
		{
			vector2 = sidestepDir;
		}
		character.SetMoveDir(vector2);
		character.SetRun(run);
		Face(vector2);
	}

	protected void Face(Vector3 dir)
	{
		dir.y = 0f;
		if (!(dir.sqrMagnitude < 0.01f))
		{
			Quaternion b = Quaternion.LookRotation(dir.normalized, Vector3.up);
			Quaternion rotation = Quaternion.Slerp(transform.rotation, b, 0.25f);
			transform.rotation = rotation;
			if (body != null)
			{
				body.rotation = rotation;
			}
		}
	}

	protected static float Ground(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 12f, SolidMask))
		{
			return p.y;
		}
		return hitInfo.point.y;
	}

	protected void Launch(string prefabName, Vector3 from, Vector3 aim, Vector3 aimVelocity, float speed, HitData hit)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung: " + prefabName + " is not in the game, nothing is shot.");
			return;
		}
		float num = Mathf.Clamp(Vector3.Distance(from, aim) / speed, 0.25f, 2.2f);
		aim += aimVelocity * num;
		Projectile component = gameObject.GetComponent<Projectile>();
		float num2 = ((component != null) ? component.m_gravity : 0f);
		Vector3 vector = aim - from;
		Vector3 vector2 = new Vector3(vector.x / num, vector.y / num + 0.5f * num2 * num, vector.z / num);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, from, Quaternion.LookRotation(vector2));
		hit.SetAttacker(character);
		Projectile component2 = gameObject2.GetComponent<Projectile>();
		if (component2 != null)
		{
			component2.Setup(character, vector2, -1f, hit, null, null);
		}
	}

	protected void Claw(float range, float halfAngle, float slash, float pierce, float push, float blunt = 0f)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer == null || allPlayer.IsDead() || !BaseAI.IsEnemy(character, allPlayer))
			{
				continue;
			}
			Vector3 vector = allPlayer.transform.position - transform.position;
			if (!(Mathf.Abs(vector.y) > 2.5f))
			{
				Vector3 vector2 = new Vector3(vector.x, 0f, vector.z);
				if (!(vector2.magnitude > range) && (!(halfAngle < 179f) || !(Vector3.Angle(transform.forward, vector2) > halfAngle)))
				{
					Hurt(allPlayer, slash, pierce, blunt, 0f, 0f, push, vector2);
				}
			}
		}
	}

	protected void Burst(Vector3 at, float radius, float slash, float blunt, float push)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					Hurt(allPlayer, slash, 0f, blunt, 0f, 0f, push, new Vector3(vector.x, 0f, vector.z));
				}
			}
		}
	}

	protected void BurstElement(Vector3 at, float radius, float fire, float lightning, float push)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					HitData hitData = new HitData();
					hitData.m_damage.m_fire = fire;
					hitData.m_damage.m_lightning = lightning;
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

	protected void Hurt(Character victim, float slash, float pierce, float blunt, float poison, float spirit, float push, Vector3 dir)
	{
		HitData hitData = new HitData();
		hitData.m_damage.m_slash = slash;
		hitData.m_damage.m_pierce = pierce;
		hitData.m_damage.m_blunt = blunt;
		hitData.m_damage.m_poison = poison;
		hitData.m_damage.m_spirit = spirit;
		hitData.m_point = victim.GetCenterPoint();
		hitData.m_dir = ((dir.sqrMagnitude > 0.001f) ? dir.normalized : transform.forward);
		hitData.m_pushForce = push;
		hitData.m_staggerMultiplier = 1f;
		hitData.m_dodgeable = true;
		hitData.m_blockable = true;
		hitData.SetAttacker(character);
		victim.Damage(hitData);
	}

	private bool IsLeader()
	{
		int num = Group;
		Brother brother = null;
		int num2 = int.MaxValue;
		foreach (Brother item in Active)
		{
			if (!(item == null) && item.Alive && item.Group == num && !(item.nview == null) && item.nview.IsValid())
			{
				int hashCode = item.nview.GetZDO().m_uid.GetHashCode();
				if (hashCode < num2)
				{
					num2 = hashCode;
					brother = item;
				}
			}
		}
		return brother == this;
	}

	private bool AnyBelow()
	{
		int num = Group;
		foreach (Brother item in Active)
		{
			if (item != null && item.Alive && item.Group == num && item.Self.GetHealthPercentage() < 0.3f)
			{
				return true;
			}
		}
		return false;
	}

	private bool TriggerRite()
	{
		int num = Group;
		if (riteStarted.TryGetValue(num, out var value) && Time.time - value < 5f)
		{
			return false;
		}
		riteStarted[num] = Time.time;
		List<Brother> list = new List<Brother>();
		foreach (Brother item in Active)
		{
			if (item != null && item.Alive && item.Group == num)
			{
				list.Add(item);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		Vector3 vec = nview.GetZDO().GetVec3("br_c", Vector3.zero);
		if (vec == Vector3.zero)
		{
			foreach (Brother item2 in list)
			{
				vec += item2.transform.position;
			}
			vec /= (float)list.Count;
		}
		vec.y = Ground(vec);
		list.Sort((Brother x, Brother y) => x.nview.GetZDO().m_uid.GetHashCode().CompareTo(y.nview.GetZDO().m_uid.GetHashCode()));
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			list[num2].nview.InvokeRPC("br_rite", vec, num2 * 100 + list.Count);
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(BogObelisk.PrefabName) : null);
		if (gameObject != null)
		{
			BogObelisk component = UnityEngine.Object.Instantiate(gameObject, vec, Quaternion.identity).GetComponent<BogObelisk>();
			if (component != null)
			{
				component.Init(num);
			}
		}
		else
		{
			Host.Log.LogWarning("IT dung: no obelisk prefab, the rite has no obelisk.");
		}
		Host.Log.LogInfo("IT dung brothers: the rite begins (group " + num + ", " + list.Count + " brother(s)).");
		return true;
	}

	private void RpcRite(long sender, Vector3 centre, int slot)
	{
		if (nview.IsOwner() && !character.IsDead() && !nview.GetZDO().GetBool("br_done"))
		{
			int num = slot % 100;
			int num2 = slot / 100;
			ZDO zDO = nview.GetZDO();
			zDO.Set("br_done", value: true);
			zDO.Set("br_c", centre);
			zDO.Set("br_i", num2 * 100 + num);
			Begin(7);
		}
	}

	private void RpcStun(long sender)
	{
		if (nview.IsOwner() && !character.IsDead())
		{
			Begin(8);
		}
	}

	internal static Vector3 Corner(Vector3 centre, int index, int count)
	{
		float num;
		if (count >= 3)
		{
			num = 10f / Mathf.Sqrt(3f);
		}
		else
		{
			num = ((count == 2) ? 5f : (10f / Mathf.Sqrt(3f)));
		}
		float num2 = ((count >= 3) ? 120f : 180f);
		float f = (90f + (float)index * num2) * (MathF.PI / 180f);
		Vector3 vector = centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
		vector.y = Ground(vector);
		return vector;
	}

	private void RiteStep(float t)
	{
		ZDO zDO = nview.GetZDO();
		Vector3 vec = zDO.GetVec3("br_c", transform.position);
		int num = zDO.GetInt("br_i", 3);
		Vector3 vector = Corner(vec, num / 100, num % 100);
		Vector3 vector2 = vector - transform.position;
		vector2.y = 0f;
		if (vector2.magnitude > 0.8f && t < 8f)
		{
			Walk(vector, 0.6f);
		}
		else
		{
			Hold();
			Face(vec - transform.position);
			if (donor != null && RiteTrigger != null && Time.time >= nextRiteAnim)
			{
				nextRiteAnim = Time.time + 4.5f;
				Play(RiteTrigger);
			}
		}
		if (t > 10f && !BogObelisk.Exists(Group))
		{
			Begin(0);
		}
	}

	internal void HealBy(float fraction)
	{
		if (!(character == null) && !character.IsDead())
		{
			character.Heal(character.GetMaxHealth() * fraction);
		}
	}

	protected static List<Brother> Mates(Brother of)
	{
		List<Brother> list = new List<Brother>();
		int num = of.Group;
		foreach (Brother item in Active)
		{
			if (item != null && item != of && item.Alive && item.Group == num)
			{
				list.Add(item);
			}
		}
		return list;
	}

	internal static string SpawnTrio(Player player, int level)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || player == null)
		{
			return "Enter a world first.";
		}
		level = Mathf.Clamp(level, 1, 4);
		string[] array = new string[3]
		{
			Items.BroGhoul,
			Items.BroSeer,
			Items.BroDelver
		};
		Vector3 vector = player.transform.position + player.transform.forward * 16f;
		Vector3 right = player.transform.right;
		int num = UnityEngine.Random.Range(1, 1000000);
		int num2 = 0;
		for (int i = 0; i < 3; i++)
		{
			GameObject prefab = instance.GetPrefab(array[i]);
			if (prefab == null)
			{
				continue;
			}
			Vector3 vector2 = vector + right * ((float)(i - 1) * 5f);
			vector2.y = Ground(vector2) + 0.3f;
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector2, Quaternion.LookRotation(-player.transform.forward));
			Character component = gameObject.GetComponent<Character>();
			Brother component2 = gameObject.GetComponent<Brother>();
			if (!(component == null) && !(component2 == null))
			{
				int num3 = Difficulty.BossStars(level);
				if (num3 > 0)
				{
					component.SetLevel(num3 + 1);
				}
				Difficulty.Empower(component, Difficulty.BossPower(level));
				component2.SetGroup(num, vector);
				num2++;
			}
		}
		if (num2 != 3)
		{
			return "Only " + num2 + " of the brothers could be made (the Draugr prefab or ours is missing).";
		}
		return "The three brothers (level " + level + ", power x" + Difficulty.BossPower(level).ToString("0.00") + ") are 16 m ahead. Take one under 30 % of its health to see the rite.";
	}

	internal static void NoteHit(Component from)
	{
		Character character = ((from != null) ? from.GetComponentInParent<Character>() : null);
		if (character == null)
		{
			return;
		}
		foreach (Brother item in Active)
		{
			if (item != null && item.character == character)
			{
				item.animHit = true;
				break;
			}
		}
	}
}
