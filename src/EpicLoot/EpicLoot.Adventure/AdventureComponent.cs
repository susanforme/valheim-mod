using System;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Adventure;

[RequireComponent(typeof(Player))]
public class AdventureComponent : MonoBehaviour
{
	public const string SaveDataKey = "randyknapp.mods.epicloot+AdventureSaveData";

	private const string UnreadableSaveDataKey = "randyknapp.mods.epicloot+AdventureSaveData.unreadable";

	private Player _player;

	public AdventureSaveDataList SaveData = new AdventureSaveDataList();

	public void Awake()
	{
		_player = GetComponent<Player>();
		Load();
	}

	public void Load()
	{
		if (_player.m_knownTexts.TryGetValue("randyknapp.mods.epicloot+AdventureSaveData", out var value))
		{
			if (!_player.m_customData.ContainsKey("randyknapp.mods.epicloot+AdventureSaveData"))
			{
				_player.m_customData.Add("randyknapp.mods.epicloot+AdventureSaveData", value);
			}
			_player.m_knownTexts.Remove("randyknapp.mods.epicloot+AdventureSaveData");
		}
		if (_player.m_customData.TryGetValue("randyknapp.mods.epicloot+AdventureSaveData", out var value2))
		{
			SaveData = Deserialize(value2);
			if (SaveData == null)
			{
				_player.m_customData["randyknapp.mods.epicloot+AdventureSaveData.unreadable"] = value2;
				EpicLoot.LogErrorForce("Could not read " + _player.GetPlayerName() + "'s bounties and treasure maps; the unreadable data is kept in the character file under \"randyknapp.mods.epicloot+AdventureSaveData.unreadable\".");
				SaveData = new AdventureSaveDataList();
			}
			int num = 0;
			foreach (AdventureSaveData allSaveDatum in SaveData.AllSaveData)
			{
				num += allSaveDatum.Bounties.RemoveAll((BountyInfo x) => x.State == BountyState.InProgress && x.PlayerID == 0);
			}
			if (num > 0)
			{
				EpicLoot.LogWarning($"Removed {num} invalid bounties");
			}
		}
		else
		{
			SaveData = new AdventureSaveDataList();
		}
	}

	private static AdventureSaveDataList Deserialize(string data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return new AdventureSaveDataList();
		}
		if (!data.StartsWith("{"))
		{
			try
			{
				return AdventureSaveDataList.FromPackage(new ZPackage(data));
			}
			catch (Exception)
			{
			}
		}
		try
		{
			return JsonConvert.DeserializeObject<AdventureSaveDataList>(data);
		}
		catch (Exception)
		{
			return null;
		}
	}

	public void Save()
	{
		PruneStaleRecords();
		ZPackage zPackage = new ZPackage();
		SaveData.ToPackage(zPackage);
		zPackage.SetPos(0);
		_player.m_customData["randyknapp.mods.epicloot+AdventureSaveData"] = zPackage.GetBase64();
		if (_player == Player.m_localPlayer)
		{
			API.RaiseAdventureDataChanged();
		}
	}

	private void PruneStaleRecords()
	{
		if (ZNet.m_world == null || EnvMan.instance == null || AdventureDataManager.Bounties == null || AdventureDataManager.TreasureMaps == null || AdventureDataManager.Gamble == null)
		{
			return;
		}
		int currentInterval = AdventureDataManager.Bounties.GetCurrentInterval();
		int currentInterval2 = AdventureDataManager.TreasureMaps.GetCurrentInterval();
		int currentInterval3 = AdventureDataManager.Gamble.GetCurrentInterval();
		foreach (AdventureSaveData allSaveDatum in SaveData.AllSaveData)
		{
			allSaveDatum.PruneStaleRecords(currentInterval, currentInterval2, currentInterval3);
		}
	}
}
