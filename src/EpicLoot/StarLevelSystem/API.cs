using System;
using System.Collections.Generic;
using System.Reflection;
using JetBrains.Annotations;
using UnityEngine;

namespace StarLevelSystem;

[PublicAPI]
public static class API
{
	private static readonly Type APIReciever;

	private static readonly MethodInfo UpdateCreatureLevel;

	private static readonly MethodInfo UpdateCreatureColorization;

	private static readonly MethodInfo GetBaseAttributeValue;

	private static readonly MethodInfo UpdateCreatureBaseAttributes;

	private static readonly MethodInfo GetAllBaseAttributeValues;

	private static readonly MethodInfo SetAllBaseAttributeValues;

	private static readonly MethodInfo GetPerLevelAttributeValue;

	private static readonly MethodInfo UpdateCreaturePerLevelAttributes;

	private static readonly MethodInfo GetAllPerLevelAttributeValues;

	private static readonly MethodInfo SetAllPerLevelAttributeValues;

	private static readonly MethodInfo GetCreatureDamageRecievedModifier;

	private static readonly MethodInfo UpdateCreatureDamageRecievedModifier;

	private static readonly MethodInfo GetAllDamageRecievedModifiers;

	private static readonly MethodInfo SetAllDamageRecievedModifiers;

	private static readonly MethodInfo GetCreatureDamageBonus;

	private static readonly MethodInfo UpdateCreatureDamageBonus;

	private static readonly MethodInfo GetAllDamageBonus;

	private static readonly MethodInfo SetAllDamageBonus;

	private static readonly MethodInfo ApplyUpdatesToCreature;

	private static readonly MethodInfo SetCreatureSpawnManagedMethod;

	private static readonly MethodInfo GetPossibleModifiersForType;

	private static readonly MethodInfo GetAllModifiersForCreature;

	private static readonly MethodInfo AddModifierToCreature;

	private static readonly MethodInfo AddNewModifierToSLS;

	private static readonly MethodInfo RegisterLocationResetTargetMethod;

	private static readonly MethodInfo UnregisterLocationResetTargetMethod;

	private static readonly MethodInfo GetRegisteredLocationResetTargetsMethod;

	private static readonly MethodInfo GetLocationResetTargetInfoMethod;

	private static readonly MethodInfo IsLocationResetReadyMethod;

	private static readonly MethodInfo GetLocationResetStatusMethod;

	private static readonly MethodInfo IsKnownResetTargetNameMethod;

	private static readonly MethodInfo GetLocationLastResetMethod;

	private static readonly MethodInfo GetSecondsUntilLocationResetMethod;

	private static readonly MethodInfo GetLocationResetInfoMethod;

	private static readonly MethodInfo GetChunkResetInfoMethod;

	private static readonly MethodInfo ResetNamedLocationMethod;

	private static readonly MethodInfo ResetLocationsInRadiusMethod;

	public static bool IsAvailable => APIReciever != null;

	public static bool SupportsLocationReset => ResetNamedLocationMethod != null;

	public static bool SupportsSpawnManaged => SetCreatureSpawnManagedMethod != null;

	static API()
	{
		APIReciever = Type.GetType("StarLevelSystem.modules.APIReciever, StarLevelSystem");
		if (!(APIReciever == null))
		{
			UpdateCreatureLevel = APIReciever.GetMethod("UpdateCreatureLevel", BindingFlags.Static | BindingFlags.Public);
			UpdateCreatureColorization = APIReciever.GetMethod("UpdateCreatureColorization", BindingFlags.Static | BindingFlags.Public);
			GetBaseAttributeValue = APIReciever.GetMethod("GetBaseAttributeValue", BindingFlags.Static | BindingFlags.Public);
			UpdateCreatureBaseAttributes = APIReciever.GetMethod("UpdateCreatureBaseAttributes", BindingFlags.Static | BindingFlags.Public);
			GetAllBaseAttributeValues = APIReciever.GetMethod("GetAllBaseAttributes", BindingFlags.Static | BindingFlags.Public);
			SetAllBaseAttributeValues = APIReciever.GetMethod("SetAllBaseAttributes", BindingFlags.Static | BindingFlags.Public);
			GetPerLevelAttributeValue = APIReciever.GetMethod("GetPerLevelAttributeValue", BindingFlags.Static | BindingFlags.Public);
			UpdateCreaturePerLevelAttributes = APIReciever.GetMethod("UpdateCreaturePerLevelAttributes", BindingFlags.Static | BindingFlags.Public);
			GetAllPerLevelAttributeValues = APIReciever.GetMethod("GetAllPerLevelAttributes", BindingFlags.Static | BindingFlags.Public);
			SetAllPerLevelAttributeValues = APIReciever.GetMethod("SetAllPerLevelAttributes", BindingFlags.Static | BindingFlags.Public);
			GetCreatureDamageRecievedModifier = APIReciever.GetMethod("GetCreatureDamageRecievedModifier", BindingFlags.Static | BindingFlags.Public);
			UpdateCreatureDamageRecievedModifier = APIReciever.GetMethod("UpdateCreatureDamageRecievedModifier", BindingFlags.Static | BindingFlags.Public);
			GetAllDamageRecievedModifiers = APIReciever.GetMethod("GetAllDamageRecievedModifiers", BindingFlags.Static | BindingFlags.Public);
			SetAllDamageRecievedModifiers = APIReciever.GetMethod("SetAllDamageRecievedModifiers", BindingFlags.Static | BindingFlags.Public);
			GetCreatureDamageBonus = APIReciever.GetMethod("GetCreatureDamageBonus", BindingFlags.Static | BindingFlags.Public);
			UpdateCreatureDamageBonus = APIReciever.GetMethod("UpdateCreatureDamageBonus", BindingFlags.Static | BindingFlags.Public);
			GetAllDamageBonus = APIReciever.GetMethod("GetAllDamageBonus", BindingFlags.Static | BindingFlags.Public);
			SetAllDamageBonus = APIReciever.GetMethod("SetAllDamageBonus", BindingFlags.Static | BindingFlags.Public);
			ApplyUpdatesToCreature = APIReciever.GetMethod("ApplyUpdatesToCreature", BindingFlags.Static | BindingFlags.Public);
			SetCreatureSpawnManagedMethod = APIReciever.GetMethod("SetCreatureSpawnManaged", BindingFlags.Static | BindingFlags.Public);
			GetPossibleModifiersForType = APIReciever.GetMethod("GetPossibleModifiersForType", BindingFlags.Static | BindingFlags.Public);
			GetAllModifiersForCreature = APIReciever.GetMethod("GetAllModifiersForCreature", BindingFlags.Static | BindingFlags.Public);
			AddModifierToCreature = APIReciever.GetMethod("AddModifierToCreature", BindingFlags.Static | BindingFlags.Public);
			AddNewModifierToSLS = APIReciever.GetMethod("AddNewModifierToSLS", BindingFlags.Static | BindingFlags.Public);
			RegisterLocationResetTargetMethod = APIReciever.GetMethod("RegisterLocationResetTarget", BindingFlags.Static | BindingFlags.Public);
			UnregisterLocationResetTargetMethod = APIReciever.GetMethod("UnregisterLocationResetTarget", BindingFlags.Static | BindingFlags.Public);
			GetRegisteredLocationResetTargetsMethod = APIReciever.GetMethod("GetRegisteredLocationResetTargets", BindingFlags.Static | BindingFlags.Public);
			GetLocationResetTargetInfoMethod = APIReciever.GetMethod("GetLocationResetTargetInfo", BindingFlags.Static | BindingFlags.Public);
			IsLocationResetReadyMethod = APIReciever.GetMethod("IsLocationResetReady", BindingFlags.Static | BindingFlags.Public);
			GetLocationResetStatusMethod = APIReciever.GetMethod("GetLocationResetStatus", BindingFlags.Static | BindingFlags.Public);
			IsKnownResetTargetNameMethod = APIReciever.GetMethod("IsKnownResetTargetName", BindingFlags.Static | BindingFlags.Public);
			GetLocationLastResetMethod = APIReciever.GetMethod("GetLocationLastReset", BindingFlags.Static | BindingFlags.Public);
			GetSecondsUntilLocationResetMethod = APIReciever.GetMethod("GetSecondsUntilLocationReset", BindingFlags.Static | BindingFlags.Public);
			GetLocationResetInfoMethod = APIReciever.GetMethod("GetLocationResetInfo", BindingFlags.Static | BindingFlags.Public);
			GetChunkResetInfoMethod = APIReciever.GetMethod("GetChunkResetInfo", BindingFlags.Static | BindingFlags.Public);
			ResetNamedLocationMethod = APIReciever.GetMethod("ResetNamedLocation", BindingFlags.Static | BindingFlags.Public);
			ResetLocationsInRadiusMethod = APIReciever.GetMethod("ResetLocationsInRadius", BindingFlags.Static | BindingFlags.Public);
		}
	}

	private static object Call(MethodInfo method, object fallback, params object[] args)
	{
		if (method == null)
		{
			return fallback;
		}
		return method.Invoke(null, args);
	}

	public static bool SetCreatureLevel(Character creatureId, int newLevel)
	{
		return (bool)UpdateCreatureLevel.Invoke(null, new object[2] { creatureId, newLevel });
	}

	public static bool SetCreatureColorization(Character creatureId, float value, float hue, float sat, bool emission = false)
	{
		return (bool)UpdateCreatureColorization.Invoke(null, new object[5] { creatureId, value, hue, sat, emission });
	}

	public static float GetCreatureBaseAttribute(Character creatureId, int attribute)
	{
		return (float)GetBaseAttributeValue.Invoke(null, new object[2] { creatureId, attribute });
	}

	public static bool SetCreatureBaseAttribute(Character creatureId, int attribute, float value)
	{
		return (bool)UpdateCreatureBaseAttributes.Invoke(null, new object[3] { creatureId, attribute, value });
	}

	public static Dictionary<int, float> GetAllCreatureBaseAttributes(Character creatureId)
	{
		return (Dictionary<int, float>)GetAllBaseAttributeValues.Invoke(null, new object[1] { creatureId });
	}

	public static bool SetAllCreatureBaseAttributes(Character creatureId, Dictionary<int, float> attributes)
	{
		return (bool)SetAllBaseAttributeValues.Invoke(null, new object[2] { creatureId, attributes });
	}

	public static float GetCreaturePerLevelAttribute(Character creatureId, int attribute)
	{
		return (float)GetPerLevelAttributeValue.Invoke(null, new object[2] { creatureId, attribute });
	}

	public static bool SetCreaturePerLevelAttribute(Character creatureId, int attribute, float value)
	{
		return (bool)UpdateCreaturePerLevelAttributes.Invoke(null, new object[3] { creatureId, attribute, value });
	}

	public static Dictionary<int, float> GetAllCreaturePerLevelAttributes(Character creatureId)
	{
		return (Dictionary<int, float>)GetAllPerLevelAttributeValues.Invoke(null, new object[1] { creatureId });
	}

	public static bool SetAllCreaturePerLevelAttributes(Character creatureId, Dictionary<int, float> attributes)
	{
		return (bool)SetAllPerLevelAttributeValues.Invoke(null, new object[2] { creatureId, attributes });
	}

	public static float GetCreatureDamageReceivedModifier(Character creatureId, int damageType)
	{
		return (float)GetCreatureDamageRecievedModifier.Invoke(null, new object[2] { creatureId, damageType });
	}

	public static bool SetCreatureDamageReceivedModifier(Character creatureId, int damageType, float value)
	{
		return (bool)UpdateCreatureDamageRecievedModifier.Invoke(null, new object[3] { creatureId, damageType, value });
	}

	public static Dictionary<int, float> GetAllCreatureDamageReceivedModifiers(Character creatureId)
	{
		return (Dictionary<int, float>)GetAllDamageRecievedModifiers.Invoke(null, new object[1] { creatureId });
	}

	public static bool SetAllCreatureDamageReceivedModifiers(Character creatureId, Dictionary<int, float> attributes)
	{
		return (bool)SetAllDamageRecievedModifiers.Invoke(null, new object[2] { creatureId, attributes });
	}

	public static float GetCreatureFlatDamageBonus(Character creatureId, int damageType)
	{
		return (float)GetCreatureDamageBonus.Invoke(null, new object[2] { creatureId, damageType });
	}

	public static bool SetCreatureFlatDamageBonus(Character creatureId, int damageType, float value)
	{
		return (bool)UpdateCreatureDamageBonus.Invoke(null, new object[3] { creatureId, damageType, value });
	}

	public static Dictionary<int, float> GetAllCreatureFlatDamageBonuses(Character creatureId)
	{
		return (Dictionary<int, float>)GetAllDamageBonus.Invoke(null, new object[1] { creatureId });
	}

	public static bool SetAllCreatureFlatDamageBonuses(Character creatureId, Dictionary<int, float> attributes)
	{
		return (bool)SetAllDamageBonus.Invoke(null, new object[2] { creatureId, attributes });
	}

	public static bool ApplyCreatureUpdates(Character creatureId)
	{
		return (bool)ApplyUpdatesToCreature.Invoke(null, new object[1] { creatureId });
	}

	public static bool SetCreatureSpawnManaged(Character creatureId, bool managed = true)
	{
		return (bool)Call(SetCreatureSpawnManagedMethod, false, creatureId, managed);
	}

	public static List<string> GetPossibleModifiers(int modType = 0)
	{
		return (List<string>)GetPossibleModifiersForType.Invoke(null, new object[1] { modType });
	}

	public static Dictionary<string, int> GetCreaturesModifiers(Character creatureId)
	{
		return (Dictionary<string, int>)GetAllModifiersForCreature.Invoke(null, new object[1] { creatureId });
	}

	public static bool AddModifierToTargetCreature(Character creatureId, string modifierName, int modifierType, bool update = true)
	{
		return (bool)AddModifierToCreature.Invoke(null, new object[4] { creatureId, modifierName, modifierType, update });
	}

	public static bool AddNewModifier(int modifierID, string modifier_name, Delegate setupMethod = null, float selectionWeight = 10f, float basepower = 0f, float perlevelpower = 0f, Dictionary<Heightmap.Biome, List<string>> biomeConfig = null, int namingStyle = 2, string name_suffixes = null, string name_prefixes = null, int visualStyle = 0, Sprite starIcon = null, GameObject visualEffect = null, List<string> allowed_creatures = null, List<string> unallowed_creatures = null, List<Heightmap.Biome> allowed_biomes = null)
	{
		return (bool)AddNewModifierToSLS.Invoke(null, new object[16]
		{
			modifierID, modifier_name, setupMethod, selectionWeight, basepower, perlevelpower, biomeConfig, namingStyle, name_suffixes, name_prefixes,
			visualStyle, starIcon, visualEffect, allowed_creatures, unallowed_creatures, allowed_biomes
		});
	}

	public static bool RegisterLocationReset(string prefabName, string sourceId, float resetHours = 0f, string resetSchedule = null, bool enabled = true, int mode = 0, bool resetTerrain = false, float terrainRadius = 0f, float extraTerrainRadius = 0f, bool resetInterior = true, float minDistance = 0f, float maxDistance = 0f, Action<bool> onResult = null)
	{
		return (bool)Call(RegisterLocationResetTargetMethod, false, prefabName, sourceId, resetHours, resetSchedule, mode, resetTerrain, terrainRadius, extraTerrainRadius, resetInterior, minDistance, maxDistance, enabled, onResult);
	}

	public static bool UnregisterLocationReset(string prefabName, string sourceId, Action<bool> onResult = null)
	{
		return (bool)Call(UnregisterLocationResetTargetMethod, false, prefabName, sourceId, onResult);
	}

	public static bool GetRegisteredLocationResets(string sourceId, Action<List<string>> onResult)
	{
		return (bool)Call(GetRegisteredLocationResetTargetsMethod, false, sourceId, onResult);
	}

	public static bool GetLocationResetTargetInfo(string prefabName, Action<Dictionary<string, object>> onResult)
	{
		return (bool)Call(GetLocationResetTargetInfoMethod, false, prefabName, onResult);
	}

	public static bool IsLocationResetReady(Action<bool> onResult)
	{
		return (bool)Call(IsLocationResetReadyMethod, false, onResult);
	}

	public static bool GetLocationResetStatus(Action<Dictionary<string, object>> onResult)
	{
		return (bool)Call(GetLocationResetStatusMethod, false, onResult);
	}

	public static bool IsKnownLocationResetTarget(string prefabName, Action<bool> onResult)
	{
		return (bool)Call(IsKnownResetTargetNameMethod, false, prefabName, onResult);
	}

	public static bool GetLocationLastReset(string locationName, Vector3 center, float radius, Action<long> onResult)
	{
		return (bool)Call(GetLocationLastResetMethod, false, locationName, center, radius, onResult);
	}

	public static bool GetSecondsUntilLocationReset(string locationName, Vector3 center, float radius, Action<double> onResult)
	{
		return (bool)Call(GetSecondsUntilLocationResetMethod, false, locationName, center, radius, onResult);
	}

	public static bool GetLocationResetInfo(string locationName, Vector3 center, float radius, Action<Dictionary<string, object>> onResult)
	{
		return (bool)Call(GetLocationResetInfoMethod, false, locationName, center, radius, onResult);
	}

	public static bool GetChunkResetInfo(Vector3 position, bool includePrefabs, Action<Dictionary<string, object>> onResult)
	{
		return (bool)Call(GetChunkResetInfoMethod, false, position, includePrefabs, onResult);
	}

	public static bool ResetNamedLocation(string locationName, Vector3 center, float radius = 128f, int safety = 0, bool resetAllMatches = false, float safeWaitSeconds = 0f, bool includeDetail = false, Action<Dictionary<string, object>> onComplete = null)
	{
		return (bool)Call(ResetNamedLocationMethod, false, locationName, center, radius, safety, resetAllMatches, safeWaitSeconds, includeDetail, onComplete);
	}

	public static bool ResetLocationsInRadius(Vector3 center, float radius = 128f, int safety = 0, float safeWaitSeconds = 0f, bool includeDetail = false, Action<Dictionary<string, object>> onComplete = null)
	{
		return (bool)Call(ResetLocationsInRadiusMethod, false, center, radius, safety, safeWaitSeconds, includeDetail, onComplete);
	}
}
