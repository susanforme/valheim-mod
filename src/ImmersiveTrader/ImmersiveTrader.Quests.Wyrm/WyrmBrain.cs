using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class WyrmBrain : MonoBehaviour
{
	public bool Air;

	private const string KAct = "it.wyrm.act";

	private const string KRise = "it.wyrm.rise";

	private const string KLeap = "it.wyrm.leap";

	private const string KHome = "it.wyrm.home";

	private const float WaterRetreat = 32f;

	private const float AirRetreat = 38f;

	private const float ChargePatience = 9f;

	private const float AirPatience = 34f;

	private WyrmBody.Act act;

	private float timer;

	private Vector3 home;

	private const int BitesPerPass = 2;

	private int passBites;

	private int strikes;

	private int strikeGoal;

	private bool struck;

	private bool wasAttacking;

	private bool retreating;

	private bool bitten;

	private float retreatTimer;

	private float chargeTimer;

	private float bittenAt;

	private Vector3 retreatDir;

	private Vector3 retreatFrom;

	private Character character;

	private ZNetView view;

	private MonsterAI ai;

	private Rigidbody body;

	private WyrmBody visual;

	private List<Collider> colliders = new List<Collider>();

	private float retreatTurn;

	private void Awake()
	{
		character = GetComponent<Character>();
		view = GetComponent<ZNetView>();
		ai = GetComponent<MonsterAI>();
		body = GetComponent<Rigidbody>();
		visual = GetComponentInChildren<WyrmBody>(includeInactive: true);
		act = (Air ? WyrmBody.Act.Fly : WyrmBody.Act.Swim);
	}

	private void Start()
	{
		if (!view || !view.IsValid() || !view.IsOwner())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		strikeGoal = (Air ? 2 : Random.Range(2, 4));
		if (!Air)
		{
			if (zDO.GetBool("it.wyrm.rise"))
			{
				zDO.Set("it.wyrm.rise", value: false);
				Set(WyrmBody.Act.Rise);
				SetBody(solid: false);
			}
			return;
		}
		home = zDO.GetVec3("it.wyrm.home", transform.position);
		if (zDO.GetBool("it.wyrm.leap"))
		{
			zDO.Set("it.wyrm.leap", value: false);
			Set(WyrmBody.Act.Leap);
			if ((bool)ai)
			{
				ai.enabled = false;
			}
		}
	}

	private void Set(WyrmBody.Act next)
	{
		act = next;
		timer = 0f;
		if ((bool)view && view.IsValid())
		{
			view.GetZDO().Set("it.wyrm.act", (int)next);
		}
		if ((bool)visual)
		{
			visual.State = next;
		}
		if (next == WyrmBody.Act.Dive || next == WyrmBody.Act.Rise || next == WyrmBody.Act.Leap || next == WyrmBody.Act.Plunge)
		{
			WyrmScriptedMotion.Scripted.Add(character);
		}
		else
		{
			WyrmScriptedMotion.Scripted.Remove(character);
		}
	}

	private void OnDestroy()
	{
		WyrmScriptedMotion.Scripted.Remove(character);
	}

	private float Level()
	{
		return Floating.GetLiquidLevel(transform.position);
	}

	private static bool Sea(Vector3 at)
	{
		if ((bool)ZoneSystem.instance)
		{
			return ZoneSystem.instance.GetGroundHeight(at) < Floating.GetLiquidLevel(at) - 2f;
		}
		return false;
	}

	private bool Owner()
	{
		if ((bool)view && view.IsValid() && view.IsOwner() && (bool)character)
		{
			return !character.IsDead();
		}
		return false;
	}

	private void SetBody(bool solid)
	{
		if (solid)
		{
			foreach (Collider collider2 in colliders)
			{
				if ((bool)collider2)
				{
					collider2.enabled = true;
				}
			}
			colliders.Clear();
			if ((bool)ai)
			{
				ai.enabled = true;
			}
			return;
		}
		colliders.Clear();
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider.enabled)
			{
				colliders.Add(collider);
				collider.enabled = false;
			}
		}
		if ((bool)ai)
		{
			ai.enabled = false;
		}
	}

	private static void Effect(Vector3 at, params string[] names)
	{
		if (!ZNetScene.instance)
		{
			return;
		}
		foreach (string text in names)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(text);
			if ((bool)prefab)
			{
				Object.Instantiate(prefab, at, Quaternion.identity);
			}
		}
	}

	private Vector3 Surface()
	{
		Vector3 result = (visual ? visual.Snout : transform.position);
		result.y = Level();
		return result;
	}

	private void Update()
	{
		if (!view || !view.IsValid())
		{
			return;
		}
		if (!view.IsOwner())
		{
			act = (WyrmBody.Act)view.GetZDO().GetInt("it.wyrm.act", Air ? 5 : 0);
			if ((bool)visual)
			{
				visual.State = act;
			}
			return;
		}
		if ((bool)visual)
		{
			visual.State = act;
		}
		if ((bool)character && !character.IsDead())
		{
			float deltaTime = Time.deltaTime;
			timer += deltaTime;
			if (!Air)
			{
				UpdateWater(deltaTime);
			}
			else
			{
				UpdateAir(deltaTime);
			}
		}
	}

	private void FixedUpdate()
	{
		if (Owner())
		{
			Steer();
		}
	}

	private bool Retreat(float dt, float seconds, float lift)
	{
		if (!retreating)
		{
			return false;
		}
		retreatTimer += dt;
		Vector3 vector = transform.position - retreatFrom;
		vector.y = 0f;
		if (retreatTimer >= seconds || vector.magnitude >= (Air ? 38f : 32f) || (!Air && !Sea(transform.position + retreatDir * 8f)))
		{
			retreating = false;
			chargeTimer = 0f;
			character.SetRun(run: false);
			if ((bool)ai)
			{
				ai.enabled = true;
			}
			return false;
		}
		retreatDir = Quaternion.Euler(0f, retreatTurn * dt, 0f) * retreatDir;
		character.SetLookDir(retreatDir);
		character.SetMoveDir((retreatDir + Vector3.up * lift).normalized);
		character.SetRun(run: true);
		return true;
	}

	private void StartRetreat()
	{
		Vector3 vector = transform.position + transform.forward * 4f;
		Character character = (ai ? ai.GetTargetCreature() : null);
		if ((bool)character)
		{
			vector = character.transform.position;
		}
		else
		{
			Player closestPlayer = Player.GetClosestPlayer(transform.position, 80f);
			if ((bool)closestPlayer)
			{
				vector = closestPlayer.transform.position;
			}
		}
		Vector3 vector2 = transform.position - vector;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 1f)
		{
			vector2 = -transform.forward;
		}
		vector2 = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * vector2.normalized;
		if (!Air && !Sea(transform.position + vector2 * 14f))
		{
			vector2 = -vector2;
		}
		retreatDir = vector2;
		retreatFrom = transform.position;
		retreatTimer = 0f;
		retreating = true;
		retreatTurn = ((Random.value < 0.5f) ? (-1f) : 1f) * Random.Range(8f, 20f);
		if ((bool)ai)
		{
			ai.enabled = false;
		}
	}

	private bool StrikeEnded()
	{
		bool flag = character.InAttack();
		if (flag)
		{
			struck = true;
		}
		bool num = struck && !flag && wasAttacking;
		wasAttacking = flag;
		if (num)
		{
			struck = false;
		}
		return num;
	}

	private void UpdateWater(float dt)
	{
		switch (act)
		{
		case WyrmBody.Act.Swim:
		{
			if (Retreat(dt, 4f, 0f))
			{
				break;
			}
			if ((bool)ai && (ai.IsAlerted() || (bool)ai.GetTargetCreature()))
			{
				chargeTimer += dt;
			}
			StrikeEnded();
			bool flag = bitten && Time.time - bittenAt > 0.7f && !character.InAttack();
			if (flag && ++passBites < 2)
			{
				chargeTimer = 0f;
				bitten = false;
			}
			else if (flag || chargeTimer > 9f)
			{
				strikes++;
				chargeTimer = 0f;
				bitten = false;
				passBites = 0;
				if (strikes >= strikeGoal)
				{
					strikes = 0;
					Set(WyrmBody.Act.Dive);
					SetBody(solid: false);
					Effect(Surface(), "fx_land_water", "sfx_serpent_taunt");
				}
				else
				{
					StartRetreat();
				}
			}
			break;
		}
		case WyrmBody.Act.Dive:
			if (timer >= 4f)
			{
				SpawnAir();
			}
			break;
		case WyrmBody.Act.Rise:
			if (timer >= 1.6f)
			{
				Set(WyrmBody.Act.Roar);
				SetBody(solid: true);
				Effect(Surface(), "fx_land_water");
				if ((bool)ai)
				{
					ai.m_alertedEffects.Create(transform.position, transform.rotation);
				}
			}
			break;
		case WyrmBody.Act.Roar:
			if (timer >= 1.2f)
			{
				strikes = 0;
				chargeTimer = 0f;
				Set(WyrmBody.Act.Swim);
			}
			break;
		}
	}

	internal void Splash()
	{
		if (!Owner())
		{
			return;
		}
		if (!bitten)
		{
			bittenAt = Time.time;
		}
		bitten = true;
		Vector3 vector = Surface();
		Effect(vector, "vfx_dragon_ice_hit", "sfx_dragon_coldball_explode", "fx_land_water");
		int stableHashCode = "IT_BrineFrost".GetStableHashCode();
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if ((bool)allCharacter && !(allCharacter == character) && !allCharacter.IsDead() && BaseAI.IsEnemy(character, allCharacter))
			{
				Vector3 vector2 = allCharacter.transform.position - vector;
				vector2.y = 0f;
				if (!(vector2.magnitude > 6f))
				{
					allCharacter.Damage(new HitData
					{
						m_point = allCharacter.GetCenterPoint(),
						m_dir = vector2.normalized,
						m_statusEffectHash = stableHashCode,
						m_blockable = false,
						m_dodgeable = false,
						m_hitType = HitData.HitType.EnemyHit
					});
				}
			}
		}
	}

	private void SpawnAir()
	{
		Vector3 position = transform.position;
		position.y = Level() - 1f;
		if ((bool)visual)
		{
			visual.Remember();
		}
		GameObject gameObject = Object.Instantiate(WyrmCreatures.AirPrefab, position, transform.rotation);
		ZDO zDO = gameObject.GetComponent<ZNetView>().GetZDO();
		zDO.Set("it.wyrm.leap", value: true);
		zDO.Set("it.wyrm.home", position);
		zDO.Set("it.wyrm.act", 4);
		gameObject.GetComponent<Character>().SetHealth(character.GetHealth());
		position.y = Level();
		Effect(position, "fx_land_water", "sfx_dragon_scream");
		ZNetScene.instance.Destroy(base.gameObject);
	}

	private void UpdateAir(float dt)
	{
		switch (act)
		{
		case WyrmBody.Act.Leap:
			if (timer >= 1.3f)
			{
				Set(WyrmBody.Act.Fly);
				if ((bool)ai)
				{
					ai.enabled = true;
				}
			}
			break;
		case WyrmBody.Act.Fly:
		{
			float num = transform.position.y - Level();
			float lift;
			if (num < 14f)
			{
				lift = 0.3f;
			}
			else
			{
				lift = ((num > 24f) ? (-0.2f) : 0f);
			}
			if (Retreat(dt, 4.5f, lift))
			{
				break;
			}
			bool flag = StrikeEnded();
			if (flag)
			{
				strikes++;
			}
			if ((flag && strikes >= strikeGoal) || timer > 34f)
			{
				Set(WyrmBody.Act.Plunge);
				if ((bool)ai)
				{
					ai.enabled = false;
				}
				character.SetRun(run: false);
				if (!Sea(transform.position) && !Sea(home))
				{
					home = transform.position;
				}
			}
			else if (flag)
			{
				StartRetreat();
			}
			break;
		}
		case WyrmBody.Act.Plunge:
			if (transform.position.y <= Level() - 1f || timer > 8f)
			{
				Vanish();
			}
			break;
		}
	}

	private void Steer()
	{
		if (!body)
		{
			return;
		}
		if (act == WyrmBody.Act.Dive)
		{
			float num = (ZoneSystem.instance ? (ZoneSystem.instance.GetGroundHeight(transform.position) + 1.5f) : (-9999f));
			body.velocity = ((transform.position.y > num) ? (Vector3.down * 3.5f) : Vector3.zero);
		}
		else if (act == WyrmBody.Act.Rise)
		{
			body.velocity = ((transform.position.y < Level() - 1.16f) ? (Vector3.up * 5.5f) : Vector3.zero);
		}
		else if (act == WyrmBody.Act.Leap)
		{
			body.velocity = Vector3.up * Mathf.Lerp(32f, 6f, timer / 1.3f);
		}
		else if (act == WyrmBody.Act.Plunge)
		{
			Vector3 vector = (Sea(transform.position) ? transform.position : home);
			vector.y = Level() - 3f;
			Vector3 vector2 = vector - transform.position;
			Vector3 vector3 = new Vector3(vector2.x, 0f, vector2.z);
			body.velocity = ((vector3.magnitude > 3f) ? (vector2.normalized * 34f) : new Vector3(0f, -32f, 0f));
			if (vector3.magnitude > 3f)
			{
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vector3.normalized), 0.2f);
			}
		}
	}

	private void Vanish()
	{
		Vector3 vector = (Sea(transform.position) ? transform.position : home);
		vector.y = Level();
		float health = character.GetHealth();
		Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
		Effect(vector, "fx_land_water", "sfx_land_water");
		if ((bool)visual)
		{
			visual.Remember();
		}
		WyrmDirector.Get().StartCoroutine(Resurface(vector, rotation, health));
		ZNetScene.instance.Destroy(gameObject);
	}

	private static IEnumerator Resurface(Vector3 pos, Quaternion rotation, float health)
	{
		yield return new WaitForSeconds(2.4f);
		if ((bool)ZNetScene.instance)
		{
			Vector3 vector = pos;
			vector.y = Floating.GetLiquidLevel(pos) - 8f;
			if ((bool)ZoneSystem.instance)
			{
				vector.y = Mathf.Max(vector.y, ZoneSystem.instance.GetGroundHeight(vector) + 1.5f);
			}
			GameObject gameObject = Object.Instantiate(WyrmCreatures.WaterPrefab, vector, rotation);
			ZDO zDO = gameObject.GetComponent<ZNetView>().GetZDO();
			zDO.Set("it.wyrm.rise", value: true);
			zDO.Set("it.wyrm.act", 2);
			gameObject.GetComponent<Character>().SetHealth(health);
		}
	}
}
