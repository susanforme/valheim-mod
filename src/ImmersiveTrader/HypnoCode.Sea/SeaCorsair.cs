using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaCorsair : MonoBehaviour
{
	internal CorsairRole Role;

	private Humanoid human;

	private ZNetView view;

	private float nextCheck;

	private GameObject arrow;

	private static readonly Vector3[] Skin = new Vector3[4]
	{
		new Vector3(1f, 0.86f, 0.74f),
		new Vector3(0.95f, 0.74f, 0.58f),
		new Vector3(0.78f, 0.56f, 0.42f),
		new Vector3(0.58f, 0.4f, 0.3f)
	};

	private static readonly Vector3[] Hair = new Vector3[6]
	{
		new Vector3(0.12f, 0.09f, 0.07f),
		new Vector3(0.32f, 0.2f, 0.1f),
		new Vector3(0.55f, 0.36f, 0.16f),
		new Vector3(0.78f, 0.62f, 0.36f),
		new Vector3(0.62f, 0.62f, 0.6f),
		new Vector3(0.6f, 0.22f, 0.08f)
	};

	internal static readonly List<SeaCorsair> All = new List<SeaCorsair>();

	internal CorsairBrain Brain;

	internal float NextCast;

	internal float LastArrow;

	internal float VolleyStart = -99f;

	internal bool CastOpen;

	internal int VolleyCount;

	private ZSyncAnimation zanim;

	private MonsterAI mind;

	private bool aiming;

	internal bool Fleeing;

	private float aimingSince;

	private float nextReport;

	private float swimTime;

	private float nextDrown;

	private static readonly AccessTools.FieldRef<MonsterAI, Character> TargetField = AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

	private static readonly AccessTools.FieldRef<MonsterAI, float> SinceAttack = AccessTools.FieldRefAccess<MonsterAI, float>("m_timeSinceAttacking");

	private Ladder ladder;

	private bool climbing;

	private float nextLadder;

	private Ship shipTarget;

	private float nextShipCheck;

	private float lastShot;

	internal float LastCast;

	private bool loaded;

	private bool reloading;

	private float reloadEnd;

	internal bool Aimed;

	internal float AimSince;

	internal float AimNeed = 1f;

	internal int Tier = 3;

	private static readonly FieldInfo ViewBlock = AccessTools.Field(typeof(BaseAI), "m_viewBlockMask");

	private string noShot = "";

	private static int diagLines;

	private float nextDiag;

	internal MonsterAI Mind
	{
		get
		{
			if (mind == null)
			{
				mind = GetComponent<MonsterAI>();
			}
			return mind;
		}
	}

	internal Humanoid Human => human;

	internal bool Crew
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return !view.GetZDO().GetZDOID(SeaNames.Key("hull")).IsNone();
			}
			return false;
		}
	}

	internal bool Aiming => aiming;

	internal float LastAction
	{
		get
		{
			if (!IsMage)
			{
				return lastShot;
			}
			return LastCast;
		}
	}

	internal bool Loading => reloading;

	internal bool Shooting
	{
		get
		{
			if (Role != CorsairRole.Archer && !IsMage)
			{
				return false;
			}
			if (AimSince > 0f && Time.time - AimSince < AimNeed + 2.5f)
			{
				return true;
			}
			if (IsMage && CastOpen && human != null)
			{
				return human.InAttack();
			}
			return false;
		}
	}

	internal bool IsMage => Role == CorsairRole.Mage;

	internal static SeaCorsair Of(MonsterAI ai)
	{
		if (!(ai != null))
		{
			return null;
		}
		return ai.GetComponent<SeaCorsair>();
	}

	public static bool OwnedHere(Humanoid who)
	{
		SeaCorsair obj = ((who != null) ? who.GetComponent<SeaCorsair>() : null);
		ZNetView zNetView = ((who != null) ? who.GetComponent<ZNetView>() : null);
		if (obj != null && zNetView != null && zNetView.IsValid())
		{
			return zNetView.IsOwner();
		}
		return false;
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	private void Awake()
	{
		human = GetComponent<Humanoid>();
		view = GetComponent<ZNetView>();
		string prefabName = Utils.GetPrefabName(gameObject);
		foreach (CorsairRole value in Enum.GetValues(typeof(CorsairRole)))
		{
			if (prefabName.IndexOf(value.ToString(), StringComparison.Ordinal) >= 0)
			{
				Role = value;
			}
		}
		Match match = Regex.Match(prefabName, "\\d+");
		if (match.Success)
		{
			int.TryParse(match.Value, out Tier);
		}
	}

	private void Start()
	{
		if (view == null || !view.IsValid())
		{
			return;
		}
		if (Role == CorsairRole.Boss)
		{
			transform.localScale = Vector3.one;
			if (view.IsOwner() && human != null && human.GetLevel() < 2)
			{
				human.SetLevel(2);
			}
		}
		ZDO zDO = view.GetZDO();
		if (view.IsOwner() && !zDO.GetBool(SeaNames.Key("look")))
		{
			zDO.Set(SeaNames.Key("look"), value: true);
			VisEquipment component = GetComponent<VisEquipment>();
			if (component != null)
			{
				System.Random random = new System.Random(zDO.m_uid.GetHashCode());
				component.SetSkinColor(Skin[random.Next(Skin.Length)]);
				component.SetHairColor(Hair[random.Next(Hair.Length)]);
			}
		}
		Brain = new CorsairBrain(this, human, Role == CorsairRole.Archer || IsMage, Role, view.GetZDO().m_uid.GetHashCode());
		if ((Role == CorsairRole.Archer || IsMage) && Mind != null)
		{
			if (Crew)
			{
				Mind.m_viewRange = ((IsMage && Tier != 7) ? 26f : 34f);
			}
			else
			{
				Mind.m_viewRange = 40f;
				Mind.m_viewAngle = 90f;
				Mind.m_hearRange = 9999f;
			}
		}
		Refill();
		if (human != null)
		{
			StartCoroutine(FixPose());
		}
	}

	private IEnumerator FixPose()
	{
		yield return new WaitForSeconds(1.5f);
		if (human == null || view == null || !view.IsValid() || !view.IsOwner())
		{
			yield break;
		}
		try
		{
			AccessTools.Method(typeof(Humanoid), "SetupEquipment")?.Invoke(human, null);
			ItemDrop.ItemData leftItem = human.LeftItem;
			ItemDrop.ItemData rightItem = human.RightItem;
			Animator componentInChildren = GetComponentInChildren<Animator>();
			string text = ((componentInChildren != null) ? (" animator statei " + componentInChildren.GetInteger("statei") + ", statef " + componentInChildren.GetFloat("statef").ToString("0") + ",") : "");
			SeaLog.Limited("sea.pose." + Utils.GetPrefabName(gameObject), "pose of " + Utils.GetPrefabName(gameObject) + ": left " + ((leftItem != null) ? (leftItem.m_shared.m_name + " (animation state " + leftItem.m_shared.m_animationState.ToString() + ")") : "nothing") + ", right " + ((rightItem != null) ? (rightItem.m_shared.m_name + " (animation state " + rightItem.m_shared.m_animationState.ToString() + ")") : "nothing") + "," + text + " (4 = the shield stance, 1 = one hand, 12 = staff).");
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.pose.err", "pose: " + ex.Message);
		}
	}

	private void Drown()
	{
		if (human == null || view == null || !view.IsValid() || !view.IsOwner() || human.IsDead() || !Crew || !human.IsSwimming())
		{
			swimTime = 0f;
			return;
		}
		swimTime += Time.deltaTime;
		if (!(swimTime < 15f) && !(Time.time < nextDrown))
		{
			nextDrown = Time.time + 1f;
			HitData hitData = new HitData();
			hitData.m_damage.m_damage = Mathf.Ceil(human.GetMaxHealth() / 20f);
			hitData.m_point = human.GetCenterPoint();
			hitData.m_dir = Vector3.down;
			hitData.m_pushForce = 10f;
			hitData.m_hitType = HitData.HitType.Drowning;
			human.Damage(hitData);
			Vector3 position = transform.position;
			position.y = human.GetLiquidLevel();
			if (Player.m_localPlayer != null)
			{
				Player.m_localPlayer.m_drownEffects.Create(position, transform.rotation);
			}
		}
	}

	private static ref Character TargetOf(MonsterAI ai)
	{
		return ref TargetField(ai);
	}

	internal bool Sees(Character target)
	{
		if (target == null)
		{
			return false;
		}
		if (Crew)
		{
			if (!target.IsDead())
			{
				return Vector3.Distance(transform.position, target.transform.position) <= 34f;
			}
			return false;
		}
		if (Mind != null)
		{
			return Mind.CanSeeTarget(target);
		}
		return false;
	}

	private Character DeckTarget()
	{
		Character result = null;
		float num = 1156f;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && !allPlayer.InGhostMode())
			{
				float sqrMagnitude = (allPlayer.transform.position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = allPlayer;
				}
			}
		}
		return result;
	}

	private void Climb()
	{
		if (!Crew || human == null || view == null || !view.IsValid() || !view.IsOwner() || human.IsDead() || DeckPost.IsHeld(human) || !human.IsSwimming())
		{
			if (climbing)
			{
				StopClimb();
			}
			return;
		}
		if (!climbing)
		{
			climbing = true;
			nextLadder = 0f;
		}
		if (mind != null)
		{
			mind.enabled = false;
		}
		if (this.ladder == null || Time.time >= nextLadder)
		{
			Ladder ladder = this.ladder;
			nextLadder = Time.time + 1.5f;
			this.ladder = NearestLadder();
			if (this.ladder != null && this.ladder != ladder)
			{
				SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " swims to the ladder of " + Utils.GetPrefabName(this.ladder.GetComponentInParent<Ship>().gameObject) + ", " + Vector3.Distance(transform.position, this.ladder.transform.position).ToString("0") + " m.");
			}
		}
		if (this.ladder == null)
		{
			return;
		}
		if (Vector3.Distance(transform.position, this.ladder.transform.position) < this.ladder.m_useDistance - 0.2f)
		{
			this.ladder.Interact(human, hold: false, alt: false);
			SeaLog.Info("pirates: " + Utils.GetPrefabName(gameObject) + " climbs the ladder of " + Utils.GetPrefabName(this.ladder.GetComponentInParent<Ship>().gameObject) + ".");
			StopClimb();
			return;
		}
		Ship componentInParent = this.ladder.GetComponentInParent<Ship>();
		Vector3 vector = ((componentInParent != null) ? (this.ladder.transform.position - componentInParent.transform.position) : Vector3.zero);
		vector.y = 0f;
		Vector3 vector2 = this.ladder.transform.position + ((vector.sqrMagnitude > 0.01f) ? (vector.normalized * 1.2f) : Vector3.zero) - transform.position;
		vector2.y = 0f;
		if (!(vector2.sqrMagnitude < 0.01f))
		{
			Vector3 normalized = vector2.normalized;
			human.SetMoveDir(normalized);
			human.SetLookDir(normalized);
			human.SetRun(run: false);
		}
	}

	private void StopClimb()
	{
		climbing = false;
		ladder = null;
		if (mind != null)
		{
			mind.enabled = true;
		}
	}

	private Ladder NearestLadder()
	{
		Ladder ladder = null;
		float num = 8100f;
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (ship == null)
			{
				continue;
			}
			Ladder[] componentsInChildren = ship.GetComponentsInChildren<Ladder>(includeInactive: true);
			foreach (Ladder ladder2 in componentsInChildren)
			{
				float sqrMagnitude = (ladder2.transform.position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					ladder = ladder2;
				}
			}
		}
		if (ladder == null)
		{
			SeaLog.Limited("sea.ladder.none", "pirates: a swimmer finds no ladder of any ship within 90 m.");
		}
		return ladder;
	}

	private void Update()
	{
		Drown();
		if ((Role == CorsairRole.Archer || IsMage) && human != null && view != null && view.IsValid() && view.IsOwner() && Crew)
		{
			if (mind == null)
			{
				mind = GetComponent<MonsterAI>();
			}
			Character character = ((mind != null) ? mind.GetTargetCreature() : null);
			if (Crew && mind != null && (character == null || character.IsDead()))
			{
				character = DeckTarget() ?? HullSwimmer();
				if (character != null)
				{
					TargetOf(mind) = character;
				}
			}
			float num = RangedReach();
			if (character != null && !character.IsDead() && Vector3.Distance(transform.position, character.transform.position) <= num)
			{
				shipTarget = null;
				if (DeckPost.Walking(human))
				{
					CancelAim();
				}
				else
				{
					Stand(character, Vector3.Distance(transform.position, character.transform.position), Sees(character), Time.time, forced: false, closeOk: true);
				}
			}
			else
			{
				AimAtShip(num);
			}
		}
		Climb();
		if (Role != CorsairRole.Archer)
		{
			if (IsMage && !Crew)
			{
				Diagnose();
			}
			return;
		}
		if (Time.time >= nextCheck)
		{
			nextCheck = Time.time + 3f;
			Refill();
		}
		Aim();
		Reload();
		ManualShot();
		Diagnose();
	}

	private Character HullSwimmer()
	{
		if (ZNetScene.instance == null || view == null || !view.IsValid())
		{
			return null;
		}
		GameObject gameObject = ZNetScene.instance.FindInstance(view.GetZDO().GetZDOID(SeaNames.Key("hull")));
		PirateShip pirateShip = ((gameObject != null) ? gameObject.GetComponent<PirateShip>() : null);
		Player player = ((pirateShip != null) ? pirateShip.Swimmer : null);
		if (!(player != null) || player.IsDead() || !(Vector3.Distance(transform.position, player.transform.position) <= RangedReach()))
		{
			return null;
		}
		return player;
	}

	internal float RangedReach()
	{
		if (!IsMage)
		{
			return 34f;
		}
		ItemDrop.ItemData itemData = ((human != null) ? human.GetCurrentWeapon() : null);
		if (itemData == null)
		{
			return 8f;
		}
		return Mathf.Max(8f, itemData.m_shared.m_aiAttackRange);
	}

	private Ship NearestPlayerShip(float reach)
	{
		Ship result = null;
		float num = reach;
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (!(ship == null) && !PirateShip.Is(ship) && ship.HasPlayerOnboard() && !(ship.m_floatCollider == null))
			{
				float num2 = Vector3.Distance(ship.m_floatCollider.ClosestPoint(transform.position), transform.position);
				if (num2 < num)
				{
					num = num2;
					result = ship;
				}
			}
		}
		return result;
	}

	internal bool ShipAim(out Vector3 point)
	{
		point = Vector3.zero;
		if (shipTarget == null)
		{
			return false;
		}
		point = shipTarget.transform.position + Vector3.up * 1f;
		return true;
	}

	private void AimAtShip(float reach)
	{
		if (Time.time >= nextShipCheck)
		{
			nextShipCheck = Time.time + 0.5f;
			shipTarget = NearestPlayerShip(reach);
		}
		if (shipTarget == null || DeckPost.Walking(human))
		{
			CancelAim();
			return;
		}
		ItemDrop.ItemData itemData = human.GetCurrentWeapon();
		if (IsMage && (itemData == null || !itemData.IsWeapon()))
		{
			foreach (ItemDrop.ItemData allItem in human.GetInventory().GetAllItems())
			{
				if (allItem.IsWeapon())
				{
					human.EquipItem(allItem);
					itemData = allItem;
					break;
				}
			}
		}
		if (itemData == null || itemData.m_shared.m_attack == null)
		{
			return;
		}
		bool isMage = IsMage;
		float num = ((isMage || IsCrossbow(itemData)) ? 1f : DrawTime(itemData));
		float num2 = (isMage ? NextCast : (lastShot + Mathf.Max(2.5f, itemData.m_shared.m_aiAttackInterval)));
		if (Aimed && !isMage)
		{
			if (Time.time - AimSince > num + 2f)
			{
				CancelAim();
			}
			return;
		}
		if (Time.time < num2 - num)
		{
			CancelAim();
			return;
		}
		if (AimSince == 0f)
		{
			AimSince = Time.time;
		}
		AimNeed = num;
		if (!(Time.time - AimSince < num) && !(Time.time < num2))
		{
			if (isMage)
			{
				CastAtShip(itemData);
			}
			else
			{
				Aimed = true;
			}
		}
	}

	private void CastAtShip(ItemDrop.ItemData weapon)
	{
		if (!ShipAim(out var point))
		{
			return;
		}
		Vector3 to = point - transform.position;
		to.y = 0f;
		if (to.sqrMagnitude > 1f && Vector3.Angle(transform.forward, to) > 35f)
		{
			return;
		}
		Attack attack = weapon.m_shared.m_attack;
		AimSince = 0f;
		Aimed = false;
		LastCast = Time.time;
		NextCast = Time.time + 6f;
		if (attack.m_attackProjectile == null)
		{
			SeaLog.Limited("sea.mage.noproj", "pirates: " + weapon.m_shared.m_name + " has no projectile: this mage cannot cast at a ship.");
			return;
		}
		Vector3 eyePoint = human.GetEyePoint();
		float num = Mathf.Max(8f, attack.m_projectileVel);
		int num2 = Mathf.Clamp(Mathf.Max(1, attack.m_projectiles) * Mathf.Max(1, attack.m_projectileBursts), 1, 10);
		Vector3 normalized = (point - eyePoint).normalized;
		float num3 = Mathf.Max(1f, attack.m_projectileAccuracy);
		for (int i = 0; i < num2; i++)
		{
			Vector3 vector = Quaternion.AngleAxis(UnityEngine.Random.Range(0f - num3, num3), Vector3.up) * Quaternion.AngleAxis(UnityEngine.Random.Range(0f - num3, num3) * 0.5f, Vector3.Cross(normalized, Vector3.up)) * normalized;
			GameObject gameObject = UnityEngine.Object.Instantiate(attack.m_attackProjectile, eyePoint + vector * 0.8f, Quaternion.LookRotation(vector));
			HitData hitData = new HitData();
			hitData.m_damage.Add(weapon.GetDamage());
			hitData.m_pushForce = weapon.m_shared.m_attackForce;
			hitData.m_toolTier = (short)weapon.m_shared.m_toolTier;
			hitData.m_blockable = weapon.m_shared.m_blockable;
			hitData.m_dodgeable = weapon.m_shared.m_dodgeable;
			hitData.m_skill = weapon.m_shared.m_skillType;
			hitData.SetAttacker(human);
			hitData.m_hitType = HitData.HitType.EnemyHit;
			gameObject.GetComponent<IProjectile>()?.Setup(human, vector * num, attack.m_attackHitNoise, hitData, weapon, null);
		}
		if (zanim == null)
		{
			zanim = GetComponent<ZSyncAnimation>();
		}
		if (zanim != null && !string.IsNullOrEmpty(attack.m_attackAnimation))
		{
			zanim.SetTrigger(attack.m_attackAnimation);
		}
		SeaLog.Limited("sea.mage.ship", "pirates: a mage casts " + weapon.m_shared.m_name + " at the player's ship (" + num2 + " projectile(s)).");
	}

	internal static float SkillOf(int tier)
	{
		switch (tier)
		{
		case 1:
		case 2:
			return 0.25f;
		case 3:
			return 0.3125f;
		case 4:
			return 0.375f;
		case 5:
			return 0.4375f;
		default:
			return 0.5f;
		}
	}

	private float DrawTime(ItemDrop.ItemData weapon)
	{
		return Mathf.Lerp(5f, 3.5f, Mathf.Clamp01((float)(Tier - 2) / 4f));
	}

	internal void CancelAim()
	{
		AimSince = 0f;
		Aimed = false;
	}

	internal bool Stand(Character target, float dist, bool seen, float now, bool forced = false, bool closeOk = false)
	{
		if (human == null)
		{
			return false;
		}
		if (Crew && DeckPost.Walking(human))
		{
			CancelAim();
			return false;
		}
		if (IsMage)
		{
			foreach (ItemDrop.ItemData allItem in human.GetInventory().GetAllItems())
			{
				if (allItem.IsWeapon())
				{
					if (!allItem.m_equipped)
					{
						human.EquipItem(allItem);
					}
					break;
				}
			}
		}
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared.m_attack == null)
		{
			human.EquipBestWeapon(target, null, null, null);
			currentWeapon = human.GetCurrentWeapon();
			if (currentWeapon == null)
			{
				return false;
			}
		}
		float num = ShootRange(currentWeapon);
		float num2 = ((Crew || target == null) ? 0f : target.GetRadius());
		bool flag = AimSince > 0f;
		if (!seen || (!flag && (dist - num2 > num || (dist < 2.5f && !forced && !closeOk))))
		{
			CancelAim();
			return false;
		}
		if (IsCrossbow(currentWeapon) && !loaded)
		{
			CancelAim();
			return false;
		}
		float num3;
		if (IsMage)
		{
			num3 = 1f;
		}
		else
		{
			num3 = (IsCrossbow(currentWeapon) ? 1f : DrawTime(currentWeapon));
		}
		if (forced)
		{
			num3 = 0.5f;
		}
		float num4 = (IsMage ? NextCast : (lastShot + Mathf.Max(2.5f, currentWeapon.m_shared.m_aiAttackInterval)));
		if (Aimed)
		{
			if (now - AimSince > num3 + 2f)
			{
				CancelAim();
			}
			return false;
		}
		if (now < num4 - num3)
		{
			CancelAim();
			return false;
		}
		if (AimSince == 0f)
		{
			AimSince = now;
		}
		AimNeed = num3;
		if (Mind != null)
		{
			Mind.Alert();
		}
		if (now - AimSince >= num3)
		{
			Aimed = true;
			return false;
		}
		return true;
	}

	internal float ShootRange(ItemDrop.ItemData weapon)
	{
		if (IsMage)
		{
			if (weapon == null)
			{
				return 8f;
			}
			return Mathf.Max(8f, weapon.m_shared.m_aiAttackRange);
		}
		if (!Crew)
		{
			return 26f;
		}
		return 34f;
	}

	internal bool ShootOnTheWay()
	{
		if (Crew || (Role != CorsairRole.Archer && !IsMage) || human == null || Mind == null)
		{
			return false;
		}
		float num = ShootRange(human.GetCurrentWeapon());
		float num2 = float.MaxValue;
		if (IsMage)
		{
			foreach (ItemDrop.ItemData allItem in human.GetInventory().GetAllItems())
			{
				if (allItem.IsWeapon())
				{
					num = ShootRange(allItem);
					break;
				}
			}
		}
		Player player = null;
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && !allPlayer.InGhostMode())
			{
				Vector3 vector = allPlayer.transform.position - transform.position;
				vector.y = 0f;
				float magnitude = vector.magnitude;
				if (magnitude - allPlayer.GetRadius() <= num && magnitude < num2 && Mind.CanSeeTarget(allPlayer))
				{
					num2 = magnitude;
					player = allPlayer;
				}
			}
		}
		if (player == null)
		{
			if (human.InAttack())
			{
				human.SetMoveDir(Vector3.zero);
				return true;
			}
			TargetOf(Mind) = null;
			CancelAim();
			return false;
		}
		TargetOf(Mind) = player;
		Mind.Alert();
		Vector3 to = player.transform.position - transform.position;
		to.y = 0f;
		human.SetMoveDir(Vector3.zero);
		if (to.sqrMagnitude > 0.01f)
		{
			human.SetLookDir(to.normalized);
		}
		Stand(player, to.magnitude, seen: true, Time.time, forced: false, closeOk: true);
		if (IsMage && Aimed && Vector3.Angle(transform.forward, to) <= 25f)
		{
			human.StartAttack(player, false);
		}
		return true;
	}

	private string WhyBlind(Character who)
	{
		Player player = who as Player;
		if (player != null && (player.InGhostMode() || player.InDebugFlyMode()))
		{
			return "the player is a ghost or flies (debug)";
		}
		float num = Vector3.Distance(who.transform.position, transform.position);
		float num2 = mind.m_viewRange * who.GetStealthFactor();
		if (num > num2)
		{
			return "too far (" + num.ToString("0") + " m, he sees " + num2.ToString("0") + " m)";
		}
		float num3 = Vector3.Angle(who.transform.position - transform.position, transform.forward);
		if (!mind.IsAlerted() && num3 > mind.m_viewAngle)
		{
			return "outside his view (" + num3.ToString("0") + " deg off, he sees " + mind.m_viewAngle.ToString("0") + ")";
		}
		Vector3 eyePoint = human.GetEyePoint();
		Vector3 vector = (who.IsCrouching() ? who.GetCenterPoint() : who.GetEyePoint()) - eyePoint;
		if (Physics.Raycast(eyePoint, vector.normalized, out var hitInfo, vector.magnitude, (int)ViewBlock.GetValue(null)))
		{
			return "in the way: " + hitInfo.collider.name + " of " + hitInfo.collider.transform.root.name + ", " + hitInfo.distance.ToString("0.0") + " m from him";
		}
		return "nothing in the way (mist)";
	}

	private static bool IsCrossbow(ItemDrop.ItemData weapon)
	{
		if (weapon != null)
		{
			return (weapon.m_shared.m_ammoType ?? "").IndexOf("bolt", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}

	private void Reload()
	{
		if (view == null || !view.IsValid() || !view.IsOwner() || human == null)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		if (!IsCrossbow(currentWeapon))
		{
			loaded = false;
			reloading = false;
			return;
		}
		if (zanim == null)
		{
			zanim = GetComponent<ZSyncAnimation>();
		}
		if (zanim == null)
		{
			return;
		}
		string text = (string.IsNullOrEmpty(currentWeapon.m_shared.m_attack.m_reloadAnimation) ? "reload_crossbow" : currentWeapon.m_shared.m_attack.m_reloadAnimation);
		if (!loaded)
		{
			if (reloading && (human.IsStaggering() || human.IsDead()))
			{
				reloading = false;
				zanim.SetBool(text, value: false);
			}
			else if (!reloading)
			{
				reloading = true;
				reloadEnd = Time.time + 4f;
				zanim.SetBool(text, value: true);
			}
			else if (Time.time >= reloadEnd)
			{
				reloading = false;
				loaded = true;
				zanim.SetBool(text, value: false);
				zanim.SetTrigger(text + "_done");
			}
		}
	}

	private void ManualShot()
	{
		if (view == null || !view.IsValid() || !view.IsOwner() || human == null)
		{
			return;
		}
		if (human.IsSwimming())
		{
			Aimed = false;
			AimSince = 0f;
			return;
		}
		if (mind == null)
		{
			mind = GetComponent<MonsterAI>();
		}
		if (mind == null)
		{
			return;
		}
		Character targetCreature = mind.GetTargetCreature();
		bool flag = Crew && shipTarget != null;
		bool num;
		if (!flag)
		{
			if (!(targetCreature == null) && !targetCreature.IsDead() && !Fleeing)
			{
				num = !Aimed;
				goto IL_00e2;
			}
		}
		else if (!Fleeing)
		{
			num = !Aimed;
			goto IL_00e2;
		}
		goto IL_00e4;
		IL_00e2:
		if (!num)
		{
			ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
			if (currentWeapon == null || currentWeapon.m_shared.m_attack == null)
			{
				noShot = "no weapon";
				return;
			}
			arrow = AmmoFor(currentWeapon);
			if (arrow == null)
			{
				noShot = "no arrow prefab";
				return;
			}
			if (IsCrossbow(currentWeapon) && !loaded)
			{
				noShot = "crossbow not loaded";
				return;
			}
			if (human.InAttack())
			{
				lastShot = Time.time;
				noShot = "in the game's own attack";
				return;
			}
			if (Time.time - lastShot < Mathf.Max(2.5f, currentWeapon.m_shared.m_aiAttackInterval) || Time.time - currentWeapon.m_lastAttackTime < Mathf.Max(2.5f, currentWeapon.m_shared.m_aiAttackInterval))
			{
				noShot = "interval (last shot " + (Time.time - lastShot).ToString("0.0") + " s ago, weapon's last attack " + (Time.time - currentWeapon.m_lastAttackTime).ToString("0.0") + " s ago)";
				return;
			}
			Vector3 eyePoint = human.GetEyePoint();
			Vector3 point;
			if (flag)
			{
				ShipAim(out point);
			}
			else
			{
				point = targetCreature.GetCenterPoint();
			}
			float num2 = Vector3.Distance(eyePoint, point);
			if ((Crew && num2 > 34f) || (!flag && !Sees(targetCreature)))
			{
				noShot = "range or sight";
				return;
			}
			Vector3 to = point - transform.position;
			to.y = 0f;
			if (to.sqrMagnitude > 1f && Vector3.Angle(transform.forward, to) > 35f)
			{
				noShot = "facing away";
				return;
			}
			Inventory inventory = human.GetInventory();
			ItemDrop.ItemData ammoItem = inventory.GetAmmoItem(currentWeapon.m_shared.m_ammoType);
			if (ammoItem == null)
			{
				noShot = "no ammunition in the inventory";
				return;
			}
			GameObject gameObject = ((ammoItem.m_shared.m_attack != null && ammoItem.m_shared.m_attack.m_attackProjectile != null) ? ammoItem.m_shared.m_attack.m_attackProjectile : currentWeapon.m_shared.m_attack.m_attackProjectile);
			if (gameObject == null)
			{
				noShot = "no projectile";
				return;
			}
			float num3 = currentWeapon.m_shared.m_attack.m_projectileVel + ((ammoItem.m_shared.m_attack != null) ? ammoItem.m_shared.m_attack.m_projectileVel : 0f);
			if (!flag)
			{
				point += targetCreature.GetVelocity() * (num2 / Mathf.Max(5f, num3));
			}
			Vector3 vector = point - eyePoint;
			RaycastHit[] array = Physics.RaycastAll(eyePoint, vector.normalized, vector.magnitude, LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle"), QueryTriggerInteraction.Ignore);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit = array[i];
				if (!raycastHit.collider.transform.IsChildOf(transform) && !(raycastHit.collider.GetComponentInParent<Character>() == targetCreature) && !(raycastHit.collider.GetComponentInParent<Ship>() != null) && !Crew && Vector3.Distance(raycastHit.point, point) > 1.5f)
				{
					noShot = "cover: " + raycastHit.collider.name;
					return;
				}
			}
			noShot = "";
			lastShot = Time.time;
			currentWeapon.m_lastAttackTime = Time.time;
			if (!Crew)
			{
				SinceAttack(mind) = 0f;
			}
			Aimed = false;
			AimSince = 0f;
			if (IsCrossbow(currentWeapon))
			{
				loaded = false;
			}
			Vector3 normalized = (point - eyePoint).normalized;
			normalized.y += num2 * 0.004f;
			normalized = Quaternion.AngleAxis(UnityEngine.Random.Range(-3.5f, 3.5f), Vector3.up) * Quaternion.AngleAxis(UnityEngine.Random.Range(-2f, 2f), Vector3.Cross(normalized, Vector3.up)) * normalized;
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, eyePoint + normalized.normalized * 0.8f, Quaternion.LookRotation(normalized));
			HitData hitData = new HitData();
			hitData.m_damage.Add(currentWeapon.GetDamage());
			hitData.m_damage.Add(ammoItem.GetDamage());
			hitData.m_pushForce = currentWeapon.m_shared.m_attackForce + ammoItem.m_shared.m_attackForce;
			hitData.m_toolTier = (short)currentWeapon.m_shared.m_toolTier;
			hitData.m_blockable = currentWeapon.m_shared.m_blockable;
			hitData.m_dodgeable = currentWeapon.m_shared.m_dodgeable;
			hitData.m_skill = currentWeapon.m_shared.m_skillType;
			hitData.SetAttacker(human);
			hitData.m_hitType = HitData.HitType.EnemyHit;
			gameObject2.GetComponent<IProjectile>()?.Setup(human, normalized.normalized * num3, currentWeapon.m_shared.m_attack.m_attackHitNoise, hitData, currentWeapon, ammoItem);
			inventory.RemoveItem(ammoItem, 1);
			if (zanim == null)
			{
				zanim = GetComponent<ZSyncAnimation>();
			}
			if (zanim != null)
			{
				zanim.SetTrigger(string.IsNullOrEmpty(currentWeapon.m_shared.m_attack.m_attackAnimation) ? "bow_fire" : currentWeapon.m_shared.m_attack.m_attackAnimation);
			}
			SeaLog.Limited("sea.archer.hand", "an archer shot by hand at " + (flag ? "the player's ship" : targetCreature.name) + " from " + num2.ToString("0") + " m (the game's own attack did not come).");
			return;
		}
		goto IL_00e4;
		IL_00e4:
		noShot = "not aimed yet or no target";
	}

	private void Diagnose()
	{
		if (diagLines >= 40 || Time.time < nextDiag || view == null || !view.IsValid() || !view.IsOwner() || human == null)
		{
			return;
		}
		if (mind == null)
		{
			mind = GetComponent<MonsterAI>();
		}
		Character character = ((mind != null) ? mind.GetTargetCreature() : null);
		ZDOID uid;
		if (character == null)
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null && mind != null && Vector3.Distance(localPlayer.transform.position, transform.position) < Mathf.Max(35f, mind.m_viewRange + 5f))
			{
				nextDiag = Time.time + 5f;
				diagLines++;
				string[] array = new string[18]
				{
					IsMage ? "mage " : "archer ",
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null,
					null
				};
				uid = view.GetZDO().m_uid;
				array[1] = uid.ToString();
				array[2] = ": NO TARGET with the player ";
				array[3] = Vector3.Distance(localPlayer.transform.position, transform.position).ToString("0");
				array[4] = " m away (sees him ";
				array[5] = mind.CanSeeTarget(localPlayer).ToString();
				array[6] = (mind.CanSeeTarget(localPlayer) ? "" : (", why not: " + WhyBlind(localPlayer)));
				array[7] = ", alerted ";
				array[8] = mind.IsAlerted().ToString();
				array[9] = ", ai on ";
				array[10] = mind.enabled.ToString();
				array[11] = ", faction ";
				array[12] = human.GetFaction().ToString();
				array[13] = ", weapon ";
				array[14] = ((human.GetCurrentWeapon() != null) ? human.GetCurrentWeapon().m_shared.m_name : "NONE");
				array[15] = ", view range ";
				array[16] = mind.m_viewRange.ToString("0");
				array[17] = ").";
				SeaLog.Info(string.Concat(array));
			}
			return;
		}
		nextDiag = Time.time + 4f;
		diagLines++;
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		string text = ((arrow != null) ? human.GetInventory().CountItems(arrow.GetComponent<ItemDrop>().m_itemData.m_shared.m_name).ToString() : "?");
		Attack attack = currentWeapon?.m_shared.m_attack;
		if (!mind.CanSeeTarget(character))
		{
			string[] array2 = new string[5]
			{
				IsMage ? "mage " : "archer ",
				null,
				null,
				null,
				null
			};
			uid = view.GetZDO().m_uid;
			array2[1] = uid.ToString();
			array2[2] = ": does not see its target, why not: ";
			array2[3] = WhyBlind(character);
			array2[4] = ".";
			SeaLog.Info(string.Concat(array2));
		}
		string[] array3 = new string[23];
		array3[0] = (IsMage ? "mage " : "archer ");
		uid = view.GetZDO().m_uid;
		array3[1] = uid.ToString();
		array3[2] = ": target ";
		array3[3] = character.name;
		array3[4] = " at ";
		array3[5] = Vector3.Distance(character.transform.position, transform.position).ToString("0.0");
		array3[6] = " m, weapon ";
		array3[7] = ((currentWeapon != null) ? (currentWeapon.m_shared.m_name + " (ai range " + currentWeapon.m_shared.m_aiAttackRange.ToString("0") + "-" + currentWeapon.m_shared.m_aiAttackRangeMin.ToString("0") + ", interval " + currentWeapon.m_shared.m_aiAttackInterval.ToString("0.0") + ", angle " + currentWeapon.m_shared.m_aiAttackMaxAngle.ToString("0") + ", type " + ((attack != null) ? attack.m_attackType.ToString() : "?") + ", animation " + ((attack != null) ? attack.m_attackAnimation : "?") + ", draw " + ((attack != null) ? attack.m_drawAnimationState : "?") + ")") : "NONE");
		array3[8] = ", arrows ";
		array3[9] = text;
		array3[10] = ", in attack ";
		array3[11] = human.InAttack().ToString();
		array3[12] = ", aiming ";
		array3[13] = aiming.ToString();
		array3[14] = ", alerted ";
		array3[15] = mind.IsAlerted().ToString();
		array3[16] = ", staggering ";
		array3[17] = human.IsStaggering().ToString();
		array3[18] = ", blocking ";
		array3[19] = human.IsBlocking().ToString();
		array3[20] = ", visible target ";
		array3[21] = mind.CanSeeTarget(character).ToString();
		array3[22] = ".";
		SeaLog.Info(string.Concat(array3));
	}

	private void Aim()
	{
		if (view == null || !view.IsValid() || !view.IsOwner() || human == null)
		{
			return;
		}
		if (zanim == null)
		{
			zanim = GetComponent<ZSyncAnimation>();
		}
		if (mind == null)
		{
			mind = GetComponent<MonsterAI>();
		}
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		string value = ((currentWeapon != null && currentWeapon.m_shared.m_attack != null) ? currentWeapon.m_shared.m_attack.m_drawAnimationState : "");
		bool num = !string.IsNullOrEmpty(value) && currentWeapon.m_shared.m_attack.m_attackType == Attack.AttackType.Projectile;
		bool flag = mind != null && mind.enabled && (mind.GetTargetCreature() != null || (Crew && shipTarget != null));
		bool flag2 = (num & flag) && !Fleeing && AimSince != 0f;
		if (flag2 != aiming)
		{
			aiming = flag2;
			aimingSince = Time.time;
			if (zanim != null && !string.IsNullOrEmpty(value))
			{
				zanim.SetBool(value, flag2);
				zanim.SetFloat("drawpercent", 0f);
			}
		}
		if (aiming && AimSince != 0f && zanim != null)
		{
			zanim.SetFloat("drawpercent", Mathf.Clamp01((Time.time - AimSince) / Mathf.Max(0.2f, AimNeed)));
		}
		if (aiming && !human.InAttack() && Time.time - aimingSince > 8f && Time.time > nextReport)
		{
			nextReport = Time.time + 20f;
			Character targetCreature = mind.GetTargetCreature();
			int num2 = ((arrow != null) ? human.GetInventory().CountItems(arrow.GetComponent<ItemDrop>().m_itemData.m_shared.m_name) : (-1));
			Vector3 to = ((targetCreature != null) ? (targetCreature.transform.position - transform.position) : Vector3.zero);
			to.y = 0f;
			SeaLog.Warn("an archer aims at " + ((targetCreature != null) ? (Vector3.Distance(targetCreature.transform.position, transform.position).ToString("0") + " m") : "nothing") + " for " + (Time.time - aimingSince).ToString("0") + " s and does not shoot (arrows " + num2 + ", weapon " + currentWeapon.m_shared.m_name + ", ai range " + currentWeapon.m_shared.m_aiAttackRange.ToString("0") + ", facing " + ((to.sqrMagnitude > 0.01f) ? (Vector3.Angle(transform.forward, to).ToString("0") + " deg off the target") : "-") + ", sees the target " + (targetCreature != null && Sees(targetCreature)) + ", the last reason for no shot: " + noShot + ").");
		}
	}

	private GameObject AmmoFor(ItemDrop.ItemData weapon)
	{
		if (weapon == null || ZNetScene.instance == null)
		{
			return arrow;
		}
		bool flag = (weapon.m_shared.m_ammoType ?? "").IndexOf("bolt", StringComparison.OrdinalIgnoreCase) >= 0;
		if (Tier == 7)
		{
			return ZNetScene.instance.GetPrefab(flag ? "BoltCharred" : "ArrowCharred");
		}
		ZNetScene instance = ZNetScene.instance;
		string text;
		if (flag)
		{
			text = ((weapon.m_shared.m_name.IndexOf("ripper", StringComparison.OrdinalIgnoreCase) >= 0) ? "BoltCarapace" : "BoltBlackmetal");
		}
		else
		{
			text = "ArrowBronze";
		}
		return instance.GetPrefab(text);
	}

	private void Refill()
	{
		if (human == null)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = human.GetCurrentWeapon();
		if (currentWeapon == null || string.IsNullOrEmpty(currentWeapon.m_shared.m_ammoType))
		{
			return;
		}
		arrow = AmmoFor(currentWeapon);
		if (arrow == null)
		{
			return;
		}
		Inventory inventory = human.GetInventory();
		if (inventory != null)
		{
			ItemDrop.ItemData itemData = arrow.GetComponent<ItemDrop>().m_itemData;
			if (inventory.CountItems(itemData.m_shared.m_name) < 20)
			{
				ItemDrop.ItemData itemData2 = itemData.Clone();
				itemData2.m_dropPrefab = arrow;
				itemData2.m_stack = Mathf.Min(60, itemData2.m_shared.m_maxStackSize);
				inventory.AddItem(itemData2);
			}
		}
	}
}
