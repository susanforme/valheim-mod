using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode.Crafting;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Chains;

internal static class TrophyChains
{
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class SceneAwakePatch
	{
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "p0kahontazz.coah", "com.jotunn.jotunn" })]
		private static void Postfix(ZNetScene __instance)
		{
			try
			{
				ObjectDB instance = ObjectDB.instance;
				if (!(instance == null))
				{
					Add(instance, __instance);
					Stations.Rebuild(instance);
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Trophy chains: registration in the scene failed: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	internal static class DbAwakePatch
	{
		[HarmonyPriority(800)]
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				Add(__instance, ZNetScene.instance);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Trophy chains: registration failed: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	internal static class DbCopyPatch
	{
		[HarmonyPriority(800)]
		private static void Postfix(ObjectDB __instance)
		{
			try
			{
				Add(__instance, ZNetScene.instance);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Trophy chains: registration failed: " + ex);
			}
		}
	}

	internal const string Prefix = "IT_TrophyChain_";

	internal const int MinReputation = 3;

	internal const float TrophySize = 0.24f;

	private static readonly Dictionary<string, float> Factors = new Dictionary<string, float>();

	internal static readonly ChainDef[] All = new ChainDef[11]
	{
		Def("Eikthyr", "Meadows", 0, "TrophyEikthyr", () => "$enemy_eikthyr"),
		Dungeon("CryptWarden", "Meadows", 0, "TD_TrophyCryptWarden", Tr.N("Crypt Warden")),
		Def("Elder", "BlackForest", 1, "TrophyTheElder", () => "$enemy_gdking"),
		Dungeon("Draugmar", "BlackForest", 1, "TD_TrophyWarrior", Tr.N("Draugmar the Hollow Knight")),
		Def("Bonemass", "Swamp", 2, "TrophyBonemass", () => "$enemy_bonemass"),
		Dungeon("Colossus", "Swamp", 2, "TD_TrophyMire", Tr.N("Mirebound Colossus")),
		Def("Moder", "Mountains", 3, "TrophyDragonQueen", () => "$enemy_dragon"),
		Dungeon("Isvard", "Mountains", 3, "TD_TrophyFrostGuardian", Tr.N("Isvard the Rimeguard")),
		Def("Yagluth", "Plains", 4, "TrophyGoblinKing", () => "$enemy_goblinking"),
		Def("Queen", "Mistlands", 5, "TrophySeekerQueen", () => "$enemy_seekerqueen"),
		Def("Fader", "Ashlands", 6, "TrophyFader", () => "$enemy_fader")
	};

	private static readonly Dictionary<string, (GameObject Copy, GameObject Trophy)> Made = new Dictionary<string, (GameObject, GameObject)>();

	private static GameObject? storage;

	internal static float FactorOf(string id)
	{
		if (!Factors.TryGetValue(id, out var value))
		{
			return 1f;
		}
		return value;
	}

	private static ChainDef Def(string id, string biome, int tier, string trophy, Func<string> boss)
	{
		return new ChainDef
		{
			Id = "IT_TrophyChain_" + id,
			Biome = biome,
			Tier = tier,
			Trophy = () => trophy,
			Boss = boss
		};
	}

	private static ChainDef Dungeon(string id, string biome, int tier, string trophy, string boss)
	{
		return new ChainDef
		{
			Id = "IT_TrophyChain_" + id,
			Biome = biome,
			Tier = tier,
			Trophy = () => Host.Id(trophy),
			Boss = () => Tr.T(boss)
		};
	}

	internal static void Start()
	{
		ChainDef[] all = All;
		for (int i = 0; i < all.Length; i++)
		{
			ItemKit.Declare(all[i].Id, ItemRole.Loot);
		}
	}

	internal static bool IsRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return recipe.m_item.gameObject.name.StartsWith("IT_TrophyChain_", StringComparison.Ordinal);
		}
		return false;
	}

	internal static IEnumerable<RecipeDef> Recipes(ObjectDB db)
	{
		ChainDef[] all = All;
		foreach (ChainDef chainDef in all)
		{
			ItemDrop itemDrop = Item(chainDef.Id);
			ItemDrop itemDrop2 = Item(chainDef.Trophy());
			ItemDrop itemDrop3 = Item(chainDef.Core);
			if (!(itemDrop == null) && !(itemDrop2 == null) && !(itemDrop3 == null))
			{
				int tier = chainDef.Tier;
				yield return new RecipeDef
				{
					Key = "Chain_" + chainDef.Id.Substring("IT_TrophyChain_".Length),
					Result = itemDrop,
					Costs = new KeyValuePair<ItemDrop, int>[2]
					{
						new KeyValuePair<ItemDrop, int>(itemDrop2, 1),
						new KeyValuePair<ItemDrop, int>(itemDrop3, 1)
					},
					Known = true,
					MinLevel = 3,
					Allowed = (Player player) => TraderTable.ArmorBiomeAllowed(player, tier)
				};
			}
		}
		ItemDrop? Item(string prefab)
		{
			return db.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
		}
	}

	private static bool Add(ObjectDB db, ZNetScene? scene)
	{
		if (db == null || db.m_items == null || db.m_items.Count == 0)
		{
			return false;
		}
		bool flag = false;
		ChainDef[] all = All;
		foreach (ChainDef chainDef in all)
		{
			GameObject gameObject = db.GetItemPrefab(chainDef.Trophy());
			if (gameObject == null && scene != null)
			{
				gameObject = scene.GetPrefab(chainDef.Trophy());
			}
			bool flag2 = Made.TryGetValue(chainDef.Id, out (GameObject, GameObject) value) && value.Item1 != null;
			if (gameObject == null)
			{
				continue;
			}
			object obj;
			if (flag2 && (object)value.Item2 == gameObject)
			{
				(obj, _) = value;
			}
			else
			{
				obj = null;
			}
			GameObject gameObject2 = (GameObject)obj;
			if (gameObject2 == null)
			{
				try
				{
					gameObject2 = Make(chainDef, gameObject);
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Trophy chain " + chainDef.Id + " was not made: " + ex.Message);
					continue;
				}
				if (gameObject2 == null)
				{
					continue;
				}
				if (flag2)
				{
					db.m_items.Remove(value.Item1);
					UnityEngine.Object.Destroy(value.Item1);
				}
				Made[chainDef.Id] = (gameObject2, gameObject);
			}
			if (!db.m_items.Contains(gameObject2))
			{
				db.m_items.Add(gameObject2);
				flag = true;
			}
			if (scene != null)
			{
				((Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene))[gameObject2.name.GetStableHashCode()] = gameObject2;
				if (!scene.m_prefabs.Contains(gameObject2))
				{
					scene.m_prefabs.Add(gameObject2);
				}
			}
		}
		if (flag)
		{
			AccessTools.Method(typeof(ObjectDB), "UpdateRegisters").Invoke(db, null);
		}
		return flag;
	}

	private static GameObject? Make(ChainDef def, GameObject trophy)
	{
		ItemDrop component = trophy.GetComponent<ItemDrop>();
		if (component == null || trophy.transform.Find("attach") == null)
		{
			Plugin.Log.LogWarning("Trophy chain " + def.Id + ": " + trophy.name + " is no trophy with a model.");
			return null;
		}
		if (storage == null)
		{
			storage = new GameObject("IT_TrophyChains");
			storage.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(storage);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(trophy, storage.transform, worldPositionStays: false);
		gameObject.name = def.Id;
		Transform transform = gameObject.transform.Find("attach");
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if (!(particleSystem == null) && !particleSystem.transform.IsChildOf(transform))
			{
				ParticleSystemRenderer component2 = particleSystem.GetComponent<ParticleSystemRenderer>();
				if (component2 != null)
				{
					UnityEngine.Object.DestroyImmediate(component2);
				}
				UnityEngine.Object.DestroyImmediate(particleSystem);
			}
		}
		MonoBehaviour[] componentsInChildren2 = transform.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren2)
		{
			bool flag = monoBehaviour != null;
			if (flag)
			{
				bool flag2;
				switch (monoBehaviour.GetType().Name)
				{
				case "SkullFire":
				case "LightFlicker":
				case "LightLod":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = !flag2;
			}
			if (flag)
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		AudioSource[] componentsInChildren3 = transform.GetComponentsInChildren<AudioSource>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		float num = Largest(gameObject.transform, transform);
		if (num < 0.001f)
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
			Plugin.Log.LogWarning("Trophy chain " + def.Id + ": the trophy's model has no size.");
			return null;
		}
		float num2 = 0.24f / num;
		Factors[def.Id] = num2;
		transform.localScale *= num2;
		transform.localPosition *= num2;
		Light[] componentsInChildren4 = transform.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			componentsInChildren4[i].range *= num2;
		}
		componentsInChildren = transform.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem2 in componentsInChildren)
		{
			ParticleSystem.MainModule main = particleSystem2.main;
			if (main.scalingMode != ParticleSystemScalingMode.Hierarchy)
			{
				main.scalingMode = ParticleSystemScalingMode.Local;
				particleSystem2.transform.localScale *= num2;
			}
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
		}
		ItemDrop component3 = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component.m_itemData.m_shared, null);
		sharedData.m_name = Tr.F("{0} trophy chain", def.Boss());
		sharedData.m_description = Tr.T("A boss trophy on a short chain. Once made it waits in the Keychains tab of every Traders bench: put it into the place there and it hangs at your left hip.") + "\n\n<color=orange>" + ChainBonus.Text(def.Id) + "</color>";
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Misc;
		sharedData.m_maxStackSize = 1;
		sharedData.m_maxQuality = 1;
		sharedData.m_weight = 1f;
		sharedData.m_value = 0;
		sharedData.m_teleportable = true;
		sharedData.m_questItem = false;
		sharedData.m_useDurability = false;
		sharedData.m_equipStatusEffect = null;
		component3.m_itemData = component.m_itemData.Clone();
		component3.m_itemData.m_shared = sharedData;
		component3.m_itemData.m_stack = 1;
		component3.m_itemData.m_quality = 1;
		component3.m_itemData.m_dropPrefab = gameObject;
		return gameObject;
	}

	internal static IEnumerable<Renderer> Drawn(Transform node)
	{
		HashSet<Renderer> far = new HashSet<Renderer>();
		LODGroup[] componentsInChildren = node.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			LOD[] lODs = componentsInChildren[i].GetLODs();
			Renderer[] renderers;
			for (int j = 1; j < lODs.Length; j++)
			{
				renderers = lODs[j].renderers;
				foreach (Renderer renderer in renderers)
				{
					if (renderer != null)
					{
						far.Add(renderer);
					}
				}
			}
			if (lODs.Length == 0)
			{
				continue;
			}
			renderers = lODs[0].renderers;
			foreach (Renderer renderer2 in renderers)
			{
				if (renderer2 != null)
				{
					far.Remove(renderer2);
				}
			}
		}
		return from r in node.GetComponentsInChildren<Renderer>(includeInactive: true)
			where (r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && !far.Contains(r) && Shown(r.transform)
			select r;
		bool Shown(Transform t)
		{
			while (t != null && t != node)
			{
				if (!t.gameObject.activeSelf)
				{
					return false;
				}
				t = t.parent;
			}
			return true;
		}
	}

	internal static bool Bounds(Transform root, Transform node, out Bounds bounds)
	{
		bounds = default;
		bool flag = false;
		foreach (Renderer item in Drawn(node))
		{
			SkinnedMeshRenderer skinnedMeshRenderer = item as SkinnedMeshRenderer;
			MeshFilter component = item.GetComponent<MeshFilter>();
			Mesh mesh;
			if (skinnedMeshRenderer != null)
			{
				mesh = skinnedMeshRenderer.sharedMesh;
			}
			else
			{
				mesh = ((component != null) ? component.sharedMesh : null);
			}
			if (mesh == null)
			{
				continue;
			}
			Bounds bounds2 = mesh.bounds;
			Matrix4x4 matrix4x = root.worldToLocalMatrix * item.transform.localToWorldMatrix;
			for (int i = 0; i < 8; i++)
			{
				Vector3 point = bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = matrix4x.MultiplyPoint3x4(point);
				if (!flag)
				{
					bounds = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					bounds.Encapsulate(vector);
				}
			}
		}
		return flag;
	}

	private static float Largest(Transform root, Transform node)
	{
		if (!Bounds(root, node, out var bounds))
		{
			return 0f;
		}
		return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
	}
}
