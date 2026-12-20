using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

public static class PieceLoader
{
	public class LoadedGameObjects
	{
		public GameObject Prefab { get; set; }

		public Sprite Sprite { get; set; }

		public GameObject ScenePrefab { get; set; }

		public Piece ScenePiece { get; set; }
	}

	public class PieceCost
	{
		public string Prefab { get; set; }

		public int Amount { get; set; }

		public bool Refundable { get; set; } = true;
	}

	public class PieceConfigs
	{
		public ConfigEntry<bool> Enabled { get; set; }

		public ConfigEntry<bool> RequiresWorkbench { get; set; }

		public ConfigEntry<string> Workbench { get; set; }

		public ConfigEntry<string> PieceCategory { get; set; }

		public ConfigEntry<string> PieceCost { get; set; }

		public List<PieceCost> UpdatedCost { get; set; } = new List<PieceCost>();
	}

	public class BuildPiece
	{
		public string Name { get; set; }

		public bool Enabled { get; set; } = true;

		public string Prefab { get; set; }

		public string Sprite { get; set; }

		public string Category { get; set; } = PieceCategories.Misc;

		public string PieceTable { get; set; } = PieceTables.Hammer;

		public string Workbench { get; set; } = "piece_workbench";

		public bool RequiresWorkbench { get; set; } = true;

		public bool AllowedInDungeons { get; set; }

		public List<PieceCost> PieceCost { get; set; } = new List<PieceCost>();

		public LoadedGameObjects Objs { get; set; }

		public PieceConfigs Cfgs { get; set; }
	}

	private static readonly List<BuildPiece> BuildPieces = new List<BuildPiece>();

	private static bool PiecesReady = false;

	public static void Register(BuildPiece jbuildpiece, AssetBundle assetBundle = null)
	{
		AssetBundle assetBundle2 = assetBundle ?? ModContext.AssetBundle;
		if (assetBundle2 == null)
		{
			ModLogger.LogError("No asset bundle available; piece '" + jbuildpiece.Name + "' will not be registered.");
			return;
		}
		LoadedGameObjects loadedGameObjects = new LoadedGameObjects();
		loadedGameObjects.Prefab = LoadBundleAsset<GameObject>(assetBundle2, jbuildpiece.Prefab, ".prefab");
		if (loadedGameObjects.Prefab == null)
		{
			ModLogger.LogError("Could not find prefab '" + jbuildpiece.Prefab + "' in the asset bundle; piece '" + jbuildpiece.Name + "' will not be registered.");
			return;
		}
		if (!string.IsNullOrEmpty(jbuildpiece.Sprite))
		{
			loadedGameObjects.Sprite = LoadBundleAsset<Sprite>(assetBundle2, jbuildpiece.Sprite, ".png");
		}
		jbuildpiece.Objs = loadedGameObjects;
		jbuildpiece.Cfgs = new PieceConfigs();
		InitialPieceSetup(jbuildpiece);
		BuildPieces.Add(jbuildpiece);
		PrefabManager.OnPrefabsRegistered += ResolveAndApplyScenePrefab;
		void ResolveAndApplyScenePrefab()
		{
			GameObject gameObject = ResolveScenePrefab(jbuildpiece.Prefab);
			if (gameObject == null)
			{
				ModLogger.LogWarning("Could not find a scene prefab named '" + jbuildpiece.Prefab + "' with a Piece component after prefab registration; skipping in-place setup for " + jbuildpiece.Name + ".");
			}
			else
			{
				jbuildpiece.Objs.ScenePrefab = gameObject;
				jbuildpiece.Objs.ScenePiece = gameObject.GetComponent<Piece>();
				PiecesReady = true;
				ApplyWorkbench(jbuildpiece);
				ApplyCategory(jbuildpiece);
				ApplyRecipe(jbuildpiece);
			}
		}
	}

	private static GameObject ResolveScenePrefab(string prefabName)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(prefabName);
		if (prefab != null && prefab.GetComponent<Piece>() != null)
		{
			return prefab;
		}
		List<GameObject> list = (from obj in Resources.FindObjectsOfTypeAll<GameObject>()
			where obj.name == prefabName && obj.GetComponent<Piece>() != null
			select obj).ToList();
		if (ModContext.DebugEnabled)
		{
			ModLogger.LogInfo($"Found {list.Count} scene object(s) named '{prefabName}' with a Piece component.");
		}
		return list.FirstOrDefault();
	}

	private static T LoadBundleAsset<T>(AssetBundle bundle, string name, string suffix) where T : UnityEngine.Object
	{
		T val = bundle.LoadAsset<T>(name);
		if (val != null)
		{
			return val;
		}
		if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
		{
			return bundle.LoadAsset<T>(name + suffix);
		}
		return null;
	}

	private static void InitialPieceSetup(BuildPiece jbuildpiece)
	{
		jbuildpiece.Cfgs.RequiresWorkbench = ConfigBinder.BindServerConfig(jbuildpiece.Name, "Requires Workbench", jbuildpiece.RequiresWorkbench, "Whether " + jbuildpiece.Name + " requires a crafting station to be built at all.");
		jbuildpiece.Cfgs.RequiresWorkbench.SettingChanged += RequiredBench_SettingChanged;
		jbuildpiece.Cfgs.Workbench = ConfigBinder.BindServerConfig(jbuildpiece.Name, "Workbench", jbuildpiece.Workbench, "The table required to allow building this piece, eg: 'forge', 'piece_workbench', 'blackforge', 'piece_artisanstation'.");
		jbuildpiece.Cfgs.Workbench.SettingChanged += RequiredBench_SettingChanged;
		jbuildpiece.Cfgs.Enabled = ConfigBinder.BindServerConfig(jbuildpiece.Name, "Enabled", jbuildpiece.Enabled, "Enable/Disable the " + jbuildpiece.Name + ".");
		jbuildpiece.Cfgs.Enabled.SettingChanged += BuildRecipeChanged_SettingChanged;
		jbuildpiece.Cfgs.PieceCategory = ConfigBinder.BindServerConfig(jbuildpiece.Name, "Piece Category", jbuildpiece.Category, "Piece category for building.", PieceCategories.GetAcceptableValueList());
		jbuildpiece.Cfgs.PieceCategory.SettingChanged += CraftingCategory_SettingChanged;
		List<string> list = new List<string>();
		foreach (PieceCost item in jbuildpiece.PieceCost)
		{
			list.Add($"{item.Prefab},{item.Amount},{item.Refundable}");
		}
		string text = string.Join("|", list.ToArray());
		jbuildpiece.Cfgs.PieceCost = ConfigBinder.BindServerConfig(jbuildpiece.Name, "Building Cost", text, "Cost to build. Find item ids: https://valheim.fandom.com/wiki/Item_IDs Format: resouce_id,amount,refund eg: Wood,8,true|LeatherScraps,4,false", null, advanced: true);
		if (!PieceRecipeConfigUpdater(jbuildpiece, jbuildpiece.Cfgs.PieceCost.Value, during_runtime: false))
		{
			ModLogger.LogWarning(jbuildpiece.Name + " has an invalid piece cost. The default will be used instead.");
			PieceRecipeConfigUpdater(jbuildpiece, text, during_runtime: false);
		}
		jbuildpiece.Cfgs.PieceCost.SettingChanged += BuildRecipeChanged_SettingChanged;
		PieceConfigDrawer.Attach(jbuildpiece);
		if (jbuildpiece.Cfgs.UpdatedCost.Count == 0)
		{
			ModLogger.LogError(jbuildpiece.Name + " has no valid build cost (empty or unparseable PieceCost); skipping registration so it cannot be built for free.");
			return;
		}
		List<RequirementConfig> list2 = new List<RequirementConfig>();
		foreach (PieceCost item2 in jbuildpiece.Cfgs.UpdatedCost)
		{
			list2.Add(new RequirementConfig
			{
				Item = item2.Prefab,
				Amount = item2.Amount,
				Recover = item2.Refundable
			});
		}
		PieceConfig pieceConfig = new PieceConfig
		{
			CraftingStation = ResolveWorkbenchName(jbuildpiece),
			PieceTable = jbuildpiece.PieceTable,
			Category = jbuildpiece.Cfgs.PieceCategory.Value,
			AllowedInDungeons = jbuildpiece.AllowedInDungeons,
			Icon = jbuildpiece.Objs.Sprite,
			Requirements = list2.ToArray()
		};
		PieceManager.Instance.AddPiece(new CustomPiece(jbuildpiece.Objs.Prefab, fixReference: true, pieceConfig));
		void BuildRecipeChanged_SettingChanged(object sender, EventArgs e)
		{
			if (PiecesReady && !(jbuildpiece.Objs.ScenePiece == null))
			{
				ConfigChangeDebouncer.Schedule(sender, () =>
				{
					if (sender is ConfigEntry<string> configEntry)
					{
						if (ModContext.DebugEnabled)
						{
							ModLogger.LogInfo("Recieved new piece config " + configEntry.Value);
						}
						if (!PieceRecipeConfigUpdater(jbuildpiece, configEntry.Value))
						{
							return;
						}
					}
					ApplyRecipe(jbuildpiece);
				});
			}
		}
		void CraftingCategory_SettingChanged(object sender, EventArgs e)
		{
			if (PiecesReady && !(jbuildpiece.Objs.ScenePiece == null))
			{
				ConfigChangeDebouncer.Schedule(jbuildpiece.Cfgs.PieceCategory, () =>
				{
					ApplyCategory(jbuildpiece);
				});
			}
		}
		void RequiredBench_SettingChanged(object sender, EventArgs e)
		{
			if (PiecesReady && !(jbuildpiece.Objs.ScenePiece == null))
			{
				ConfigChangeDebouncer.Schedule(jbuildpiece.Cfgs.Workbench, () =>
				{
					ApplyWorkbench(jbuildpiece);
				});
			}
		}
	}

	private static string ResolveWorkbenchName(BuildPiece jbuildpiece)
	{
		bool num = jbuildpiece.Cfgs.RequiresWorkbench?.Value ?? true;
		string value = jbuildpiece.Cfgs.Workbench.Value;
		if (!num || string.IsNullOrEmpty(value) || value.ToLower() == "none")
		{
			return null;
		}
		return value;
	}

	private static void ApplyWorkbench(BuildPiece jbuildpiece)
	{
		Piece scenePiece = jbuildpiece.Objs.ScenePiece;
		if (scenePiece == null)
		{
			return;
		}
		string text = ResolveWorkbenchName(jbuildpiece);
		if (text == null)
		{
			if (ModContext.DebugEnabled)
			{
				ModLogger.LogInfo("Setting required crafting station for " + jbuildpiece.Name + " to none.");
			}
			scenePiece.m_craftingStation = null;
			return;
		}
		CraftingStation craftingStation = PrefabManager.Instance.GetPrefab(text)?.GetComponent<CraftingStation>();
		if (craftingStation == null)
		{
			ModLogger.LogWarning("Required crafting station does not exist or does not have a crafting station component, check your prefab name (" + text + ").");
			return;
		}
		if (ModContext.DebugEnabled)
		{
			ModLogger.LogInfo("Setting crafting station to " + text + ".");
		}
		scenePiece.m_craftingStation = craftingStation;
	}

	private static void ApplyCategory(BuildPiece jbuildpiece)
	{
		Piece scenePiece = jbuildpiece.Objs.ScenePiece;
		if (!(scenePiece == null))
		{
			Piece.PieceCategory? pieceCategory = PieceManager.Instance.GetPieceCategory(jbuildpiece.Cfgs.PieceCategory.Value);
			if (!pieceCategory.HasValue)
			{
				pieceCategory = PieceManager.Instance.AddPieceCategory(jbuildpiece.Cfgs.PieceCategory.Value);
			}
			scenePiece.m_category = pieceCategory.Value;
		}
	}

	private static void ApplyRecipe(BuildPiece jbuildpiece)
	{
		Piece scenePiece = jbuildpiece.Objs.ScenePiece;
		if (scenePiece == null)
		{
			return;
		}
		if (!jbuildpiece.Cfgs.Enabled.Value)
		{
			scenePiece.m_enabled = false;
			return;
		}
		List<RequirementConfig> list = new List<RequirementConfig>();
		if (ModContext.DebugEnabled)
		{
			ModLogger.LogInfo("Validating and building requirementsConfig");
		}
		foreach (PieceCost item in jbuildpiece.Cfgs.UpdatedCost)
		{
			if (PrefabManager.Instance.GetPrefab(item.Prefab) == null)
			{
				if (ModContext.DebugEnabled)
				{
					ModLogger.LogInfo(item.Prefab + " is not a valid prefab, skipping recipe update.");
				}
				return;
			}
			if (ModContext.DebugEnabled)
			{
				ModLogger.LogInfo($"Checking entry {item.Prefab} amount:{item.Amount} refund?:{item.Refundable}");
			}
			list.Add(new RequirementConfig
			{
				Item = item.Prefab,
				Amount = item.Amount,
				Recover = item.Refundable
			});
		}
		if (ModContext.DebugEnabled)
		{
			ModLogger.LogInfo("Updating Piece.");
		}
		List<Piece.Requirement> list2 = new List<Piece.Requirement>();
		foreach (RequirementConfig item2 in list)
		{
			Piece.Requirement requirement = new Piece.Requirement();
			requirement.m_resItem = PrefabManager.Instance.GetPrefab(item2.Item.Replace("JVLmock_", ""))?.GetComponent<ItemDrop>();
			requirement.m_amount = item2.Amount;
			requirement.m_recover = item2.Recover;
			list2.Add(requirement);
		}
		if (ModContext.DebugEnabled)
		{
			ModLogger.LogInfo($"Fixed mock requirements {list2.Count}.");
		}
		scenePiece.m_resources = list2.ToArray();
		scenePiece.m_enabled = true;
	}

	private static bool PieceRecipeConfigUpdater(BuildPiece jBuildPiece, string rawRecipe, bool during_runtime = true)
	{
		string[] array = rawRecipe.Split(new char[1] { '|' });
		List<PieceCost> list = new List<PieceCost>();
		string[] array2 = array;
		foreach (string text in array2)
		{
			string[] array3 = text.Split(new char[1] { ',' });
			if (array3.Length != 3)
			{
				ModLogger.LogWarning(text + " is invalid, it does not have enough segments. Proper format is: PREFABNAME,COST,REFUND_BOOL eg: Wood,8,false");
				return false;
			}
			if (during_runtime && PrefabManager.Instance.GetPrefab(array3[0]) == null)
			{
				ModLogger.LogWarning(array3[0] + " is an invalid prefab and does not exist.");
				return false;
			}
			if (array3[0].Length == 0 || array3[1].Length == 0 || array3[2].Length == 0)
			{
				ModLogger.LogWarning(text + " is invalid, one segment does not have enough data. Proper format is: PREFABNAME,CRAFT_COST,REFUND_BOOL eg: Wood,8,false");
				return false;
			}
			if (!bool.TryParse(array3[2], out var result))
			{
				ModLogger.LogWarning(text + " is invalid, the REFUND_BOOL could not be parsed to (true/false). Proper format is: PREFABNAME,CRAFT_COST,REFUND_BOOL eg: Wood,8,false");
				return false;
			}
			if (!int.TryParse(array3[1], out var result2))
			{
				ModLogger.LogWarning(text + " is invalid, the CRAFT_COST could not be parsed to a whole number. Proper format is: PREFABNAME,CRAFT_COST,REFUND_BOOL eg: Wood,8,false");
				return false;
			}
			if (ModContext.DebugEnabled)
			{
				ModLogger.LogInfo("prefab: " + array3[0] + " c:" + array3[1] + " u:" + array3[2]);
			}
			list.Add(new PieceCost
			{
				Prefab = array3[0],
				Amount = result2,
				Refundable = result
			});
		}
		jBuildPiece.Cfgs.UpdatedCost.Clear();
		foreach (PieceCost item in list)
		{
			jBuildPiece.Cfgs.UpdatedCost.Add(item);
		}
		if (ModContext.DebugEnabled)
		{
			string text2 = "";
			foreach (PieceCost item2 in list)
			{
				text2 += $" {item2.Prefab} c:{item2.Amount} r:{item2.Refundable}";
			}
			ModLogger.LogInfo("Updated recipe:" + text2);
		}
		return true;
	}
}
