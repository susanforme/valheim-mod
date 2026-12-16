using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dummy;

internal static class Training
{
	internal static bool Active;

	internal static bool Paused;

	internal static bool BlockMode;

	internal static bool Resting;

	internal static bool Approaching;

	private static float approachUntil;

	internal static TrainingDummyBase Dummy;

	internal static string Note = "";

	internal static int Swings;

	internal static int Gains;

	private static float remaining;

	private static float nextAttack;

	private static float nextBlock;

	private static float nextSave;

	private static float nextBeat;

	private static float blockHeldAt;

	private static Vector3 anchor;

	private static Rigidbody frozenBody;

	private static RigidbodyConstraints savedConstraints;

	private static bool blocking;

	private static readonly HashSet<Skills.SkillType> Melee = new HashSet<Skills.SkillType>
	{
		Skills.SkillType.Swords,
		Skills.SkillType.Knives,
		Skills.SkillType.Clubs,
		Skills.SkillType.Polearms,
		Skills.SkillType.Spears,
		Skills.SkillType.Axes,
		Skills.SkillType.Pickaxes,
		Skills.SkillType.Unarmed
	};

	private static readonly HashSet<Skills.SkillType> Ranged = new HashSet<Skills.SkillType>
	{
		Skills.SkillType.Bows,
		Skills.SkillType.Crossbows
	};

	private static readonly Dictionary<ItemDrop.ItemData, float> durability = new Dictionary<ItemDrop.ItemData, float>();

	private static readonly Dictionary<string, int> ammoSeen = new Dictionary<string, int>();

	private static bool drawing;

	private static readonly MethodInfo BlockAttack = AccessTools.Method(typeof(Humanoid), "BlockAttack", new Type[2]
	{
		typeof(HitData),
		typeof(Character)
	});

	private const float StandDistance = 1f;

	private static bool loggedGap;

	internal static string NothingToTrain => DummySettings.T("You stupid? What do you want to train with it?");

	internal static string NeedShield => DummySettings.T("You need a shield in your hand to train blocking.");

	internal static float Remaining
	{
		get
		{
			if (!Active)
			{
				if (!(Dummy != null))
				{
					return 0f;
				}
				return Dummy.Stored;
			}
			return remaining;
		}
	}

	private static void Freeze(Player player)
	{
		Unfreeze();
		Rigidbody rigidbody = ((player != null) ? player.GetComponent<Rigidbody>() : null);
		if (!(rigidbody == null))
		{
			frozenBody = rigidbody;
			savedConstraints = rigidbody.constraints;
			rigidbody.constraints = savedConstraints | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
		}
	}

	private static void Unfreeze()
	{
		if (frozenBody != null)
		{
			frozenBody.constraints = savedConstraints;
		}
		frozenBody = null;
	}

	internal static void Capabilities(Player player, out bool canAttack, out bool canBlock, out string weapon)
	{
		canAttack = (canBlock = false);
		weapon = "nothing";
		if (!(player == null))
		{
			ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
			ItemDrop.ItemData leftItem = player.LeftItem;
			if (currentWeapon != null)
			{
				canAttack = Melee.Contains(currentWeapon.m_shared.m_skillType) || Ranged.Contains(currentWeapon.m_shared.m_skillType);
				weapon = ((Localization.instance != null) ? Localization.instance.Localize(currentWeapon.m_shared.m_name) : currentWeapon.m_shared.m_name);
			}
			canBlock = leftItem != null && leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield;
		}
	}

	internal static Sprite TrainingIcon(Player player, bool block)
	{
		if (player == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = (block ? player.LeftItem : player.GetCurrentWeapon());
		try
		{
			return itemData?.GetIcon();
		}
		catch
		{
			return null;
		}
	}

	internal static ItemDrop.ItemData TrainedItem(Player player, bool block)
	{
		if (!(player == null))
		{
			if (!block)
			{
				return player.GetCurrentWeapon();
			}
			return player.LeftItem;
		}
		return null;
	}

	internal static Skills.SkillType TrainedSkill(Player player, bool block)
	{
		if (player == null)
		{
			return Skills.SkillType.None;
		}
		if (block)
		{
			return Skills.SkillType.Blocking;
		}
		return player.GetCurrentWeapon()?.m_shared.m_skillType ?? Skills.SkillType.None;
	}

	internal static string SkillName(Skills.SkillType skill)
	{
		string text = "$skill_" + skill.ToString().ToLowerInvariant();
		if (Localization.instance == null)
		{
			return skill.ToString();
		}
		return Localization.instance.Localize(text);
	}

	internal static bool SetMode(bool block)
	{
		Player localPlayer = Player.m_localPlayer;
		Capabilities(localPlayer, out var canAttack, out var canBlock, out var weapon);
		if (block ? (!canBlock) : (!canAttack))
		{
			Say(block ? NeedShield : NothingToTrain);
			return false;
		}
		BlockMode = block;
		blocking = false;
		drawing = false;
		ammoSeen.Clear();
		if (!block && IsRanged(localPlayer) && AmmoOf(localPlayer).Count == 0)
		{
			Say(DummySettings.T("Put some ammunition in your inventory first (it is not used up)."));
			BlockMode = true;
			return false;
		}
		Say(block ? DummySettings.T("Training the block.") : DummySettings.F("Training: {0}.", weapon));
		return true;
	}

	internal static bool Swinging(TrainingDummyBase dummy)
	{
		if (Active && !Paused && !Approaching)
		{
			return (object)Dummy == dummy;
		}
		return false;
	}

	internal static bool Start(TrainingDummyBase dummy, bool blockMode)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || dummy == null)
		{
			return false;
		}
		if (dummy.BusyWithOther)
		{
			Say(DummySettings.T("Somebody else is training on this dummy."));
			return false;
		}
		if (dummy.Stored < 0.05f)
		{
			Say(DummySettings.NeedMaterials);
			return false;
		}
		Capabilities(localPlayer, out var canAttack, out var canBlock, out var weapon);
		if (blockMode ? (!canBlock) : (!canAttack))
		{
			Say(blockMode ? NeedShield : NothingToTrain);
			return false;
		}
		BlockMode = blockMode;
		if (!blockMode && IsRanged(localPlayer) && AmmoOf(localPlayer).Count == 0)
		{
			Say(DummySettings.T("Put some ammunition in your inventory first (it is not used up)."));
			return false;
		}
		durability.Clear();
		ammoSeen.Clear();
		drawing = false;
		Dummy = dummy;
		BlockMode = blockMode;
		remaining = dummy.Stored;
		Active = true;
		Paused = false;
		Resting = false;
		Swings = 0;
		Gains = 0;
		nextAttack = Time.time + 0.6f;
		nextBlock = Time.time + 1.5f;
		nextSave = Time.time + 1f;
		blocking = false;
		dummy.Stamp(on: true);
		Approaching = false;
		if (Far(localPlayer, training: false))
		{
			Approaching = true;
			approachUntil = Time.time + 8f;
		}
		else
		{
			Settle(localPlayer);
		}
		Say(blockMode ? DummySettings.T("Training the block.") : DummySettings.F("Training: {0}.", weapon), warning: false);
		return true;
	}

	private static void Settle(Player player)
	{
		Approaching = false;
		anchor = player.transform.position;
		Freeze(player);
	}

	internal static void Resume()
	{
		if (!Active || Dummy == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && Far(localPlayer, training: true))
		{
			Say(DummySettings.T("Step up to the dummy to continue."));
			return;
		}
		if (localPlayer != null)
		{
			anchor = localPlayer.transform.position;
		}
		Paused = false;
		Resting = false;
		nextAttack = Time.time + 0.6f;
		Say(DummySettings.T("Training continues."), warning: false);
	}

	internal static void Pause(string why)
	{
		if (Active)
		{
			Stop(why, quit: true);
		}
	}

	internal static void Stop(string why, bool quit = false)
	{
		TrainingDummyBase dummy = Dummy;
		bool active = Active;
		if (Dummy != null)
		{
			Save();
			Dummy.Stamp(on: false);
		}
		Unfreeze();
		Active = false;
		Paused = false;
		Resting = false;
		Approaching = false;
		blocking = false;
		Dummy = null;
		if (why != "")
		{
			Say(why, warning: false);
		}
		if ((quit & active) && dummy != null)
		{
			dummy.Scold();
		}
	}

	private static void Save()
	{
		if (Dummy != null && Active)
		{
			Dummy.SetStored(remaining);
		}
	}

	internal static void Add(float minutes)
	{
		remaining = Mathf.Min(TrainingItems.Capacity, remaining + minutes);
		Save();
	}

	private static void Say(string text, bool warning = true)
	{
		Note = text;
		if (Player.m_localPlayer != null && text != "")
		{
			Player.m_localPlayer.Message((!warning) ? MessageHud.MessageType.TopLeft : MessageHud.MessageType.Center, text);
		}
	}

	internal static bool IsRanged(Player player)
	{
		ItemDrop.ItemData itemData = ((player != null) ? player.GetCurrentWeapon() : null);
		if (!BlockMode && itemData != null)
		{
			return Ranged.Contains(itemData.m_shared.m_skillType);
		}
		return false;
	}

	private static float Gap(Player player)
	{
		Vector3 vector = Dummy.Closest(player.transform.position) - player.transform.position;
		vector.y = 0f;
		return vector.magnitude;
	}

	private static bool Far(Player player, bool training)
	{
		if (Dummy == null)
		{
			return true;
		}
		if (IsRanged(player))
		{
			return Gap(player) > 30f;
		}
		float num = Gap(player);
		if (!loggedGap)
		{
			loggedGap = true;
			DummySettings.Log.LogInfo("Training Dummy: gap to the dummy " + num.ToString("0.00") + " m, colliders: " + Dummy.ColliderKinds());
		}
		return num > 1f + (training ? 1.5f : 0.4f);
	}

	private static Dictionary<string, int> AmmoOf(Player player)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null)
		{
			return dictionary;
		}
		string ammoType = currentWeapon.m_shared.m_ammoType;
		if (string.IsNullOrEmpty(ammoType))
		{
			return dictionary;
		}
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (allItem.m_shared.m_ammoType == ammoType && allItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo && allItem.m_dropPrefab != null)
			{
				dictionary.TryGetValue(allItem.m_dropPrefab.name, out var value);
				dictionary[allItem.m_dropPrefab.name] = value + allItem.m_stack;
			}
		}
		return dictionary;
	}

	private static void Guard(Player player)
	{
		ItemDrop.ItemData[] array = new ItemDrop.ItemData[2]
		{
			player.GetCurrentWeapon(),
			player.LeftItem
		};
		foreach (ItemDrop.ItemData itemData in array)
		{
			if (itemData != null && itemData.m_shared.m_useDurability)
			{
				if (!durability.TryGetValue(itemData, out var value))
				{
					durability[itemData] = itemData.m_durability;
				}
				else if (itemData.m_durability < value)
				{
					itemData.m_durability = value;
				}
				else
				{
					durability[itemData] = itemData.m_durability;
				}
			}
		}
		if (!IsRanged(player))
		{
			return;
		}
		Dictionary<string, int> dictionary = AmmoOf(player);
		foreach (KeyValuePair<string, int> item in ammoSeen)
		{
			dictionary.TryGetValue(item.Key, out var value2);
			if (value2 < item.Value)
			{
				GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(item.Key) : null);
				if (gameObject != null)
				{
					player.GetInventory().AddItem(gameObject, item.Value - value2);
				}
			}
		}
		ammoSeen.Clear();
		foreach (KeyValuePair<string, int> item2 in AmmoOf(player))
		{
			ammoSeen[item2.Key] = item2.Value;
		}
	}

	internal static void Tick()
	{
		if (!Active)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || Dummy == null)
		{
			Stop("");
		}
		else if (Approaching)
		{
			Vector3 vector = Dummy.Closest(localPlayer.transform.position) - localPlayer.transform.position;
			vector.y = 0f;
			if (vector.sqrMagnitude > 0.0001f)
			{
				localPlayer.SetLookDir(vector.normalized);
			}
			if (Gap(localPlayer) <= 1f)
			{
				Settle(localPlayer);
				nextAttack = Time.time + 0.6f;
			}
			else if (Time.time >= approachUntil)
			{
				Stop(DummySettings.T("You cannot reach the dummy."));
			}
			else if (Time.time >= nextSave)
			{
				nextSave = Time.time + 1f;
				Dummy.Stamp(on: true);
			}
		}
		else if (!Paused)
		{
			if (Far(localPlayer, training: true))
			{
				Pause("");
				return;
			}
			if (IsRanged(localPlayer))
			{
				localPlayer.SetLookDir((Dummy.Center() - localPlayer.GetEyePoint()).normalized);
			}
			else
			{
				Vector3 vector2 = Dummy.Closest(localPlayer.transform.position) - localPlayer.transform.position;
				vector2.y = 0f;
				if (vector2.sqrMagnitude > 0.0001f)
				{
					localPlayer.SetLookDir(vector2.normalized);
				}
			}
			Guard(localPlayer);
			float staminaPercentage = localPlayer.GetStaminaPercentage();
			if (!Resting && staminaPercentage < DummySettings.LowStamina.Value)
			{
				Resting = true;
				Note = DummySettings.T("Resting: waiting for stamina.");
			}
			else if (Resting && staminaPercentage >= DummySettings.ResumeStamina.Value)
			{
				Resting = false;
				Note = DummySettings.T("Training.");
			}
			remaining -= Time.deltaTime / 60f;
			if (Time.time >= nextSave)
			{
				nextSave = Time.time + 1f;
				Save();
				Dummy.Stamp(on: true);
			}
			if (remaining <= 0f)
			{
				remaining = 0f;
				Save();
				Stop(DummySettings.T("The training is over."));
			}
		}
		else if (Time.time >= nextSave)
		{
			nextSave = Time.time + 2f;
			Dummy.Stamp(on: true);
		}
	}

	internal static void Hold()
	{
		if (!Active || Paused || Approaching)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 position = localPlayer.transform.position;
		if (!(new Vector3(position.x - anchor.x, 0f, position.z - anchor.z).sqrMagnitude < 0.0004f))
		{
			position.x = anchor.x;
			position.z = anchor.z;
			localPlayer.transform.position = position;
			Rigidbody component = localPlayer.GetComponent<Rigidbody>();
			if (component != null)
			{
				component.position = position;
				component.linearVelocity = new Vector3(0f, component.linearVelocity.y, 0f);
			}
		}
	}

	internal static void Controls(ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun)
	{
		if (Paused)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (Approaching)
		{
			if (DummySettings.PauseOnMove.Value && ((movedir.sqrMagnitude > 0.01f) | jump))
			{
				Stop("");
				return;
			}
			movedir = new Vector3(0f, 0f, 1f);
			run = false;
			jump = false;
			crouch = false;
			autoRun = false;
			attack = false;
			attackHold = false;
			secondaryAttack = false;
			secondaryAttackHold = false;
			block = false;
			blockHold = false;
			return;
		}
		if (DummySettings.PauseOnMove.Value && ((movedir.sqrMagnitude > 0.01f) | jump))
		{
			Pause("");
			return;
		}
		movedir = Vector3.zero;
		run = false;
		jump = false;
		crouch = false;
		autoRun = false;
		secondaryAttack = false;
		secondaryAttackHold = false;
		if (BlockMode)
		{
			attack = false;
			attackHold = false;
			blockHold = !Resting;
			block = !Resting && !blocking;
			blocking = !Resting;
			return;
		}
		block = false;
		blockHold = false;
		if (localPlayer != null && IsRanged(localPlayer))
		{
			RangedControls(localPlayer, ref attack, ref attackHold);
		}
		else if (!Resting && localPlayer != null && !localPlayer.InAttack() && Time.time >= nextAttack)
		{
			attack = true;
			attackHold = false;
			nextAttack = Time.time + 0.3f;
			Swings++;
		}
		else
		{
			attack = false;
			attackHold = false;
		}
	}

	private static void RangedControls(Player player, ref bool attack, ref bool attackHold)
	{
		attack = false;
		attackHold = false;
		if (Resting)
		{
			drawing = false;
			return;
		}
		Attack attack2 = player.GetCurrentWeapon()?.m_shared.m_attack;
		if (attack2 == null)
		{
			return;
		}
		if (attack2.m_requiresReload && !player.IsWeaponLoaded())
		{
			attack = !player.InAttack();
			attackHold = true;
		}
		else if (attack2.m_bowDraw)
		{
			if (!drawing && !player.InAttack() && Time.time >= nextAttack)
			{
				attack = true;
				attackHold = true;
				drawing = true;
			}
			else if (drawing)
			{
				if (player.GetAttackDrawPercentage() >= 0.98f)
				{
					drawing = false;
					attackHold = false;
					nextAttack = Time.time + 0.5f;
					Swings++;
				}
				else
				{
					attackHold = true;
				}
			}
		}
		else if (!player.InAttack() && Time.time >= nextAttack)
		{
			attack = true;
			nextAttack = Time.time + 0.5f;
			Swings++;
		}
	}

	private static void TakeBlockedHit(Player player)
	{
		if (BlockAttack == null)
		{
			return;
		}
		try
		{
			HitData hitData = new HitData();
			hitData.m_damage.m_blunt = 1f;
			hitData.m_dir = -player.transform.forward;
			hitData.m_point = player.transform.position + player.transform.forward + Vector3.up;
			hitData.m_pushForce = 0f;
			hitData.m_staggerMultiplier = 0f;
			hitData.m_blockable = true;
			hitData.m_dodgeable = false;
			BlockAttack.Invoke(player, new object[2] { hitData, null });
		}
		catch (Exception ex)
		{
			DummySettings.Log.LogWarning("The blocked hit failed: " + ex.Message);
		}
	}
}
