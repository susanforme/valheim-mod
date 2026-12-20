using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot;

public static class CreatureLootGate
{
	public const string ZdoNoLootKey = "el-noloot";

	private static readonly List<Func<Character, bool>> Filters = new List<Func<Character, bool>>();

	private static readonly HashSet<Func<Character, bool>> ReportedFilters = new HashSet<Func<Character, bool>>();

	private const float LatchLifetimeSeconds = 5f;

	private static Character _latchedCharacter;

	private static bool _latchedCancelled;

	private static float _latchedStamp;

	public static bool AddFilter(Func<Character, bool> filter)
	{
		if (filter == null || Filters.Contains(filter))
		{
			return false;
		}
		Filters.Add(filter);
		return true;
	}

	public static bool RemoveFilter(Func<Character, bool> filter)
	{
		ReportedFilters.Remove(filter);
		if (filter != null)
		{
			return Filters.Remove(filter);
		}
		return false;
	}

	public static bool HasNoLootFlag(Character character)
	{
		return ((character != null && character.m_nview != null) ? character.m_nview.GetZDO() : null)?.GetBool("el-noloot") ?? false;
	}

	public static bool IsCancelled(CharacterDrop characterDrop)
	{
		if (characterDrop != null)
		{
			return IsCancelled(characterDrop.m_character);
		}
		return false;
	}

	public static bool IsCancelled(Character character)
	{
		if (character == null)
		{
			return false;
		}
		if (_latchedCharacter == character && Time.time - _latchedStamp <= 5f)
		{
			return _latchedCancelled;
		}
		string text;
		if (HasNoLootFlag(character))
		{
			text = "flag";
		}
		else
		{
			text = (AskFilters(character) ? null : "filter");
		}
		_latchedCharacter = character;
		_latchedCancelled = text != null;
		_latchedStamp = Time.time;
		if (_latchedCancelled)
		{
			EpicLoot.Log("Epic Loot drops cancelled for " + EpicLoot.GetCharacterCleanName(character) + " by a " + text + ".");
		}
		return _latchedCancelled;
	}

	private static bool AskFilters(Character character)
	{
		Func<Character, bool>[] array = Filters.ToArray();
		foreach (Func<Character, bool> func in array)
		{
			try
			{
				if (!func(character))
				{
					return false;
				}
			}
			catch (Exception arg)
			{
				if (ReportedFilters.Add(func))
				{
					EpicLoot.LogErrorForce($"[EpicLoot.API] Creature loot filter threw: {arg}");
				}
			}
		}
		return true;
	}
}
