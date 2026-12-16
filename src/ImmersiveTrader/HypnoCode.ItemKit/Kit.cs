using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;

namespace HypnoCode.ItemKit;

internal static class Kit
{
	internal static ManualLogSource Log;

	internal static string Name = "Mod";

	internal static string AssetPrefix = "";

	internal static Func<string, string> Translator = (string s) => s;

	internal static string DevFolder;

	internal static readonly Dictionary<string, Action<GameObject, ItemDef>> Extras = new Dictionary<string, Action<GameObject, ItemDef>>();

	private static readonly List<ItemFile> files = new List<ItemFile>();

	internal static string Translate(string english)
	{
		if (!string.IsNullOrEmpty(english))
		{
			return Translator(english);
		}
		return english;
	}

	internal static void Warn(string text)
	{
		Log.LogWarning(Name + ": " + text);
	}

	internal static void Info(string text)
	{
		Log.LogInfo(Name + ": " + text);
	}

	internal static void Start()
	{
		PrefabManager.OnVanillaPrefabsAvailable += Make;
		try
		{
			new Harmony("hypnocode.itemkit." + Name).CreateClassProcessor(typeof(GenderSwitch)).Patch();
		}
		catch (Exception ex)
		{
			Log.LogError(Name + ": the gender switch of the item kit failed to patch: " + ex.Message);
		}
	}

	internal static byte[] Raw(string file)
	{
		if (!string.IsNullOrEmpty(DevFolder))
		{
			string path = Path.Combine(DevFolder, file);
			if (File.Exists(path))
			{
				return File.ReadAllBytes(path);
			}
		}
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(AssetPrefix + file);
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private static IEnumerable<string> Manifests()
	{
		SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.Ordinal);
		string[] manifestResourceNames = Assembly.GetExecutingAssembly().GetManifestResourceNames();
		foreach (string text in manifestResourceNames)
		{
			if (text.StartsWith(AssetPrefix + "item.", StringComparison.Ordinal) && text.EndsWith(".json", StringComparison.Ordinal))
			{
				sortedSet.Add(text.Substring(AssetPrefix.Length));
			}
		}
		if (!string.IsNullOrEmpty(DevFolder) && Directory.Exists(DevFolder))
		{
			manifestResourceNames = Directory.GetFiles(DevFolder, "item.*.json");
			foreach (string path in manifestResourceNames)
			{
				sortedSet.Add(Path.GetFileName(path));
			}
		}
		return sortedSet;
	}

	private static void Make()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Make;
		int num = 0;
		int num2 = 0;
		foreach (string item in Manifests())
		{
			ItemFile itemFile;
			try
			{
				itemFile = JsonConvert.DeserializeObject<ItemFile>(Encoding.UTF8.GetString(Raw(item)));
			}
			catch (Exception ex)
			{
				Warn(item + " cannot be read: " + ex.Message);
				continue;
			}
			if (itemFile == null)
			{
				continue;
			}
			files.Add(itemFile);
			Check(item, itemFile);
			foreach (ItemDef item2 in itemFile.Items)
			{
				if (string.IsNullOrEmpty(item2.Id) || item2.Id.IndexOfAny(new char[3] { ' ', '(', ')' }) >= 0)
				{
					Warn(item + ": an item has no usable Id (no spaces or brackets: the game cuts a prefab name there): '" + item2.Id + "'");
					num2++;
				}
				else if (Builder.Build(item2, itemFile))
				{
					num++;
				}
				else
				{
					num2++;
				}
			}
		}
		Info(num + " items made" + ((num2 > 0) ? (", " + num2 + " failed (see the warnings)") : "") + ".");
	}

	private static void Check(string name, ItemFile file)
	{
		foreach (SetDef set in file.Sets)
		{
			int num = Enumerable.Count(file.Items, (ItemDef i) => i.Set == set.Id);
			int num2 = ((set.Size > 0) ? set.Size : num);
			if (string.IsNullOrEmpty(set.Id) || set.Id.IndexOf(' ') >= 0)
			{
				Warn(name + ": a set has no usable Id: '" + set.Id + "'");
			}
			if (num2 <= 1)
			{
				Warn(name + ": the set " + set.Id + " has " + num2 + " piece(s): the game ignores a set of 1.");
			}
			else if (num < num2)
			{
				Warn(name + ": the set " + set.Id + " needs " + num2 + " pieces but " + num + " items name it: it can never be completed.");
			}
		}
		foreach (ItemDef item in file.Items.Where((ItemDef i) => !string.IsNullOrEmpty(i.Set) && file.Sets.All((SetDef s) => s.Id != i.Set)))
		{
			Warn(name + ": " + item.Id + " names the set " + item.Set + " which is not defined.");
		}
	}

	internal static void JoinSet(ItemDrop.ItemData.SharedData shared, string setId, ItemFile file)
	{
		SetDef setDef = file.Sets.FirstOrDefault((SetDef s) => s.Id == setId);
		if (setDef != null)
		{
			int num = Enumerable.Count(file.Items, (ItemDef i) => i.Set == setId);
			if (string.IsNullOrEmpty(setDef.Effect.Name))
			{
				setDef.Effect.Name = setDef.Name;
			}
			string file2 = ((!string.IsNullOrEmpty(setDef.Icon)) ? setDef.Icon : (from i in file.Items
				where i.Set == setId && !string.IsNullOrEmpty(i.Icon)
				select i.Icon).FirstOrDefault());
			shared.m_setName = setDef.Id;
			shared.m_setSize = ((setDef.Size > 0) ? setDef.Size : num);
			shared.m_setStatusEffect = Effects.Get("SetEffect_" + setDef.Id, setDef.Effect, Textures.Icon(file2));
		}
	}
}
