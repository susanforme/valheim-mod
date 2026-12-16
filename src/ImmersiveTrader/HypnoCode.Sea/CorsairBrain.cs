using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class CorsairBrain
{
	private enum Mode
	{
		None,
		Flee,
		Return,
		StepBack,
		Evade,
		Block,
		Flank
	}

	private readonly SeaCorsair body;

	private readonly Humanoid human;

	private readonly bool archer;

	private readonly float courage;

	private Mode mode;

	private float modeUntil;

	private float nextEvade;

	private float blockCool;

	private float nextAllies;

	private float desperateUntil;

	private float cornered;

	private float restUntil;

	private float nextRoll;

	private float shieldCheck;

	private float corneredUntil;

	private float retreatCheck;

	private float standUntil;

	private float standRollAt;

	private Vector3 retreatPos;

	private bool hasShield;

	private Vector3 home;

	private Vector3 flankPoint;

	private bool haveHome;

	private bool wasInAttack;

	private bool enemyAttacking;

	private bool careful;

	private float lastEnemyStart;

	private float rhythm;

	private Vector3 wayDir;

	private Vector3 avoidDir;

	private Vector3 stuckPos;

	private float wayUntil;

	private float avoidUntil;

	private float stuckCheck;

	private Character lastTarget;

	private string lastWhy = "";

	private static int logged;

	private const float CircleEvery = 15f;

	private const float CircleFor = 6f;

	private float circleAt;

	private float circleUntil;

	private static readonly Action<BaseAI, float, Vector3, float, bool> CircleMove = AccessTools.MethodDelegate<Action<BaseAI, float, Vector3, float, bool>>(AccessTools.Method(typeof(BaseAI), "RandomMovementArroundPoint"));

	private static readonly AccessTools.FieldRef<Character, bool> Blocking = AccessTools.FieldRefAccess<Character, bool>("m_blocking");

	private static readonly AccessTools.FieldRef<MonsterAI, Character> TargetField = AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

	private static readonly MethodInfo BlockerMethod = AccessTools.Method(typeof(Humanoid), "GetCurrentBlocker");

	private static readonly int ObstacleMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "terrain");

	internal bool OwnWalk;

	internal bool Held;

	internal bool Away;

	internal bool Posted;

	internal Action LedHome;

	internal bool Ashore
	{
		get
		{
			if (archer)
			{
				return !body.Crew;
			}
			return false;
		}
	}

	internal CorsairBrain(SeaCorsair body, Humanoid human, bool archer, CorsairRole role, int seed)
	{
		this.body = body;
		this.human = human;
		this.archer = archer;
		System.Random random = new System.Random(seed);
		courage = (0.8f + (float)random.NextDouble() * 0.4f) * role switch
		{
			CorsairRole.Brute => 0.85f,
			CorsairRole.Captain => 0.7f,
			_ => 1f,
		};
	}

	private void Log(string what, string why)
	{
		string text = what + why;
		if (!(text == lastWhy))
		{
			lastWhy = text;
			if (logged < 400)
			{
				logged++;
				SeaLog.Info("corsair " + Utils.GetPrefabName(human.gameObject) + " " + human.GetZDOID().ID + ": " + what + ((why.Length > 0) ? (" (" + why + ")") : "") + ".");
			}
		}
	}

	private static bool Heavy(Character c)
	{
		Humanoid humanoid = c as Humanoid;
		if (humanoid != null)
		{
			ItemDrop.ItemData currentWeapon = humanoid.GetCurrentWeapon();
			if (currentWeapon != null)
			{
				ItemDrop.ItemData.ItemType itemType = currentWeapon.m_shared.m_itemType;
				if (itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
				{
					return true;
				}
				if (currentWeapon.GetDamage().GetTotalDamage() >= 60f)
				{
					return true;
				}
			}
			return false;
		}
		if (!(c.GetMaxHealth() >= 300f))
		{
			return c.IsBoss();
		}
		return true;
	}

	private bool Shielded()
	{
		if (Time.time >= shieldCheck)
		{
			shieldCheck = Time.time + 1f;
			hasShield = HasBlocker();
		}
		return hasShield;
	}

	private static bool Wet(Vector3 p)
	{
		if (ZoneSystem.instance == null || !ZoneSystem.instance.GetGroundHeight(p, out var height))
		{
			return false;
		}
		return height < SeaWater.Level - 0.4f;
	}

	private bool HasBlocker()
	{
		try
		{
			return BlockerMethod != null && BlockerMethod.Invoke(human, null) != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private float Reach()
	{
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		if (currentWeapon == null)
		{
			return 2.2f;
		}
		return Mathf.Max(2f, currentWeapon.m_shared.m_aiAttackRange);
	}

	private void Move(Vector3 dir, bool run)
	{
		Move(dir, run, Vector3.zero);
	}

	private void Move(Vector3 dir, bool run, Vector3 look)
	{
		dir.y = 0f;
		if (dir.sqrMagnitude < 0.0001f)
		{
			human.SetMoveDir(Vector3.zero);
			if (look.sqrMagnitude > 0.0001f)
			{
				human.SetLookDir(look.normalized);
			}
		}
		else
		{
			dir.Normalize();
			look.y = 0f;
			human.SetMoveDir(dir);
			human.SetRun(run);
			human.SetLookDir((look.sqrMagnitude > 0.0001f) ? look.normalized : dir);
		}
	}

	private float Clear(Vector3 from, Vector3 dir, float length)
	{
		if (!Physics.SphereCast(from + Vector3.up * 0.7f, 0.3f, dir, out var hitInfo, length, ObstacleMask, QueryTriggerInteraction.Ignore))
		{
			return length;
		}
		if (hitInfo.collider != null && hitInfo.collider.transform.IsChildOf(human.transform))
		{
			return length;
		}
		if (hitInfo.normal.y > 0.7f)
		{
			return length;
		}
		return hitInfo.distance;
	}

	private bool HasRetreatFloor(Vector3 pos, Vector3 dir)
	{
		if (dir.sqrMagnitude < 0.001f)
		{
			return false;
		}
		float radius = human.GetRadius();
		float num = Mathf.Max(0.25f, radius);
		float num2 = Mathf.Max(3f * num, human.GetVelocity().magnitude * Time.fixedDeltaTime + 2f * radius);
		int num3 = Mathf.CeilToInt(num2 / num);
		Vector3 vector = Vector3.Cross(Vector3.up, dir) * radius * 0.65f;
		float height = pos.y;
		for (int i = 1; i <= num3; i++)
		{
			Vector3 vector2 = pos + dir * (num2 * (float)i / (float)num3);
			vector2.y = height;
			if (!WalkSurface(vector2, num, out height) || !WalkSurface(vector2 - vector, num, out var height2) || !WalkSurface(vector2 + vector, num, out height2))
			{
				return false;
			}
		}
		return true;
	}

	private static bool WalkSurface(Vector3 feet, float stride, out float height)
	{
		float num = Mathf.Max(0.35f, stride);
		bool flag = Physics.Raycast(feet + Vector3.up * num, Vector3.down, out var hitInfo, 2f * num, ObstacleMask, QueryTriggerInteraction.Ignore);
		height = hitInfo.point.y;
		if (flag)
		{
			return hitInfo.normal.y >= 0.7f;
		}
		return false;
	}

	private Vector3 Steer(Vector3 pos, Vector3 want, float now, Vector3 enemy = default(Vector3))
	{
		want.y = 0f;
		want = ((want.sqrMagnitude < 0.0001f) ? human.transform.forward : want.normalized);
		enemy.y = 0f;
		if (enemy.sqrMagnitude > 0.0001f)
		{
			enemy.Normalize();
		}
		if (now >= stuckCheck)
		{
			if (stuckCheck > 0f && now - stuckCheck < 1.5f && (pos - stuckPos).sqrMagnitude < 0.2f)
			{
				avoidDir = wayDir;
				avoidUntil = now + 1.5f;
				wayUntil = 0f;
				Log("is stuck and takes another way", "it did not move for a moment");
			}
			stuckPos = pos;
			stuckCheck = now + 0.6f;
		}
		bool flag = archer && !body.Crew && enemy.sqrMagnitude > 0f;
		if (now < wayUntil && Clear(pos, wayDir, 2f) >= 1.8f && (!flag || (Vector3.Dot(wayDir, enemy) <= 0f && HasRetreatFloor(pos, wayDir))))
		{
			return wayDir;
		}
		float num = float.MinValue;
		Vector3 vector = (flag ? Vector3.zero : want);
		bool flag2 = UnityEngine.Random.value < 0.05f;
		for (int i = 0; i < 12; i++)
		{
			Vector3 vector2 = Quaternion.AngleAxis((float)((i + 1) / 2) * 30f * ((i % 2 == 1) ? 1f : (-1f)), Vector3.up) * want;
			float num2 = Clear(pos, vector2, 6f);
			if (!flag || (!(Vector3.Dot(vector2, enemy) > 0.001f) && !(num2 < human.GetRadius() * 2f) && HasRetreatFloor(pos, vector2)))
			{
				float num3 = ((num2 >= 5.5f) ? 6f : num2) + 3f * Vector3.Dot(vector2, want);
				if (enemy.sqrMagnitude > 0f && Vector3.Dot(vector2, enemy) > 0.5f)
				{
					num3 -= 8f;
				}
				if (now < avoidUntil && Vector3.Dot(vector2, avoidDir) > 0.75f)
				{
					num3 -= 10f;
				}
				if (!flag2 && !body.Crew && (Wet(pos + vector2 * 3f) || Wet(pos + vector2 * 6f)))
				{
					num3 -= 30f;
				}
				if (num3 > num)
				{
					num = num3;
					vector = vector2;
				}
			}
		}
		wayDir = vector;
		wayUntil = now + 0.8f;
		if (Vector3.Dot(vector, want) < 0.7f)
		{
			Log("goes round an obstacle", "the way straight on is shut");
		}
		return vector;
	}

	internal void GuardRetreat(Character target)
	{
		if (archer && !body.Crew && !(target == null))
		{
			Vector3 moveDir = human.GetMoveDir();
			moveDir.y = 0f;
			Vector3 rhs = target.transform.position - human.transform.position;
			rhs.y = 0f;
			if (Vector3.Dot(moveDir, rhs) < 0f && !HasRetreatFloor(human.transform.position, moveDir.normalized))
			{
				human.SetMoveDir(Vector3.zero);
				human.SetLookDir(rhs.normalized);
			}
		}
	}

	private void Set(Mode m, float seconds)
	{
		mode = m;
		modeUntil = Time.time + seconds;
	}

	internal bool Control(MonsterAI ai, float dt)
	{
		if (human == null || ai == null || human.IsDead() || Away || DeckPost.IsHeld(human))
		{
			return false;
		}
		ZNetView component = human.GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || !component.IsOwner())
		{
			return false;
		}
		float time = Time.time;
		Vector3 position = human.transform.position;
		if (!haveHome || body.Crew)
		{
			home = position;
			haveHome = true;
		}
		Character character = TargetField(ai);
		if (character != null && character.IsDead())
		{
			character = null;
		}
		if (character != lastTarget)
		{
			lastTarget = character;
			rhythm = 0f;
			lastEnemyStart = 0f;
			enemyAttacking = false;
		}
		bool flag = human.InAttack();
		float healthPercentage = human.GetHealthPercentage();
		if (mode != Mode.None && time > modeUntil)
		{
			if (mode == Mode.Block)
			{
				float num = ((healthPercentage < 0.4f) ? 3f : 2f);
				Blocking(human) = false;
				restUntil = time + num;
				Log("lowers the shield", num + " s to strike");
			}
			if (mode == Mode.Flee && character == null)
			{
				Set(Mode.Return, 12f);
				Log("goes back to its post", "the enemy lost, hp " + (int)(healthPercentage * 100f) + "%");
			}
			else
			{
				mode = Mode.None;
			}
		}
		float num2 = (archer ? 26f : 18f);
		if (character != null && (!Ashore || mode != Mode.Return) && Vector3.Distance(position, home) > 45f && mode != Mode.Flee && Vector3.Distance(position, character.transform.position) > num2)
		{
			TargetField(ai) = null;
			character = null;
			lastTarget = null;
			Log("lets go of its target and goes back to its post", "led " + (int)Vector3.Distance(position, home) + " m from it");
			if (Ashore && LedHome != null)
			{
				mode = Mode.None;
				circleAt = (circleUntil = 0f);
				human.SetMoveDir(Vector3.zero);
				LedHome();
				return true;
			}
			Set(Mode.Return, 25f);
		}
		if (OwnWalk && mode == Mode.Return)
		{
			mode = Mode.None;
		}
		if (mode == Mode.Return)
		{
			float num3 = Vector3.Distance(position, home);
			if (!(character != null) || Ashore)
			{
				if (num3 < 4f)
				{
					mode = Mode.None;
					Log("is at its post", "");
					human.SetMoveDir(Vector3.zero);
					return false;
				}
				if (Ashore && body.ShootOnTheWay())
				{
					modeUntil = time + 25f;
				}
				else
				{
					Move(Steer(position, home - position, time), num3 > 12f);
				}
				return true;
			}
			mode = Mode.None;
		}
		body.Fleeing = mode == Mode.Flee;
		if (character == null)
		{
			careful = false;
			circleAt = (circleUntil = 0f);
			return false;
		}
		if (Held)
		{
			Vector3 vector = character.transform.position - position;
			vector.y = 0f;
			if (!body.Stand(character, vector.magnitude, body.Sees(character), time, forced: false, closeOk: true))
			{
				return false;
			}
			human.SetMoveDir(Vector3.zero);
			human.SetLookDir(vector.normalized);
			return true;
		}
		bool flag2 = character.InAttack();
		if (flag2 && !enemyAttacking)
		{
			float num4 = time - lastEnemyStart;
			if (lastEnemyStart > 0f && num4 < 6f)
			{
				rhythm = ((rhythm <= 0f) ? num4 : Mathf.Lerp(rhythm, num4, 0.4f));
			}
			lastEnemyStart = time;
		}
		enemyAttacking = flag2;
		Vector3 vector2 = character.transform.position - position;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		float num5 = ((character is Humanoid) ? 3.2f : Mathf.Max(2.6f, character.GetRadius() + 1.6f));
		bool flag3 = true;
		MonsterAI monsterAI = character.GetBaseAI() as MonsterAI;
		if (monsterAI != null && monsterAI.GetTargetCreature() != null && monsterAI.GetTargetCreature() != human)
		{
			flag3 = false;
		}
		float num6 = 0.6f * courage;
		bool flag4 = !archer && Shielded();
		careful = healthPercentage < num6;
		if (mode == Mode.Flee)
		{
			if (magnitude < 2.5f)
			{
				cornered += dt;
			}
			else
			{
				cornered = Mathf.Max(0f, cornered - dt);
			}
			if (!(magnitude > 26f))
			{
				Vector3 vector3 = -vector2.normalized;
				Vector3 vector4 = home - position;
				vector4.y = 0f;
				Move(Steer(position, vector3 + ((vector4.sqrMagnitude > 1f) ? (vector4.normalized * 0.5f) : Vector3.zero), time, vector2), run: true);
				modeUntil = Mathf.Max(modeUntil, time + 0.5f);
				return true;
			}
			Set(Mode.Return, 15f);
			Log("got away", "the enemy " + (int)magnitude + " m behind");
		}
		bool flag5 = rhythm > 0f && time > lastEnemyStart + rhythm - 0.35f && time < lastEnemyStart + rhythm + 0.4f;
		if (((flag4 && mode != Mode.Block && !flag && time >= restUntil) & flag3) && magnitude < num5 + 2.5f)
		{
			bool flag6 = false;
			string text = "";
			if (healthPercentage < 0.4f)
			{
				flag6 = true;
				text = "hurt, hp " + (int)(healthPercentage * 100f) + "%";
			}
			else if (flag2 && time >= nextRoll)
			{
				nextRoll = time + 10f;
				flag6 = UnityEngine.Random.value < 0.35f;
				text = "rolled, the enemy is swinging";
			}
			if (flag6)
			{
				Blocking(human) = true;
				human.SetMoveDir(Vector3.zero);
				human.SetLookDir(vector2.normalized);
				float seconds = ((healthPercentage >= 0.3f && healthPercentage < 0.4f) ? UnityEngine.Random.Range(1.5f, 2f) : UnityEngine.Random.Range(2f, 3f));
				Set(Mode.Block, seconds);
				Log("raises the shield", text + ", " + seconds.ToString("0.0") + " s");
				return true;
			}
		}
		if (((!archer && !flag4 && magnitude < num5 + 1.5f && (enemyAttacking | flag5)) & flag3) && !flag && time >= nextEvade && UnityEngine.Random.value < (careful ? 0.75f : 0.45f))
		{
			Vector3 vector5 = Vector3.Cross(Vector3.up, vector2.normalized) * ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
			Move(vector5 - vector2.normalized * 0.3f, run: true);
			Set(Mode.Evade, 0.45f);
			nextEvade = time + 1.5f;
			Log("steps aside", "the enemy swings");
			return true;
		}
		if (mode == Mode.Block || mode == Mode.Evade)
		{
			if (mode == Mode.Evade)
			{
				Vector3 dir = Vector3.Cross(Vector3.up, vector2.normalized);
				Move(dir, run: true);
			}
			else
			{
				Blocking(human) = true;
				human.SetMoveDir(Vector3.zero);
				human.SetLookDir(vector2.normalized);
			}
			return true;
		}
		if (Blocking(human))
		{
			Blocking(human) = false;
		}
		if (archer)
		{
			bool crew = body.Crew;
			bool flag7 = time < corneredUntil;
			bool shooting = body.Shooting;
			if (shooting && mode == Mode.StepBack)
			{
				mode = Mode.None;
			}
			bool flag8 = (shooting | crew) || time < standUntil;
			if (!crew && !flag7 && !flag8 && magnitude < 7f && time >= modeUntil)
			{
				if (time >= standRollAt)
				{
					standRollAt = time + 3f;
					if (UnityEngine.Random.value < 0.15f)
					{
						standUntil = time + 4f;
						flag8 = true;
						mode = Mode.None;
						Log("stops to attack", "the enemy " + (int)magnitude + " m away, a chance taken");
					}
				}
				if (!flag8)
				{
					Set(Mode.StepBack, 1.6f);
					Log("steps back to shoot", "the enemy " + (int)magnitude + " m away");
				}
			}
			if (!crew && mode == Mode.StepBack && magnitude < 11f && !flag7 && !flag8)
			{
				Vector3 vector6 = Steer(position, -vector2.normalized, time, vector2);
				bool flag9 = time >= retreatCheck && retreatCheck > 0f && time - retreatCheck < 1.5f && (position - retreatPos).sqrMagnitude < 0.0625f;
				if (vector6 != Vector3.zero && !flag9)
				{
					Move(vector6, run: false, vector2);
					if (time >= retreatCheck)
					{
						retreatPos = position;
						retreatCheck = time + 0.6f;
					}
					return true;
				}
				human.SetMoveDir(Vector3.zero);
				human.SetLookDir(vector2.normalized);
				corneredUntil = time + 4f;
				mode = Mode.None;
				flag7 = true;
			}
			if (!crew && !Posted)
			{
				if (circleAt == 0f)
				{
					circleAt = time + 15f;
				}
				if (time >= circleAt && !flag7 && !flag8)
				{
					circleUntil = time + 6f;
					circleAt = circleUntil + 15f;
					body.CancelAim();
					Log("circles the enemy", 6f + " s at " + (int)body.ShootRange(human.GetCurrentWeapon()) + " m");
				}
				if (time < circleUntil && !flag7 && !flag8)
				{
					CircleMove(ai, dt, character.transform.position, body.ShootRange(human.GetCurrentWeapon()), arg5: true);
					return true;
				}
			}
			if (body.Stand(character, magnitude, body.Sees(character), time, flag7, flag8))
			{
				human.SetMoveDir(Vector3.zero);
				human.SetLookDir(vector2.normalized);
				return true;
			}
			if (!crew && body.Loading && magnitude < 12f)
			{
				Vector3 dir2 = (flag7 ? Vector3.zero : Steer(position, -vector2.normalized, time, vector2));
				Move(dir2, run: false, vector2);
				return true;
			}
			return false;
		}
		if (wasInAttack && !flag && (Heavy(character) || careful) && magnitude < Reach() + 1.5f)
		{
			Set(Mode.StepBack, 0.8f);
			Log("hits and steps back", Heavy(character) ? "a heavy hitter" : ("careful, hp " + (int)(healthPercentage * 100f) + "%"));
		}
		wasInAttack = flag;
		if (mode == Mode.StepBack && !flag && magnitude < Reach() + 3.5f)
		{
			Move(Steer(position, -vector2.normalized, time, vector2), run: true);
			return true;
		}
		if (magnitude > Reach() + 1.2f && magnitude < 16f && Reach() < 5f)
		{
			if (time >= nextAllies)
			{
				nextAllies = time + 0.6f;
				SeaCorsair seaCorsair = null;
				float num7 = float.MaxValue;
				foreach (SeaCorsair item in SeaCorsair.All)
				{
					if (!(item == null) && !(item == body) && !(item.Mind == null) && !(item.Human == null) && !item.Human.IsDead() && !(TargetField(item.Mind) != character))
					{
						float num8 = Vector3.Distance(item.transform.position, character.transform.position);
						if (num8 < num7 && num8 < Reach() + 3f)
						{
							num7 = num8;
							seaCorsair = item;
						}
					}
				}
				if (seaCorsair != null)
				{
					Vector3 vector7 = seaCorsair.transform.position - character.transform.position;
					vector7.y = 0f;
					Vector3 vector8 = Quaternion.Euler(0f, 110f, 0f) * vector7.normalized;
					Vector3 vector9 = Quaternion.Euler(0f, -110f, 0f) * vector7.normalized;
					Vector3 vector10 = position - character.transform.position;
					vector10.y = 0f;
					Vector3 vector11 = ((Vector3.Dot(vector8, vector10.normalized) > Vector3.Dot(vector9, vector10.normalized)) ? vector8 : vector9);
					flankPoint = character.transform.position + vector11 * (Reach() * 0.8f);
					Set(Mode.Flank, 2.5f);
					Log("goes round the enemy", "an ally already holds it in front");
				}
				else if (mode == Mode.Flank)
				{
					mode = Mode.None;
				}
			}
			if (mode == Mode.Flank)
			{
				Move(Steer(position, flankPoint - position, time), run: true);
				return true;
			}
		}
		else if (mode == Mode.Flank)
		{
			mode = Mode.None;
		}
		return false;
	}
}
