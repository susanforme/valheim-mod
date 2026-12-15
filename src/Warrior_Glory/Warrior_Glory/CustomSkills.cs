using static ValheimCommon.UiText;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

public static class CustomSkills
{
	private sealed class Definition
	{
		public readonly string SkillName;
		public readonly string SkillId;
		public readonly string NameLocalizationKey;
		public readonly string DescriptionLocalizationKey;
		public readonly string IconName;
		public readonly float SkillGainFactor;
		public readonly string[] PrefabNames;
		public Definition(string skillName, params string[] prefabNames)
			: this(skillName, CreateDefaultNameLocalizationKey(skillName), CreateDefaultDescriptionLocalizationKey(skillName), CreateDefaultIconName(skillName), 1f, prefabNames)
		{
		}

		public Definition(string skillName, float skillGainFactor, params string[] prefabNames)
			: this(skillName, CreateDefaultNameLocalizationKey(skillName), CreateDefaultDescriptionLocalizationKey(skillName), CreateDefaultIconName(skillName), skillGainFactor, prefabNames)
		{
		}

		public Definition(string skillName, string nameLocalizationKey, string descriptionLocalizationKey, string iconName, float skillGainFactor, params string[] prefabNames)
		{
			SkillName = NormalizeSkillName(skillName);
			SkillId = CreateSkillId(SkillName);
			NameLocalizationKey = NormalizeLocalizationKey(nameLocalizationKey);
			DescriptionLocalizationKey = NormalizeLocalizationKey(descriptionLocalizationKey);
			IconName = iconName?.Trim() ?? string.Empty;
			SkillGainFactor = skillGainFactor;
			PrefabNames = prefabNames?.Where((string prefabName) => !string.IsNullOrWhiteSpace(prefabName)).Select((string prefabName) => prefabName.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)
				.ToArray() ?? Array.Empty<string>();
		}
	}

	private sealed class RegisteredSkill
	{
		public readonly string SkillName;
		public readonly string SkillId;
		public readonly string ConsoleName;
		public readonly string NameLocalizationKey;
		public readonly string DescriptionLocalizationKey;
		public readonly string IconName;
		public readonly Skills.SkillType Type;
		public readonly Skills.SkillDef SkillDef;
		public readonly HashSet<string> PrefabNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		public RegisteredSkill(Definition definition, Sprite icon)
		{
			SkillName = definition.SkillName;
			SkillId = definition.SkillId;
			NameLocalizationKey = definition.NameLocalizationKey;
			DescriptionLocalizationKey = definition.DescriptionLocalizationKey;
			IconName = definition.IconName;
			Type = CreateSkillType(SkillId);
			ConsoleName = CreateConsoleName(SkillId);
			new LocalizeKey("skill_" + (int)Type).Alias(NameLocalizationKey);
			LocalizeKey localizeKey = new LocalizeKey("skilldesc_" + (int)Type);
			localizeKey.Alias(DescriptionLocalizationKey);
			SkillDef = new Skills.SkillDef
			{
				m_skill = Type,
				m_icon = icon,
				m_description = "$" + localizeKey.Key,
				m_increseStep = definition.SkillGainFactor
			};
			PrefabNames.UnionWith(definition.PrefabNames);
		}

		public void AddContribution(Definition definition)
		{
			if (!string.Equals(NameLocalizationKey, definition.NameLocalizationKey, StringComparison.OrdinalIgnoreCase))
			{
				LogWarning("Skill contribution differs from the registered localization key | skill=" + SkillId + " | registered=$" + NameLocalizationKey + " | ignored=$" + definition.NameLocalizationKey);
			}
			if (!string.Equals(DescriptionLocalizationKey, definition.DescriptionLocalizationKey, StringComparison.OrdinalIgnoreCase))
			{
				LogWarning("Skill contribution differs from the registered description key | skill=" + SkillId + " | registered=$" + DescriptionLocalizationKey + " | ignored=$" + definition.DescriptionLocalizationKey);
			}
			if (!string.Equals(IconName, definition.IconName, StringComparison.OrdinalIgnoreCase))
			{
				LogWarning("Skill contribution differs from the registered icon | skill=" + SkillId + " | registered=" + IconName + " | ignored=" + definition.IconName);
			}
			if (!Mathf.Approximately(SkillDef.m_increseStep, definition.SkillGainFactor))
			{
				LogWarning("Skill contribution differs from the registered gain factor | " + $"skill={SkillId} | registered={SkillDef.m_increseStep:0.###} | " + $"ignored={definition.SkillGainFactor:0.###}");
			}
			PrefabNames.UnionWith(definition.PrefabNames);
		}
	}

	private sealed class LocalizeKey
	{
		private static readonly List<LocalizeKey> Keys = new List<LocalizeKey>();
		public readonly string Key;
		private string alias = string.Empty;
		public LocalizeKey(string key)
		{
			Key = NormalizeLocalizationKey(key);
			Keys.Add(this);
		}

		public void Alias(string localizationKey)
		{
			alias = "$" + NormalizeLocalizationKey(localizationKey);
			if (Localization.m_instance != null)
			{
				Localization.instance.AddWord(Key, Localization.instance.Localize(alias));
			}
		}

		[HarmonyPriority(300)]
		internal static void AddLocalizedKeys(Localization __instance, string language)
		{
			foreach (LocalizeKey key in Keys)
			{
				if (!string.IsNullOrWhiteSpace(key.alias))
				{
					__instance.AddWord(key.Key, __instance.Localize(key.alias));
				}
			}
		}
	}

	private const string SystemPrefix = "WG";
	private const string SkillNamespace = "DistantOrigins";
	private const bool EnableDebugLogging = false;
	private const bool EnableVerboseLogging = false;
	private const string LogPrefix = "[WG:CustomSkills]";
	private static readonly Definition[] Definitions = new Definition[3]
	{
		new Definition("Chakrams", "ChakramBronze_DO", "ChakramIron_DO", "ChakramBlackmetal_DO", "ChakramFlametal_DO"),
		new Definition("Throwing", "OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO", "OffhandThrowingShurikenIron_DO", "OffhandThrowingJavelinBlackmetal_DO", "OffhandThrowingJavelinBloodgold_DO", "OffhandThrowingJavelinFlametal_DO", "OffhandThrowingJavelinIron_DO", "OffhandThrowingJavelinSilver_DO", "OffhandThrowingJavelinWood_DO"),
		new Definition("Scythes", "ScytheHeavyBronze_DO", "ScytheHeavyIron_DO", "ScytheHeavyBlackmetal_DO", "ScytheHeavyFlametal_DO")
	};
	private static readonly Dictionary<string, RegisteredSkill> SkillsById = new Dictionary<string, RegisteredSkill>(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<Skills.SkillType, RegisteredSkill> SkillsByType = new Dictionary<Skills.SkillType, RegisteredSkill>();
	private static readonly HashSet<string> AssignedPrefabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<string> MissingPrefabWarnings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly FieldInfo ObjectDbItemsField = AccessTools.Field(typeof(ObjectDB), "m_items");
	private static AssetBundle assetBundle;
	private static ManualLogSource logger;
	private static Harmony harmony;
	private static bool initialized;
	private static bool terminalWasAlreadyInitialized;
	public static void Initialize(AssetBundle bundle, ManualLogSource logSource)
	{
		if (initialized)
		{
			LogWarning("Initialize was called more than once. The additional call was ignored.");
			return;
		}
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		if (logSource == null)
		{
			throw new ArgumentNullException("logSource");
		}
		initialized = true;
		assetBundle = bundle;
		logger = logSource;
		RegisterDefinitions();
		ApplyPrefabAssignments(logMissingPrefabs: false);
		ApplyHarmonyPatches();
		Log($"Initialized | skills={SkillsById.Count} | " + $"prefabs={SkillsById.Values.Sum((RegisteredSkill skill) => skill.PrefabNames.Count)}");
	}

	public static Skills.SkillType GetSkillType(string skillName)
	{
		return CreateSkillType(CreateSkillId(skillName));
	}

	public static bool TryGetSkillType(string skillName, out Skills.SkillType skillType)
	{
		string text;
		try
		{
			text = CreateSkillId(skillName);
		}
		catch
		{
			skillType = Skills.SkillType.None;
			return false;
		}
		if (SkillsById.TryGetValue(text, out var value))
		{
			skillType = value.Type;
			return true;
		}
		skillType = CreateSkillType(text);
		return true;
	}

	public static float GetSkillFactor(Character character, string skillName)
	{
		if (character == null)
		{
			return 0f;
		}
		return character.GetSkillFactor(GetSkillType(skillName));
	}

	public static float GetSkillFactor(Skills skills, string skillName)
	{
		if (skills == null)
		{
			return 0f;
		}
		return skills.GetSkillFactor(GetSkillType(skillName));
	}

	public static void RaiseSkill(Character character, string skillName, float value = 1f)
	{
		if (!(character == null))
		{
			character.RaiseSkill(GetSkillType(skillName), value);
		}
	}

	public static void RaiseSkill(Skills skills, string skillName, float value = 1f)
	{
		if (!(skills == null))
		{
			skills.RaiseSkill(GetSkillType(skillName), value);
		}
	}

	public static void LowerSkill(Character character, string skillName, float factor = 1f)
	{
		if (!(character == null))
		{
			LowerSkill(character.GetSkills(), skillName, factor);
		}
	}

	public static void LowerSkill(Skills skills, string skillName, float factor = 1f)
	{
		if (!(skills == null) && !(factor <= 0f))
		{
			Skills.SkillType skillType = GetSkillType(skillName);
			if (skills.m_skillData.TryGetValue(skillType, out var value))
			{
				value.m_level -= value.m_level * factor;
				value.m_level = Mathf.Clamp(value.m_level, 0f, 100f);
				value.m_accumulator = 0f;
			}
		}
	}

	public static void ApplyToPrefabs()
	{
		ApplyPrefabAssignments(logMissingPrefabs: true);
	}

	private static void RegisterDefinitions()
	{
		Definition[] definitions = Definitions;
		for (int i = 0; i < definitions.Length; i++)
		{
			RegisterDefinition(definitions[i]);
		}
	}

	private static void RegisterDefinition(Definition definition)
	{
		if (definition == null)
		{
			LogError("A null custom skill definition was found.");
			return;
		}
		if (SkillsById.TryGetValue(definition.SkillId, out var value))
		{
			value.AddContribution(definition);
			Verbose("Merged skill contribution | skill=" + definition.SkillId + " | " + $"prefabs={definition.PrefabNames.Length}");
			return;
		}
		Skills.SkillType skillType;
		try
		{
			skillType = CreateSkillType(definition.SkillId);
		}
		catch (Exception ex)
		{
			LogError("Could not create custom SkillType | skill=" + definition.SkillId + " | " + ex.Message);
			return;
		}
		if (SkillsByType.TryGetValue(skillType, out var value2))
		{
			LogError("Custom skill hash collision | first=" + value2.SkillId + " | " + $"second={definition.SkillId} | value={(int)skillType}");
			return;
		}
		if (string.IsNullOrWhiteSpace(definition.IconName))
		{
			LogError("Custom skill icon name is empty | skill=" + definition.SkillId);
			return;
		}
		Sprite sprite = assetBundle.LoadAsset<Sprite>(definition.IconName);
		if (sprite == null)
		{
			LogError("Custom skill icon was not found in the AssetBundle | skill=" + definition.SkillId + " | icon=" + definition.IconName);
			return;
		}
		RegisteredSkill registeredSkill;
		try
		{
			registeredSkill = new RegisteredSkill(definition, sprite);
		}
		catch (Exception arg)
		{
			LogError("Custom skill registration failed | skill=" + definition.SkillId + " | " + $"{arg}");
			return;
		}
		SkillsById.Add(registeredSkill.SkillId, registeredSkill);
		SkillsByType.Add(registeredSkill.Type, registeredSkill);
		Log("Registered skill | skill=" + registeredSkill.SkillId + " | " + $"type={(int)registeredSkill.Type} | icon={registeredSkill.IconName} | " + $"prefabs={registeredSkill.PrefabNames.Count} | " + $"gain={registeredSkill.SkillDef.m_increseStep:0.###}");
	}

	private static void ApplyPrefabAssignments(bool logMissingPrefabs)
	{
		foreach (RegisteredSkill value in SkillsById.Values)
		{
			foreach (string prefabName in value.PrefabNames)
			{
				ApplySkillToPrefab(value, prefabName, logMissingPrefabs);
			}
		}
	}

	private static void ApplySkillToPrefab(RegisteredSkill skill, string prefabName, bool logMissingPrefab)
	{
		GameObject gameObject = FindPrefab(prefabName);
		if (gameObject == null)
		{
			if (logMissingPrefab && MissingPrefabWarnings.Add(prefabName))
			{
				LogWarning("Weapon prefab was not found | skill=" + skill.SkillId + " | prefab=" + prefabName);
			}
			return;
		}
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		if (component == null)
		{
			LogError("Prefab does not contain ItemDrop | skill=" + skill.SkillId + " | prefab=" + prefabName);
			return;
		}
		if (component.m_itemData == null || component.m_itemData.m_shared == null)
		{
			LogError("Prefab contains invalid ItemData | skill=" + skill.SkillId + " | prefab=" + prefabName);
			return;
		}
		Skills.SkillType skillType = component.m_itemData.m_shared.m_skillType;
		component.m_itemData.m_shared.m_skillType = skill.Type;
		string item = skill.SkillId + "|" + prefabName;
		if (AssignedPrefabs.Add(item))
		{
			Verbose("Assigned custom skill | prefab=" + prefabName + " | " + $"previous={skillType}({(int)skillType}) | " + $"skill={skill.SkillId}({(int)skill.Type})");
		}
	}

	private static GameObject FindPrefab(string prefabName)
	{
		if (assetBundle != null)
		{
			GameObject gameObject = assetBundle.LoadAsset<GameObject>(prefabName);
			if (gameObject != null)
			{
				return gameObject;
			}
		}
		if (ZNetScene.instance != null)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab != null)
			{
				return prefab;
			}
		}
		if (ObjectDB.instance != null && ObjectDbItemsField != null && ObjectDbItemsField.GetValue(ObjectDB.instance) is IEnumerable<GameObject> source)
		{
			GameObject gameObject2 = source.FirstOrDefault((GameObject item) => item != null && string.Equals(item.name, prefabName, StringComparison.OrdinalIgnoreCase));
			if (gameObject2 != null)
			{
				return gameObject2;
			}
		}
		return null;
	}

	private static string CreateSkillId(string skillName)
	{
		return "DistantOrigins." + NormalizeSkillName(skillName);
	}

	private static Skills.SkillType CreateSkillType(string skillId)
	{
		if (string.IsNullOrWhiteSpace(skillId))
		{
			throw new ArgumentException("Custom skill ID cannot be empty.", "skillId");
		}
		int num = skillId.GetStableHashCode() & 0x7FFFFFFF;
		if (num == 0)
		{
			throw new InvalidOperationException("Custom skill ID '" + skillId + "' produced an invalid SkillType value of 0.");
		}
		Skills.SkillType skillType = (Skills.SkillType)num;
		if (Enum.IsDefined(typeof(Skills.SkillType), skillType))
		{
			throw new InvalidOperationException($"Custom skill ID '{skillId}' collides with vanilla SkillType '{skillType}'.");
		}
		return skillType;
	}

	private static string NormalizeSkillName(string skillName)
	{
		if (string.IsNullOrWhiteSpace(skillName))
		{
			throw new ArgumentException("Custom skill name cannot be empty.", "skillName");
		}
		string[] array = (from part in Regex.Split(skillName.Trim(), "[^a-zA-Z0-9]+")
			where !string.IsNullOrWhiteSpace(part)
			select part).ToArray();
		if (array.Length == 0)
		{
			throw new ArgumentException("Custom skill name '" + skillName + "' does not contain valid characters.", "skillName");
		}
		StringBuilder stringBuilder = new StringBuilder();
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (text.Length == 1)
			{
				stringBuilder.Append(char.ToUpperInvariant(text[0]));
				continue;
			}
			stringBuilder.Append(char.ToUpperInvariant(text[0]));
			stringBuilder.Append(text.Substring(1));
		}
		return stringBuilder.ToString();
	}

	private static string CreateConsoleName(string skillId)
	{
		return Regex.Replace(skillId, "[^a-zA-Z0-9_]", "_", RegexOptions.CultureInvariant);
	}

	private static string CreateDefaultNameLocalizationKey(string skillName)
	{
		return "skill_" + ToSnakeCase(NormalizeSkillName(skillName)) + "_DO";
	}

	private static string CreateDefaultDescriptionLocalizationKey(string skillName)
	{
		return "skill_" + ToSnakeCase(NormalizeSkillName(skillName)) + "_description_DO";
	}

	private static string CreateDefaultIconName(string skillName)
	{
		return "Skill" + NormalizeSkillName(skillName) + "_DO";
	}

	private static string NormalizeLocalizationKey(string localizationKey)
	{
		if (string.IsNullOrWhiteSpace(localizationKey))
		{
			throw new ArgumentException("Localization key cannot be empty.", "localizationKey");
		}
		return localizationKey.Trim().TrimStart('$');
	}

	private static string ToSnakeCase(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < value.Length; i++)
		{
			char c = value[i];
			if (char.IsUpper(c) && i > 0 && value[i - 1] != '_' && (!char.IsUpper(value[i - 1]) || (i + 1 < value.Length && char.IsLower(value[i + 1]))))
			{
				stringBuilder.Append('_');
			}
			stringBuilder.Append(char.ToLowerInvariant(c));
		}
		return stringBuilder.ToString();
	}

	private static void ApplyHarmonyPatches()
	{
		string text = (Assembly.GetExecutingAssembly().GetName().Name ?? "WG") + ".CustomSkills";
		harmony = new Harmony(text);
		Patch(typeof(Skills), "GetSkillDef", null, "PatchSkillsGetSkillDef");
		Patch(typeof(Skills), "IsSkillValid", null, "PatchSkillsIsSkillValid");
		Patch(typeof(Skills), "CheatRaiseSkill", "PatchSkillsCheatRaiseSkill");
		Patch(typeof(Skills), "CheatResetSkill", "PatchSkillsCheatResetSkill");
		Patch(typeof(Localization), "LoadCSV", null, "AddLocalizedKeys", null, typeof(LocalizeKey));
		Patch(typeof(Terminal), "InitTerminal", "PatchTerminalInitTerminalPrefix", "PatchTerminalInitTerminal");
		Patch(typeof(ObjectDB), "Awake", null, "PatchPrefabDatabaseReady");
		Patch(typeof(ObjectDB), "CopyOtherDB", null, "PatchPrefabDatabaseReady");
		Patch(typeof(ZNetScene), "Awake", null, "PatchPrefabDatabaseReady");
		Verbose("Harmony patches applied | id=" + text);
	}

	private static void Patch(Type targetType, string targetMethodName, string prefixName = null, string postfixName = null, Type prefixType = null, Type postfixType = null)
	{
		MethodInfo methodInfo = AccessTools.DeclaredMethod(targetType, targetMethodName);
		if (methodInfo == null)
		{
			LogError("Harmony target method was not found | type=" + targetType.FullName + " | method=" + targetMethodName);
			return;
		}
		HarmonyMethod prefix = null;
		HarmonyMethod postfix = null;
		if (!string.IsNullOrWhiteSpace(prefixName))
		{
			MethodInfo methodInfo2 = AccessTools.DeclaredMethod(prefixType ?? typeof(CustomSkills), prefixName);
			if (methodInfo2 == null)
			{
				LogError("Harmony prefix method was not found | method=" + prefixName);
				return;
			}
			prefix = new HarmonyMethod(methodInfo2);
		}
		if (!string.IsNullOrWhiteSpace(postfixName))
		{
			MethodInfo methodInfo3 = AccessTools.DeclaredMethod(postfixType ?? typeof(CustomSkills), postfixName);
			if (methodInfo3 == null)
			{
				LogError("Harmony postfix method was not found | method=" + postfixName);
				return;
			}
			postfix = new HarmonyMethod(methodInfo3);
		}
		harmony.Patch(methodInfo, prefix, postfix);
	}

	private static void PatchSkillsGetSkillDef(ref Skills.SkillDef __result, List<Skills.SkillDef> ___m_skills, Skills.SkillType type)
	{
		if (__result != null)
		{
			return;
		}
		Skills.SkillDef skillDef = ___m_skills?.FirstOrDefault((Skills.SkillDef definition) => definition != null && definition.m_skill == type);
		RegisteredSkill value;
		if (skillDef != null)
		{
			__result = skillDef;
		}
		else if (SkillsByType.TryGetValue(type, out value))
		{
			if (___m_skills != null && !___m_skills.Contains(value.SkillDef))
			{
				___m_skills.Add(value.SkillDef);
			}
			__result = value.SkillDef;
		}
	}

	private static void PatchSkillsIsSkillValid(Skills.SkillType type, ref bool __result)
	{
		if (!__result && SkillsByType.ContainsKey(type))
		{
			__result = true;
		}
	}

	private static bool PatchSkillsCheatRaiseSkill(Skills __instance, string name, float value, Player ___m_player)
	{
		RegisteredSkill registeredSkill = FindSkillByConsoleName(name);
		if (registeredSkill == null)
		{
			return true;
		}
		Skills.Skill skill = __instance.GetSkill(registeredSkill.Type);
		skill.m_level += value;
		skill.m_level = Mathf.Clamp(skill.m_level, 0f, 100f);
		___m_player?.Message(MessageHud.MessageType.TopLeft, T("vc_skill_increased", Localization.instance.Localize("$skill_" + (int)registeredSkill.Type), (int)skill.m_level), 0, skill.m_info.m_icon);
		Console.instance?.Print(T("vc_skill_value", registeredSkill.ConsoleName, skill.m_level));
		return false;
	}

	private static bool PatchSkillsCheatResetSkill(Skills __instance, string name)
	{
		RegisteredSkill registeredSkill = FindSkillByConsoleName(name);
		if (registeredSkill == null)
		{
			return true;
		}
		__instance.ResetSkill(registeredSkill.Type);
		Console.instance?.Print(T("vc_skill_reset", registeredSkill.ConsoleName));
		return false;
	}

	private static RegisteredSkill FindSkillByConsoleName(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		return SkillsByType.Values.FirstOrDefault((RegisteredSkill skill) => string.Equals(skill.ConsoleName, name, StringComparison.OrdinalIgnoreCase) || string.Equals(skill.SkillName, name, StringComparison.OrdinalIgnoreCase) || string.Equals(skill.SkillId, name, StringComparison.OrdinalIgnoreCase));
	}

	private static void PatchTerminalInitTerminalPrefix()
	{
		terminalWasAlreadyInitialized = Terminal.m_terminalInitialized;
	}

	private static void PatchTerminalInitTerminal()
	{
		if (!terminalWasAlreadyInitialized)
		{
			AddCustomSkillOptions("raiseskill");
			AddCustomSkillOptions("resetskill");
		}
	}

	private static void AddCustomSkillOptions(string commandName)
	{
		if (!Terminal.commands.TryGetValue(commandName, out var value))
		{
			LogWarning("Terminal command was not found | command=" + commandName);
			return;
		}
		Terminal.ConsoleOptionsFetcher originalFetcher = value.m_tabOptionsFetcher;
		value.m_tabOptionsFetcher = () =>
		{
			List<string> list = ((originalFetcher != null) ? originalFetcher() : new List<string>());
			list.AddRange(SkillsByType.Values.Select((RegisteredSkill skill) => skill.ConsoleName));
			return list.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy((string option) => option, StringComparer.OrdinalIgnoreCase).ToList();
		};
	}

	private static void PatchPrefabDatabaseReady()
	{
		ApplyPrefabAssignments(logMissingPrefabs: true);
	}

	private static void Log(string message)
	{
	}

	private static void Verbose(string message)
	{
	}

	private static void LogWarning(string message)
	{
		logger?.LogWarning("[WG:CustomSkills] " + message);
	}

	private static void LogError(string message)
	{
		logger?.LogError("[WG:CustomSkills] " + message);
	}
}
