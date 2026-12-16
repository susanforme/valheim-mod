using System;
using System.Reflection;
using HarmonyLib;
using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

public sealed class RnrGreylingBehaviour : MonoBehaviour
{
	internal const float LowHealth = 0.2f;

	internal const float StoneHealTo = 0.75f;

	internal const float StoneSeconds = 7f;

	internal const float StoneCooldown = 30f;

	private const string StoneKey = "it_stone";

	public Transform[] Bones;

	public Vector3[] LocalPos;

	public float[] Lengths;

	private Vector3[] lastPos;

	private Vector3[] animPos;

	public Quaternion[] Rest;

	public Quaternion[] Stone;

	public Transform Visual;

	public Vector3 VisualPos;

	public float Drop;

	public string RushItem;

	public string QuickItem;

	private Character character;

	private Humanoid humanoid;

	private MonsterAI ai;

	private ZNetView nview;

	private ZSyncAnimation zanim;

	private bool wasInAttack;

	private bool stone;

	private float weight;

	private float lowTimer;

	private float nextFeign;

	private float stoneSince;

	private float stoneHealth;

	private static readonly FieldInfo TargetCreature = AccessTools.Field(typeof(MonsterAI), "m_targetCreature");

	private void Awake()
	{
		character = GetComponent<Character>();
		humanoid = GetComponent<Humanoid>();
		ai = GetComponent<MonsterAI>();
		nview = GetComponent<ZNetView>();
		zanim = GetComponent<ZSyncAnimation>();
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid() || character == null)
		{
			return;
		}
		if (nview.IsOwner() && !character.IsDead())
		{
			try
			{
				UpdateAttacks();
				UpdateFeign();
			}
			catch (Exception ex)
			{
				LogLimit.Warn(StoneKit.Log, "stone.greyling", "Stone Greyling behaviour: " + ex.Message);
			}
		}
		stone = nview.GetZDO().GetBool("it_stone");
	}

	private void UpdateAttacks()
	{
		bool flag = this.character.InAttack();
		if (flag && !wasInAttack)
		{
			ItemDrop.ItemData itemData = ((humanoid != null) ? humanoid.GetCurrentWeapon() : null);
			string text = ((itemData != null && itemData.m_dropPrefab != null) ? itemData.m_dropPrefab.name : "");
			if (zanim != null)
			{
				zanim.SetSpeed((text == QuickItem) ? 1.9f : 1.6f);
			}
			if (text == RushItem)
			{
				Character character = ((ai != null && TargetCreature != null) ? (TargetCreature.GetValue(ai) as Character) : null);
				Vector3 vector = transform.forward;
				float num = 4f;
				if (character != null)
				{
					Vector3 vector2 = character.transform.position - transform.position;
					vector2.y = 0f;
					num = vector2.magnitude;
					if (num > 0.1f)
					{
						vector = vector2 / num;
					}
				}
				this.character.ForceJump(vector * Mathf.Clamp((num - 1f) / 0.6f, 3f, 9f) + Vector3.up * 3.2f, effects: false);
			}
		}
		else if (!flag && wasInAttack && zanim != null)
		{
			zanim.SetSpeed(1f);
		}
		wasInAttack = flag;
	}

	private void UpdateFeign()
	{
		ZDO zDO = nview.GetZDO();
		if (!zDO.GetBool("it_stone"))
		{
			if (character.GetHealthPercentage() < 0.2f && Time.time > nextFeign && !character.InAttack() && character.IsOnGround())
			{
				zDO.Set("it_stone", value: true);
				stoneSince = Time.time;
				stoneHealth = character.GetHealth();
				if (ai != null)
				{
					ai.StopMoving();
					ai.enabled = false;
				}
			}
			return;
		}
		character.SetMoveDir(Vector3.zero);
		if (ai != null && ai.enabled)
		{
			ai.enabled = false;
		}
		float num = character.GetMaxHealth() * 0.75f;
		if (character.GetHealth() < num)
		{
			character.Heal(Mathf.Max(0f, num - stoneHealth) / 7f * Time.deltaTime, showText: false);
		}
		if (Time.time - stoneSince >= 7f)
		{
			zDO.Set("it_stone", value: false);
			nextFeign = Time.time + 30f;
			if (ai != null)
			{
				ai.enabled = true;
			}
		}
	}

	private void LateUpdate()
	{
		if (Bones == null)
		{
			return;
		}
		RnrBoneLengths.Restore(Bones, LocalPos, Lengths, ref lastPos, ref animPos);
		bool flag = stone && character != null && !character.IsDead();
		weight = Mathf.MoveTowards(weight, flag ? 1f : 0f, Time.deltaTime * (flag ? 1.4f : 2.2f));
		if (Visual != null)
		{
			Visual.localPosition = VisualPos;
		}
		if (weight <= 0f)
		{
			return;
		}
		float num = weight * weight * (3f - 2f * weight);
		if (Visual != null)
		{
			Visual.position -= Vector3.up * (Drop * num);
		}
		Quaternion rotation = transform.rotation;
		for (int i = 0; i < Bones.Length; i++)
		{
			if (Bones[i] != null)
			{
				Bones[i].rotation = Quaternion.Slerp(Bones[i].rotation, rotation * Stone[i] * Rest[i], num);
			}
		}
	}
}
