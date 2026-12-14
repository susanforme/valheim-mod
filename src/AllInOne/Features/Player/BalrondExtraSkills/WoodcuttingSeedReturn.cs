using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class WoodcuttingSeedReturn
{
	private struct FellState
	{
		internal float Factor;
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetSceneAwakePatch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			try
			{
				RebuildRegistry();
			}
			catch
			{
			}
		}
	}

	[HarmonyPatch(typeof(TreeBase), "RPC_Damage")]
	private static class TreeDamagePatch
	{
		[HarmonyPrefix]
		private static void Prefix(TreeBase __instance, HitData hit)
		{
			if (__instance == null)
			{
				return;
			}
			int instanceID = __instance.GetInstanceID();
			LastHit.Remove(instanceID);
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null || !settings.WoodcuttingSeedReturnEnabled.Value || hit == null)
			{
				return;
			}
			Character character = null;
			try
			{
				character = hit.GetAttacker();
			}
			catch
			{
			}
			Player player = character as Player;
			if (SkillRuntime.IsLocal(player))
			{
				float num = SkillRuntime.PositiveFactor(player, Skills.SkillType.WoodCutting);
				if (!(num <= 0f))
				{
					LastHit[instanceID] = new FellState
					{
						Factor = num
					};
				}
			}
		}
	}

	[HarmonyPatch(typeof(TreeBase), "SpawnLog")]
	private static class TreeSpawnLogPatch
	{
		[HarmonyPostfix]
		private static void Postfix(TreeBase __instance)
		{
			if (__instance == null)
			{
				return;
			}
			int instanceID = __instance.GetInstanceID();
			if (!LastHit.TryGetValue(instanceID, out var value))
			{
				return;
			}
			LastHit.Remove(instanceID);
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null || !settings.WoodcuttingSeedReturnEnabled.Value || !TryGetSeed(__instance, out var seed))
			{
				return;
			}
			int num = Mathf.Max(0, settings.WoodcuttingSeedReturnMaxExtraSeeds.Value);
			float num2 = Mathf.Clamp01(value.Factor * settings.WoodcuttingSeedReturnChanceAt100.Value);
			if (num <= 0 || num2 <= 0f)
			{
				return;
			}
			for (int i = 0; i < num; i++)
			{
				if (!(UnityEngine.Random.value >= num2))
				{
					Vector3 vector = UnityEngine.Random.insideUnitSphere * 0.35f;
					vector.y = Mathf.Abs(vector.y) + 0.35f;
					try
					{
						UnityEngine.Object.Instantiate(seed, __instance.transform.position + vector, Quaternion.identity);
					}
					catch
					{
					}
				}
			}
		}
	}

	private static readonly Dictionary<string, GameObject> SeedByTree = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<int, FellState> LastHit = new Dictionary<int, FellState>();

	private static readonly FieldInfo PrefabsField = AccessTools.Field(typeof(ZNetScene), "m_prefabs");

	private static readonly FieldInfo GrownPrefabsField = AccessTools.Field(typeof(Plant), "m_grownPrefabs");

	private static readonly FieldInfo ResourcesField = AccessTools.Field(typeof(Piece), "m_resources");

	private static readonly FieldInfo RequirementItemField = AccessTools.Field(typeof(Piece.Requirement), "m_resItem");

	private static string s_overrideSnapshot;

	private static int s_sceneId;

	private static string PrefabName(GameObject go)
	{
		if (go == null)
		{
			return string.Empty;
		}
		try
		{
			return Utils.GetPrefabName(go);
		}
		catch
		{
			string text = go.name ?? string.Empty;
			return text.EndsWith("(Clone)", StringComparison.Ordinal) ? text.Substring(0, text.Length - 7) : text;
		}
	}

	private static bool IsTreePrefab(GameObject go)
	{
		return go != null && (go.GetComponent<TreeBase>() != null || go.GetComponentInChildren<TreeBase>(includeInactive: true) != null);
	}

	private static GameObject SeedFromPlantPrefab(GameObject plantingPrefab)
	{
		if (plantingPrefab == null)
		{
			return null;
		}
		Piece component = plantingPrefab.GetComponent<Piece>();
		if (component == null || ResourcesField == null)
		{
			return null;
		}
		try
		{
			if (!(ResourcesField.GetValue(component) is IEnumerable enumerable))
			{
				return null;
			}
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					ItemDrop itemDrop = ((RequirementItemField != null) ? (RequirementItemField.GetValue(item) as ItemDrop) : null);
					if (itemDrop != null)
					{
						return itemDrop.gameObject;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static IEnumerable<GameObject> GrownPrefabs(Plant plant)
	{
		if (plant == null || GrownPrefabsField == null)
		{
			yield break;
		}
		IEnumerable values = null;
		try
		{
			values = GrownPrefabsField.GetValue(plant) as IEnumerable;
		}
		catch
		{
		}
		if (values == null)
		{
			yield break;
		}
		foreach (object value in values)
		{
			if (value is GameObject go)
			{
				yield return go;
			}
		}
	}

	private static IEnumerable<GameObject> ScenePrefabs()
	{
		if (ZNetScene.instance == null || PrefabsField == null)
		{
			yield break;
		}
		IEnumerable values = null;
		try
		{
			values = PrefabsField.GetValue(ZNetScene.instance) as IEnumerable;
		}
		catch
		{
		}
		if (values == null)
		{
			yield break;
		}
		foreach (object value in values)
		{
			if (value is GameObject go)
			{
				yield return go;
			}
		}
	}

	private static GameObject ResolveItemPrefab(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string name2 = name.Trim();
		try
		{
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(name2) : null);
			if (gameObject != null && gameObject.GetComponent<ItemDrop>() != null)
			{
				return gameObject;
			}
		}
		catch
		{
		}
		try
		{
			GameObject gameObject2 = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name2) : null);
			if (gameObject2 != null && gameObject2.GetComponent<ItemDrop>() != null)
			{
				return gameObject2;
			}
		}
		catch
		{
		}
		return null;
	}

	private static void RebuildRegistry()
	{
		SeedByTree.Clear();
		foreach (GameObject item in ScenePrefabs())
		{
			Plant component = item.GetComponent<Plant>();
			if (component == null)
			{
				continue;
			}
			GameObject gameObject = SeedFromPlantPrefab(item);
			if (gameObject == null)
			{
				continue;
			}
			foreach (GameObject item2 in GrownPrefabs(component))
			{
				if (IsTreePrefab(item2))
				{
					string text = PrefabName(item2);
					if (!string.IsNullOrEmpty(text))
					{
						SeedByTree[text] = gameObject;
					}
				}
			}
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		string text2 = ((settings != null) ? settings.WoodcuttingSeedReturnOverrides.Value : string.Empty);
		if (!string.IsNullOrWhiteSpace(text2))
		{
			string[] array = text2.Split(new char[1] { ',' });
			for (int i = 0; i < array.Length; i++)
			{
				string text3 = array[i].Trim();
				if (text3.Length == 0)
				{
					continue;
				}
				int num = text3.IndexOf(':');
				if (num > 0 && num < text3.Length - 1)
				{
					string text4 = text3.Substring(0, num).Trim();
					string name = text3.Substring(num + 1).Trim();
					GameObject gameObject2 = ResolveItemPrefab(name);
					if (!string.IsNullOrEmpty(text4) && gameObject2 != null)
					{
						SeedByTree[text4] = gameObject2;
					}
				}
			}
		}
		s_overrideSnapshot = text2 ?? string.Empty;
		s_sceneId = ((ZNetScene.instance != null) ? ZNetScene.instance.GetInstanceID() : 0);
		if (BesRuntime.Settings != null && BesRuntime.Settings.LogCompatibility.Value)
		{
			BesRuntime.Log?.LogInfo("[BES WoodCutting] Seed return registry contains " + SeedByTree.Count + " mature-tree mappings.");
		}
	}

	private static void EnsureRegistry()
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		string a = ((settings != null) ? (settings.WoodcuttingSeedReturnOverrides.Value ?? string.Empty) : string.Empty);
		int num = ((ZNetScene.instance != null) ? ZNetScene.instance.GetInstanceID() : 0);
		if (num != s_sceneId || !string.Equals(a, s_overrideSnapshot, StringComparison.Ordinal))
		{
			RebuildRegistry();
		}
	}

	private static bool TryGetSeed(TreeBase tree, out GameObject seed)
	{
		seed = null;
		if (tree == null)
		{
			return false;
		}
		EnsureRegistry();
		return SeedByTree.TryGetValue(PrefabName(tree.gameObject), out seed) && seed != null;
	}
}
