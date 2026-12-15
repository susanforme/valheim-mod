using ValheimCommon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

using static ValheimCommon.UiText;

namespace CreatureManager;

[PublicAPI]
public class Creature
{
	[PublicAPI]
	public class DropList
	{
		internal class SerializedDrops
		{
			public readonly List<KeyValuePair<string, Drop>> Drops;
			public SerializedDrops(DropList drops, Creature creature)
			{
				Drops = (drops.drops ?? creature.Prefab.GetComponent<CharacterDrop>()?.m_drops.ToDictionary((CharacterDrop.Drop drop) => drop.m_prefab.name, (CharacterDrop.Drop drop) => new Drop
				{
					Amount = new Range(drop.m_amountMin, drop.m_amountMax),
					DropChance = drop.m_chance,
					DropOnePerPlayer = drop.m_onePerPlayer,
					MultiplyDropByLevel = drop.m_levelMultiplier
				}) ?? new Dictionary<string, Drop>()).ToList();
			}

			public SerializedDrops(List<KeyValuePair<string, Drop>> drops)
			{
				Drops = drops;
			}

			public SerializedDrops(string reqs)
			{
				Drops = (from r in reqs.Split(',')
					select r.Split(':')).ToDictionary((string[] l) => l[0], (string[] parts) =>
				{
					Range amount = new Range(1f, 1f);
					if (parts.Length > 1)
					{
						string[] array = parts[1].Split('-');
						if (!int.TryParse(array[0], out var result))
						{
							result = 1;
						}
						if (array.Length == 1 || !int.TryParse(array[0], out var result2))
						{
							result2 = result;
						}
						amount = new Range(result, result2);
					}
					float result3;
					return new Drop
					{
						Amount = amount,
						DropChance = ((parts.Length > 2 && float.TryParse(parts[2], out result3)) ? result3 : 100f),
						DropOnePerPlayer = (parts.Length > 3 && parts[3] == "onePerPlayer"),
						MultiplyDropByLevel = (parts.Length > 4 && parts[4] == "multiplyByLevel")
					};
				}).ToList();
			}

			public override string ToString()
			{
				return string.Join(",", Drops.Select((KeyValuePair<string, Drop> kv) => string.Format("{0}:{1}-{2}:{3}:{4}:{5}", kv.Key, kv.Value.Amount.min, kv.Value.Amount.max, kv.Value.DropChance, kv.Value.DropOnePerPlayer ? "onePerPlayer" : "unrestricted", kv.Value.MultiplyDropByLevel ? "multiplyByLevel" : "unaffectedByLevel")));
			}
		}

		private Dictionary<string, Drop> drops;
		public Drop this[string prefabName]
		{
			get
			{
				if (!(drops ?? (drops = new Dictionary<string, Drop>())).TryGetValue(prefabName, out var value))
				{
					return drops[prefabName] = new Drop();
				}
				return value;
			}
		}

		public void None()
		{
			drops = new Dictionary<string, Drop>();
		}

		[HarmonyPriority(700)]
		internal static void AddDropsToCreature()
		{
			foreach (Creature registeredCreature in registeredCreatures)
			{
				UpdateDrops(registeredCreature);
			}
		}

		internal static void UpdateDrops(Creature creature)
		{
			if (creatureConfigs[creature].Drops.get() == DropOption.Default && creature.Drops.drops == null)
			{
				return;
			}
			CharacterDrop characterDrop = creature.Prefab.GetComponent<CharacterDrop>() ?? creature.Prefab.AddComponent<CharacterDrop>();
			characterDrop.m_drops = (from d in (creatureConfigs[creature].Drops.get() switch
				{
					DropOption.Custom => (IEnumerable<KeyValuePair<string, Drop>>)new SerializedDrops(creatureConfigs[creature].CustomDrops.get()).Drops,
					DropOption.Disabled => new List<KeyValuePair<string, Drop>>(),
					_ => creature.Drops.drops.ToList(),
				}).Select((KeyValuePair<string, Drop> kv) =>
				{
					if (kv.Key == "" || (object)ZNetScene.instance == null)
					{
						return (CharacterDrop.Drop)null;
					}
					GameObject prefab = ZNetScene.instance.GetPrefab(kv.Key);
					if ((object)prefab == null)
					{
						Debug.LogWarning("Found invalid prefab name " + kv.Key + " for creature " + creature.Prefab.name);
						return (CharacterDrop.Drop)null;
					}
					return new CharacterDrop.Drop
					{
						m_prefab = prefab,
						m_amountMin = (int)kv.Value.Amount.min,
						m_amountMax = (int)kv.Value.Amount.max,
						m_chance = kv.Value.DropChance / 100f,
						m_onePerPlayer = kv.Value.DropOnePerPlayer,
						m_levelMultiplier = kv.Value.MultiplyDropByLevel
					};
				})
				where d != null
				select d).ToList();
		}
	}

	[PublicAPI]
	public class Drop
	{
		public Range Amount = new Range(1f, 1f);
		public float DropChance = 100f;
		public bool DropOnePerPlayer;
		public bool MultiplyDropByLevel = true;
	}

	private class CustomConfig<T>
	{
		public Func<T> get;
		public ConfigEntry<T> config;
	}

	private class CreatureConfig
	{
		public readonly CustomConfig<SpawnOption> Spawn = new CustomConfig<SpawnOption>();
		public readonly CustomConfig<Toggle> CanBeTamed = new CustomConfig<Toggle>();
		public readonly CustomConfig<string> ConsumesItemName = new CustomConfig<string>();
		public readonly CustomConfig<SpawnTime> SpecificSpawnTime = new CustomConfig<SpawnTime>();
		public readonly CustomConfig<Range> RequiredAltitude = new CustomConfig<Range>();
		public readonly CustomConfig<Range> RequiredOceanDepth = new CustomConfig<Range>();
		public readonly CustomConfig<GlobalKey> RequiredGlobalKey = new CustomConfig<GlobalKey>();
		public readonly CustomConfig<Range> GroupSize = new CustomConfig<Range>();
		public readonly CustomConfig<Heightmap.Biome> Biome = new CustomConfig<Heightmap.Biome>();
		public readonly CustomConfig<SpawnArea> SpecificSpawnArea = new CustomConfig<SpawnArea>();
		public readonly CustomConfig<Weather> RequiredWeather = new CustomConfig<Weather>();
		public readonly CustomConfig<float> SpawnAltitude = new CustomConfig<float>();
		public readonly CustomConfig<Toggle> CanHaveStars = new CustomConfig<Toggle>();
		public readonly CustomConfig<Toggle> AttackImmediately = new CustomConfig<Toggle>();
		public readonly CustomConfig<int> CheckSpawnInterval = new CustomConfig<int>();
		public readonly CustomConfig<float> SpawnChance = new CustomConfig<float>();
		public readonly CustomConfig<Forest> ForestSpawn = new CustomConfig<Forest>();
		public readonly CustomConfig<int> Maximum = new CustomConfig<int>();
		public readonly CustomConfig<DropOption> Drops = new CustomConfig<DropOption>();
		public readonly CustomConfig<string> CustomDrops = new CustomConfig<string>();
	}

	private class ConfigurationManagerAttributes
	{
		[UsedImplicitly]
		public int? Order;
		[UsedImplicitly]
		public bool? Browsable;
		[UsedImplicitly]
		public string Category;
		[UsedImplicitly]
		public Action<ConfigEntryBase> CustomDrawer;
	}

	private class AcceptableEnumValues<T> : AcceptableValueBase where T : struct, IConvertible
	{
		[PublicAPI]
		public virtual T[] AcceptableValues
		{
			get;
		}

		public AcceptableEnumValues(params T[] acceptableValues)
			: base(typeof(T))
		{
			AcceptableValues = acceptableValues;
		}

		public override object Clamp(object value)
		{
			if (!IsValid(value))
			{
				return AcceptableValues[0];
			}
			return value;
		}

		public override bool IsValid(object value)
		{
			return AcceptableValues.Contains((T)value);
		}

		public override string ToDescriptionString()
		{
			return string.Join(", ", AcceptableValues);
		}
	}

	public bool ConfigurationEnabled = true;
	public readonly GameObject Prefab;
	public DropList Drops = new DropList();
	public bool CanSpawn = true;
	public bool CanBeTamed;
	[Description("List of items the creature consumes to get tame.\nFor multiple item names, separate them with a comma.")]
	public string FoodItems;
	[Description("Sets the time of day the creature can spawn.")]
	public SpawnTime SpecificSpawnTime = SpawnTime.Always;
	[Description("Sets the minimum and maximum altitude for the creature to spawn.")]
	public Range RequiredAltitude = new Range(5f, 1000f);
	[Description("Sets the minimum and maximum depth of the ocean for the creature to spawn.")]
	public Range RequiredOceanDepth = new Range(0f, 0f);
	[Description("Sets a global key required for the creature to spawn.")]
	public GlobalKey RequiredGlobalKey;
	[Description("Sets a range for the group size the creature spawns in.")]
	public Range GroupSize = new Range(1f, 1f);
	[Description("Sets the biome the creature spawns in.")]
	public Heightmap.Biome Biome = Heightmap.Biome.Meadows;
	[Description("Sets spawning area for the creature inside the biome.\nUse SpawnArea.Edge, to make the creature spawn more towards the edge of the biome.\nUse SpawnArea.Center, to make the creature spawn more towards the center of the biome.")]
	public SpawnArea SpecificSpawnArea = SpawnArea.Everywhere;
	[Description("Sets the weather condition for the creature to spawn.\nUse the Weather enum for easy configuration.")]
	public Weather RequiredWeather;
	[Description("Sets altitude relative to the current ground level for the creature to spawn.\nShould be a higher number for flying creatures, so they spawn in the sky.")]
	public float SpawnAltitude = 0.5f;
	public bool CanHaveStars = true;
	[Description("Controls the first AI command right after spawn.\nSet to true for the creature to immediately start to hunt down the player.")]
	public bool AttackImmediately;
	[Description("The time between attempts to spawn the creature in.")]
	public int CheckSpawnInterval = 600;
	[Description("The chance in percent for the creature to spawn, every time Valheim checks if it should spawn.")]
	public float SpawnChance = 100f;
	[Description("Can be used to make the creature spawn in forests or prevent it from spawning in forests.\nUse the Forest enum for easy configuration.")]
	public Forest ForestSpawn = Forest.Both;
	[Description("Sets the maximum number of the creature that can be near the player, before Valheim disables its spawn.")]
	public int Maximum = 1;
	private static readonly List<Creature> registeredCreatures = new List<Creature>();
	private static Dictionary<Creature, CreatureConfig> creatureConfigs = new Dictionary<Creature, CreatureConfig>();
	private static object configManager;
	private static List<SpawnSystem.SpawnData> lastRegisteredSpawns = new List<SpawnSystem.SpawnData>();
	private static Localization _english;
	private static BaseUnityPlugin _plugin;
	private static Localization english
	{
		get
		{
			if (_english == null)
			{
				_english = new Localization();
				_english.SetupLanguage("English");
			}
			return _english;
		}
	}

	private static BaseUnityPlugin plugin
	{
		get
		{
			if ((object)_plugin == null)
			{
				IEnumerable<TypeInfo> source;
				try
				{
					source = Assembly.GetExecutingAssembly().DefinedTypes.ToList();
				}
				catch (ReflectionTypeLoadException ex)
				{
					source = from t in ex.Types
						where t != null
						select t.GetTypeInfo();
				}
				_plugin = (BaseUnityPlugin)Chainloader.ManagerObject.GetComponent(source.First((TypeInfo t) => t.IsClass && typeof(BaseUnityPlugin).IsAssignableFrom(t)));
			}
			return _plugin;
		}
	}

	public Creature(string assetBundleFileName, string prefabName, string folderName = "assets")
		: this(PrefabManager.RegisterAssetBundle(assetBundleFileName, folderName), prefabName)
	{
	}

	public Creature(AssetBundle bundle, string prefabName)
		: this(PrefabManager.RegisterPrefab(bundle, prefabName))
	{
	}

	public Creature(GameObject creature)
	{
		Prefab = creature;
		registeredCreatures.Add(this);
		CanBeTamed = creature.GetComponent<Tameable>();
		FoodItems = string.Join(",", creature.GetComponent<MonsterAI>()?.m_consumeItems.Where((ItemDrop i) => i.m_itemData.m_dropPrefab).Select((ItemDrop i) => i.m_itemData.m_dropPrefab.name) ?? Enumerable.Empty<string>());
	}

	public LocalizeKey Localize()
	{
		return new LocalizeKey(Prefab.GetComponent<Character>().m_name);
	}

	internal static void Patch_FejdStartup()
	{
		Type type = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "ConfigurationManager")?.GetType("ConfigurationManager.ConfigurationManager");
		configManager = ((type == null) ? null : Chainloader.ManagerObject.GetComponent(type));
		if (!TomlTypeConverter.CanConvert(typeof(Range)))
		{
			TomlTypeConverter.AddConverter(typeof(Range), new BepInEx.Configuration.TypeConverter
			{
				ConvertToObject = (string s, Type _) =>
				{
					Match match = Regex.Match(s, "^(-?\\d+(?:\\.\\d*)?)\\s*-\\s*(-?\\d+(?:\\.\\d*)?)$");
					return match.Success ? new Range(float.Parse(match.Groups[1].Value), float.Parse(match.Groups[2].Value)) : default(Range);
				},
				ConvertToString = (object obj, Type _) =>
				{
					Range range = (Range)obj;
					return $"{range.min} - {range.max}";
				}
			});
		}
		bool saveOnConfigSet = plugin.Config.SaveOnConfigSet;
		plugin.Config.SaveOnConfigSet = false;
		foreach (Creature registeredCreature in registeredCreatures)
		{
			Creature creature = registeredCreature;
			CreatureConfig creatureConfig = (creatureConfigs[creature] = new CreatureConfig());
			CreatureConfig cfg = creatureConfig;
			string name = creature.Prefab.GetComponent<Character>().m_name;
			string englishName = new Regex("['[\"\\]]").Replace(english.Localize(name), "").Trim();
			string localizedName = Localization.instance.Localize(name).Trim();
			int order = 0;
			ConfigurationManagerAttributes tameConfigVisibility = new ConfigurationManagerAttributes();
			config<Toggle>(cfg.CanBeTamed, () => (!creature.CanBeTamed) ? Toggle.Off : Toggle.On, () =>
			{
				tameConfigVisibility.Browsable = cfg.CanBeTamed.get() == Toggle.On;
				reloadConfigDisplay();
				updateAI();
			}, "Can be tamed", "Decides, if the creature can be tamed.");
			tameConfigVisibility.Browsable = cfg.CanBeTamed.get() == Toggle.On;
			configWithDesc<string>(cfg.ConsumesItemName, () => creature.FoodItems, updateAI, "Food items", new ConfigDescription("The items the creature consumes to get tame.", null, tameConfigVisibility));
			ConfigurationManagerAttributes spawnConfigVisibility = new ConfigurationManagerAttributes();
			ConfigurationManagerAttributes dropConfigVisibility = new ConfigurationManagerAttributes();
			config<SpawnOption>(cfg.Spawn, () => creature.CanSpawn ? SpawnOption.Default : SpawnOption.Disabled, () =>
			{
				spawnConfigVisibility.Browsable = cfg.Spawn.get() == SpawnOption.Custom;
				reloadConfigDisplay();
				updateAllSpawnConfigs();
			}, "Spawn", "Configures the spawn for the creature.");
			spawnConfigVisibility.Browsable = cfg.Spawn.get() == SpawnOption.Custom;
			spawnConfig<SpawnTime>(cfg.SpecificSpawnTime, () => creature.SpecificSpawnTime, "Spawn time", "Configures the time of day for the creature to spawn.");
			spawnConfig<Range>(cfg.RequiredAltitude, () => creature.RequiredAltitude, "Required altitude", "Configures the altitude required for the creature to spawn.");
			spawnConfig<Range>(cfg.RequiredOceanDepth, () => creature.RequiredOceanDepth, "Required ocean depth", "Configures the ocean depth required for the creature to spawn.");
			spawnConfig<GlobalKey>(cfg.RequiredGlobalKey, () => creature.RequiredGlobalKey, "Required global key", "Configures the global key required for the creature to spawn.");
			spawnConfig<Range>(cfg.GroupSize, () => creature.GroupSize, "Group size", "Configures the size of the groups in which the creature spawns.");
			spawnConfig<Heightmap.Biome>(cfg.Biome, () => creature.Biome, "Biome", "Configures the biome required for the creature to spawn.");
			spawnConfig<SpawnArea>(cfg.SpecificSpawnArea, () => creature.SpecificSpawnArea, "Spawn area", "Configures if the creature spawns more towards the center or the edge of the biome.");
			spawnConfig<Weather>(cfg.RequiredWeather, () => creature.RequiredWeather, "Required weather", "Configures the weather required for the creature to spawn.");
			spawnConfig<float>(cfg.SpawnAltitude, () => creature.SpawnAltitude, "Spawn altitude", "Configures the height from the ground in which the creature will spawn.");
			spawnConfig<Toggle>(cfg.CanHaveStars, () => (!creature.CanHaveStars) ? Toggle.Off : Toggle.On, "Can have stars", "If the creature can have stars.");
			spawnConfig<Toggle>(cfg.AttackImmediately, () => (!creature.AttackImmediately) ? Toggle.Off : Toggle.On, "Hunt player", "Makes the creature immediately hunt down the player after it spawns.");
			spawnConfig<int>(cfg.CheckSpawnInterval, () => creature.CheckSpawnInterval, "Maximum spawn interval", "Configures the timespan that Valheim has to make the creature spawn.");
			spawnConfig<float>(cfg.SpawnChance, () => creature.SpawnChance, "Spawn chance", "Sets the chance for the creature to be spawned, every time Valheim checks the spawn.");
			spawnConfig<Forest>(cfg.ForestSpawn, () => creature.ForestSpawn, "Forest condition", "If the creature can spawn in forests or cannot spawn in forests. Or both.");
			spawnConfig<int>(cfg.Maximum, () => creature.Maximum, "Maximum creature count", "The maximum number of this creature near the player, before Valheim stops spawning it in. Setting this lower than the upper limit of the group size does not make sense.");
			config<DropOption>(cfg.Drops, () => DropOption.Default, () =>
			{
				dropConfigVisibility.Browsable = cfg.Drops.get() == DropOption.Custom;
				reloadConfigDisplay();
				DropList.UpdateDrops(creature);
			}, "Drops", "Configures the drops for the creature.");
			dropConfigVisibility.Browsable = cfg.Drops.get() == DropOption.Custom;
			configWithDesc<string>(cfg.CustomDrops, () => new DropList.SerializedDrops(creature.Drops, creature).ToString(), () =>
			{
				DropList.UpdateDrops(creature);
			}, "Drop config", new ConfigDescription("", null, dropConfigVisibility));
			void config<T>(CustomConfig<T> customConfig, Func<T> getter, Action configChanged, string name2, string desc)
			{
				configWithDesc<T>(customConfig, getter, configChanged, name2, new ConfigDescription(desc, null));
			}
			void configWithDesc<T>(CustomConfig<T> customConfig, Func<T> getter, Action configChanged, string name2, ConfigDescription desc)
			{
				if (creature.ConfigurationEnabled)
				{
					customConfig.config = pluginConfig(englishName, name2, getter(), new ConfigDescription(desc.Description, desc.AcceptableValues, desc.Tags.Concat(new ConfigurationManagerAttributes[1]
					{
						new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							CustomDrawer = (((object)customConfig == cfg.CustomDrops) ? new Action<ConfigEntryBase>(drawConfigTable) : ((typeof(T) == typeof(Range)) ? new Action<ConfigEntryBase>(drawRange) : null)),
							Category = localizedName
						}
					}).ToArray()));
					ValheimCommon.ConfigLabels.RegisterGenerated(customConfig.config, name, typeof(Creature).Assembly);
					customConfig.config.SettingChanged += (object _, EventArgs _) =>
					{
						configChanged();
					};
					customConfig.get = () => customConfig.config.Value;
				}
				else
				{
					customConfig.get = getter;
				}
			}
			void spawnConfig<T>(CustomConfig<T> customConfig, Func<T> getter, string name2, string desc, AcceptableValueBase acceptableValues = null)
			{
				configWithDesc<T>(customConfig, getter, updateAllSpawnConfigs, name2, new ConfigDescription(desc, acceptableValues, spawnConfigVisibility));
			}
			void updateAI()
			{
				if ((bool)ObjectDB.instance)
				{
					BaseAI[] array = UnityEngine.Object.FindObjectsOfType<BaseAI>();
					foreach (BaseAI ai in array)
					{
						creature.updateAi(ai);
					}
					creature.updateAi(creature.Prefab.GetComponent<BaseAI>());
				}
			}
			void updateAllSpawnConfigs()
			{
				SpawnSystem[] array = UnityEngine.Object.FindObjectsOfType<SpawnSystem>();
				for (int i = 0; i < array.Length; i++)
				{
					foreach (SpawnSystemList spawnList in array[i].m_spawnLists)
					{
						foreach (SpawnSystem.SpawnData spawner in spawnList.m_spawners)
						{
							if (creature.Prefab == spawner.m_prefab)
							{
								creature.updateSpawnData(spawner);
							}
						}
					}
				}
			}
		}
		if (saveOnConfigSet)
		{
			plugin.Config.SaveOnConfigSet = true;
			plugin.Config.Save();
		}

		static void reloadConfigDisplay()
		{
			object obj = configManager?.GetType().GetProperty("DisplayingWindow").GetValue(configManager);
			if (obj is bool && (bool)obj)
			{
				configManager.GetType().GetMethod("BuildSettingList").Invoke(configManager, Array.Empty<object>());
			}
		}
	}

	private static void drawRange(ConfigEntryBase cfg)
	{
		bool valueOrDefault = cfg.Description.Tags.Select((object a) => (!(a.GetType().Name == "ConfigurationManagerAttributes")) ? ((bool?)null) : ((bool?)a.GetType().GetField("ReadOnly")?.GetValue(a))).FirstOrDefault((bool? v) => v.HasValue) == true;
		ConfigEntry<Range> configEntry = (ConfigEntry<Range>)cfg;
		GUILayout.BeginHorizontal();
		float.TryParse(GUILayout.TextField(configEntry.Value.min.ToString(CultureInfo.InvariantCulture)), out var result);
		GUILayout.Label(" - ", new GUIStyle(GUI.skin.label)
		{
			fixedWidth = 14f
		});
		float.TryParse(GUILayout.TextField(configEntry.Value.max.ToString(CultureInfo.InvariantCulture)), out var result2);
		GUILayout.EndHorizontal();
		if (!valueOrDefault && (Math.Abs(configEntry.Value.min - result) > 1E-05f || Math.Abs(configEntry.Value.max - result2) > 1E-05f))
		{
			configEntry.Value = new Range(result, result2);
		}
	}

	private static void drawConfigTable(ConfigEntryBase cfg)
	{
		bool valueOrDefault = cfg.Description.Tags.Select((object a) => (!(a.GetType().Name == "ConfigurationManagerAttributes")) ? ((bool?)null) : ((bool?)a.GetType().GetField("ReadOnly")?.GetValue(a))).FirstOrDefault((bool? v) => v.HasValue) == true;
		List<KeyValuePair<string, Drop>> list = new List<KeyValuePair<string, Drop>>();
		bool flag = false;
		int num = (int)(configManager?.GetType().GetProperty("RightColumnWidth", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(nonPublic: true)
			.Invoke(configManager, Array.Empty<object>()) ?? ((object)130));
		GUILayout.BeginVertical();
		foreach (KeyValuePair<string, Drop> drop in new DropList.SerializedDrops((string)cfg.BoxedValue).Drops)
		{
			GUILayout.BeginHorizontal();
			int num2 = Mathf.RoundToInt(drop.Value.Amount.min);
			if (int.TryParse(GUILayout.TextField(num2.ToString(), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 35f
			}), out var result) && result != num2 && !valueOrDefault)
			{
				num2 = result;
				flag = true;
			}
			GUILayout.Label(" - ", new GUIStyle(GUI.skin.label)
			{
				fixedWidth = 14f
			});
			int num3 = Mathf.RoundToInt(drop.Value.Amount.max);
			if (int.TryParse(GUILayout.TextField(num3.ToString(), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 35f
			}), out var result2) && result2 != num3 && !valueOrDefault)
			{
				num3 = result2;
				flag = true;
			}
			GUILayout.Label(" ", new GUIStyle(GUI.skin.label)
			{
				fixedWidth = 10f
			});
			string text = GUILayout.TextField(drop.Key, new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = num - 35 - 14 - 35 - 10 - 21 - 18
			});
			string text2 = (valueOrDefault ? drop.Key : text);
			flag = flag || text2 != drop.Key;
			bool num4 = GUILayout.Button("x", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			}) && !valueOrDefault;
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			float num5 = drop.Value.DropChance;
			if (float.TryParse(GUILayout.TextField(num5.ToString(CultureInfo.InvariantCulture), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 45f
			}), out var result3) && Math.Abs(result3 - num5) > 1E-05f && !valueOrDefault)
			{
				num5 = result3;
				flag = true;
			}
			GUILayout.Label("% ");
			string tooltip = GUI.tooltip;
			bool flag2 = drop.Value.MultiplyDropByLevel;
			bool flag3 = GUILayout.Toggle(flag2, new GUIContent(T(flag2 ? "ms_drop_level" : "ms_drop_fixed"), T("ms_drop_level_hint")));
			if (flag3 != flag2 && !valueOrDefault)
			{
				flag2 = flag3;
				flag = true;
			}
			bool flag4 = drop.Value.DropOnePerPlayer;
			bool flag5 = GUILayout.Toggle(flag4, new GUIContent(T(flag4 ? "ms_drop_player" : "ms_drop_independent"), T("ms_drop_player_hint")));
			if (flag5 != flag4 && !valueOrDefault)
			{
				flag4 = flag5;
				flag = true;
			}
			if (GUI.tooltip != tooltip)
			{
				Vector3 mousePosition = Input.mousePosition;
				GUI.Label(new Rect(mousePosition.x, mousePosition.y, 100f, 35f), GUI.tooltip);
			}
			if (num4)
			{
				flag = true;
			}
			else
			{
				Drop value = new Drop
				{
					Amount = new Range(num2, num3),
					DropChance = num5,
					MultiplyDropByLevel = flag2,
					DropOnePerPlayer = flag4
				};
				list.Add(new KeyValuePair<string, Drop>(text2, value));
			}
			if (GUILayout.Button("+", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			}) && !valueOrDefault)
			{
				flag = true;
				list.Add(new KeyValuePair<string, Drop>("", new Drop()));
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.EndVertical();
		if (flag)
		{
			cfg.BoxedValue = new DropList.SerializedDrops(list).ToString();
		}
	}

	private void updateAi(BaseAI ai)
	{
		CreatureConfig creatureConfig = creatureConfigs[this];
		if ((bool)ai.GetComponent<Tameable>() != (creatureConfig.CanBeTamed.get() == Toggle.On))
		{
			if (creatureConfig.CanBeTamed.get() == Toggle.On)
			{
				ai.m_tamable = ai.gameObject.AddComponent<Tameable>();
			}
			else
			{
				UnityEngine.Object.Destroy(ai.m_tamable);
				ai.m_tamable = null;
			}
		}
		if (!(ai is MonsterAI monsterAI))
		{
			return;
		}
		monsterAI.m_consumeItems.Clear();
		string[] array = creatureConfig.ConsumesItemName.get().Split(',');
		foreach (string text in array)
		{
			ItemDrop itemDrop = ObjectDB.instance.GetItemPrefab(text.Trim())?.GetComponent<ItemDrop>();
			if ((object)itemDrop != null)
			{
				monsterAI.m_consumeItems.Add(itemDrop);
			}
		}
	}

	internal static void UpdateCreatureAis(ObjectDB __instance)
	{
		foreach (Creature registeredCreature in registeredCreatures)
		{
			registeredCreature.updateAi(registeredCreature.Prefab.GetComponent<BaseAI>());
		}
	}

	private void updateSpawnData(SpawnSystem.SpawnData spawnData)
	{
		CreatureConfig cfg = creatureConfigs[this];
		spawnData.m_enabled = cfg.Spawn.get() != SpawnOption.Disabled;
		spawnData.m_biome = cfg.Biome.get();
		SpawnSystem.SpawnData spawnData2 = spawnData;
		spawnData2.m_biomeArea = cfg.SpecificSpawnArea.get() switch
		{
			SpawnArea.Center => Heightmap.BiomeArea.Median,
			SpawnArea.Edge => Heightmap.BiomeArea.Edge,
			_ => Heightmap.BiomeArea.Everything,
		};
		spawnData.m_maxSpawned = cfg.Maximum.get();
		spawnData.m_spawnInterval = cfg.CheckSpawnInterval.get();
		spawnData.m_spawnChance = cfg.SpawnChance.get();
		spawnData.m_requiredGlobalKey = ((InternalName)typeof(GlobalKey).GetMember(cfg.RequiredGlobalKey.get().ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName;
		spawnData.m_requiredEnvironments = (from Weather w in Enum.GetValues(typeof(Weather))
			where (w & cfg.RequiredWeather.get()) != 0
			select ((InternalName)typeof(Weather).GetMember(w.ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName).ToList();
		spawnData.m_groupSizeMin = (int)cfg.GroupSize.get().min;
		spawnData.m_groupSizeMax = (int)cfg.GroupSize.get().max;
		spawnData2 = spawnData;
		SpawnTime spawnTime = cfg.SpecificSpawnTime.get();
		bool spawnAtNight = (uint)(spawnTime - 1) <= 1u;
		spawnData2.m_spawnAtNight = spawnAtNight;
		spawnData2 = spawnData;
		spawnTime = cfg.SpecificSpawnTime.get();
		spawnAtNight = ((spawnTime == SpawnTime.Day || spawnTime == SpawnTime.Always) ? true : false);
		spawnData2.m_spawnAtDay = spawnAtNight;
		spawnData.m_minAltitude = cfg.RequiredAltitude.get().min;
		spawnData.m_maxAltitude = cfg.RequiredAltitude.get().max;
		spawnData2 = spawnData;
		Forest forest = cfg.ForestSpawn.get();
		spawnAtNight = ((forest == Forest.Yes || forest == Forest.Both) ? true : false);
		spawnData2.m_inForest = spawnAtNight;
		spawnData2 = spawnData;
		forest = cfg.ForestSpawn.get();
		spawnAtNight = (uint)(forest - 1) <= 1u;
		spawnData2.m_outsideForest = spawnAtNight;
		spawnData.m_minOceanDepth = cfg.RequiredOceanDepth.get().min;
		spawnData.m_maxOceanDepth = cfg.RequiredOceanDepth.get().max;
		spawnData.m_huntPlayer = cfg.AttackImmediately.get() == Toggle.On;
		spawnData.m_groundOffset = cfg.SpawnAltitude.get();
		spawnData.m_maxLevel = ((cfg.CanHaveStars.get() != Toggle.On) ? 1 : 3);
	}

	[HarmonyPriority(700)]
	internal static void AddToSpawnSystem(SpawnSystem __instance)
	{
		SpawnSystemList spawnSystemList = __instance.m_spawnLists.First();
		foreach (SpawnSystem.SpawnData lastRegisteredSpawn in lastRegisteredSpawns)
		{
			spawnSystemList.m_spawners.Remove(lastRegisteredSpawn);
		}
		lastRegisteredSpawns.Clear();
		foreach (Creature registeredCreature in registeredCreatures)
		{
			SpawnSystem.SpawnData spawnData = new SpawnSystem.SpawnData
			{
				m_name = registeredCreature.Prefab.name,
				m_prefab = registeredCreature.Prefab
			};
			registeredCreature.updateSpawnData(spawnData);
			lastRegisteredSpawns.Add(spawnData);
			spawnSystemList.m_spawners.Add(spawnData);
		}
	}

	private static ConfigEntry<T> pluginConfig<T>(string group, string name, T value, ConfigDescription description)
	{
		ConfigEntry<T> configEntry = plugin.Config.Bind(group, name, value, description);
		Magic_Supremacy.Magic_SupremacyPlugin.ConfigSync.AddConfigEntry(configEntry).SynchronizedConfig = true;
		return configEntry;
	}

	private static ConfigEntry<T> pluginConfig<T>(string group, string name, T value, string description)
	{
		return pluginConfig(group, name, value, new ConfigDescription(description, null));
	}
}
