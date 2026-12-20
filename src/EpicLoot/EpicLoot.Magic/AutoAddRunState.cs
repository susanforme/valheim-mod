using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using EpicLoot.Config;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Magic;

internal static class AutoAddRunState
{
	private class Record
	{
		public string Fingerprint;
	}

	private const int Format = 2;

	private static readonly string[] ConfigFiles = new string[4] { "iteminfo.json", "loottables.json", "adventuredata.json", "itemsorter.json" };

	private static string FilePath => Path.Combine(Paths.ConfigPath, "EpicLoot", "autoadd-state.json");

	internal static string DescribeGameInputs(IEnumerable<string> equipmentLines, IEnumerable<string> magicMats, IEnumerable<string> selfKillingItems)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("format ").Append(Format).Append('\n');
		stringBuilder.Append(InstalledMods.Describe());
		stringBuilder.Append("settings ").Append(ELConfig.AutoAddEquipment.Value).Append(',')
			.Append(ELConfig.AutoRemoveEquipmentNotFound.Value)
			.Append(',')
			.Append(ELConfig.OnlyAddEquipmentWithRecipes.Value)
			.Append(',')
			.Append(ELConfig.AutoAddRemoveEquipmentFromVendor.Value)
			.Append(',')
			.Append(ELConfig.AutoAddRemoveEquipmentFromLootLists.Value)
			.Append('\n');
		AppendSorted(stringBuilder, "equipment", equipmentLines);
		AppendSorted(stringBuilder, "magic materials", magicMats);
		AppendSorted(stringBuilder, "self-killing", selfKillingItems);
		AppendSorted(stringBuilder, "objectdb", from item in ObjectDB.instance.m_items
			where item != null
			select item.name);
		AppendSorted(stringBuilder, "recipes", ObjectDB.instance.m_recipes.Where((Recipe recipe) => recipe != null).Select(DescribeRecipe));
		return stringBuilder.ToString();
	}

	internal static string Fingerprint(string gameInputs)
	{
		StringBuilder stringBuilder = new StringBuilder(gameInputs);
		string[] configFiles = ConfigFiles;
		foreach (string text in configFiles)
		{
			string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), text);
			stringBuilder.Append(text).Append(' ').Append(File.Exists(path) ? InstalledMods.Hash(File.ReadAllText(path)) : "missing")
				.Append('\n');
		}
		return InstalledMods.Hash(stringBuilder.ToString());
	}

	internal static bool Matches(string fingerprint)
	{
		try
		{
			return File.Exists(FilePath) && JsonConvert.DeserializeObject<Record>(File.ReadAllText(FilePath))?.Fingerprint == fingerprint;
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Could not read " + FilePath + ", the equipment auto-add pass runs: " + ex.Message);
			return false;
		}
	}

	internal static void Save(string fingerprint)
	{
		try
		{
			File.WriteAllText(FilePath, JsonConvert.SerializeObject(new Record
			{
				Fingerprint = fingerprint
			}, Formatting.Indented));
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Could not write " + FilePath + ": " + ex.Message);
		}
	}

	private static string DescribeRecipe(Recipe recipe)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append((recipe.m_item != null) ? recipe.m_item.name : "").Append('|').Append(recipe.m_enabled)
			.Append('|')
			.Append((recipe.m_craftingStation != null) ? recipe.m_craftingStation.name : "")
			.Append('|');
		Piece.Requirement[] array = recipe.m_resources ?? Array.Empty<Piece.Requirement>();
		foreach (Piece.Requirement requirement in array)
		{
			stringBuilder.Append((requirement?.m_resItem != null) ? requirement.m_resItem.name : "").Append(',');
		}
		return stringBuilder.ToString();
	}

	private static void AppendSorted(StringBuilder text, string heading, IEnumerable<string> lines)
	{
		text.Append(heading).Append('\n');
		foreach (string item in lines.OrderBy((string line) => line, StringComparer.Ordinal))
		{
			text.Append(item).Append('\n');
		}
	}
}
