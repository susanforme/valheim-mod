using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using StarLevelSystem;
using UnityEngine;

namespace EpicLoot.Adventure;

[RequireComponent(typeof(Character))]
public class BountyTarget : MonoBehaviour
{
	private static bool _starLevelsUnusable;

	private static readonly List<BountyTarget> _instances = new List<BountyTarget>();

	private BountyInfo _bountyInfo;

	private string _monsterID;

	private bool _isAdd;

	private Character _character;

	private ZDO _zdo;

	[UsedImplicitly]
	public void Awake()
	{
		_character = GetComponent<Character>();
		Character character = _character;
		character.m_onDeath = (Action)Delegate.Combine(character.m_onDeath, new Action(OnDeath));
		_zdo = _character.m_nview.GetZDO();
		_instances.Add(this);
		if (HasBeenSetup())
		{
			Reinitialize();
		}
		else if (_zdo.IsOwner())
		{
			BaseAI component = gameObject.GetComponent<BaseAI>();
			if ((bool)component)
			{
				component.SetAlerted(true);
			}
		}
	}

	[UsedImplicitly]
	public void OnDestroy()
	{
		_instances.Remove(this);
		if (_character != null)
		{
			Character character = _character;
			character.m_onDeath = (Action)Delegate.Remove(character.m_onDeath, new Action(OnDeath));
		}
	}

	public static Character FindClosestInRange(Vector3 point, float range)
	{
		Character result = null;
		float num = range;
		foreach (BountyTarget instance in _instances)
		{
			if (instance._bountyInfo != null && !instance._character.IsDead())
			{
				float num2 = Vector3.Distance(point, instance.transform.position);
				if (num2 < num)
				{
					result = instance._character;
					num = num2;
				}
			}
		}
		return result;
	}

	private bool HasBeenSetup()
	{
		return !string.IsNullOrEmpty(_zdo.GetString("BountyID"));
	}

	private void OnDeath()
	{
		if (_bountyInfo == null)
		{
			EpicLoot.LogWarning("Bounty target died with no bounty info: " + _monsterID + " (" + (_isAdd ? "minion" : "target") + "); not reporting the slay.");
		}
		else
		{
			EpicLoot.Log("Reporting bounty kill: " + _monsterID + " (" + (_isAdd ? "minion" : "target") + ")");
			ZRoutedRpc.instance.InvokeRoutedRPC("SlayBountyTarget", _zdo.m_uid, _monsterID, _isAdd);
		}
	}

	public void Initialize(BountyInfo bounty, string monsterID, bool isAdd)
	{
		_zdo.Set("BountyID", bounty.ID);
		ZPackage zPackage = new ZPackage();
		bounty.ToPackage(zPackage);
		zPackage.SetPos(0);
		_zdo.Set("BountyData", zPackage.GetBase64());
		_zdo.Set("MonsterID", monsterID);
		_zdo.Set("IsAdd", isAdd);
		_zdo.Set("BountyTargetName", GetTargetName(_character.m_name, isAdd, bounty.TargetName));
		_character.SetLevel(GetTargetLevel(bounty, monsterID, isAdd));
		_character.m_baseAI.SetPatrolPoint();
		Reinitialize(spawning: true);
	}

	public void Reinitialize(bool spawning = false)
	{
		string text = _zdo.GetString("BountyData");
		ZPackage pkg = new ZPackage(text);
		try
		{
			_bountyInfo = BountyInfo.FromPackage(pkg);
		}
		catch (Exception)
		{
			Debug.LogError("[EpicLoot] Error loading bounty info on creature (" + name + ")! Possibly old or outdated bounty target, destroying creature.\nBountyData:\n" + text);
			DestroyInstance();
			return;
		}
		_monsterID = _zdo.GetString("MonsterID");
		_isAdd = _zdo.GetBool("IsAdd");
		_character.m_name = _zdo.GetString("BountyTargetName");
		_character.m_boss = !_isAdd;
		ApplyHealthBonus(spawning);
	}

	private void ApplyHealthBonus(bool spawning)
	{
		float maxHealthModifier = GetMaxHealthModifier(_bountyInfo, _isAdd);
		bool flag = _character.m_nview.IsOwner();
		if (StarLevelSystem.API.IsAvailable && !_starLevelsUnusable)
		{
			try
			{
				if (flag)
				{
					StarLevelSystem.API.SetCreatureSpawnManaged(_character);
				}
				StarLevelSystem.API.SetCreatureBaseAttribute(_character, 0, maxHealthModifier);
				if (flag)
				{
					StarLevelSystem.API.ApplyCreatureUpdates(_character);
				}
				return;
			}
			catch (Exception arg)
			{
				_starLevelsUnusable = true;
				EpicLoot.LogWarningForce("StarLevelSystem's creature API could not be used; bounty creature " + $"health falls back to EpicLoot's own multiplier for this session. {arg}");
			}
		}
		if (!flag)
		{
			return;
		}
		if (spawning)
		{
			_character.SetMaxHealth(_character.GetMaxHealth() * maxHealthModifier);
			return;
		}
		float maxHealth = _character.GetMaxHealth();
		if (Mathf.Approximately(maxHealth, _character.GetMaxHealthBase() * (float)_character.GetLevel()))
		{
			float num = maxHealth - _character.GetHealth();
			float num2 = maxHealth * maxHealthModifier;
			_character.SetMaxHealth(num2);
			_character.SetHealth(num2 - num);
		}
	}

	private void DestroyInstance()
	{
		_zdo.SetOwner(ZDOMan.GetSessionID());
		_character.m_nview.Destroy();
	}

	private static float GetMaxHealthModifier(BountyInfo bounty, bool isAdd)
	{
		if (isAdd)
		{
			return AdventureDataManager.Config.Bounties.AddsHealthMultiplier;
		}
		if (bounty.RewardGold > 0)
		{
			return AdventureDataManager.Config.Bounties.GoldHealthMultiplier;
		}
		return AdventureDataManager.Config.Bounties.IronHealthMultiplier;
	}

	private static string GetTargetName(string originalName, bool isAdd, string targetName)
	{
		if (!isAdd)
		{
			if (!string.IsNullOrEmpty(targetName))
			{
				return targetName;
			}
			return originalName;
		}
		return Localization.instance.Localize("$mod_epicloot_bounties_minionname", originalName);
	}

	private static int GetTargetLevel(BountyInfo bounty, string monsterID, bool isAdd)
	{
		if (isAdd)
		{
			foreach (BountyTargetInfo add in bounty.Adds)
			{
				if (add.MonsterID == monsterID)
				{
					return add.Level;
				}
			}
			return 1;
		}
		return bounty.Target.Level;
	}
}
