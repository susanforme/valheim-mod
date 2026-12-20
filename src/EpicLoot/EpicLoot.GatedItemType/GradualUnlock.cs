using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EpicLoot.Biomes;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.GatedItemType;

public static class GradualUnlock
{
	internal enum View
	{
		FullyUnlocked,
		Rolling,
		Possible
	}

	public readonly struct Scope : IDisposable
	{
		private readonly bool _exempt;

		private readonly bool _restoreView;

		private readonly View _previous;

		internal Scope(bool exempt, bool restoreView, View previous)
		{
			_exempt = exempt;
			_restoreView = restoreView;
			_previous = previous;
		}

		public void Dispose()
		{
			if (_exempt)
			{
				_exemptDepth--;
			}
			if (_restoreView)
			{
				_view = _previous;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "OnDeath")]
	private static class Character_OnDeath_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance)
		{
			try
			{
				CreditAttackers(__instance);
			}
			catch (Exception arg)
			{
				EpicLoot.LogError($"[GradualUnlock] {arg}");
			}
		}
	}

	public const string SaveKey = "randyknapp.mods.epicloot+BiomeKills";

	private const string KillRpc = "el.BiomeKill";

	private static readonly int[] MilestonePercents = new int[4] { 25, 50, 75, 100 };

	private static View _view = View.FullyUnlocked;

	private static int _exemptDepth;

	private static readonly Dictionary<Heightmap.Biome, bool> _rolledTiers = new Dictionary<Heightmap.Biome, bool>();

	private static Player _loadedFor;

	private static readonly Dictionary<long, Dictionary<string, int>> _killsByWorld = new Dictionary<long, Dictionary<string, int>>();

	private static IReadOnlyList<BiomeDefinition> _tierSource;

	private static readonly Dictionary<Heightmap.Biome, Heightmap.Biome> _tierOf = new Dictionary<Heightmap.Biome, Heightmap.Biome>();

	private static readonly Dictionary<Heightmap.Biome, int> _tierKills = new Dictionary<Heightmap.Biome, int>();

	private static bool _totalsValid;

	private static Player _totalsFor;

	private static long _totalsWorld;

	internal static Scope RollFor(GatedItemTypeMode mode)
	{
		if (mode != GatedItemTypeMode.CurrentBiomeGradualUnlock)
		{
			return default;
		}
		Scope result = new Scope(exempt: false, restoreView: true, _view);
		_view = View.Rolling;
		_rolledTiers.Clear();
		return result;
	}

	internal static Scope PossibleFor(GatedItemTypeMode mode)
	{
		if (mode != GatedItemTypeMode.CurrentBiomeGradualUnlock)
		{
			return default;
		}
		Scope result = new Scope(exempt: false, restoreView: true, _view);
		_view = View.Possible;
		return result;
	}

	public static Scope ExemptIfBoss(string characterName)
	{
		if (EpicLoot.GetGatedItemTypeMode() != GatedItemTypeMode.CurrentBiomeGradualUnlock || string.IsNullOrEmpty(characterName) || ZNetScene.instance == null)
		{
			return default;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(characterName);
		Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character == null || !character.IsBoss())
		{
			return default;
		}
		_exemptDepth++;
		return new Scope(exempt: true, restoreView: false, _view);
	}

	internal static bool IsItemTierOpen(GatedItemDetails details)
	{
		if (details?.RequiredBosses == null)
		{
			return true;
		}
		foreach (string requiredBoss in details.RequiredBosses)
		{
			Heightmap.Biome firstBiomeForBossKey = BiomeDataManager.GetFirstBiomeForBossKey(requiredBoss);
			if (firstBiomeForBossKey != Heightmap.Biome.None && !IsTierOpen(firstBiomeForBossKey))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsTierOpen(Heightmap.Biome tier)
	{
		if (_exemptDepth > 0)
		{
			return true;
		}
		if (_view == View.Rolling && _rolledTiers.TryGetValue(tier, out var value))
		{
			return value;
		}
		float unlockChance = GetUnlockChance(tier);
		switch (_view)
		{
		case View.Rolling:
		{
			bool flag = unlockChance >= 1f || UnityEngine.Random.value < unlockChance;
			_rolledTiers[tier] = flag;
			return flag;
		}
		case View.Possible:
			return unlockChance > 0f;
		default:
			return unlockChance >= 1f;
		}
	}

	public static float GetUnlockChance(Heightmap.Biome tier)
	{
		int unlockKills = BiomeDataManager.GetUnlockKills(tier);
		if (unlockKills <= 0)
		{
			return 1f;
		}
		return Mathf.Clamp01((float)GetTierKills(tier) / (float)unlockKills);
	}

	public static Heightmap.Biome GetTier(Heightmap.Biome biome)
	{
		EnsureTiers();
		if (!_tierOf.TryGetValue(biome, out var value))
		{
			return biome;
		}
		return value;
	}

	private static void EnsureTiers()
	{
		IReadOnlyList<BiomeDefinition> biomesInOrder = BiomeDataManager.BiomesInOrder;
		if (biomesInOrder != _tierSource)
		{
			_tierSource = biomesInOrder;
			_tierOf.Clear();
			for (int i = 0; i < biomesInOrder.Count; i++)
			{
				_tierOf[biomesInOrder[i].Biome] = FindTier(biomesInOrder[i].Biome);
			}
			_totalsValid = false;
		}
	}

	private static Heightmap.Biome FindTier(Heightmap.Biome biome)
	{
		Heightmap.Biome result = biome;
		int num = BiomeDataManager.GetOrder(biome);
		foreach (string bossKey in BiomeDataManager.GetBossKeys(biome))
		{
			Heightmap.Biome firstBiomeForBossKey = BiomeDataManager.GetFirstBiomeForBossKey(bossKey);
			int order = BiomeDataManager.GetOrder(firstBiomeForBossKey);
			if (firstBiomeForBossKey != Heightmap.Biome.None && order < num)
			{
				result = firstBiomeForBossKey;
				num = order;
			}
		}
		return result;
	}

	public static int GetTierKills(Heightmap.Biome tier)
	{
		EnsureTotals();
		if (!_tierKills.TryGetValue(tier, out var value))
		{
			return 0;
		}
		return value;
	}

	private static void EnsureTotals()
	{
		EnsureTiers();
		Player localPlayer = Player.m_localPlayer;
		long num = ZNet.m_world?.m_uid ?? 0;
		if (_totalsValid && (object)localPlayer == _totalsFor && num == _totalsWorld)
		{
			return;
		}
		_tierKills.Clear();
		Dictionary<string, int> dictionary = CurrentWorldKills(create: false);
		_totalsFor = localPlayer;
		_totalsWorld = num;
		_totalsValid = true;
		if (dictionary == null)
		{
			return;
		}
		IReadOnlyList<BiomeDefinition> biomesInOrder = BiomeDataManager.BiomesInOrder;
		for (int i = 0; i < biomesInOrder.Count; i++)
		{
			if (dictionary.TryGetValue(biomesInOrder[i].Name, out var value))
			{
				Heightmap.Biome tier = GetTier(biomesInOrder[i].Biome);
				_tierKills.TryGetValue(tier, out var value2);
				_tierKills[tier] = value2 + value;
			}
		}
	}

	public static int GetKills(Heightmap.Biome biome)
	{
		Dictionary<string, int> dictionary = CurrentWorldKills(create: false);
		if (dictionary == null || !dictionary.TryGetValue(BiomeDataManager.GetName(biome), out var value))
		{
			return 0;
		}
		return value;
	}

	public static bool SetKills(Heightmap.Biome biome, int count)
	{
		Player localPlayer = Player.m_localPlayer;
		Dictionary<string, int> dictionary = CurrentWorldKills(create: true);
		if (localPlayer == null || dictionary == null)
		{
			return false;
		}
		string name = BiomeDataManager.GetName(biome);
		if (count > 0)
		{
			dictionary[name] = count;
		}
		else
		{
			dictionary.Remove(name);
		}
		_totalsValid = false;
		Save(localPlayer);
		return true;
	}

	private static bool IsCounting()
	{
		return EpicLoot.GetGatedItemTypeMode() == GatedItemTypeMode.CurrentBiomeGradualUnlock;
	}

	public static void RegisterRPC(ZRoutedRpc routedRpc)
	{
		routedRpc.Register("el.BiomeKill", (long sender, int biome) =>
		{
			Credit((Heightmap.Biome)biome);
		});
	}

	private static void CreditAttackers(Character character)
	{
		if (!IsCounting() || character == null || character.IsPlayer() || character.IsTamed() || ZNet.instance == null || WorldGenerator.instance == null)
		{
			return;
		}
		ZNetView nview = character.m_nview;
		if (nview == null || !nview.IsValid() || !nview.IsOwner())
		{
			return;
		}
		Heightmap.Biome biome = WorldGenerator.instance.GetBiome(character.transform.position);
		if (!BiomeDataManager.IsKnown(biome))
		{
			return;
		}
		ZDO zDO = nview.GetZDO();
		foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
		{
			int s_attackers = ZDOVars.s_attackers;
			if (!zDO.GetBool(s_attackers + player.m_name))
			{
				continue;
			}
			ZDOID characterID = player.m_characterID;
			if (characterID.IsNone())
			{
				continue;
			}
			if (player.m_characterID == ZNet.instance.LocalPlayerCharacterID && Player.m_localPlayer != null)
			{
				Credit(biome);
				continue;
			}
			ZRoutedRpc instance = ZRoutedRpc.instance;
			if (instance != null)
			{
				characterID = player.m_characterID;
				instance.InvokeRoutedRPC(characterID.UserID, "el.BiomeKill", (int)biome);
			}
		}
	}

	private static void Credit(Heightmap.Biome biome)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && IsCounting() && BiomeDataManager.IsKnown(biome))
		{
			Dictionary<string, int> dictionary = CurrentWorldKills(create: true);
			Heightmap.Biome tier = GetTier(biome);
			int tierKills = GetTierKills(tier);
			string name = BiomeDataManager.GetName(biome);
			dictionary.TryGetValue(name, out var value);
			dictionary[name] = value + 1;
			_totalsValid = false;
			Save(localPlayer);
			ShowMilestone(localPlayer, tier, tierKills, tierKills + 1);
		}
	}

	private static void ShowMilestone(Player player, Heightmap.Biome tier, int before, int after)
	{
		long num = BiomeDataManager.GetUnlockKills(tier);
		if (num <= 0 || !BiomeDataManager.HasAllBossKeys(tier))
		{
			return;
		}
		int num2 = -1;
		int[] milestonePercents = MilestonePercents;
		foreach (int num3 in milestonePercents)
		{
			long num4 = num3 * num;
			if ((long)before * 100L < num4 && (long)after * 100L >= num4)
			{
				num2 = num3;
			}
		}
		if (num2 >= 0)
		{
			string text = Localization.instance.Localize(BiomeDataManager.GetLocalizationToken(tier));
			player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$mod_epicloot_gradualunlock_milestone", text, num2.ToString(CultureInfo.InvariantCulture)), 0, null, log: true);
		}
	}

	public static IEnumerable<string> Describe()
	{
		yield return $"Item Drop Limits: {EpicLoot.GetGatedItemTypeMode()}, world {ZNet.m_world?.m_uid ?? 0}";
		foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
		{
			Heightmap.Biome tier = GetTier(item.Biome);
			int kills = GetKills(item.Biome);
			if (tier != item.Biome)
			{
				yield return $"{item.Name}: {kills} kills, counted toward {BiomeDataManager.GetName(tier)}";
				continue;
			}
			int unlockKills = item.UnlockKills;
			int tierKills = GetTierKills(tier);
			string text;
			if (item.BossDefeatedKeys.Count != 0)
			{
				text = (BiomeDataManager.HasAllBossKeys(tier) ? "boss defeated" : "boss alive");
			}
			else
			{
				text = "ungated";
			}
			string text2 = ((unlockKills <= 0) ? "no kills needed" : $"{tierKills}/{unlockKills} kills, {GetUnlockChance(tier):0%}");
			yield return item.Name + ": " + text2 + ", " + text;
		}
	}

	private static Dictionary<string, int> CurrentWorldKills(bool create)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		if (_loadedFor != localPlayer)
		{
			Load(localPlayer);
		}
		long key = ZNet.m_world?.m_uid ?? 0;
		if (!_killsByWorld.TryGetValue(key, out var value) & create)
		{
			value = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			_killsByWorld[key] = value;
		}
		return value;
	}

	private static void Load(Player player)
	{
		_killsByWorld.Clear();
		_loadedFor = player;
		if (!player.m_customData.TryGetValue("randyknapp.mods.epicloot+BiomeKills", out var value) || string.IsNullOrEmpty(value))
		{
			return;
		}
		string[] array = value.Split(new char[1] { ';' });
		foreach (string text in array)
		{
			int num = text.IndexOf(':');
			if (num <= 0 || !long.TryParse(text.Substring(0, num), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				continue;
			}
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			string[] array2 = text.Substring(num + 1).Split(new char[1] { ',' });
			foreach (string text2 in array2)
			{
				int num2 = text2.IndexOf('=');
				if (num2 > 0 && int.TryParse(text2.Substring(num2 + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) && result2 > 0)
				{
					dictionary[text2.Substring(0, num2)] = result2;
				}
			}
			_killsByWorld[result] = dictionary;
		}
	}

	private static void Save(Player player)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<long, Dictionary<string, int>> item in _killsByWorld.Where((KeyValuePair<long, Dictionary<string, int>> w) => w.Value.Count > 0))
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(';');
			}
			stringBuilder.Append(item.Key.ToString(CultureInfo.InvariantCulture)).Append(':');
			stringBuilder.Append(string.Join(",", item.Value.Select((KeyValuePair<string, int> e) => e.Key + "=" + e.Value.ToString(CultureInfo.InvariantCulture))));
		}
		player.m_customData["randyknapp.mods.epicloot+BiomeKills"] = stringBuilder.ToString();
	}
}
