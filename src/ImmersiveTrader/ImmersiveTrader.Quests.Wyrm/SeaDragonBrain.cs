using System.Collections;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class SeaDragonBrain : MonoBehaviour
{
	private const string KAct = "it.wyrm.act";

	private Character character;

	private ZNetView view;

	private MonsterAI ai;

	private WyrmBody visual;

	private WyrmBody.Act act;

	private float screamTime;

	private bool thrown;

	private void Awake()
	{
		character = GetComponent<Character>();
		view = GetComponent<ZNetView>();
		ai = GetComponent<MonsterAI>();
		visual = GetComponentInChildren<WyrmBody>(includeInactive: true);
	}

	private void Update()
	{
		if (!view || !view.IsValid())
		{
			return;
		}
		if (!view.IsOwner())
		{
			this.act = (WyrmBody.Act)view.GetZDO().GetInt("it.wyrm.act");
			if ((bool)visual)
			{
				visual.State = this.act;
			}
			return;
		}
		ItemDrop.ItemData itemData = ((character is Humanoid humanoid) ? humanoid.GetCurrentWeapon() : null);
		int num;
		int num2;
		if ((bool)character && !character.IsDead() && character.InAttack() && itemData != null)
		{
			num = ((itemData.m_shared == SeaDragon.SpitShared) ? 1 : 0);
			if (num != 0)
			{
				num2 = 3;
				goto IL_00bd;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 0;
		goto IL_00bd;
		IL_00bd:
		WyrmBody.Act act = (WyrmBody.Act)num2;
		if (act != this.act)
		{
			this.act = act;
			view.GetZDO().Set("it.wyrm.act", (int)this.act);
			screamTime = 0f;
			thrown = false;
		}
		if (num != 0)
		{
			screamTime += Time.deltaTime;
			if (!thrown && screamTime > 0.9f)
			{
				Volley();
			}
		}
		if ((bool)visual)
		{
			visual.State = this.act;
		}
	}

	internal void Volley()
	{
		if (!thrown && (bool)view && view.IsValid() && view.IsOwner() && (bool)character && !character.IsDead())
		{
			thrown = true;
			StartCoroutine(Shots());
		}
	}

	private IEnumerator Shots()
	{
		for (int i = 0; i < 3; i++)
		{
			Shoot();
			yield return new WaitForSeconds(0.35f);
			if (!character || character.IsDead())
			{
				break;
			}
		}
	}

	private void Shoot()
	{
		if ((bool)SeaDragon.Ball && (bool)ZNetScene.instance)
		{
			Vector3 vector = (visual ? visual.Snout : (transform.position + Vector3.up * 2f)) + Vector3.up * 0.4f;
			Character character = (ai ? ai.GetTargetCreature() : null);
			if (!character)
			{
				character = Player.GetClosestPlayer(transform.position, 60f);
			}
			Vector3 vector2 = (character ? character.transform.position : (transform.position + transform.forward * 20f));
			float num = Vector3.Distance(new Vector3(vector2.x, 0f, vector2.z), new Vector3(vector.x, 0f, vector.z));
			float num2 = Mathf.Clamp(num / 13f, 1.8f, 3.2f);
			if ((bool)character)
			{
				vector2 += character.GetVelocity() * num2;
			}
			Vector2 vector3 = Random.insideUnitCircle * (2.5f + num * 0.07f);
			vector2 += new Vector3(vector3.x, 0f, vector3.y);
			float gravity = SeaDragon.Ball.GetComponent<Projectile>().m_gravity;
			Vector3 vector4 = vector2 - vector;
			Vector3 vector5 = new Vector3(vector4.x / num2, vector4.y / num2 + 0.5f * gravity * num2, vector4.z / num2);
			GameObject gameObject = Object.Instantiate(SeaDragon.Ball, vector, Quaternion.LookRotation(vector5));
			HitData hitData = new HitData
			{
				m_statusEffectHash = "IT_BilePoison".GetStableHashCode(),
				m_blockable = true,
				m_dodgeable = true,
				m_ranged = true,
				m_hitType = HitData.HitType.EnemyHit
			};
			hitData.SetAttacker(this.character);
			gameObject.GetComponent<IProjectile>()?.Setup(this.character, vector5, -1f, hitData, null, null);
			GameObject prefab = ZNetScene.instance.GetPrefab("sfx_bonemaw_serpent_spit");
			if ((bool)prefab)
			{
				Object.Instantiate(prefab, vector, Quaternion.identity);
			}
		}
	}
}
