using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class CreatureSkills : MonoBehaviour
{
	private sealed class Skill
	{
		internal AttackDef Def;

		internal float Next;
	}

	internal static readonly List<CreatureSkills> Active = new List<CreatureSkills>();

	private Character character;

	private MonsterAI ai;

	private ZNetView nview;

	private ZSyncAnimation zanim;

	private Rigidbody body;

	private CapsuleCollider capsule;

	private DonorRig donor;

	private float size = 1f;

	private readonly List<Skill> skills = new List<Skill>();

	private readonly Queue<string> pending = new Queue<string>();

	internal bool Scripted;

	private Skill current;

	private float modeStart;

	private bool dashing;

	private float dashStart;

	private float dashTime;

	private Vector3 dashFrom;

	private Vector3 dashTo;

	private readonly List<Transform> orbs = new List<Transform>();

	private bool wantOrbs;

	private float orbStart = -1f;

	private float riseStart = -1f;

	private float fireStart = -1f;

	private int launched;

	private float dashArc;

	private int comboStarted;

	private bool comboWasAttacking;

	private bool comboHop;

	private float triggerAt = -1f;

	private string triggerName;

	private AnimatorOverrideController own;

	private int variantApplied;

	private CreatureEntry entry;

	private const string VariantKey = "td_variant";

	private static readonly FieldInfo weaponTimer = AccessTools.Field(typeof(MonsterAI), "m_updateWeaponTimer");

	private float Height
	{
		get
		{
			if (!(donor != null))
			{
				return 1.95f * size;
			}
			return donor.Stand;
		}
	}

	private bool Owner
	{
		get
		{
			if (nview != null && nview.IsValid())
			{
				return nview.IsOwner();
			}
			return false;
		}
	}

	private AttackDef Of(string type)
	{
		return skills.FirstOrDefault((Skill x) => x.Def.Type == type)?.Def;
	}

	private static float P(AttackDef d, string key, float fallback)
	{
		if (d == null || d.Params == null || !d.Params.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}

	private void Awake()
	{
		character = GetComponent<Character>();
		ai = GetComponent<MonsterAI>();
		nview = GetComponent<ZNetView>();
		zanim = GetComponent<ZSyncAnimation>();
		body = GetComponent<Rigidbody>();
		capsule = GetComponent<CapsuleCollider>();
		donor = GetComponent<DonorRig>();
		if (!Creatures.Registered.TryGetValue(name.Replace("(Clone)", ""), out entry) || entry.Def == null)
		{
			return;
		}
		if (entry.Def.Rig != null)
		{
			size = entry.Def.Rig.Scale;
		}
		foreach (AttackDef attack in entry.Attacks)
		{
			if (attack.Type == "Leap" || attack.Type == "Charge" || attack.Type == "Combo" || attack.Type == "Ram" || attack.Type == "Storm" || attack.Type == "Shards")
			{
				skills.Add(new Skill
				{
					Def = attack,
					Next = Time.time + attack.Cooldown * 0.5f
				});
			}
		}
		Animator componentInChildren = GetComponentInChildren<Animator>(includeInactive: true);
		AnimatorOverrideController animatorOverrideController = ((componentInChildren != null) ? (componentInChildren.runtimeAnimatorController as AnimatorOverrideController) : null);
		if (animatorOverrideController != null)
		{
			own = new AnimatorOverrideController(animatorOverrideController.runtimeAnimatorController)
			{
				name = animatorOverrideController.name
			};
			List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
			animatorOverrideController.GetOverrides(overrides);
			own.ApplyOverrides(overrides);
			componentInChildren.runtimeAnimatorController = own;
		}
		if (nview != null && nview.IsValid())
		{
			Vfx.RegisterFx(nview);
		}
		Active.Add(this);
	}

	private void OnDestroy()
	{
		Active.Remove(this);
		ClearOrbs();
	}

	private void OnDisable()
	{
		ClearOrbs();
	}

	internal void Event(string step)
	{
		pending.Enqueue(step);
	}

	private void FixedUpdate()
	{
		if (nview == null || !nview.IsValid() || character == null || !nview.IsOwner() || character.IsDead() || skills.Count == 0)
		{
			return;
		}
		try
		{
			Tick();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung skills: " + ex);
			End();
		}
	}

	private Character Target()
	{
		if (!(ai != null))
		{
			return null;
		}
		return ai.GetTargetCreature();
	}

	private static float Flat(Vector3 v)
	{
		v.y = 0f;
		return v.magnitude;
	}

	private void Tick()
	{
		if (current == null)
		{
			Character character = Target();
			if (character == null || this.character.InAttack() || this.character.IsStaggering() || !this.character.IsOnGround())
			{
				return;
			}
			float num = Flat(character.transform.position - transform.position);
			{
				foreach (Skill skill in skills)
				{
					if (!(Time.time < skill.Next) && num >= skill.Def.AIRange * size && num <= skill.Def.Range * size)
					{
						Begin(skill);
						break;
					}
				}
				return;
			}
		}
		if (current.Def.Type == "Combo" && !comboHop)
		{
			ComboTick();
			return;
		}
		Scripted = true;
		this.character.SetMoveDir(Vector3.zero);
		if (triggerAt >= 0f && Time.time >= triggerAt)
		{
			triggerAt = -1f;
			if (zanim != null)
			{
				zanim.SetTrigger(triggerName);
			}
		}
		if (this.character.IsStaggering() || Time.time - modeStart > 9f)
		{
			End();
			return;
		}
		if (Time.time - modeStart > 1.6f && triggerAt < 0f && !dashing && !this.character.InAttack())
		{
			End();
			return;
		}
		Character character2 = Target();
		if (character2 != null && (!dashing || current.Def.Type == "Combo"))
		{
			Face(character2.transform.position - transform.position);
		}
		if (dashing)
		{
			float num2 = Mathf.Clamp01((Time.time - dashStart) / dashTime);
			MoveTo(Vector3.Lerp(dashFrom, dashTo, num2) + Vector3.up * (dashArc * Mathf.Sin(MathF.PI * num2)));
			if (num2 >= 1f && Time.time - dashStart > dashTime + 0.5f)
			{
				dashing = false;
				Restore();
			}
		}
		if (current.Def.Type == "Charge" && fireStart > 0f && character2 != null)
		{
			int num3 = (int)P(current.Def, "Balls", 8f);
			float num4 = P(current.Def, "FireLead", 0.1f);
			float num5 = P(current.Def, "FireGap", 0.2f);
			while (launched < num3 && Time.time - fireStart >= num4 + (float)launched * num5)
			{
				Vector3 position = character2.transform.position;
				position.y = Ground(position) + 0.1f;
				Throw(OrbPos(launched, Time.time), position);
				launched++;
			}
		}
	}

	private void Begin(Skill s)
	{
		current = s;
		modeStart = Time.time;
		Scripted = true;
		dashing = false;
		launched = 0;
		s.Next = Time.time + UnityEngine.Random.Range(s.Def.Cooldown * 0.9f, s.Def.Cooldown * 1.1f);
		foreach (Skill skill in skills)
		{
			if (skill != s)
			{
				skill.Next = Mathf.Max(skill.Next, Time.time + 5f);
			}
		}
		if (s.Def.Type == "Combo")
		{
			comboStarted = 0;
			comboHop = false;
			comboWasAttacking = false;
			Scripted = false;
		}
		else
		{
			StartAnimation(s);
		}
	}

	private void StartAnimation(Skill s)
	{
		int num = skills.IndexOf(s) + 1;
		bool flag = num != variantApplied && s.Def.Replaces != null;
		if (flag)
		{
			SetVariant(num);
		}
		triggerName = s.Def.Animation;
		triggerAt = Time.time + (flag ? 0.25f : 0f);
	}

	private void SetVariant(int idx)
	{
		variantApplied = idx;
		ApplyVariant(skills[idx - 1]);
		if (Owner)
		{
			nview.GetZDO().Set("td_variant", idx);
		}
	}

	private void ApplyVariant(Skill s)
	{
		if (own == null || s.Def.Replaces == null || entry == null)
		{
			return;
		}
		foreach (KeyValuePair<string, string> replace in s.Def.Replaces)
		{
			if (entry.Clips.TryGetValue(replace.Value, out var value))
			{
				own[replace.Key] = value;
			}
		}
	}

	private void ComboTick()
	{
		Character character = Target();
		AttackDef def = current.Def;
		bool flag = this.character.InAttack();
		if (flag && !comboWasAttacking)
		{
			comboStarted++;
		}
		comboWasAttacking = flag;
		if (this.character.IsStaggering() || character == null || Time.time - modeStart > 25f || Flat(character.transform.position - transform.position) > Mathf.Max(def.Range, 1f) * size * 1.7f)
		{
			End();
		}
		else if (comboStarted >= (int)P(def, "Hits", 3f) && !flag)
		{
			BeginHop();
		}
		else
		{
			if (flag)
			{
				return;
			}
			Humanoid humanoid = this.character as Humanoid;
			if (humanoid != null)
			{
				foreach (ItemDrop.ItemData allItem in humanoid.GetInventory().GetAllItems())
				{
					allItem.m_lastAttackTime = -100f;
				}
			}
			if (ai != null && weaponTimer != null)
			{
				weaponTimer.SetValue(ai, 0f);
			}
		}
	}

	private void BeginHop()
	{
		comboHop = true;
		Scripted = true;
		modeStart = Time.time;
		dashing = false;
		StartAnimation(current);
	}

	internal bool Force(string type)
	{
		if (nview == null || !nview.IsValid() || !nview.IsOwner() || current != null || character.IsDead())
		{
			return false;
		}
		Skill skill = skills.FirstOrDefault((Skill x) => string.Equals(x.Def.Type, type, StringComparison.OrdinalIgnoreCase));
		if (skill == null)
		{
			return false;
		}
		Begin(skill);
		return true;
	}

	internal string Skills()
	{
		return string.Join(", ", skills.Select((Skill s) => s.Def.Name + " (" + s.Def.Type + ", in " + Mathf.Max(0f, s.Next - Time.time).ToString("0") + " s)").ToArray());
	}

	private void End()
	{
		current = null;
		Scripted = false;
		dashing = false;
		Restore();
		comboHop = false;
		comboStarted = 0;
		comboWasAttacking = false;
		triggerAt = -1f;
		dashArc = 0f;
		if (donor != null)
		{
			donor.GroundLock = true;
		}
		if (character != null)
		{
			character.SetMoveDir(Vector3.zero);
		}
	}

	private void Restore()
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

	private void MoveTo(Vector3 p)
	{
		if (capsule != null)
		{
			capsule.isTrigger = true;
		}
		if (body != null)
		{
			body.position = p;
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
		}
		transform.position = p;
	}

	private void Face(Vector3 dir)
	{
		dir.y = 0f;
		if (!(dir.sqrMagnitude < 0.01f))
		{
			Quaternion rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 0.25f);
			transform.rotation = rotation;
			if (body != null)
			{
				body.rotation = rotation;
			}
		}
	}

	private static float Ground(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 14f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			return p.y;
		}
		return hitInfo.point.y;
	}

	private void Update()
	{
		while (pending.Count > 0)
		{
			try
			{
				Step(pending.Dequeue());
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung skills: " + ex);
			}
		}
		if (own != null && nview != null && nview.IsValid() && !Owner)
		{
			int num = nview.GetZDO().GetInt("td_variant");
			if (num != variantApplied && num > 0 && num <= skills.Count)
			{
				variantApplied = num;
				ApplyVariant(skills[num - 1]);
			}
		}
		if (character != null && (character.IsDead() || character.IsStaggering()))
		{
			ClearOrbs();
		}
		else
		{
			UpdateOrbs();
		}
	}

	private void Step(string step)
	{
		AttackDef attackDef = Of("Leap") ?? Of("Ram");
		Of("Charge");
		if (step == null)
		{
			return;
		}
		switch (step.Length)
		{
		case 4:
			switch (step[0])
			{
			case 'd':
				if (!(step == "dash"))
				{
					break;
				}
				if (donor != null)
				{
					donor.GroundLock = false;
				}
				Play(attackDef, "Dash", transform.position + Vector3.up * Height * 0.5f);
				if (Owner)
				{
					Character character = Target();
					Vector3 vector = ((character != null) ? character.transform.position : (transform.position + transform.forward * 10f * size)) - transform.position;
					vector.y = 0f;
					if (vector.sqrMagnitude < 0.01f)
					{
						vector = transform.forward;
					}
					float num = Mathf.Max(0f, vector.magnitude - P(attackDef, "StopShort", 1.2f) * size);
					vector.Normalize();
					dashFrom = transform.position;
					dashTo = dashFrom + vector * num;
					dashTo.y = Ground(dashTo);
					dashTime = Mathf.Clamp(num / Mathf.Max(1f, P(attackDef, "TravelSpeed", 44f)), P(attackDef, "MinTravel", 0.12f), P(attackDef, "MaxTravel", 0.4f));
					dashing = true;
					dashStart = Time.time;
					dashArc = 0f;
					transform.rotation = Quaternion.LookRotation(vector, Vector3.up);
				}
				break;
			case 'l':
				if (!(step == "land"))
				{
					break;
				}
				if (donor != null)
				{
					donor.GroundLock = true;
				}
				if (Owner && Of("Combo") != null)
				{
					if (dashing)
					{
						MoveTo(dashTo);
					}
					dashing = false;
					dashArc = 0f;
					Restore();
				}
				break;
			case 'c':
			{
				if (!(step == "call"))
				{
					break;
				}
				AttackDef attackDef3 = Of("Storm");
				if (attackDef3 == null)
				{
					break;
				}
				if (attackDef3.Vfx != null && attackDef3.Vfx.TryGetValue("Call", out var value))
				{
					string[] array = value;
					for (int i = 0; i < array.Length; i++)
					{
						Fx.Play(array[i], transform.position + Vector3.up * Height * 0.55f, Quaternion.identity, P(attackDef3, "CallSeconds", 2.6f), P(attackDef3, "CallScale", 2.4f) * size);
					}
				}
				Fx.Shake(transform.position, 45f, 0.3f);
				if (Owner)
				{
					StartCoroutine(Storm(attackDef3));
				}
				break;
			}
			case 's':
			{
				if (!(step == "slam"))
				{
					break;
				}
				if (donor != null)
				{
					donor.GroundLock = true;
				}
				Vector3 vector2 = transform.position + transform.forward * (P(attackDef, "StopShort", 1.2f) * size);
				vector2.y = Ground(vector2) + 0.05f;
				Play(attackDef, "Slam", vector2);
				Fx.Shake(vector2, 40f, 0.35f);
				if (Owner && attackDef != null)
				{
					if (dashing)
					{
						MoveTo(dashTo);
					}
					dashing = false;
					Restore();
					Slam(attackDef, vector2);
				}
				break;
			}
			case 'o':
				if (step == "orbs")
				{
					orbStart = Time.time;
					riseStart = (fireStart = -1f);
					launched = 0;
					wantOrbs = true;
				}
				break;
			case 'r':
				if (step == "rise")
				{
					riseStart = Time.time;
				}
				break;
			case 'f':
				if (step == "fire")
				{
					fireStart = Time.time;
					launched = 0;
				}
				break;
			}
			break;
		case 3:
			switch (step[0])
			{
			case 'h':
			{
				if (!(step == "hop"))
				{
					break;
				}
				if (donor != null)
				{
					donor.GroundLock = false;
				}
				AttackDef attackDef4 = Of("Combo");
				Play(attackDef4, "Dash", transform.position + Vector3.up * Height * 0.5f);
				if (!Owner || attackDef4 == null)
				{
					break;
				}
				Character character2 = Target();
				Vector3 position = transform.position;
				Vector3 vector3 = ((character2 != null) ? (position - character2.transform.position) : (-transform.forward));
				vector3.y = 0f;
				if (vector3.sqrMagnitude < 0.01f)
				{
					vector3 = -transform.forward;
				}
				vector3.Normalize();
				Vector3 vector4 = ((character2 != null) ? character2.transform.position : position);
				float num2 = ((character2 != null) ? Flat(position - vector4) : 0f);
				float num3 = Mathf.Max(P(attackDef4, "HopDistance", 10f), num2 + 1.5f);
				int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
				Vector3 p = position;
				bool flag = false;
				float[] array2 = new float[9] { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f };
				foreach (float angle in array2)
				{
					Vector3 vector5 = vector4 + Quaternion.AngleAxis(angle, Vector3.up) * vector3 * num3;
					vector5.y = Ground(vector5);
					if (!(Mathf.Abs(vector5.y - position.y) > 4f * size))
					{
						Vector3 vector6 = vector5 - position;
						vector6.y = 0f;
						float magnitude = vector6.magnitude;
						if (!(magnitude < 0.5f) && !Physics.SphereCast(position + Vector3.up * Height * 0.4f, 0.6f * size, vector6.normalized, out var _, magnitude + 0.3f, mask))
						{
							p = vector5;
							flag = true;
							break;
						}
					}
				}
				if (!flag)
				{
					float num4 = num3 - num2;
					if (Physics.SphereCast(position + Vector3.up * Height * 0.4f, 0.6f * size, vector3, out var hitInfo2, num4 + 0.5f, mask))
					{
						num4 = Mathf.Max(0f, hitInfo2.distance - 0.7f * size);
					}
					p = position + vector3 * num4;
					p.y = Ground(p);
				}
				dashFrom = position;
				dashTo = p;
				dashTime = P(attackDef4, "HopTime", 0.55f);
				dashArc = P(attackDef4, "HopHeight", 0.45f) * size;
				dashing = true;
				dashStart = Time.time;
				break;
			}
			case 'e':
				if (step == "end")
				{
					ClearOrbs();
					if (donor != null)
					{
						donor.GroundLock = true;
					}
					if (Owner)
					{
						End();
					}
				}
				break;
			}
			break;
		case 6:
		{
			if (!(step == "shards"))
			{
				break;
			}
			AttackDef attackDef2 = Of("Shards");
			if (attackDef2 != null)
			{
				Play(attackDef2, "Call", transform.position + Vector3.up * 0.2f);
				Fx.Shake(transform.position, 50f, 0.35f);
				if (Owner)
				{
					StartCoroutine(Shower(attackDef2));
				}
			}
			break;
		}
		case 5:
			break;
		}
	}

	private void Play(AttackDef def, string set, Vector3 at)
	{
		if (def == null || def.Vfx == null || !def.Vfx.TryGetValue(set, out var value))
		{
			return;
		}
		float num = P(def, "Hue", -1f);
		string[] array = value;
		for (int i = 0; i < array.Length; i++)
		{
			GameObject gameObject = Fx.Play(array[i], at, Quaternion.identity, 6f, size);
			if (gameObject != null && num >= 0f)
			{
				Vfx.Tint(gameObject, num, set == "Slam");
			}
		}
	}

	private void MakeOrbs()
	{
		DestroyOrbs();
		AttackDef attackDef = Of("Charge");
		string[] value = null;
		if (attackDef != null && attackDef.Vfx != null)
		{
			attackDef.Vfx.TryGetValue("Orb", out value);
		}
		int num = (int)P(attackDef, "Balls", 8f);
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = ((value != null && value.Length != 0) ? Vfx.Visual(value[0], base.transform.position) : null);
			if (gameObject == null)
			{
				break;
			}
			gameObject.name = Host.Id("TD_Fragment");
			orbs.Add(gameObject.transform);
		}
		if (orbs.Count == num)
		{
			return;
		}
		Host.Log.LogWarning("IT dung skills: the fragments of " + name + " could not be made from the game's effect (" + ((value != null && value.Length != 0) ? value[0] : "none named") + ").");
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
		wantOrbs = false;
	}

	private void DestroyOrbs()
	{
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
	}

	private void ClearOrbs()
	{
		DestroyOrbs();
		wantOrbs = false;
		orbStart = (riseStart = (fireStart = -1f));
	}

	private Vector3 OrbPos(int i, float now)
	{
		AttackDef d = Of("Charge");
		float num = P(d, "CircleTime", 1.5f);
		float num2 = P(d, "RiseGap", 0.15f);
		float num3 = P(d, "RiseTime", 0.7f);
		int num4 = (int)P(d, "Balls", 8f);
		float num5 = now - orbStart;
		float num6 = 360f * Mathf.Min(num5, num) / num + Mathf.Max(0f, num5 - num) * 110f;
		float num7 = 0f;
		if (riseStart > 0f)
		{
			num7 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((now - riseStart - (float)i * num2) / num3));
		}
		float f = ((float)i * 360f / (float)num4 + num6 + num7 * 50f) * (MathF.PI / 180f);
		float num8 = Mathf.Lerp(0.42f, 0.7f, num7) * Height;
		float num9 = Mathf.Lerp(0.58f, 1.22f, num7) * Height;
		return transform.position + Vector3.up * num9 + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num8;
	}

	private void UpdateOrbs()
	{
		if (wantOrbs && orbs.Count == 0)
		{
			MakeOrbs();
		}
		if (orbs.Count == 0)
		{
			return;
		}
		AttackDef d = Of("Charge");
		float time = Time.time;
		if (time - orbStart > 10f)
		{
			ClearOrbs();
			return;
		}
		float num = P(d, "FireLead", 0.1f);
		float num2 = P(d, "FireGap", 0.2f);
		float num3 = Mathf.Clamp01((time - orbStart) / 0.35f);
		for (int i = 0; i < orbs.Count; i++)
		{
			Transform transform = orbs[i];
			if (!(transform == null))
			{
				bool flag = fireStart > 0f && time - fireStart >= num + (float)i * num2;
				transform.gameObject.SetActive(!flag);
				transform.position = OrbPos(i, time);
				transform.localScale = Vector3.one * (size * 0.7f * num3 * (1f + 0.12f * Mathf.Sin(time * 9f + (float)i)));
			}
		}
	}

	private static HitData.DamageTypes Damage(string type, float amount)
	{
		HitData.DamageTypes result = default;
		switch (type)
		{
		case "Blunt":
			result.m_blunt = amount;
			break;
		case "Slash":
			result.m_slash = amount;
			break;
		case "Pierce":
			result.m_pierce = amount;
			break;
		case "Fire":
			result.m_fire = amount;
			break;
		case "Frost":
			result.m_frost = amount;
			break;
		case "Lightning":
			result.m_lightning = amount;
			break;
		case "Poison":
			result.m_poison = amount;
			break;
		case "Spirit":
			result.m_spirit = amount;
			break;
		default:
			result.m_blunt = amount;
			break;
		}
		return result;
	}

	private void Hurt(Vector3 at, float radius, HitData.DamageTypes damage, float push, bool blockable)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f * size) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					HitData hitData = new HitData();
					hitData.m_damage = damage;
					hitData.m_point = allPlayer.GetCenterPoint();
					hitData.m_dir = ((new Vector3(vector.x, 0f, vector.z).sqrMagnitude > 0.001f) ? new Vector3(vector.x, 0f, vector.z).normalized : transform.forward);
					hitData.m_pushForce = push;
					hitData.m_staggerMultiplier = 1f;
					hitData.m_dodgeable = true;
					hitData.m_blockable = blockable;
					hitData.SetAttacker(character);
					allPlayer.Damage(hitData);
				}
			}
		}
	}

	private void Slam(AttackDef def, Vector3 at)
	{
		Hurt(at, P(def, "SlamRadius", 2.6f) * size, Damage(def.DamageType, def.Damage), P(def, "SlamPush", 45f), blockable: true);
	}

	private void Throw(Vector3 from, Vector3 ground)
	{
		AttackDef attackDef = ((current != null) ? current.Def : Of("Charge"));
		float num = P(attackDef, "Flight", 0.85f);
		HitData hit = new HitData
		{
			m_blockable = false,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		ZNetScene instance = ZNetScene.instance;
		string prefabName = ((!string.IsNullOrEmpty(attackDef.Projectile) && instance != null && instance.GetPrefab(Host.Id(attackDef.Projectile)) != null) ? Host.Id(attackDef.Projectile) : "staff_fireball_projectile");
		Launch(prefabName, from, ground, Vector3.Distance(from, ground) / num, hit);
		StartCoroutine(StrikeLater(attackDef, ground, num + 0.04f));
	}

	private IEnumerator StrikeLater(AttackDef def, Vector3 ground, float seconds)
	{
		yield return new WaitForSeconds(seconds);
		if (character == null || character.IsDead())
		{
			yield break;
		}
		Hurt(damage: new HitData.DamageTypes
		{
			m_fire = P(def, "Fire", 12f),
			m_lightning = P(def, "Lightning", 30f)
		}, at: ground, radius: P(def, "StrikeRadius", 1.3f) * size, push: P(def, "StrikePush", 28f), blockable: false);
		if (def.Vfx != null && def.Vfx.TryGetValue("Strike", out var value))
		{
			string[] array = value;
			foreach (string text in array)
			{
				Vfx.Everywhere(nview, text, ground, 0.9f);
			}
		}
	}

	private IEnumerator Storm(AttackDef def)
	{
		int volleys = (int)P(def, "Volleys", 1f);
		float warn = P(def, "Warn", 1.5f);
		float pause = P(def, "Pause", 1f);
		for (int v = 0; v < volleys; v++)
		{
			if (this.character == null)
			{
				break;
			}
			if (this.character.IsDead())
			{
				break;
			}
			Character character = Target();
			if (character != null)
			{
				Vector3 position = character.transform.position;
				position.y = Ground(position);
				StartCoroutine(Bolt(def, position, warn));
			}
			yield return new WaitForSeconds(warn + pause);
		}
	}

	private IEnumerator Bolt(AttackDef def, Vector3 at, float warn)
	{
		float radius = P(def, "StrikeRadius", 5f) * size;
		Vfx.Everywhere(nview, string.Format(CultureInfo.InvariantCulture, "@storm:{0:0.00}", warn), at, P(def, "Scale", 0.4f) * size);
		yield return new WaitForSeconds(warn);
		if (!(character == null) && !character.IsDead())
		{
			Hurt(at, radius, Damage(def.DamageType, def.Damage), P(def, "StrikePush", 30f), blockable: false);
		}
	}

	private IEnumerator Shower(AttackDef def)
	{
		int count = (int)P(def, "Count", 5f);
		float warn = P(def, "Warn", 1.2f);
		float gap = P(def, "Gap", 0.5f);
		for (int i = 0; i < count; i++)
		{
			if (this.character == null)
			{
				break;
			}
			if (this.character.IsDead())
			{
				break;
			}
			Character character = Target();
			if (character != null)
			{
				Vector3 velocity = character.GetVelocity();
				velocity.y = 0f;
				Vector3 vector = character.transform.position + Vector3.ClampMagnitude(velocity * warn, 14f * size);
				vector.y = Ground(vector);
				StartCoroutine(Shard(def, vector, warn));
			}
			yield return new WaitForSeconds(gap * UnityEngine.Random.Range(0.85f, 1.15f));
		}
	}

	private IEnumerator Shard(AttackDef def, Vector3 at, float warn)
	{
		float radius = P(def, "StrikeRadius", 2f) * size;
		Vfx.Everywhere(nview, string.Format(CultureInfo.InvariantCulture, "@shards:{0:0.00}", warn), at, P(def, "Chunks", 7f));
		yield return new WaitForSeconds(warn);
		if (character == null || character.IsDead())
		{
			yield break;
		}
		if (def.Vfx != null && def.Vfx.TryGetValue("Strike", out var value))
		{
			string[] array = value;
			foreach (string text in array)
			{
				Vfx.Everywhere(nview, text, at, P(def, "StrikeScale", 0.6f) * size);
			}
		}
		HitData.DamageTypes damage = Damage(def.DamageType, def.Damage);
		damage.m_blunt += P(def, "Blunt", 20f);
		Hurt(at, radius, damage, P(def, "StrikePush", 20f), blockable: false);
	}

	private void Launch(string prefabName, Vector3 from, Vector3 aim, float speed, HitData hit)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung skills: " + prefabName + " is not in the game, nothing is shot.");
			return;
		}
		float num = Mathf.Clamp(Vector3.Distance(from, aim) / speed, 0.25f, 2.2f);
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
}
