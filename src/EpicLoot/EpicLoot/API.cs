using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Common;
using EpicLoot.Abilities;
using EpicLoot.Adventure;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using EpicLoot.ShardStones;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using JetBrains.Annotations;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public static class API
{
	private class AbilityProxyDefinition
	{
		public readonly AbilityDefinition Ability;

		public readonly Dictionary<string, Delegate> Delegates;

		public AbilityProxyDefinition(AbilityDefinition ability, Dictionary<string, Delegate> delegates)
		{
			Ability = ability;
			Delegates = delegates;
		}
	}

	public class AbilityProxy : Ability
	{
		public Dictionary<string, Delegate> _callbacks = new Dictionary<string, Delegate>();

		private T GetCallback<T>(string name) where T : Delegate
		{
			if (_callbacks.TryGetValue(name, out var value) && value is T result)
			{
				return result;
			}
			return null;
		}

		public override void Initialize(AbilityDefinition abilityDef, Player player)
		{
			base.Initialize(abilityDef, player);
			GetCallback<Action<Player, string, float>>("Initialize")?.Invoke(player, abilityDef.ID, abilityDef.Cooldown);
		}

		public override void OnUpdate()
		{
			Action callback = GetCallback<Action>("OnUpdate");
			if (callback == null)
			{
				base.OnUpdate();
			}
			else
			{
				callback();
			}
		}

		protected override bool ShouldTrigger()
		{
			return GetCallback<Func<bool>>("ShouldTrigger")?.Invoke() ?? base.ShouldTrigger();
		}

		public override bool IsOnCooldown()
		{
			return GetCallback<Func<bool>>("IsOnCooldown")?.Invoke() ?? base.IsOnCooldown();
		}

		public override float TimeUntilCooldownEnds()
		{
			return GetCallback<Func<float>>("TimeUntilCooldownEnds")?.Invoke() ?? base.TimeUntilCooldownEnds();
		}

		public override float PercentCooldownComplete()
		{
			return GetCallback<Func<float>>("PercentCooldownComplete")?.Invoke() ?? base.PercentCooldownComplete();
		}

		public override bool CanActivate()
		{
			return GetCallback<Func<bool>>("CanActivate")?.Invoke() ?? base.CanActivate();
		}

		public override void TryActivate()
		{
			Action callback = GetCallback<Action>("TryActivate");
			if (callback == null)
			{
				base.TryActivate();
			}
			else
			{
				callback();
			}
		}

		protected override void Activate()
		{
			Action callback = GetCallback<Action>("Activate");
			if (callback == null)
			{
				base.Activate();
			}
			else
			{
				callback();
			}
		}

		protected override void ActivateCustomAction()
		{
			Action callback = GetCallback<Action>("ActivateCustomAction");
			if (callback == null)
			{
				base.ActivateCustomAction();
			}
			else
			{
				callback();
			}
		}

		protected override void ActivateStatusEffectAction()
		{
			Action callback = GetCallback<Action>("ActivateStatusEffectAction");
			if (callback == null)
			{
				base.ActivateStatusEffectAction();
			}
			else
			{
				callback();
			}
		}

		protected override bool HasCooldown()
		{
			return GetCallback<Func<bool>>("HasCooldown")?.Invoke() ?? base.HasCooldown();
		}

		protected override void SetCooldownEndTime(float cooldownEndTime)
		{
			Action<float> callback = GetCallback<Action<float>>("SetCooldownEndTime");
			if (callback == null)
			{
				base.SetCooldownEndTime(cooldownEndTime);
			}
			else
			{
				callback(cooldownEndTime);
			}
		}

		public override float GetCooldownEndTime()
		{
			return GetCallback<Func<float>>("GetCooldownEndTime")?.Invoke() ?? base.GetCooldownEndTime();
		}

		public override void OnRemoved()
		{
			Action callback = GetCallback<Action>("OnRemoved");
			if (callback == null)
			{
				base.OnRemoved();
			}
			else
			{
				callback();
			}
		}
	}

	private sealed class ActiveBountyJson
	{
		public string Id;

		public long PlayerId;

		public string MonsterId;

		public string Name;

		public string Biome;

		public float X;

		public float Y;

		public float Z;

		public float Radius;

		public string State;

		public bool Slain;

		public List<ActiveBountyAddJson> Adds = new List<ActiveBountyAddJson>();

		public int RewardIron;

		public int RewardGold;

		public int RewardCoins;

		public int Interval;
	}

	private sealed class ActiveBountyAddJson
	{
		public string MonsterId;

		public int Count;
	}

	public static class ChangeReason
	{
		public const string Enchant = "Enchant";

		public const string Augment = "Augment";

		public const string Disenchant = "Disenchant";

		public const string Rune = "Rune";

		public const string Temper = "Temper";

		public const string Socket = "Socket";

		public const string Unsocket = "Unsocket";

		public const string LootRoll = "LootRoll";

		public const string Transfer = "Transfer";

		public const string AddSocket = "AddSocket";

		public const string Create = "Create";

		public const string Unspecified = "Unspecified";
	}

	private class InventoryProvider
	{
		public string Id;

		public Func<List<ItemDrop.ItemData>> GetItems;

		public Func<string, int> CountItem;

		public Func<string, int, int> RemoveItem;

		public Func<ItemDrop.ItemData, int, int> RemoveExactItem;

		public Func<ItemDrop.ItemData, bool> SaveItem;

		public bool WarnedNoSaveHandler;
	}

	private static class RuntimeRegistry
	{
		private static readonly Dictionary<string, object> registry = new Dictionary<string, object>();

		private static int counter;

		public static string Register(object obj)
		{
			string name = obj.GetType().Name;
			string text = $"{name}_obj_{++counter}";
			registry[text] = obj;
			return text;
		}

		public static bool TryGetValue<T>(string key, out T value) where T : class
		{
			if (key != null && registry.TryGetValue(key, out var value2) && value2 is T val)
			{
				value = val;
				return true;
			}
			value = null;
			return false;
		}
	}

	private enum SecretStashType
	{
		Materials,
		RandomItems,
		OtherItems,
		Gamble,
		Sale
	}

	private static bool ShowLogs;

	private static readonly Dictionary<string, MagicItemEffectDefinition> ExternalMagicItemEffectDefinitions;

	private static readonly Dictionary<string, AbilityDefinition> ExternalAbilities;

	private static readonly List<LegendaryInfo> ExternalLegendaryItems;

	private static readonly List<LegendarySetInfo> ExternalLegendarySets;

	private static readonly Dictionary<string, UnityEngine.Object> ExternalAssets;

	private static readonly List<MaterialConversion> ExternalMaterialConversions;

	private static readonly List<RecipeConfig> ExternalRecipes;

	private static readonly List<DisenchantProductsConfig> ExternalSacrifices;

	private static readonly List<BountyTargetConfig> ExternalBountyTargets;

	private static readonly Dictionary<SecretStashType, List<SecretStashItemConfig>> ExternalSecretStashItems;

	private static readonly List<TreasureMapBiomeInfoConfig> ExternalTreasureMaps;

	private static readonly Dictionary<string, Dictionary<string, Delegate>> AbilityProxies;

	private static string _activeChangeReason;

	internal static bool SuppressChangeEvents;

	private const string RecipeApiObsolete = "Epic Loot's recipes.json was removed in 0.13.0 and it no longer ships the recipes.json file. ";

	private const int MaxLootTableRolls = 50;

	private static readonly List<LootTable> ExternalLootTables;

	private static readonly Dictionary<string, Func<ItemDrop.ItemData, object, string, bool, bool, bool, bool>> ExternalMagicEffectRequirements;

	private static readonly List<InventoryProvider> InventoryProviders;

	private static readonly Dictionary<string, Func<Player, List<ItemDrop.ItemData>>> EquipmentProviders;

	private static readonly Dictionary<string, Func<ItemDrop.ItemData, bool>> SacrificeFilters;

	private static readonly Dictionary<string, Func<ItemDrop.ItemData, bool>> ItemContainers;

	internal static bool AnyInventoryProviders;

	internal static bool AnyEquipmentProviders;

	internal static bool AnySacrificeFilters;

	internal static bool AnyItemContainers;

	private static string _spendOnlyRaw;

	private static readonly HashSet<string> SpendOnlyIds;

	private static readonly int RarityCount;

	[PublicAPI]
	public const int ApiVersion = 5;

	private static readonly HashSet<string> EndpointNames;

	private const string IconBackgroundName = "magicItemIconBG";

	private static event Action<string> OnReload;

	private static event Action<string> OnError;

	private static event Action<ItemDrop.ItemData, string> MagicItemChanged;

	private static event Action<ItemDrop.ItemData> LootGenerated;

	private static event Action<Player, string> BountyCompleted;

	private static event Action AdventureDataChanged;

	private static event Action<string> BountyTargetSlain;

	[PublicAPI]
	public static string AddAbility(string json)
	{
		try
		{
			AbilityDefinition abilityDefinition = JsonConvert.DeserializeObject<AbilityDefinition>(json);
			if (abilityDefinition == null)
			{
				return null;
			}
			if (AbilityDefinitions.Abilities.ContainsKey(abilityDefinition.ID))
			{
				OnError?.Invoke("Duplicate entry found for Abilities: " + abilityDefinition.ID + " when adding from external plugin.");
				return null;
			}
			ExternalAbilities[abilityDefinition.ID] = abilityDefinition;
			AbilityDefinitions.Config.Abilities.Add(abilityDefinition);
			AbilityDefinitions.Abilities[abilityDefinition.ID] = abilityDefinition;
			return RuntimeRegistry.Register(abilityDefinition);
		}
		catch
		{
			OnError?.Invoke("Failed to parse ability definition passed in through external plugin.");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateAbility(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<AbilityDefinition>(key, out var value))
		{
			return false;
		}
		try
		{
			AbilityDefinition abilityDefinition = JsonConvert.DeserializeObject<AbilityDefinition>(json);
			if (abilityDefinition == null)
			{
				return false;
			}
			value.CopyFieldsFrom(abilityDefinition);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse ability definition from external plugin");
			return false;
		}
	}

	public static bool HasCurrentAbility(Player player, string key)
	{
		if (!RuntimeRegistry.TryGetValue<AbilityDefinition>(key, out var value))
		{
			return false;
		}
		if (player == null || !player.TryGetComponent<AbilityController>(out var component))
		{
			return false;
		}
		return component.GetCurrentAbility(value.ID) != null;
	}

	[PublicAPI]
	public static string RegisterProxyAbility(string json, Dictionary<string, Delegate> delegates)
	{
		if (delegates == null)
		{
			delegates = new Dictionary<string, Delegate>();
		}
		try
		{
			AbilityDefinition abilityDefinition = JsonConvert.DeserializeObject<AbilityDefinition>(json);
			if (abilityDefinition == null)
			{
				return null;
			}
			if (AbilityDefinitions.Abilities.ContainsKey(abilityDefinition.ID))
			{
				OnError?.Invoke("Duplicate entry found for Abilities: " + abilityDefinition.ID + " when registering proxy from external plugin.");
				return null;
			}
			AbilityFactory.Register(abilityDefinition.ID, typeof(AbilityProxy));
			Dictionary<string, Delegate> dictionary = new Dictionary<string, Delegate>(delegates);
			AbilityProxies[abilityDefinition.ID] = dictionary;
			AbilityProxyDefinition obj = new AbilityProxyDefinition(abilityDefinition, dictionary);
			ExternalAbilities[abilityDefinition.ID] = abilityDefinition;
			AbilityDefinitions.Config.Abilities.Add(abilityDefinition);
			AbilityDefinitions.Abilities[abilityDefinition.ID] = abilityDefinition;
			return RuntimeRegistry.Register(obj);
		}
		catch
		{
			OnError?.Invoke("Failed to parse ability definition from external plugin");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateProxyAbility(string key, string json, Dictionary<string, Delegate> proxy)
	{
		if (!RuntimeRegistry.TryGetValue<AbilityProxyDefinition>(key, out var value))
		{
			return false;
		}
		try
		{
			AbilityDefinition abilityDefinition = JsonConvert.DeserializeObject<AbilityDefinition>(json);
			if (abilityDefinition == null || proxy == null)
			{
				return false;
			}
			value.Ability.CopyFieldsFrom(abilityDefinition);
			value.Delegates.Clear();
			foreach (KeyValuePair<string, Delegate> item in proxy)
			{
				value.Delegates[item.Key] = item.Value;
			}
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse proxy ability definition from external plugin");
			return false;
		}
	}

	public static bool InjectCallbacks(this AbilityProxy proxy, string abilityID)
	{
		if (!AbilityProxies.TryGetValue(abilityID, out var value))
		{
			return false;
		}
		proxy._callbacks = value;
		return true;
	}

	static API()
	{
		ShowLogs = false;
		ExternalMagicItemEffectDefinitions = new Dictionary<string, MagicItemEffectDefinition>();
		ExternalAbilities = new Dictionary<string, AbilityDefinition>();
		ExternalLegendaryItems = new List<LegendaryInfo>();
		ExternalLegendarySets = new List<LegendarySetInfo>();
		ExternalAssets = new Dictionary<string, UnityEngine.Object>();
		ExternalMaterialConversions = new List<MaterialConversion>();
		ExternalRecipes = new List<RecipeConfig>();
		ExternalSacrifices = new List<DisenchantProductsConfig>();
		ExternalBountyTargets = new List<BountyTargetConfig>();
		ExternalSecretStashItems = new Dictionary<SecretStashType, List<SecretStashItemConfig>>();
		ExternalTreasureMaps = new List<TreasureMapBiomeInfoConfig>();
		AbilityProxies = new Dictionary<string, Dictionary<string, Delegate>>();
		ExternalLootTables = new List<LootTable>();
		ExternalMagicEffectRequirements = new Dictionary<string, Func<ItemDrop.ItemData, object, string, bool, bool, bool, bool>>();
		InventoryProviders = new List<InventoryProvider>();
		EquipmentProviders = new Dictionary<string, Func<Player, List<ItemDrop.ItemData>>>();
		SacrificeFilters = new Dictionary<string, Func<ItemDrop.ItemData, bool>>();
		ItemContainers = new Dictionary<string, Func<ItemDrop.ItemData, bool>>();
		SpendOnlyIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		RarityCount = Enum.GetValues(typeof(ItemRarity)).Length;
		EndpointNames = (from m in typeof(API).GetMethods(BindingFlags.Static | BindingFlags.Public)
			select m.Name).ToHashSet();
		LootRoller.OnSetupLootTables += ReloadExternalLootTables;
		MagicItemEffectDefinitions.OnSetupMagicItemEffectDefinitions += ReloadExternalMagicEffects;
		UniqueLegendaryHelper.OnSetupLegendaryItemConfig += ReloadExternalLegendary;
		AbilityDefinitions.OnSetupAbilityDefinitions += ReloadExternalAbilities;
		MaterialConversions.OnSetupMaterialConversions += ReloadExternalMaterialConversions;
		RecipesHelper.OnSetupRecipeConfig += ReloadExternalRecipes;
		EnchantCostsHelper.OnSetupEnchantingCosts += ReloadExternalSacrifices;
		AdventureDataManager.OnSetupAdventureData += ReloadExternalAdventureData;
		OnReload += (string message) =>
		{
			if (ShowLogs)
			{
				EpicLoot.Log(message);
			}
		};
		OnError += EpicLoot.LogWarningForce;
	}

	[PublicAPI]
	public static bool RegisterAsset(string name, UnityEngine.Object asset)
	{
		if (string.IsNullOrEmpty(name) || asset == null)
		{
			OnError?.Invoke("RegisterAsset needs a name and an asset.");
			return false;
		}
		if (EpicAssets.AssetCache.ContainsKey(name))
		{
			OnError?.Invoke("Duplicate asset: " + name);
			return false;
		}
		EpicAssets.AssetCache[name] = asset;
		ExternalAssets[name] = asset;
		return true;
	}

	[PublicAPI]
	public static bool HasLegendaryItem(Player player, string legendaryItemID)
	{
		if (player == null)
		{
			return false;
		}
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			if (item.IsMagic(out var magicItem) && magicItem.LegendaryID == legendaryItemID)
			{
				return true;
			}
		}
		return false;
	}

	[PublicAPI]
	public static bool HasLegendarySet(Player player, string legendarySetID, ref int count)
	{
		if (!UniqueLegendaryHelper.TryGetLegendarySetInfo(legendarySetID, out var legendarySetInfo))
		{
			return false;
		}
		LegendarySetProgress setProgress = SetBonusEvaluator.GetSetProgress(player, legendarySetInfo);
		count = setProgress.Count;
		return setProgress.IsFull;
	}

	[PublicAPI]
	public static string GetMagicItemEffectDefinition(string type)
	{
		if (!MagicItemEffectDefinitions.AllDefinitions.TryGetValue(type, out var value))
		{
			return "";
		}
		return JsonConvert.SerializeObject(value);
	}

	[PublicAPI]
	public static float GetTotalActiveMagicEffectValue(Player player, ItemDrop.ItemData item, string effectType, float scale)
	{
		return MagicEffectsHelper.GetTotalActiveMagicEffectValue(player, item, effectType, scale);
	}

	[PublicAPI]
	public static float GetTotalActiveMagicEffectValueForWeapon(Player player, ItemDrop.ItemData item, string effectType, float scale)
	{
		return MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, item, effectType, scale);
	}

	[PublicAPI]
	public static bool HasActiveMagicEffect(Player player, string effectType, ItemDrop.ItemData item, ref float effectValue)
	{
		return MagicEffectsHelper.HasActiveMagicEffect(player, item, effectType, out effectValue);
	}

	[PublicAPI]
	public static bool HasActiveMagicEffectOnWeapon(Player player, ItemDrop.ItemData item, string effectType, ref float effectValue)
	{
		return MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, effectType, out effectValue);
	}

	[PublicAPI]
	public static float GetTotalActiveSetEffectValue(Player player, string effectType, float scale)
	{
		return MagicEffectsHelper.GetTotalActiveSetEffectValue(player, effectType, scale);
	}

	[PublicAPI]
	public static List<string> GetAllActiveMagicEffects(Player player, string effectType = null)
	{
		if (player == null)
		{
			return new List<string>();
		}
		List<MagicItemEffect> allActiveMagicEffects = player.GetAllActiveMagicEffects(effectType);
		List<string> list = new List<string>();
		foreach (MagicItemEffect item in allActiveMagicEffects)
		{
			list.Add(JsonConvert.SerializeObject(item));
		}
		return list;
	}

	[PublicAPI]
	public static List<string> GetAllActiveSetMagicEffects(Player player, string effectType = null)
	{
		if (player == null)
		{
			return new List<string>();
		}
		List<MagicItemEffect> allActiveSetMagicEffects = player.GetAllActiveSetMagicEffects(effectType);
		List<string> list = new List<string>();
		foreach (MagicItemEffect item in allActiveSetMagicEffects)
		{
			list.Add(JsonConvert.SerializeObject(item));
		}
		return list;
	}

	[PublicAPI]
	public static float GetTotalPlayerActiveMagicEffectValue(Player player, string effectType, float scale, ItemDrop.ItemData ignoreThisItem = null)
	{
		if (!(player == null))
		{
			return player.GetTotalActiveMagicEffectValue(effectType, scale, ignoreThisItem);
		}
		return 0f;
	}

	[PublicAPI]
	public static bool PlayerHasActiveMagicEffect(Player player, string effectType, ref float effectValue, float scale = 1f, ItemDrop.ItemData ignoreThisItem = null)
	{
		if (player == null)
		{
			effectValue = 0f;
			return false;
		}
		return player.HasActiveMagicEffect(effectType, out effectValue, scale, ignoreThisItem);
	}

	[PublicAPI]
	public static string GetMagicItemJson(ItemDrop.ItemData itemData)
	{
		if (itemData == null || !itemData.IsMagic())
		{
			return null;
		}
		return JsonConvert.SerializeObject(itemData.GetMagicItem());
	}

	[PublicAPI]
	public static string AddBountyTarget(string json)
	{
		try
		{
			BountyTargetConfig bountyTargetConfig = JsonConvert.DeserializeObject<BountyTargetConfig>(json);
			if (bountyTargetConfig == null)
			{
				return null;
			}
			ExternalBountyTargets.Add(bountyTargetConfig);
			AdventureDataManager.Config.Bounties.Targets.Add(bountyTargetConfig);
			return RuntimeRegistry.Register(bountyTargetConfig);
		}
		catch
		{
			OnError?.Invoke("Failed to parse bounty target passed in through external plugin.");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateBountyTarget(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<BountyTargetConfig>(key, out var value))
		{
			return false;
		}
		try
		{
			BountyTargetConfig bountyTargetConfig = JsonConvert.DeserializeObject<BountyTargetConfig>(json);
			if (bountyTargetConfig == null)
			{
				return false;
			}
			value.CopyFieldsFrom(bountyTargetConfig);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse bounty target from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static string GetActiveBounties()
	{
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || ZNet.m_world == null)
			{
				return "[]";
			}
			float areaRadius = MinimapController.AreaRadius;
			List<ActiveBountyJson> list = new List<ActiveBountyJson>();
			foreach (BountyInfo bounty in localPlayer.GetAdventureSaveData().Bounties)
			{
				if (bounty?.Target == null || (bounty.State != BountyState.InProgress && bounty.State != BountyState.Complete))
				{
					continue;
				}
				Vector3 vector = bounty.Position + bounty.MinimapCircleOffset;
				ActiveBountyJson activeBountyJson = new ActiveBountyJson
				{
					Id = bounty.ID,
					PlayerId = bounty.PlayerID,
					MonsterId = bounty.Target.MonsterID,
					Name = AdventureDataManager.GetBountyName(bounty),
					Biome = bounty.Biome.ToString(),
					X = vector.x,
					Y = vector.y,
					Z = vector.z,
					Radius = areaRadius,
					State = bounty.State.ToString(),
					Slain = bounty.Slain,
					RewardIron = bounty.RewardIron,
					RewardGold = bounty.RewardGold,
					RewardCoins = bounty.RewardCoins,
					Interval = bounty.Interval
				};
				if (bounty.Adds != null)
				{
					foreach (BountyTargetInfo add in bounty.Adds)
					{
						activeBountyJson.Adds.Add(new ActiveBountyAddJson
						{
							MonsterId = add.MonsterID,
							Count = add.Count
						});
					}
				}
				list.Add(activeBountyJson);
			}
			return JsonConvert.SerializeObject(list);
		}
		catch (Exception ex)
		{
			OnError?.Invoke("Failed to list active bounties: " + ex.Message);
			return "[]";
		}
	}

	[PublicAPI]
	public static int GetBountyPinType()
	{
		return (int)EpicLoot.BountyPinType;
	}

	[PublicAPI]
	public static ItemDrop.ItemData CreateMagicItem(string requestJson, ref string error)
	{
		if (string.IsNullOrEmpty(requestJson))
		{
			error = "empty request";
			return null;
		}
		MagicItemRequest magicItemRequest;
		try
		{
			magicItemRequest = JsonConvert.DeserializeObject<MagicItemRequest>(requestJson);
		}
		catch (Exception ex)
		{
			error = "could not parse the request: " + ex.Message;
			return null;
		}
		try
		{
			ItemDrop.ItemData itemData = MagicItemFactory.Create(magicItemRequest, out var error2);
			if (itemData == null)
			{
				error = error2;
			}
			return itemData;
		}
		catch (Exception ex2)
		{
			EpicLoot.LogErrorForce($"[EpicLoot.API] CreateMagicItem failed for {magicItemRequest?.Prefab}: {ex2}");
			error = ex2.Message;
			return null;
		}
	}

	[PublicAPI]
	public static bool SetCreatureLootEnabled(Character character, bool enabled)
	{
		ZNetView zNetView = ((character != null) ? character.m_nview : null);
		if (zNetView == null || !zNetView.IsValid())
		{
			OnError?.Invoke("SetCreatureLootEnabled needs a creature that is in the world.");
			return false;
		}
		if (!zNetView.IsOwner())
		{
			OnError?.Invoke("SetCreatureLootEnabled: this machine does not own " + character.name + "; call it where the creature was spawned.");
			return false;
		}
		zNetView.GetZDO().Set("el-noloot", !enabled);
		return true;
	}

	[PublicAPI]
	public static bool IsCreatureLootEnabled(Character character)
	{
		return !CreatureLootGate.HasNoLootFlag(character);
	}

	[PublicAPI]
	public static bool AddCreatureLootFilter(Func<Character, bool> filter)
	{
		return CreatureLootGate.AddFilter(filter);
	}

	[PublicAPI]
	public static bool RemoveCreatureLootFilter(Func<Character, bool> filter)
	{
		return CreatureLootGate.RemoveFilter(filter);
	}

	private static void LogListenerFailure(string family, Exception ex)
	{
		EpicLoot.LogErrorForce($"[EpicLoot.API] {family} listener threw: {ex}");
	}

	[PublicAPI]
	public static bool AddMagicItemChangedListener(Action<ItemDrop.ItemData, string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		MagicItemChanged += listener;
		return true;
	}

	[PublicAPI]
	public static bool RemoveMagicItemChangedListener(Action<ItemDrop.ItemData, string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		MagicItemChanged -= listener;
		return true;
	}

	[PublicAPI]
	public static bool AddLootGeneratedListener(Action<ItemDrop.ItemData> listener)
	{
		if (listener == null)
		{
			return false;
		}
		LootGenerated += listener;
		return true;
	}

	[PublicAPI]
	public static bool RemoveLootGeneratedListener(Action<ItemDrop.ItemData> listener)
	{
		if (listener == null)
		{
			return false;
		}
		LootGenerated -= listener;
		return true;
	}

	[PublicAPI]
	public static bool AddBountyCompletedListener(Action<Player, string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		BountyCompleted += listener;
		return true;
	}

	[PublicAPI]
	public static bool RemoveBountyCompletedListener(Action<Player, string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		BountyCompleted -= listener;
		return true;
	}

	[PublicAPI]
	public static bool AddAdventureDataChangedListener(Action listener)
	{
		if (listener == null)
		{
			return false;
		}
		AdventureDataChanged += listener;
		return true;
	}

	[PublicAPI]
	public static bool RemoveAdventureDataChangedListener(Action listener)
	{
		if (listener == null)
		{
			return false;
		}
		AdventureDataChanged -= listener;
		return true;
	}

	[PublicAPI]
	public static bool AddBountyTargetSlainListener(Action<string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		BountyTargetSlain += listener;
		return true;
	}

	[PublicAPI]
	public static bool RemoveBountyTargetSlainListener(Action<string> listener)
	{
		if (listener == null)
		{
			return false;
		}
		BountyTargetSlain -= listener;
		return true;
	}

	internal static void WithChangeReason(string reason, Action write)
	{
		if (_activeChangeReason != null)
		{
			write();
			return;
		}
		_activeChangeReason = reason;
		try
		{
			write();
		}
		finally
		{
			_activeChangeReason = null;
		}
	}

	internal static void RaiseMagicItemChanged(ItemDrop.ItemData item)
	{
		RaiseMagicItemChanged(item, _activeChangeReason ?? "Unspecified");
	}

	internal static void RaiseMagicItemChanged(ItemDrop.ItemData item, string reason)
	{
		if (SuppressChangeEvents || item == null || MagicItemChanged == null)
		{
			return;
		}
		Delegate[] invocationList = MagicItemChanged.GetInvocationList();
		foreach (Delegate obj in invocationList)
		{
			try
			{
				((Action<ItemDrop.ItemData, string>)obj)(item, reason);
			}
			catch (Exception ex)
			{
				LogListenerFailure("MagicItemChanged", ex);
			}
		}
	}

	internal static void RaiseLootGenerated(ItemDrop.ItemData item)
	{
		if (item == null || LootGenerated == null)
		{
			return;
		}
		Delegate[] invocationList = LootGenerated.GetInvocationList();
		foreach (Delegate obj in invocationList)
		{
			try
			{
				((Action<ItemDrop.ItemData>)obj)(item);
			}
			catch (Exception ex)
			{
				LogListenerFailure("LootGenerated", ex);
			}
		}
	}

	internal static void RaiseBountyCompleted(Player player, string targetId)
	{
		if (BountyCompleted == null)
		{
			return;
		}
		Delegate[] invocationList = BountyCompleted.GetInvocationList();
		foreach (Delegate obj in invocationList)
		{
			try
			{
				((Action<Player, string>)obj)(player, targetId);
			}
			catch (Exception ex)
			{
				LogListenerFailure("BountyCompleted", ex);
			}
		}
	}

	internal static void RaiseAdventureDataChanged()
	{
		if (AdventureDataChanged == null)
		{
			return;
		}
		Delegate[] invocationList = AdventureDataChanged.GetInvocationList();
		foreach (Delegate obj in invocationList)
		{
			try
			{
				((Action)obj)();
			}
			catch (Exception ex)
			{
				LogListenerFailure("AdventureDataChanged", ex);
			}
		}
	}

	internal static void RaiseBountyTargetSlain(BountyInfo bounty, string monsterID, bool isAdd)
	{
		if (BountyTargetSlain == null || bounty?.Target == null)
		{
			return;
		}
		string obj = JsonConvert.SerializeObject(new
		{
			BountyId = bounty.ID,
			PlayerId = bounty.PlayerID,
			MonsterId = monsterID,
			IsAdd = isAdd
		});
		Delegate[] invocationList = BountyTargetSlain.GetInvocationList();
		foreach (Delegate obj2 in invocationList)
		{
			try
			{
				((Action<string>)obj2)(obj);
			}
			catch (Exception ex)
			{
				LogListenerFailure("BountyTargetSlain", ex);
			}
		}
	}

	[PublicAPI]
	[Obsolete("Epic Loot's recipes.json was removed in 0.13.0 and it no longer ships the recipes.json file. ")]
	public static string AddRecipe(string json)
	{
		try
		{
			RecipeConfig recipeConfig = JsonConvert.DeserializeObject<RecipeConfig>(json);
			if (recipeConfig == null)
			{
				return null;
			}
			ExternalRecipes.Add(recipeConfig);
			RecipesHelper.Config.recipes.Add(recipeConfig);
			return RuntimeRegistry.Register(recipeConfig);
		}
		catch
		{
			OnError?.Invoke("Failed to parse recipe passed in through external plugin.");
			return null;
		}
	}

	[PublicAPI]
	[Obsolete("Epic Loot's recipes.json was removed in 0.13.0 and it no longer ships the recipes.json file. ")]
	public static string AddRecipes(string json)
	{
		try
		{
			List<RecipeConfig> list = JsonConvert.DeserializeObject<List<RecipeConfig>>(json);
			if (list == null)
			{
				return null;
			}
			ExternalRecipes.AddRange(list);
			RecipesHelper.Config.recipes.AddRange(list);
			return RuntimeRegistry.Register(list);
		}
		catch
		{
			OnError?.Invoke("Failed to parse recipe from external plugin");
			return null;
		}
	}

	[PublicAPI]
	[Obsolete("Epic Loot's recipes.json was removed in 0.13.0 and it no longer ships the recipes.json file. ")]
	public static bool UpdateRecipes(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<List<RecipeConfig>>(key, out var value))
		{
			return false;
		}
		List<RecipeConfig> list;
		try
		{
			list = JsonConvert.DeserializeObject<List<RecipeConfig>>(json);
		}
		catch (Exception ex)
		{
			OnError?.Invoke("Failed to parse recipes passed in through external plugin: " + ex.Message);
			return false;
		}
		if (list == null)
		{
			return false;
		}
		ExternalRecipes.ReplaceThenAdd(value, list);
		RecipesHelper.Config.recipes.ReplaceThenAdd(value, list);
		return true;
	}

	private static void AddOrSet<T, V>(this Dictionary<T, List<V>> dict, T key, V value)
	{
		if (!dict.ContainsKey(key))
		{
			dict[key] = new List<V>();
		}
		dict[key].Add(value);
	}

	private static void CopyFieldsFrom<T>(this T target, T source)
	{
		FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			object value = fieldInfo.GetValue(source);
			if (value != null)
			{
				fieldInfo.SetValue(target, value);
			}
		}
	}

	private static void ReplaceThenAdd<T>(this List<T> list, List<T> original, List<T> replacements)
	{
		list.RemoveAll(original);
		list.AddRange(replacements);
	}

	private static void RemoveAll<T>(this List<T> list, List<T> itemsToRemove)
	{
		foreach (T item in itemsToRemove)
		{
			list.Remove(item);
		}
	}

	[PublicAPI]
	public static string AddLegendaryItem(string type, string json)
	{
		try
		{
			if (!TryParseRarity(type, out var rarity))
			{
				OnError?.Invoke("AddLegendaryItem: unknown rarity '" + type + "'.");
				return null;
			}
			LegendaryInfo legendaryInfo = JsonConvert.DeserializeObject<LegendaryInfo>(json);
			if (legendaryInfo == null)
			{
				return null;
			}
			UniqueLegendaryHelper.RegisterUnique(legendaryInfo, rarity);
			ExternalLegendaryItems.Add(legendaryInfo);
			return RuntimeRegistry.Register(legendaryInfo);
		}
		catch
		{
			OnError?.Invoke("Failed to parse legendary item from external plugin.");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateLegendaryItem(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<LegendaryInfo>(key, out var value))
		{
			return false;
		}
		try
		{
			LegendaryInfo legendaryInfo = JsonConvert.DeserializeObject<LegendaryInfo>(json);
			if (legendaryInfo == null)
			{
				return false;
			}
			List<ItemRarity> rarities = value.Rarities;
			value.CopyFieldsFrom(legendaryInfo);
			if (value.Rarities == null || value.Rarities.Count == 0)
			{
				value.Rarities = rarities;
			}
			UniqueLegendaryHelper.RefreshDerived();
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse legendary item from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static string AddLegendarySet(string type, string json)
	{
		try
		{
			if (!TryParseRarity(type, out var rarity))
			{
				OnError?.Invoke("AddLegendarySet: unknown rarity '" + type + "'.");
				return null;
			}
			LegendarySetInfo legendarySetInfo = JsonConvert.DeserializeObject<LegendarySetInfo>(json);
			if (legendarySetInfo == null)
			{
				return null;
			}
			UniqueLegendaryHelper.RegisterSet(legendarySetInfo, rarity);
			ExternalLegendarySets.Add(legendarySetInfo);
			return RuntimeRegistry.Register(legendarySetInfo);
		}
		catch
		{
			OnError?.Invoke("Failed to parse legendary set from external plugin.");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateLegendarySet(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<LegendarySetInfo>(key, out var value))
		{
			return false;
		}
		try
		{
			LegendarySetInfo legendarySetInfo = JsonConvert.DeserializeObject<LegendarySetInfo>(json);
			if (legendarySetInfo == null)
			{
				return false;
			}
			List<ItemRarity> rarities = value.Rarities;
			value.CopyFieldsFrom(legendarySetInfo);
			if (value.Rarities == null || value.Rarities.Count == 0)
			{
				value.Rarities = rarities;
			}
			UniqueLegendaryHelper.RefreshDerived();
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse legendary set from external plugin");
			return false;
		}
	}

	private static bool TryParseRarity(string type, out ItemRarity rarity)
	{
		if (Enum.TryParse<ItemRarity>(type, ignoreCase: true, out rarity))
		{
			return Enum.IsDefined(typeof(ItemRarity), rarity);
		}
		return false;
	}

	[PublicAPI]
	public static bool TryMakeMagicItem(ItemDrop.ItemData item, int rarity, float luck, string legendaryID)
	{
		if (!EpicLoot.CanBeMagicItem(item) || !TryToRarity(rarity, out var result))
		{
			return false;
		}
		try
		{
			MagicItem magicItem = LootRoller.RollMagicItem(result, item, luck);
			if (magicItem == null)
			{
				return false;
			}
			if (!string.IsNullOrEmpty(legendaryID))
			{
				if (!UniqueLegendaryHelper.TryGetLegendaryInfo(legendaryID, out var legendaryInfo) || !legendaryInfo.Requirements.CheckRequirements(item, magicItem))
				{
					OnError?.Invoke("TryMakeMagicItem: legendary '" + legendaryID + "' is unknown or does not fit " + item.m_shared.m_name);
					return false;
				}
				magicItem.LegendaryID = legendaryID;
				magicItem.DisplayName = legendaryInfo.Name;
				magicItem.SetID = UniqueLegendaryHelper.GetSetForLegendaryItem(legendaryInfo);
			}
			WithChangeReason("LootRoll", () =>
			{
				item.SaveMagicItem(magicItem);
			});
			LootRoller.InitializeMagicItem(item);
			RaiseLootGenerated(item);
			return true;
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"[EpicLoot.API] TryMakeMagicItem failed for {item.m_shared?.m_name}: {arg}");
			return false;
		}
	}

	[PublicAPI]
	public static string RollMagicItemJson(int rarity, ItemDrop.ItemData item, float luck)
	{
		if (item == null || !TryToRarity(rarity, out var result))
		{
			return "";
		}
		try
		{
			MagicItem magicItem = LootRoller.RollMagicItem(result, item, luck);
			return (magicItem == null) ? "" : JsonConvert.SerializeObject(magicItem);
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"[EpicLoot.API] RollMagicItemJson failed: {arg}");
			return "";
		}
	}

	[PublicAPI]
	public static bool ApplyMagicItemJson(ItemDrop.ItemData item, string magicItemJson)
	{
		if (item == null || string.IsNullOrEmpty(magicItemJson))
		{
			return false;
		}
		try
		{
			MagicItem magicItem = JsonConvert.DeserializeObject<MagicItem>(magicItemJson);
			if (magicItem == null)
			{
				return false;
			}
			item.SaveMagicItem(magicItem);
			return true;
		}
		catch (Exception ex)
		{
			OnError?.Invoke("ApplyMagicItemJson: could not parse magic item json: " + ex.Message);
			return false;
		}
	}

	[PublicAPI]
	public static float GetLuckFactor(Vector3 position)
	{
		return LootRoller.GetLuckFactor(position);
	}

	[PublicAPI]
	public static int RollEffectCountForRarity(int rarity)
	{
		if (!TryToRarity(rarity, out var result))
		{
			return 0;
		}
		return LootRoller.RollEffectCountPerRarity(result);
	}

	[PublicAPI]
	public static List<string> GetLegendaryIDs(int rarity)
	{
		if (!TryToRarity(rarity, out var result))
		{
			return new List<string>();
		}
		return UniqueLegendaryHelper.GetUniquesEnabledAt(result);
	}

	[PublicAPI]
	public static string GetLegendaryInfoJson(string legendaryID)
	{
		if (string.IsNullOrEmpty(legendaryID) || !UniqueLegendaryHelper.TryGetLegendaryInfo(legendaryID, out var legendaryInfo))
		{
			return "";
		}
		return JsonConvert.SerializeObject(legendaryInfo);
	}

	[PublicAPI]
	public static List<string> GetAvailableEffectTypes(ItemDrop.ItemData item, string magicItemJson, int rarity)
	{
		if (item == null)
		{
			return new List<string>();
		}
		try
		{
			MagicItem magicItem = (string.IsNullOrEmpty(magicItemJson) ? null : JsonConvert.DeserializeObject<MagicItem>(magicItemJson));
			if (magicItem == null)
			{
				if (!TryToRarity(rarity, out var result))
				{
					return new List<string>();
				}
				magicItem = new MagicItem
				{
					Rarity = result
				};
			}
			return (from x in MagicItemEffectDefinitions.GetAvailableEffects(item, magicItem)
				select x.Type).ToList();
		}
		catch (Exception ex)
		{
			OnError?.Invoke("GetAvailableEffectTypes failed: " + ex.Message);
			return new List<string>();
		}
	}

	[PublicAPI]
	public static string AddLootTables(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return null;
		}
		try
		{
			List<LootTable> list = (json.TrimStart(Array.Empty<char>()).StartsWith("[") ? JsonConvert.DeserializeObject<List<LootTable>>(json) : new List<LootTable> { JsonConvert.DeserializeObject<LootTable>(json) });
			list?.RemoveAll((LootTable x) => x == null);
			if (list == null || list.Count == 0)
			{
				return null;
			}
			ExternalLootTables.AddRange(list);
			LootRoller.AddLootTables(list);
			return RuntimeRegistry.Register(list);
		}
		catch (Exception ex)
		{
			OnError?.Invoke("Failed to parse loot table passed in through external plugin: " + ex.Message);
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateLootTables(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<List<LootTable>>(key, out var value))
		{
			return false;
		}
		List<LootTable> list;
		try
		{
			list = JsonConvert.DeserializeObject<List<LootTable>>(json);
		}
		catch
		{
			OnError?.Invoke("Failed to parse loot tables from external plugin");
			return false;
		}
		list?.RemoveAll((LootTable x) => x == null);
		if (list == null || list.Count == 0)
		{
			return false;
		}
		try
		{
			LootRoller.RemoveLootTables(value);
			ExternalLootTables.RemoveAll(value);
			ExternalLootTables.AddRange(list);
			value.Clear();
			value.AddRange(list);
			LootRoller.AddLootTables(list);
			return true;
		}
		catch (Exception ex)
		{
			OnError?.Invoke("Failed to update loot tables passed in through external plugin: " + ex.Message);
			return false;
		}
	}

	[PublicAPI]
	public static List<ItemDrop.ItemData> RollLootTable(string requestJson, Vector3 position, ref string error)
	{
		if (!TryReadLootTableRequest(requestJson, ref error, out var request, out var tables, out var options))
		{
			return null;
		}
		try
		{
			using (GradualUnlock.ExemptIfBoss(request.Table))
			{
				return LootRoller.RollLootTable(tables, request.Level, request.Table, position, options);
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce($"[EpicLoot.API] RollLootTable failed for {request.Table}: {ex}");
			error = ex.Message;
			return null;
		}
	}

	[PublicAPI]
	public static List<GameObject> DropLootTable(string requestJson, Vector3 position, ref string error)
	{
		if (!TryReadLootTableRequest(requestJson, ref error, out var request, out var tables, out var options))
		{
			return null;
		}
		try
		{
			using (GradualUnlock.ExemptIfBoss(request.Table))
			{
				List<GameObject> list = LootRoller.RollLootTableAndSpawnObjects(tables, request.Level, request.Table, position, options);
				EpicLootDropsHelper.DropItems(list, position);
				return list;
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce($"[EpicLoot.API] DropLootTable failed for {request.Table}: {ex}");
			error = ex.Message;
			return null;
		}
	}

	private static bool TryReadLootTableRequest(string requestJson, ref string error, out LootTableRequest request, out List<LootTable> tables, out LootRollOptions options)
	{
		request = null;
		tables = null;
		options = null;
		if (string.IsNullOrEmpty(requestJson))
		{
			error = "empty request";
			return false;
		}
		try
		{
			request = JsonConvert.DeserializeObject<LootTableRequest>(requestJson);
		}
		catch (Exception ex)
		{
			error = "could not parse the request: " + ex.Message;
			return false;
		}
		if (request == null || string.IsNullOrEmpty(request.Table))
		{
			error = "the request names no Table";
			return false;
		}
		if (ObjectDB.instance == null || ZNetScene.instance == null)
		{
			error = "no world is loaded";
			return false;
		}
		if (Player.m_localPlayer == null)
		{
			error = "no local player: gating reads the local player's progress, so roll on that player's client";
			return false;
		}
		tables = LootRoller.GetLootTable(request.Table);
		if (tables.Count == 0)
		{
			error = "no loot table named '" + request.Table + "'";
			return false;
		}
		if (request.Level < 1)
		{
			error = "Level must be 1 or more";
			return false;
		}
		if (request.Rolls < 1 || request.Rolls > 50)
		{
			error = $"Rolls must be from 1 to {50}";
			return false;
		}
		if (request.Luck.HasValue && (float.IsNaN(request.Luck.Value) || float.IsInfinity(request.Luck.Value)))
		{
			error = "Luck must be a finite number";
			return false;
		}
		if (request.Blocked == LootResultKind.All)
		{
			error = "NoItems, NoShards, NoUnidentified and NoMaterials together leave nothing to roll";
			return false;
		}
		options = new LootRollOptions
		{
			Luck = request.Luck,
			Rolls = request.Rolls,
			BonusRolls = request.BonusRolls,
			Blocked = request.Blocked
		};
		return true;
	}

	private static void ReloadExternalLootTables()
	{
		if (ExternalLootTables.Count != 0)
		{
			LootRoller.AddLootTables(ExternalLootTables);
			OnReload?.Invoke("Reloaded external loot tables");
		}
	}

	[PublicAPI]
	public static bool RegisterMagicEffectRequirement(string externalRequirement, Func<ItemDrop.ItemData, object, string, bool, bool, bool, bool> requirement)
	{
		if (string.IsNullOrWhiteSpace(externalRequirement))
		{
			OnError?.Invoke("Failed to register magic effect requirement: external requirement is empty");
			return false;
		}
		if (requirement == null)
		{
			OnError?.Invoke("Failed to register magic effect requirement '" + externalRequirement + "': requirement is null");
			return false;
		}
		if (ExternalMagicEffectRequirements.ContainsKey(externalRequirement))
		{
			OnError?.Invoke("Duplicate magic effect requirement: " + externalRequirement);
			return false;
		}
		ExternalMagicEffectRequirements[externalRequirement] = requirement;
		OnReload?.Invoke("Registered magic effect requirement: " + externalRequirement);
		return true;
	}

	internal static bool CheckMagicEffectExternalRequirements(List<string> externalRequirements, ItemDrop.ItemData itemData, MagicItem magicItem, string magicEffectType, bool checklootroll, bool checkaugmentroll, bool checkruneroll)
	{
		if (externalRequirements == null || externalRequirements.Count == 0)
		{
			return true;
		}
		foreach (string externalRequirement in externalRequirements)
		{
			if (string.IsNullOrWhiteSpace(externalRequirement))
			{
				OnError?.Invoke("Magic effect '" + magicEffectType + "' has an empty external requirement");
				return false;
			}
			if (!ExternalMagicEffectRequirements.TryGetValue(externalRequirement, out var value))
			{
				OnError?.Invoke("Magic effect '" + magicEffectType + "' requires unregistered external requirement '" + externalRequirement + "'");
				return false;
			}
			try
			{
				if (!value(itemData, magicItem, magicEffectType, checklootroll, checkaugmentroll, checkruneroll))
				{
					return false;
				}
			}
			catch (Exception ex)
			{
				OnError?.Invoke("Magic effect requirement '" + externalRequirement + "' failed for '" + magicEffectType + "': " + ex.Message);
				return false;
			}
		}
		return true;
	}

	[PublicAPI]
	public static string AddMagicEffect(string json)
	{
		try
		{
			MagicItemEffectDefinition magicItemEffectDefinition = JsonConvert.DeserializeObject<MagicItemEffectDefinition>(json);
			if (magicItemEffectDefinition == null)
			{
				return null;
			}
			MagicItemEffectDefinitions.Add(magicItemEffectDefinition);
			ExternalMagicItemEffectDefinitions[magicItemEffectDefinition.Type] = magicItemEffectDefinition;
			return RuntimeRegistry.Register(magicItemEffectDefinition);
		}
		catch
		{
			OnError?.Invoke("Failed to parse magic effect from external plugin");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateMagicEffect(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<MagicItemEffectDefinition>(key, out var value))
		{
			return false;
		}
		try
		{
			MagicItemEffectDefinition magicItemEffectDefinition = JsonConvert.DeserializeObject<MagicItemEffectDefinition>(json);
			if (magicItemEffectDefinition == null)
			{
				return false;
			}
			value.CopyFieldsFrom(magicItemEffectDefinition);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse magic effect from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static string AddMaterialConversion(string json)
	{
		try
		{
			MaterialConversion materialConversion = JsonConvert.DeserializeObject<MaterialConversion>(json);
			if (materialConversion == null)
			{
				return null;
			}
			ExternalMaterialConversions.Add(materialConversion);
			MaterialConversions.Config.MaterialConversions.Add(materialConversion);
			MaterialConversions.Conversions.Add(materialConversion.Type, materialConversion);
			return RuntimeRegistry.Register(materialConversion);
		}
		catch
		{
			OnError?.Invoke("Failed to parse material conversion passed in through external plugin.");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateMaterialConversion(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<MaterialConversion>(key, out var value))
		{
			return false;
		}
		try
		{
			MaterialConversion materialConversion = JsonConvert.DeserializeObject<MaterialConversion>(json);
			if (materialConversion == null)
			{
				return false;
			}
			value.CopyFieldsFrom(materialConversion);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse material conversion from external plugin");
			return false;
		}
	}

	private static void LogProviderFailure(string family, string id, Exception ex)
	{
		EpicLoot.LogErrorForce($"[EpicLoot.API] {family} provider '{id}' threw and was skipped: {ex}");
	}

	[PublicAPI]
	public static bool RegisterInventoryProvider(string id, Func<List<ItemDrop.ItemData>> getItems, Func<string, int> countItem, Func<string, int, int> removeItem, Func<ItemDrop.ItemData, int, int> removeExactItem)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			OnError?.Invoke("Failed to register inventory provider: id is empty");
			return false;
		}
		if (InventoryProviders.Exists((InventoryProvider x) => x.Id == id))
		{
			OnError?.Invoke("Duplicate inventory provider: " + id);
			return false;
		}
		InventoryProviders.Add(new InventoryProvider
		{
			Id = id,
			GetItems = getItems,
			CountItem = countItem,
			RemoveItem = removeItem,
			RemoveExactItem = removeExactItem
		});
		AnyInventoryProviders = true;
		OnReload?.Invoke("Registered inventory provider: " + id);
		return true;
	}

	[PublicAPI]
	public static bool UnregisterInventoryProvider(string id)
	{
		bool result = InventoryProviders.RemoveAll((InventoryProvider x) => x.Id == id) > 0;
		AnyInventoryProviders = InventoryProviders.Count > 0;
		return result;
	}

	[PublicAPI]
	public static bool RegisterInventoryProviderSaveHandler(string id, Func<ItemDrop.ItemData, bool> saveItem)
	{
		if (saveItem == null)
		{
			OnError?.Invoke("Failed to register inventory provider save handler '" + id + "': callback is null");
			return false;
		}
		InventoryProvider inventoryProvider = InventoryProviders.Find((InventoryProvider x) => x.Id == id);
		if (inventoryProvider == null)
		{
			OnError?.Invoke("Failed to register inventory provider save handler: no inventory provider '" + id + "'");
			return false;
		}
		inventoryProvider.SaveItem = saveItem;
		OnReload?.Invoke("Registered inventory provider save handler: " + id);
		return true;
	}

	internal static bool IsSpendOnlyProvider(string id)
	{
		string text = ELConfig.SpendOnlyStorageMods?.Value ?? string.Empty;
		if (text != _spendOnlyRaw)
		{
			SpendOnlyIds.Clear();
			string[] array = text.Split(new char[1] { ',' });
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = array[i].Trim();
				if (text2.Length > 0)
				{
					SpendOnlyIds.Add(text2);
				}
			}
			_spendOnlyRaw = text;
		}
		if (id != null)
		{
			return SpendOnlyIds.Contains(id);
		}
		return false;
	}

	internal static void AppendProviderItems(List<ItemDrop.ItemData> into, bool forEditing = false)
	{
		if (!AnyInventoryProviders || into == null)
		{
			return;
		}
		foreach (InventoryProvider inventoryProvider in InventoryProviders)
		{
			if (inventoryProvider.GetItems == null || (forEditing && IsSpendOnlyProvider(inventoryProvider.Id)))
			{
				continue;
			}
			try
			{
				List<ItemDrop.ItemData> list = inventoryProvider.GetItems();
				if (list == null)
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in list)
				{
					if (item != null && !into.Contains(item))
					{
						into.Add(item);
					}
				}
			}
			catch (Exception ex)
			{
				LogProviderFailure("Inventory", inventoryProvider.Id, ex);
			}
		}
	}

	internal static int CountProviderItems(string itemName)
	{
		if (!AnyInventoryProviders)
		{
			return 0;
		}
		int num = 0;
		foreach (InventoryProvider inventoryProvider in InventoryProviders)
		{
			if (inventoryProvider.CountItem != null)
			{
				try
				{
					num += Math.Max(0, inventoryProvider.CountItem(itemName));
				}
				catch (Exception ex)
				{
					LogProviderFailure("Inventory", inventoryProvider.Id, ex);
				}
			}
		}
		return num;
	}

	internal static int RemoveProviderItems(string itemName, int amount)
	{
		if (!AnyInventoryProviders || amount <= 0)
		{
			return 0;
		}
		int num = amount;
		foreach (InventoryProvider inventoryProvider in InventoryProviders)
		{
			if (num <= 0)
			{
				break;
			}
			if (inventoryProvider.RemoveItem != null)
			{
				try
				{
					int num2 = Mathf.Clamp(inventoryProvider.RemoveItem(itemName, num), 0, num);
					num -= num2;
				}
				catch (Exception ex)
				{
					LogProviderFailure("Inventory", inventoryProvider.Id, ex);
				}
			}
		}
		return amount - num;
	}

	internal static int RemoveExactProviderItem(ItemDrop.ItemData item, int amount)
	{
		if (!AnyInventoryProviders || item == null || amount <= 0)
		{
			return 0;
		}
		int num = amount;
		foreach (InventoryProvider inventoryProvider in InventoryProviders)
		{
			if (num <= 0)
			{
				break;
			}
			if (inventoryProvider.RemoveExactItem != null)
			{
				try
				{
					int num2 = Mathf.Clamp(inventoryProvider.RemoveExactItem(item, num), 0, num);
					num -= num2;
				}
				catch (Exception ex)
				{
					LogProviderFailure("Inventory", inventoryProvider.Id, ex);
				}
			}
		}
		return amount - num;
	}

	internal static void SaveProviderItem(ItemDrop.ItemData item)
	{
		if (!AnyInventoryProviders || item == null)
		{
			return;
		}
		foreach (InventoryProvider inventoryProvider in InventoryProviders)
		{
			if (inventoryProvider.GetItems == null)
			{
				continue;
			}
			try
			{
				List<ItemDrop.ItemData> list = inventoryProvider.GetItems();
				if (list == null || !list.Contains(item))
				{
					continue;
				}
				if (inventoryProvider.SaveItem == null)
				{
					if (!inventoryProvider.WarnedNoSaveHandler)
					{
						inventoryProvider.WarnedNoSaveHandler = true;
						EpicLoot.LogWarningForce("[EpicLoot.API] Changed '" + item.m_shared?.m_name + "', which inventory provider '" + inventoryProvider.Id + "' offered, but that provider registered no save handler, so the change may be lost when its storage reloads. Add its id to the Spend-Only Storage Mods setting to keep its items out of enchanting, augmenting and etching.");
					}
				}
				else if (!inventoryProvider.SaveItem(item))
				{
					EpicLoot.LogWarningForce("[EpicLoot.API] Inventory provider '" + inventoryProvider.Id + "' could not save the change to '" + item.m_shared?.m_name + "'; it may be lost when its storage reloads.");
				}
				return;
			}
			catch (Exception ex)
			{
				LogProviderFailure("Inventory", inventoryProvider.Id, ex);
			}
		}
		EpicLoot.LogWarningForce("[EpicLoot.API] Changed '" + item.m_shared?.m_name + "', which is neither in the player's inventory nor offered by any inventory provider any more; the change may not be saved.");
	}

	[PublicAPI]
	public static bool RegisterEquipmentProvider(string id, Func<Player, List<ItemDrop.ItemData>> getExtraEquipped)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			OnError?.Invoke("Failed to register equipment provider: id is empty");
			return false;
		}
		if (getExtraEquipped == null)
		{
			OnError?.Invoke("Failed to register equipment provider '" + id + "': callback is null");
			return false;
		}
		if (EquipmentProviders.ContainsKey(id))
		{
			OnError?.Invoke("Duplicate equipment provider: " + id);
			return false;
		}
		EquipmentProviders[id] = getExtraEquipped;
		AnyEquipmentProviders = true;
		OnReload?.Invoke("Registered equipment provider: " + id);
		return true;
	}

	[PublicAPI]
	public static bool UnregisterEquipmentProvider(string id)
	{
		bool result = id != null && EquipmentProviders.Remove(id);
		AnyEquipmentProviders = EquipmentProviders.Count > 0;
		return result;
	}

	[PublicAPI]
	public static void InvalidatePlayerEffectCache(Player player)
	{
		if (player != null)
		{
			EquipmentEffectCache.Reset(player);
			VisEquipment_Patch.RefreshPlayerFx(player);
		}
	}

	internal static void AppendProviderEquipment(Player player, List<ItemDrop.ItemData> into)
	{
		if (!AnyEquipmentProviders || player == null || into == null)
		{
			return;
		}
		foreach (KeyValuePair<string, Func<Player, List<ItemDrop.ItemData>>> equipmentProvider in EquipmentProviders)
		{
			try
			{
				List<ItemDrop.ItemData> list = equipmentProvider.Value(player);
				if (list == null)
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in list)
				{
					if (item != null && item.IsMagic() && !into.Contains(item))
					{
						into.Add(item);
					}
				}
			}
			catch (Exception ex)
			{
				LogProviderFailure("Equipment", equipmentProvider.Key, ex);
			}
		}
	}

	[PublicAPI]
	public static bool RegisterSacrificeFilter(string id, Func<ItemDrop.ItemData, bool> canSacrifice)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			OnError?.Invoke("Failed to register sacrifice filter: id is empty");
			return false;
		}
		if (canSacrifice == null)
		{
			OnError?.Invoke("Failed to register sacrifice filter '" + id + "': callback is null");
			return false;
		}
		if (SacrificeFilters.ContainsKey(id))
		{
			OnError?.Invoke("Duplicate sacrifice filter: " + id);
			return false;
		}
		SacrificeFilters[id] = canSacrifice;
		AnySacrificeFilters = true;
		OnReload?.Invoke("Registered sacrifice filter: " + id);
		return true;
	}

	[PublicAPI]
	public static bool UnregisterSacrificeFilter(string id)
	{
		bool result = id != null && SacrificeFilters.Remove(id);
		AnySacrificeFilters = SacrificeFilters.Count > 0;
		return result;
	}

	internal static bool SacrificeAllowed(ItemDrop.ItemData item)
	{
		if (!AnySacrificeFilters || item == null)
		{
			return true;
		}
		foreach (KeyValuePair<string, Func<ItemDrop.ItemData, bool>> sacrificeFilter in SacrificeFilters)
		{
			try
			{
				if (!sacrificeFilter.Value(item))
				{
					return false;
				}
			}
			catch (Exception ex)
			{
				LogProviderFailure("Sacrifice", sacrificeFilter.Key, ex);
			}
		}
		return true;
	}

	[PublicAPI]
	public static bool RegisterItemContainer(string id, Func<ItemDrop.ItemData, bool> isContainer)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			OnError?.Invoke("Failed to register item container: id is empty");
			return false;
		}
		if (isContainer == null)
		{
			OnError?.Invoke("Failed to register item container '" + id + "': callback is null");
			return false;
		}
		if (ItemContainers.ContainsKey(id))
		{
			OnError?.Invoke("Duplicate item container: " + id);
			return false;
		}
		ItemContainers[id] = isContainer;
		AnyItemContainers = true;
		OnReload?.Invoke("Registered item container: " + id);
		return true;
	}

	[PublicAPI]
	public static bool UnregisterItemContainer(string id)
	{
		bool result = id != null && ItemContainers.Remove(id);
		AnyItemContainers = ItemContainers.Count > 0;
		return result;
	}

	internal static bool IsRegisteredItemContainer(ItemDrop.ItemData item)
	{
		if (!AnyItemContainers || item == null)
		{
			return false;
		}
		string id = null;
		try
		{
			foreach (KeyValuePair<string, Func<ItemDrop.ItemData, bool>> itemContainer in ItemContainers)
			{
				id = itemContainer.Key;
				if (itemContainer.Value(item))
				{
					return true;
				}
			}
			id = null;
		}
		catch (Exception ex)
		{
			LogProviderFailure("Item container", id, ex);
			UnregisterItemContainer(id);
		}
		return false;
	}

	[PublicAPI]
	public static Dictionary<string, List<string>> GetRegisteredProviders()
	{
		return new Dictionary<string, List<string>>
		{
			["Inventory"] = InventoryProviders.ConvertAll((InventoryProvider x) => x.Id),
			["InventorySave"] = InventoryProviders.FindAll((InventoryProvider x) => x.SaveItem != null).ConvertAll((InventoryProvider x) => x.Id),
			["Equipment"] = new List<string>(EquipmentProviders.Keys),
			["Sacrifice"] = new List<string>(SacrificeFilters.Keys),
			["ItemContainer"] = new List<string>(ItemContainers.Keys),
			["TooltipEditor"] = ItemTooltip.GetEditorIds(),
			["TooltipOverride"] = ItemTooltip.GetOverrideOwners()
		};
	}

	private static bool TryToRarity(int rarity, out ItemRarity result)
	{
		result = ItemRarity.Magic;
		if (rarity < 0 || rarity >= RarityCount)
		{
			return false;
		}
		result = (ItemRarity)rarity;
		return true;
	}

	[PublicAPI]
	public static bool IsMagicItem(ItemDrop.ItemData item)
	{
		return item?.IsMagic() ?? false;
	}

	[PublicAPI]
	public static bool TryGetRarity(ItemDrop.ItemData item, ref int rarity)
	{
		if (item == null || !item.HasRarity())
		{
			return false;
		}
		rarity = (int)item.GetRarity();
		return true;
	}

	[PublicAPI]
	public static string GetItemDisplayName(ItemDrop.ItemData item)
	{
		if (item != null)
		{
			return item.GetDisplayName();
		}
		return "";
	}

	[PublicAPI]
	public static string GetItemDecoratedName(ItemDrop.ItemData item, string colorOverride = null)
	{
		if (item != null)
		{
			return item.GetDecoratedName(colorOverride);
		}
		return "";
	}

	[PublicAPI]
	public static int GetRarityCount()
	{
		return RarityCount;
	}

	[PublicAPI]
	public static string GetRarityColorByIndex(int rarity)
	{
		if (!TryToRarity(rarity, out var result))
		{
			return "#FFFFFF";
		}
		return EpicLoot.GetRarityColor(result);
	}

	[PublicAPI]
	public static string GetRarityDisplayNameByIndex(int rarity)
	{
		if (!TryToRarity(rarity, out var result))
		{
			return "";
		}
		return EpicLoot.GetRarityDisplayName(result);
	}

	[PublicAPI]
	public static string GetItemRarityColor(ItemDrop.ItemData item)
	{
		if (item == null || !item.HasRarity())
		{
			return "#FFFFFF";
		}
		return GetRarityColorByIndex((int)item.GetRarity());
	}

	[PublicAPI]
	public static string GetSetItemColor()
	{
		return EpicLoot.GetSetItemColor();
	}

	[PublicAPI]
	public static bool IsEpicLootItem(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null)
		{
			return false;
		}
		if (!item.m_shared.m_name.StartsWith("$mod_epicloot", StringComparison.Ordinal) && !item.IsShardStone() && !item.IsRunestone() && !item.IsMagicCraftingMaterial())
		{
			return item.IsUnidentifiedMaterial();
		}
		return true;
	}

	[PublicAPI]
	public static bool IsShardStone(ItemDrop.ItemData item)
	{
		return item?.IsShardStone() ?? false;
	}

	[PublicAPI]
	public static bool IsRunestone(ItemDrop.ItemData item)
	{
		return item?.IsRunestone() ?? false;
	}

	[PublicAPI]
	public static bool IsMagicCraftingMaterial(ItemDrop.ItemData item)
	{
		return item?.IsMagicCraftingMaterial() ?? false;
	}

	[PublicAPI]
	public static bool IsUnidentified(ItemDrop.ItemData item)
	{
		return item?.IsUnidentified() ?? false;
	}

	[PublicAPI]
	public static bool CanBeMagicItem(ItemDrop.ItemData item)
	{
		return EpicLoot.CanBeMagicItem(item);
	}

	[PublicAPI]
	public static bool ItemHasMagicEffect(ItemDrop.ItemData item, string effectType, bool includeSocketed)
	{
		return item?.HasMagicEffect(effectType, includeSocketed) ?? false;
	}

	[PublicAPI]
	public static bool IsShardSlotPress(ItemDrop.ItemData item)
	{
		if (item != null)
		{
			return SocketOverlayInput.IsShardSlotPress(item);
		}
		return false;
	}

	[PublicAPI]
	public static List<string> GetAllMagicEffectTypes()
	{
		return MagicItemEffectDefinitions.AllDefinitions.Keys.ToList();
	}

	[PublicAPI]
	public static string GetEnchantCostsJson(ItemDrop.ItemData item, int rarity)
	{
		if (item == null || !TryToRarity(rarity, out var result))
		{
			return "[]";
		}
		return JsonConvert.SerializeObject(EnchantCostsHelper.GetEnchantCost(item, result) ?? new List<ItemAmountConfig>());
	}

	[PublicAPI]
	public static string GetSacrificeProductsJson(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "[]";
		}
		return JsonConvert.SerializeObject(EnchantCostsHelper.GetSacrificeProducts(item) ?? new List<ItemAmountConfig>());
	}

	private static void AddMissing<T>(List<T> target, IEnumerable<T> items) where T : class
	{
		if (target == null || items == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(from x in target.Where((T x) => x != null).Select(ContentKey)
			where x != null
			select x);
		foreach (T item in items)
		{
			if (item != null)
			{
				string text = ContentKey(item);
				if ((text != null) ? hashSet.Add(text) : (!target.Contains(item)))
				{
					target.Add(item);
				}
			}
		}
	}

	private static string ContentKey(object item)
	{
		try
		{
			return JsonConvert.SerializeObject(item);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void ReloadExternalAdventureData()
	{
		ReloadExternalBounties();
		ReloadExternalSecretStashItems();
		ReloadExternalTreasures();
	}

	private static void ReloadExternalSecretStashItems()
	{
		if (AdventureDataManager.Config?.SecretStash == null)
		{
			return;
		}
		foreach (KeyValuePair<SecretStashType, List<SecretStashItemConfig>> externalSecretStashItem in ExternalSecretStashItems)
		{
			switch (externalSecretStashItem.Key)
			{
			case SecretStashType.Materials:
				AddMissing(AdventureDataManager.Config.SecretStash.Materials, externalSecretStashItem.Value);
				break;
			case SecretStashType.OtherItems:
				AddMissing(AdventureDataManager.Config.SecretStash.OtherItems, externalSecretStashItem.Value);
				break;
			case SecretStashType.RandomItems:
				AddMissing(AdventureDataManager.Config.SecretStash.RandomItems, externalSecretStashItem.Value);
				break;
			case SecretStashType.Gamble:
				AddMissing(AdventureDataManager.Config.Gamble?.GambleCosts, externalSecretStashItem.Value);
				break;
			case SecretStashType.Sale:
				AddMissing(AdventureDataManager.Config.TreasureMap?.SaleItems, externalSecretStashItem.Value);
				break;
			}
		}
	}

	private static void ReloadExternalTreasures()
	{
		if (AdventureDataManager.Config?.TreasureMap != null)
		{
			AddMissing(AdventureDataManager.Config.TreasureMap.BiomeInfo, ExternalTreasureMaps);
			AdventureDataManager.Config.TreasureMap.UpdateBiomeList();
			OnReload?.Invoke("Reloaded external treasures");
		}
	}

	private static void ReloadExternalBounties()
	{
		AddMissing(AdventureDataManager.Config?.Bounties?.Targets, ExternalBountyTargets);
		OnReload?.Invoke("Reloaded external bounties");
	}

	private static void ReloadExternalSacrifices()
	{
		AddMissing(EnchantCostsHelper.Config?.DisenchantProducts, ExternalSacrifices);
		OnReload?.Invoke("Reloaded external sacrifices");
	}

	private static void ReloadExternalRecipes()
	{
		if (RecipesHelper.Config?.recipes != null)
		{
			RecipesHelper.Config.recipes.RemoveAll(ExternalRecipes);
			AddMissing(RecipesHelper.Config.recipes, ExternalRecipes);
			OnReload?.Invoke("Reloaded external recipes");
		}
	}

	private static void ReloadExternalMaterialConversions()
	{
		AddMissing(MaterialConversions.Config?.MaterialConversions, ExternalMaterialConversions);
		OnReload?.Invoke("Reloaded external material conversions");
	}

	private static void ReloadExternalMagicEffects()
	{
		foreach (MagicItemEffectDefinition value in ExternalMagicItemEffectDefinitions.Values)
		{
			MagicItemEffectDefinitions.Add(value);
		}
		OnReload?.Invoke("Reloaded external magic effects");
	}

	private static void ReloadExternalAbilities()
	{
		List<AbilityDefinition> list = AbilityDefinitions.Config?.Abilities;
		if (list == null)
		{
			return;
		}
		foreach (KeyValuePair<string, AbilityDefinition> kvp in ExternalAbilities)
		{
			list.RemoveAll((AbilityDefinition x) => x != null && x.ID == kvp.Value.ID);
			list.Add(kvp.Value);
		}
		OnReload?.Invoke("Reloaded external abilities");
	}

	private static void ReloadExternalLegendary()
	{
		AddMissing(UniqueLegendaryHelper.Config?.LegendaryItems, ExternalLegendaryItems);
		AddMissing(UniqueLegendaryHelper.Config?.LegendarySets, ExternalLegendarySets);
		OnReload?.Invoke("Reloaded external legendary items and sets");
	}

	public static void ReloadExternalAssets()
	{
		foreach (KeyValuePair<string, UnityEngine.Object> externalAsset in ExternalAssets)
		{
			EpicAssets.AssetCache[externalAsset.Key] = externalAsset.Value;
		}
		OnReload?.Invoke("Reloaded external assets");
	}

	[PublicAPI]
	public static string AddSacrifice(string json)
	{
		try
		{
			DisenchantProductsConfig disenchantProductsConfig = JsonConvert.DeserializeObject<DisenchantProductsConfig>(json);
			if (disenchantProductsConfig == null)
			{
				return null;
			}
			ExternalSacrifices.Add(disenchantProductsConfig);
			EnchantCostsHelper.Config.DisenchantProducts.Add(disenchantProductsConfig);
			return RuntimeRegistry.Register(disenchantProductsConfig);
		}
		catch
		{
			OnError?.Invoke("Failed to parse sacrifice from external plugin");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateSacrifice(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<DisenchantProductsConfig>(key, out var value))
		{
			return false;
		}
		try
		{
			DisenchantProductsConfig disenchantProductsConfig = JsonConvert.DeserializeObject<DisenchantProductsConfig>(json);
			if (disenchantProductsConfig == null)
			{
				return false;
			}
			value.CopyFieldsFrom(disenchantProductsConfig);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse sacrifice from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static string AddSecretStashItem(string type, string json)
	{
		try
		{
			if (!Enum.TryParse<SecretStashType>(type, ignoreCase: true, out var result) || !Enum.IsDefined(typeof(SecretStashType), result))
			{
				return null;
			}
			SecretStashItemConfig secretStashItemConfig = JsonConvert.DeserializeObject<SecretStashItemConfig>(json);
			if (secretStashItemConfig == null)
			{
				return null;
			}
			ExternalSecretStashItems.AddOrSet(result, secretStashItemConfig);
			switch (result)
			{
			case SecretStashType.Materials:
				AdventureDataManager.Config.SecretStash.Materials.Add(secretStashItemConfig);
				break;
			case SecretStashType.OtherItems:
				AdventureDataManager.Config.SecretStash.OtherItems.Add(secretStashItemConfig);
				break;
			case SecretStashType.RandomItems:
				AdventureDataManager.Config.SecretStash.RandomItems.Add(secretStashItemConfig);
				break;
			case SecretStashType.Gamble:
				AdventureDataManager.Config.Gamble.GambleCosts.Add(secretStashItemConfig);
				break;
			case SecretStashType.Sale:
				AdventureDataManager.Config.TreasureMap.SaleItems.Add(secretStashItemConfig);
				break;
			}
			return RuntimeRegistry.Register(secretStashItemConfig);
		}
		catch
		{
			OnError?.Invoke("Failed to parse secret stash from external plugin");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateSecretStashItem(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<SecretStashItemConfig>(key, out var value))
		{
			return false;
		}
		try
		{
			SecretStashItemConfig secretStashItemConfig = JsonConvert.DeserializeObject<SecretStashItemConfig>(json);
			if (secretStashItemConfig == null)
			{
				return false;
			}
			value.CopyFieldsFrom(secretStashItemConfig);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse secret stash item from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static string GetItemTooltipData(ItemDrop.ItemData item, int qualityLevel, bool includeDetails, bool localize)
	{
		if (item == null)
		{
			return "";
		}
		try
		{
			return ItemTooltip.GetJson(item, (qualityLevel < 1) ? item.m_quality : qualityLevel, includeDetails, localize);
		}
		catch (Exception arg)
		{
			OnError?.Invoke($"GetItemTooltipData failed for {item.m_shared?.m_name}: {arg}");
			return "";
		}
	}

	[PublicAPI]
	public static bool SetTooltipOverride(string ownerId, bool overriding)
	{
		if (string.IsNullOrWhiteSpace(ownerId))
		{
			OnError?.Invoke("Failed to set tooltip override: owner id is empty");
			return false;
		}
		ItemTooltip.SetOverride(ownerId, overriding);
		return true;
	}

	[PublicAPI]
	public static bool IsTooltipOverridden()
	{
		return ItemTooltip.IsOverridden;
	}

	[PublicAPI]
	public static string GetItemTooltipWithoutEpicLoot(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride)
	{
		if (item == null)
		{
			return "";
		}
		return ItemTooltip.GetTextWithoutEpicLoot(item, (qualityLevel < 1) ? item.m_quality : qualityLevel, crafting, (worldLevel < 0f) ? ((float)item.m_worldLevel) : worldLevel, stackOverride);
	}

	[PublicAPI]
	public static bool AddTooltipEditor(string id, Func<ItemDrop.ItemData, string, string> editor)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			OnError?.Invoke("Failed to register tooltip editor: id is empty");
			return false;
		}
		if (editor == null)
		{
			OnError?.Invoke("Failed to register tooltip editor '" + id + "': callback is null");
			return false;
		}
		if (ItemTooltip.HasEditor(id))
		{
			OnError?.Invoke("Duplicate tooltip editor: " + id);
			return false;
		}
		ItemTooltip.AddEditor(id, editor);
		OnReload?.Invoke("Registered tooltip editor: " + id);
		return true;
	}

	[PublicAPI]
	public static bool RemoveTooltipEditor(string id)
	{
		if (id != null)
		{
			return ItemTooltip.RemoveEditor(id);
		}
		return false;
	}

	[PublicAPI]
	public static string AddTreasureMap(string json)
	{
		try
		{
			TreasureMapBiomeInfoConfig treasureMapBiomeInfoConfig = JsonConvert.DeserializeObject<TreasureMapBiomeInfoConfig>(json);
			if (treasureMapBiomeInfoConfig == null)
			{
				return null;
			}
			ExternalTreasureMaps.Add(treasureMapBiomeInfoConfig);
			AdventureDataManager.Config.TreasureMap.BiomeInfo.Add(treasureMapBiomeInfoConfig);
			AdventureDataManager.Config.TreasureMap.UpdateBiomeList();
			return RuntimeRegistry.Register(treasureMapBiomeInfoConfig);
		}
		catch
		{
			OnError?.Invoke("Failed to parse treasure map from external plugin");
			return null;
		}
	}

	[PublicAPI]
	public static bool UpdateTreasureMap(string key, string json)
	{
		if (!RuntimeRegistry.TryGetValue<TreasureMapBiomeInfoConfig>(key, out var value))
		{
			return false;
		}
		try
		{
			TreasureMapBiomeInfoConfig source = JsonConvert.DeserializeObject<TreasureMapBiomeInfoConfig>(json);
			value.CopyFieldsFrom(source);
			return true;
		}
		catch
		{
			OnError?.Invoke("Failed to parse treasure map from external plugin");
			return false;
		}
	}

	[PublicAPI]
	public static int GetApiVersion()
	{
		return 5;
	}

	[PublicAPI]
	public static string GetPluginVersion()
	{
		return EpicLoot.Version;
	}

	[PublicAPI]
	public static string GetPluginId()
	{
		return "randyknapp.mods.epicloot";
	}

	[PublicAPI]
	public static bool HasEndpoint(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		return EndpointNames.Contains(name);
	}

	[PublicAPI]
	public static List<string> GetEndpointNames()
	{
		return EndpointNames.ToList();
	}

	[PublicAPI]
	public static void SetVerboseLogging(bool enabled)
	{
		ShowLogs = enabled;
	}

	[PublicAPI]
	public static bool ApplyMagicItemBackground(GameObject slotRoot, GameObject equippedOverlay, ItemDrop.ItemData item, bool inventoryGrid)
	{
		if (slotRoot == null || equippedOverlay == null)
		{
			return false;
		}
		ItemBackgroundHelper.ApplyEquippedSprite(equippedOverlay, inventoryGrid);
		bool flag = item?.UseMagicBackground() ?? false;
		string text = (inventoryGrid ? ItemBackgroundHelper.GetMarkerColor(item) : null);
		bool isUnique = item?.IsUniqueItem() ?? false;
		if (!flag && text == null && slotRoot.transform.Find("magicItem") == null)
		{
			return true;
		}
		Image image = ItemBackgroundHelper.CreateAndGetMagicItemBackgroundImage(slotRoot, equippedOverlay, inventoryGrid);
		if (image == null)
		{
			return false;
		}
		image.enabled = flag;
		if (flag)
		{
			image.sprite = EpicLoot.GetMagicItemBgSprite();
			image.color = item.GetRarityColor();
		}
		if (!inventoryGrid)
		{
			return true;
		}
		Transform transform = slotRoot.transform.Find("setItem");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.enabled = text != null;
				if (text != null)
				{
					ItemBackgroundHelper.StyleMarker(component, text, isUnique);
				}
			}
		}
		ItemBackgroundHelper.UpdateUniqueEffects(slotRoot, isUnique);
		return true;
	}

	[PublicAPI]
	public static bool ApplyMagicItemBackgroundToIcon(GameObject iconObject, ItemDrop.ItemData item)
	{
		if (iconObject == null || iconObject.transform.parent == null)
		{
			return false;
		}
		Transform parent = iconObject.transform.parent;
		Transform transform = parent.Find("magicItemIconBG");
		bool flag = item?.UseMagicBackground() ?? false;
		if (!flag && transform == null)
		{
			return true;
		}
		Image component;
		if (transform == null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(iconObject, parent);
			gameObject.name = "magicItemIconBG";
			gameObject.SetActive(value: true);
			gameObject.transform.SetSiblingIndex(iconObject.transform.GetSiblingIndex());
			component = gameObject.GetComponent<Image>();
			if (component == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				return false;
			}
			component.raycastTarget = false;
		}
		else
		{
			component = transform.GetComponent<Image>();
			if (component == null)
			{
				return false;
			}
		}
		component.enabled = flag;
		if (flag)
		{
			component.sprite = EpicLoot.GetMagicItemBgSprite();
			component.color = item.GetRarityColor();
		}
		return true;
	}
}
