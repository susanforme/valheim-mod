using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using BepInEx;
using Common;
using EpicLoot.Adventure.Feature;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Adventure;

public class BountyManagmentSystem : MonoBehaviour
{
	private BountyLedger _bountyLedger;

	private static BountyManagmentSystem _instance;

	private const string LedgerIdentifier = "randyknapp.mods.epicloot.BountyLedger";

	private static string _ledgerSaveDirectory = Path.Combine(Paths.ConfigPath, "EpicLoot", "BountySaves");

	private string _ledgerSaveFile;

	public static BountyManagmentSystem Instance => _instance;

	public BountyLedger BountyLedger => _bountyLedger;

	public void Awake()
	{
		Directory.CreateDirectory(_ledgerSaveDirectory);
		_ledgerSaveFile = Path.Combine(_ledgerSaveDirectory, string.Format("{0}.{1}.dat", "randyknapp.mods.epicloot.BountyLedger", ZNet.m_world.m_uid));
		_instance = this;
	}

	public void Start()
	{
		LoadBounties();
	}

	private void SaveBounties()
	{
		try
		{
			string value = JsonConvert.SerializeObject(_bountyLedger);
			using FileStream stream = File.Create(_ledgerSaveFile);
			using StreamWriter streamWriter = new StreamWriter(stream);
			streamWriter.Write(value);
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce("Could not save the bounty ledger (" + _ledgerSaveFile + "): " + ex.Message);
		}
	}

	private void LoadBounties()
	{
		if (!Common.Utils.IsServer())
		{
			return;
		}
		if (ZoneSystem.instance == null)
		{
			EpicLoot.LogWarning("ZoneSystem not ready when loading the bounty ledger; retrying.");
			Invoke("LoadBounties", 0f);
			return;
		}
		List<string> globalKeys = ZoneSystem.instance.GetGlobalKeys();
		if (File.Exists(_ledgerSaveFile))
		{
			try
			{
				BinaryFormatter binaryFormatter = new BinaryFormatter();
				using FileStream fileStream = File.Open(_ledgerSaveFile, FileMode.Open);
				using StreamReader streamReader = new StreamReader(fileStream);
				try
				{
					string value = streamReader.ReadToEnd();
					_bountyLedger = JsonConvert.DeserializeObject<BountyLedger>(value);
				}
				catch
				{
					fileStream.Position = 0L;
					_bountyLedger = binaryFormatter.Deserialize(fileStream) as BountyLedger;
				}
			}
			catch (Exception ex)
			{
				EpicLoot.LogErrorForce("Could not read the bounty ledger (" + _ledgerSaveFile + "): " + ex.Message + ". A new ledger will be started.");
				_bountyLedger = null;
			}
		}
		else
		{
			string text = globalKeys.Find((string x) => x.StartsWith("randyknapp.mods.epicloot.BountyLedger", StringComparison.OrdinalIgnoreCase))?.Substring("randyknapp.mods.epicloot.BountyLedger".Length);
			if (!text.IsNullOrWhiteSpace())
			{
				try
				{
					_bountyLedger = JsonConvert.DeserializeObject<BountyLedger>(text);
				}
				catch (Exception)
				{
					Debug.LogWarning("[EpicLoot] WARNING! Could not load bounty kill ledger, kills made by other players may not have counted towards your bounties.");
				}
			}
		}
		if (_bountyLedger == null)
		{
			_bountyLedger = new BountyLedger
			{
				WorldID = ZNet.m_world.m_uid
			};
		}
		foreach (string item in globalKeys.Where((string globalKey) => globalKey.StartsWith("randyknapp.mods.epicloot.BountyLedger", StringComparison.OrdinalIgnoreCase)))
		{
			ZoneSystem.instance.m_globalKeys.Remove(item);
		}
	}

	public void Save()
	{
		if (Common.Utils.IsServer() && BountyLedger != null)
		{
			SaveBounties();
		}
	}
}
