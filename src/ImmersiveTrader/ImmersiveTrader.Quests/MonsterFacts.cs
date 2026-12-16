using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class MonsterFacts
{
	private static readonly Dictionary<string, MonsterInfo> Cache = new Dictionary<string, MonsterInfo>();

	private static readonly Dictionary<string, RenderTexture?> Previews = new Dictionary<string, RenderTexture>();

	private static List<SpawnSystem.SpawnData>? _spawns;

	private static readonly (Heightmap.Biome Biome, string Key, string Name)[] Biomes = new (Heightmap.Biome, string, string)[9]
	{
		(Heightmap.Biome.Meadows, "$biome_meadows", "Meadows"),
		(Heightmap.Biome.BlackForest, "$biome_blackforest", "Black Forest"),
		(Heightmap.Biome.Swamp, "$biome_swamp", "Swamp"),
		(Heightmap.Biome.Mountain, "$biome_mountain", "Mountain"),
		(Heightmap.Biome.Plains, "$biome_plains", "Plains"),
		(Heightmap.Biome.Mistlands, "$biome_mistlands", "Mistlands"),
		(Heightmap.Biome.AshLands, "$biome_ashlands", "Ashlands"),
		(Heightmap.Biome.DeepNorth, "$biome_deepnorth", "Deep North"),
		(Heightmap.Biome.Ocean, "$biome_ocean", "Ocean")
	};

	private static readonly Vector3 Far = new Vector3(9000f, 1500f, 9000f);

	private const int PoseSteps = 10;

	private const float PoseStep = 0.1f;

	internal static MonsterInfo Get(string prefabName)
	{
		if (Cache.TryGetValue(prefabName, out MonsterInfo value))
		{
			return value;
		}
		MonsterInfo monsterInfo = new MonsterInfo
		{
			Prefab = prefabName,
			Name = ContractTargetNames.DisplayName(prefabName)
		};
		try
		{
			Fill(monsterInfo);
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Monster facts for " + prefabName + ": " + ex.Message);
		}
		Cache[prefabName] = monsterInfo;
		return monsterInfo;
	}

	private static GameObject? PrefabOf(string name)
	{
		if (!(ZNetScene.instance != null))
		{
			return null;
		}
		return ZNetScene.instance.GetPrefab(name);
	}

	private static string Loc(string key, string fallback)
	{
		string text = ((Localization.instance != null) ? Localization.instance.Localize(key) : key);
		if (!string.IsNullOrEmpty(text) && !text.StartsWith("$") && !text.StartsWith("["))
		{
			return text;
		}
		return fallback;
	}

	private static void Fill(MonsterInfo info)
	{
		GameObject gameObject = PrefabOf(info.Prefab);
		List<string> weak;
		List<string> resists;
		if (!(gameObject == null))
		{
			info.FromPrefab = true;
			Character component = gameObject.GetComponent<Character>();
			if (component != null)
			{
				info.Health = component.m_health;
				HitData.DamageModifiers damageModifiers = component.m_damageModifiers;
				weak = new List<string>();
				resists = new List<string>();
				Sort("blunt", "Blunt", damageModifiers.m_blunt);
				Sort("slash", "Slash", damageModifiers.m_slash);
				Sort("pierce", "Pierce", damageModifiers.m_pierce);
				Sort("fire", "Fire", damageModifiers.m_fire);
				Sort("frost", "Frost", damageModifiers.m_frost);
				Sort("lightning", "Lightning", damageModifiers.m_lightning);
				Sort("poison", "Poison", damageModifiers.m_poison);
				Sort("spirit", "Spirit", damageModifiers.m_spirit);
				info.Weak = string.Join(", ", weak);
				info.Resists = string.Join(", ", resists);
			}
			FillAttacks(info, gameObject);
			FillFound(info, gameObject);
			FillDrops(info, gameObject);
		}
		void Sort(string key, string fallback, HitData.DamageModifier mod)
		{
			string item = Loc("$inventory_" + key, fallback);
			switch (mod)
			{
			case HitData.DamageModifier.Weak:
			case HitData.DamageModifier.VeryWeak:
				weak.Add(item);
				break;
			case HitData.DamageModifier.Resistant:
			case HitData.DamageModifier.Immune:
			case HitData.DamageModifier.VeryResistant:
				resists.Add(item);
				break;
			}
		}
	}

	private static void FillAttacks(MonsterInfo info, GameObject go)
	{
		Humanoid component = go.GetComponent<Humanoid>();
		if (component == null)
		{
			return;
		}
		List<GameObject> list = new List<GameObject>();
		if (component.m_defaultItems != null)
		{
			list.AddRange(component.m_defaultItems);
		}
		if (component.m_randomWeapon != null)
		{
			list.AddRange(component.m_randomWeapon);
		}
		if (component.m_randomSets != null)
		{
			Humanoid.ItemSet[] randomSets = component.m_randomSets;
			foreach (Humanoid.ItemSet itemSet in randomSets)
			{
				if (itemSet?.m_items != null)
				{
					list.AddRange(itemSet.m_items);
				}
			}
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (GameObject item in list)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop.ItemData.SharedData sharedData = item.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
			if (sharedData == null)
			{
				continue;
			}
			HitData.DamageTypes damages = sharedData.m_damages;
			List<string> parts = new List<string>();
			Add(damages.m_damage, "damage", "damage");
			Add(damages.m_blunt, "blunt", "Blunt");
			Add(damages.m_slash, "slash", "Slash");
			Add(damages.m_pierce, "pierce", "Pierce");
			Add(damages.m_fire, "fire", "Fire");
			Add(damages.m_frost, "frost", "Frost");
			Add(damages.m_lightning, "lightning", "Lightning");
			Add(damages.m_poison, "poison", "Poison");
			Add(damages.m_spirit, "spirit", "Spirit");
			if (parts.Count == 0)
			{
				continue;
			}
			string text = Tr.T("Melee");
			Attack attack = sharedData.m_attack;
			if (attack != null)
			{
				if (attack.m_attackType == Attack.AttackType.Projectile || attack.m_attackType == Attack.AttackType.TriggerProjectile)
				{
					text = Tr.T("Ranged");
				}
				else if (attack.m_attackType == Attack.AttackType.Area)
				{
					text = Tr.T("Area");
				}
			}
			string text2 = text + ": " + string.Join(", ", parts);
			if (sharedData.m_attackStatusEffect != null)
			{
				string text3 = Loc(sharedData.m_attackStatusEffect.m_name, sharedData.m_attackStatusEffect.name);
				if (!string.IsNullOrEmpty(text3))
				{
					text2 = text2 + "  (" + text3 + ")";
				}
			}
			if (hashSet.Add(text2))
			{
				info.Attacks.Add(text2);
			}
			if (info.Attacks.Count >= 5)
			{
				break;
			}
			void Add(float value, string key, string fallback)
			{
				if (value >= 0.5f)
				{
					parts.Add(string.Format("{0:0} {1}", value, Loc("$inventory_" + key, fallback).ToLowerInvariant()));
				}
			}
		}
	}

	private static List<SpawnSystem.SpawnData> Spawns()
	{
		if (_spawns != null && _spawns.Count > 0)
		{
			return _spawns;
		}
		List<SpawnSystem.SpawnData> list = new List<SpawnSystem.SpawnData>();
		try
		{
			HashSet<SpawnSystemList> hashSet = new HashSet<SpawnSystemList>();
			SpawnSystemList[] array = Resources.FindObjectsOfTypeAll<SpawnSystemList>();
			foreach (SpawnSystemList spawnSystemList in array)
			{
				if (spawnSystemList != null)
				{
					hashSet.Add(spawnSystemList);
				}
			}
			SpawnSystem[] array2 = Resources.FindObjectsOfTypeAll<SpawnSystem>();
			foreach (SpawnSystem spawnSystem in array2)
			{
				if (spawnSystem?.m_spawnLists == null)
				{
					continue;
				}
				foreach (SpawnSystemList spawnList in spawnSystem.m_spawnLists)
				{
					if (spawnList != null)
					{
						hashSet.Add(spawnList);
					}
				}
			}
			foreach (SpawnSystemList item in hashSet)
			{
				if (item.m_spawners == null)
				{
					continue;
				}
				foreach (SpawnSystem.SpawnData spawner in item.m_spawners)
				{
					if (spawner != null && spawner.m_enabled && spawner.m_prefab != null)
					{
						list.Add(spawner);
					}
				}
			}
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Spawn lists could not be read: " + ex.Message);
		}
		_spawns = list;
		return list;
	}

	private static void FillFound(MonsterInfo info, GameObject go)
	{
		List<SpawnSystem.SpawnData> list = (from s in Spawns()
			where s.m_prefab != null && s.m_prefab.name == go.name
			select s).ToList();
		if (list.Count == 0)
		{
			info.Found = Tr.T("Only in special places: camps, crypts, ruins and events.");
			return;
		}
		Heightmap.Biome biome = Heightmap.Biome.None;
		bool flag = false;
		bool flag2 = false;
		int num = 1;
		foreach (SpawnSystem.SpawnData item in list)
		{
			biome |= item.m_biome;
			flag |= item.m_spawnAtDay;
			flag2 |= item.m_spawnAtNight;
			num = Math.Max(num, item.m_groupSizeMax);
		}
		List<string> list2 = (from b in Biomes
			where (biome & b.Biome) != 0
			select Loc(b.Key, b.Name)).ToList();
		string text = ((list2.Count == 0) ? Tr.T("Unknown") : string.Join(", ", list2));
		if (flag2 && !flag)
		{
			text = text + "  -  " + Tr.T("at night");
		}
		else if (flag && !flag2)
		{
			text = text + "  -  " + Tr.T("by day");
		}
		if (num > 1)
		{
			text = text + "  -  " + Tr.F("groups of up to {0}", num);
		}
		info.Found = text;
	}

	private static void FillDrops(MonsterInfo info, GameObject go)
	{
		CharacterDrop component = go.GetComponent<CharacterDrop>();
		if (component?.m_drops == null)
		{
			return;
		}
		foreach (CharacterDrop.Drop drop in component.m_drops)
		{
			ItemDrop itemDrop = ((drop?.m_prefab != null) ? drop.m_prefab.GetComponent<ItemDrop>() : null);
			if (!(itemDrop == null))
			{
				Sprite icon = itemDrop.m_itemData.GetIcon();
				string name = Loc(itemDrop.m_itemData.m_shared.m_name, drop.m_prefab.name);
				string count = ((drop.m_amountMin == drop.m_amountMax) ? ("x" + drop.m_amountMin) : ("x" + drop.m_amountMin + "-" + drop.m_amountMax));
				string chance = ((drop.m_chance < 0.999f) ? (Mathf.Max(1, Mathf.RoundToInt(drop.m_chance * 100f)) + "%") : "");
				info.Drops.Add(new DropInfo
				{
					Icon = icon,
					Name = name,
					Count = count,
					Chance = chance
				});
				if (info.Fallback == null && drop.m_prefab.name.StartsWith("Trophy"))
				{
					info.Fallback = icon;
				}
				if (info.Drops.Count >= 8)
				{
					break;
				}
			}
		}
	}

	internal static RenderTexture? Preview(string prefabName)
	{
		if (Previews.TryGetValue(prefabName, out RenderTexture value) && (value == null || value.IsCreated()))
		{
			return value;
		}
		RenderTexture renderTexture = null;
		try
		{
			renderTexture = Render(prefabName);
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Monster picture for " + prefabName + ": " + ex.Message);
		}
		Previews[prefabName] = renderTexture;
		return renderTexture;
	}

	private static RenderTexture? Render(string prefabName)
	{
		GameObject gameObject = PrefabOf(prefabName);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("Visual") : null);
		if (transform == null)
		{
			return null;
		}
		GameObject gameObject2 = new GameObject("IT_PreviewHolder");
		gameObject2.SetActive(value: false);
		gameObject2.transform.position = Far;
		GameObject gameObject3 = null;
		GameObject gameObject4 = null;
		GameObject gameObject5 = null;
		try
		{
			GameObject gameObject6 = UnityEngine.Object.Instantiate(transform.gameObject, gameObject2.transform, worldPositionStays: false);
			gameObject6.transform.localPosition = Vector3.zero;
			gameObject6.transform.localRotation = transform.localRotation;
			for (int i = 0; i < 3; i++)
			{
				MonoBehaviour[] componentsInChildren = gameObject6.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
				foreach (MonoBehaviour monoBehaviour in componentsInChildren)
				{
					if (monoBehaviour != null)
					{
						try
						{
							UnityEngine.Object.DestroyImmediate(monoBehaviour);
						}
						catch (Exception)
						{
						}
					}
				}
			}
			Component[] componentsInChildren2 = gameObject6.GetComponentsInChildren<Component>(includeInactive: true);
			foreach (Component component in componentsInChildren2)
			{
				if (component is ParticleSystem || component is Light || component is AudioSource || component is Collider || component is TrailRenderer || component is LineRenderer)
				{
					try
					{
						UnityEngine.Object.DestroyImmediate(component);
					}
					catch (Exception)
					{
					}
				}
			}
			SkinnedMeshRenderer[] componentsInChildren3 = gameObject6.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			for (int j = 0; j < componentsInChildren3.Length; j++)
			{
				componentsInChildren3[j].updateWhenOffscreen = true;
			}
			gameObject2.SetActive(value: true);
			Character component2 = gameObject.GetComponent<Character>();
			Animator[] componentsInChildren4 = gameObject6.GetComponentsInChildren<Animator>();
			foreach (Animator animator in componentsInChildren4)
			{
				try
				{
					animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
					animator.fireEvents = false;
					if (component2 != null)
					{
						AnimatorControllerParameter[] parameters = animator.parameters;
						foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
						{
							if (animatorControllerParameter.type == AnimatorControllerParameterType.Bool && animatorControllerParameter.name == "flying")
							{
								animator.SetBool("flying", component2.m_flying);
							}
						}
					}
					animator.Update(0f);
					for (int l = 0; l < 10; l++)
					{
						animator.Update(0.1f);
					}
				}
				catch (Exception)
				{
				}
			}
			Renderer[] array = (from r in gameObject6.GetComponentsInChildren<Renderer>()
				where r.enabled
				select r).ToArray();
			if (array.Length == 0)
			{
				return null;
			}
			Bounds bounds = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			float num = Mathf.Max(0.3f, bounds.extents.magnitude);
			gameObject5 = new GameObject("IT_PreviewCamera");
			Camera camera = gameObject5.AddComponent<Camera>();
			camera.enabled = false;
			camera.clearFlags = CameraClearFlags.Color;
			camera.backgroundColor = new Color(0.07f, 0.06f, 0.05f, 1f);
			camera.fieldOfView = 28f;
			camera.nearClipPlane = 0.05f;
			camera.farClipPlane = num * 20f + 20f;
			camera.allowHDR = false;
			RenderTexture renderTexture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32)
			{
				name = "IT_Portrait_" + prefabName
			};
			renderTexture.Create();
			camera.targetTexture = renderTexture;
			Vector3 normalized = new Vector3(0.55f, 0.25f, 1f).normalized;
			Quaternion rotation = Quaternion.LookRotation(-normalized);
			Quaternion quaternion = Quaternion.Inverse(rotation);
			float num2 = Mathf.Tan(camera.fieldOfView * 0.5f * (MathF.PI / 180f));
			float num3 = 0.3f;
			for (int num4 = 0; num4 < 8; num4++)
			{
				Vector3 vector = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((num4 & 1) == 0) ? (-1f) : 1f, ((num4 & 2) == 0) ? (-1f) : 1f, ((num4 & 4) == 0) ? (-1f) : 1f));
				Vector3 vector2 = quaternion * (vector - bounds.center);
				num3 = Mathf.Max(num3, Mathf.Max(Mathf.Abs(vector2.x), Mathf.Abs(vector2.y)) / num2 - vector2.z);
			}
			float num5 = num3 * 1.04f + 0.05f;
			camera.transform.position = bounds.center + normalized * num5;
			camera.transform.rotation = rotation;
			gameObject3 = new GameObject("IT_PreviewLightA");
			Light light = gameObject3.AddComponent<Light>();
			light.type = LightType.Point;
			light.range = num5 * 4f;
			light.intensity = 1.8f;
			light.color = new Color(1f, 0.95f, 0.85f);
			light.shadows = LightShadows.None;
			gameObject3.transform.position = bounds.center + new Vector3(0.8f, 0.9f, 1f).normalized * num5 * 0.9f;
			gameObject4 = new GameObject("IT_PreviewLightB");
			Light light2 = gameObject4.AddComponent<Light>();
			light2.type = LightType.Point;
			light2.range = num5 * 4f;
			light2.intensity = 0.8f;
			light2.color = new Color(0.7f, 0.8f, 1f);
			light2.shadows = LightShadows.None;
			gameObject4.transform.position = bounds.center + new Vector3(-0.9f, 0.3f, 0.6f).normalized * num5;
			camera.Render();
			camera.targetTexture = null;
			return renderTexture;
		}
		finally
		{
			if (gameObject3 != null)
			{
				UnityEngine.Object.Destroy(gameObject3);
			}
			if (gameObject4 != null)
			{
				UnityEngine.Object.Destroy(gameObject4);
			}
			if (gameObject5 != null)
			{
				UnityEngine.Object.Destroy(gameObject5);
			}
			UnityEngine.Object.Destroy(gameObject2);
		}
	}
}
