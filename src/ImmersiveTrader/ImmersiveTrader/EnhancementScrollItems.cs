using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class EnhancementScrollItems
{
	internal const string PrefabPrefix = "ImmersiveTrader_EnhancementScroll_";

	private const string AtlasResource = "ImmersiveTrader.Assets.EnhancementScrollInventoryIcons.png";

	private const int Cell = 128;

	private const string LaughIconResource = "ImmersiveTrader.Assets.ItAintFunny_Scroll.png";

	private static readonly string[] AtlasOrder = new string[17]
	{
		"embers", "frost", "storm", "venom", "spirit", "lumberjack", "miner", "burden", "vitality", "endurance",
		"focus", "craftsman", "wanderer", "pathfinder", "hunter", "rested", "nokidding"
	};

	internal static readonly string[] Enabled = AtlasOrder;

	private static Texture2D? atlas;

	private static bool atlasLoaded;

	private static readonly HashSet<string> Registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<ItemDrop.ItemData.SharedData, string> ByShared = new Dictionary<ItemDrop.ItemData.SharedData, string>();

	private static readonly Dictionary<string, string> ByName = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> EffectText = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["embers"] = Tr.N("+5-10 Fire damage on hit"),
		["frost"] = Tr.N("+5-10 Frost damage on hit"),
		["storm"] = Tr.N("+5-10 Lightning damage on hit"),
		["venom"] = Tr.N("+5-10 Poison damage on hit"),
		["spirit"] = Tr.N("+5-10 Spirit damage on hit"),
		["lumberjack"] = Tr.N("+20% Chop damage"),
		["miner"] = Tr.N("+20% Pickaxe damage"),
		["burden"] = Tr.N("+10% max carry weight"),
		["vitality"] = Tr.N("+10% max Health (scales with food)"),
		["endurance"] = Tr.N("+20% Stamina regen, -10% melee attack stamina"),
		["focus"] = Tr.N("+15% max Eitr (scales with food)"),
		["craftsman"] = Tr.N("-20% tool stamina"),
		["wanderer"] = Tr.N("-15% run stamina"),
		["pathfinder"] = Tr.N("-15% jump stamina"),
		["hunter"] = Tr.N("-10% bow stamina"),
		["rested"] = Tr.N("Rested: faster regeneration and skill gain")
	};

	internal static IEnumerable<string> RegisteredIds => Registered.Where((string id) => !WardScrolls.IsWard(id));

	internal static IEnumerable<string> RegisteredWardIds => Registered.Where(WardScrolls.IsWard);

	internal static string PrefabName(string id)
	{
		return "ImmersiveTrader_EnhancementScroll_" + id.ToLowerInvariant();
	}

	internal static bool IsRegistered(string id)
	{
		return Registered.Contains(id);
	}

	internal static void Register()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Coins");
		if (prefab == null)
		{
			Plugin.Log.LogError("Enhancement scrolls: base prefab Coins missing; skipping.");
			return;
		}
		string[] array = Enabled.Concat(WardScrolls.Ids).ToArray();
		string[] array2 = array;
		foreach (string text in array2)
		{
			try
			{
				RegisterOne(text, prefab);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError($"Enhancement scroll '{text}' registration failed: {arg}");
			}
		}
		Plugin.Log.LogDebug(string.Format("Enhancement scrolls registered: {0}/{1} ({2}).", Registered.Count, array.Length, string.Join(", ", Registered)));
	}

	private static void RegisterOne(string id, GameObject source)
	{
		id = id.ToLowerInvariant();
		StatusEffect statusEffect;
		if (id == "rested")
		{
			statusEffect = EnhancementStatusRegistry.RestedTemplate();
			if (statusEffect == null)
			{
				Plugin.Log.LogDebug("Scroll of Rested: native Rested resolves on use (not in ObjectDB at registration).");
			}
		}
		else
		{
			statusEffect = EnhancementStatusRegistry.Template(id);
			if (statusEffect == null)
			{
				Plugin.Log.LogError("Enhancement scroll '" + id + "': status effect not registered; skipping.");
				return;
			}
		}
		Sprite sprite = InventoryIcon(id) ?? FallbackIcon();
		if (sprite == null)
		{
			Plugin.Log.LogError("Enhancement scroll '" + id + "': no icon available; skipping.");
			return;
		}
		CustomItem customItem = new CustomItem(PrefabName(id), source);
		ItemDrop itemDrop = customItem.ItemDrop;
		if (itemDrop == null)
		{
			Plugin.Log.LogError("Enhancement scroll '" + id + "': clone has no ItemDrop; skipping.");
			return;
		}
		ItemDrop.ItemData.SharedData shared = itemDrop.m_itemData.m_shared;
		shared.m_icons = new Sprite[1] { sprite };
		shared.m_name = Tr.F("Scroll of {0}", EnhancementStatusRegistry.DisplayName(id));
		shared.m_description = Description(id);
		shared.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
		shared.m_consumeStatusEffect = statusEffect;
		shared.m_food = 0f;
		shared.m_foodStamina = 0f;
		shared.m_foodEitr = 0f;
		shared.m_foodBurnTime = 0f;
		shared.m_foodRegen = 0f;
		shared.m_maxStackSize = 10;
		shared.m_weight = 0.5f;
		shared.m_value = 0;
		shared.m_teleportable = true;
		shared.m_questItem = false;
		shared.m_equipStatusEffect = null;
		shared.m_setStatusEffect = null;
		itemDrop.m_itemData.m_variant = 0;
		ScrollWorldModel.Attach(customItem.ItemPrefab, id);
		if (!ItemManager.Instance.AddItem(customItem))
		{
			Plugin.Log.LogError("Enhancement scroll '" + id + "': ItemManager rejected the item.");
			return;
		}
		Registered.Add(id);
		ByShared[shared] = id;
		ByName[shared.m_name] = id;
	}

	private static string Description(string id)
	{
		if (!id.Equals("nokidding", StringComparison.OrdinalIgnoreCase))
		{
			if (!WardScrolls.IsWard(id))
			{
				return Tr.T("Enhancement scroll. Read it to call upon a blessing of the old gods.");
			}
			return Tr.T("Ward scroll. Read it to call upon the protection of the old gods.");
		}
		return Tr.T("There is nothing funny about this scroll.");
	}

	internal static string? IdFor(ItemDrop.ItemData? item)
	{
		ItemDrop.ItemData.SharedData sharedData = item?.m_shared;
		if (sharedData == null)
		{
			return null;
		}
		if (ByShared.TryGetValue(sharedData, out string value))
		{
			return value;
		}
		string text = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : null);
		if (text != null && text.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
		{
			string text2 = text.Substring("ImmersiveTrader_EnhancementScroll_".Length);
			int num = text2.IndexOf('(');
			if (num >= 0)
			{
				text2 = text2.Substring(0, num);
			}
			text2 = text2.Trim();
			if (Registered.Contains(text2))
			{
				return text2.ToLowerInvariant();
			}
		}
		if (sharedData.m_name == null || !ByName.TryGetValue(sharedData.m_name, out value))
		{
			return null;
		}
		return value;
	}

	internal static string ShopTooltip(string id)
	{
		return Description(id) + "\n\n" + TooltipLines(id);
	}

	internal static string TooltipLines(string id)
	{
		string text = EnhancementStatusRegistry.DisplayName(id);
		string text2 = (EffectText.TryGetValue(id, out string value) ? value : (WardScrolls.Get(id)?.Effect ?? text));
		string text3 = ((id == "rested" || id == "nokidding") ? "20" : "30");
		return Tr.F("Effect: <color=yellow>{0}</color>\nDuration: <color=yellow>{1} min</color>\nUse: <color=yellow>consumes 1 scroll</color>\nStacking: <color=yellow>reading again refreshes to {2} min, does not stack</color>", Tr.T(text2), text3, text3);
	}

	internal static Texture2D? Atlas()
	{
		if (!atlasLoaded)
		{
			atlas = LoadAtlas();
			atlasLoaded = true;
		}
		return atlas;
	}

	private static Sprite? InventoryIcon(string id)
	{
		if (id.Equals("nokidding", StringComparison.OrdinalIgnoreCase))
		{
			return LoadStandaloneIcon("ImmersiveTrader.Assets.ItAintFunny_Scroll.png", "ImmersiveTrader_ScrollIcon_nokidding");
		}
		WardScrolls.Ward ward = WardScrolls.Get(id);
		int num = Array.IndexOf(AtlasOrder, ward?.BaseArt ?? id);
		if (num < 0)
		{
			return null;
		}
		if (!atlasLoaded)
		{
			atlas = LoadAtlas();
			atlasLoaded = true;
		}
		if (ward != null)
		{
			return WardScrolls.WithShield(atlas, num, ward.Shield, "ImmersiveTrader_ScrollIcon_" + id, mipmaps: true, FilterMode.Trilinear, ward.Emblem);
		}
		if (atlas == null || atlas.width < (num + 1) * 128 || atlas.height < 128)
		{
			Plugin.Log.LogWarning("Enhancement scroll inventory atlas unavailable for '" + id + "'; using fallback icon.");
			return null;
		}
		Sprite sprite = Sprite.Create(atlas, new Rect(num * 128, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = "ImmersiveTrader_ScrollIcon_" + id;
		return sprite;
	}

	private static Sprite? LoadStandaloneIcon(string resource, string name)
	{
		return EmbeddedAssets.LoadSprite(resource, name, TextureWrapMode.Clamp, "Standalone scroll icon missing from DLL: " + resource, missingIsError: true);
	}

	private static Sprite? FallbackIcon()
	{
		Sprite parchment = ContractIconRegistry.Parchment;
		if (parchment != null)
		{
			return parchment;
		}
		Sprite[] array = PrefabManager.Instance.GetPrefab("Coins")?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_icons;
		if (array == null || array.Length == 0)
		{
			return null;
		}
		return array[0];
	}

	private static Texture2D? LoadAtlas()
	{
		return EmbeddedAssets.LoadTexture("ImmersiveTrader.Assets.EnhancementScrollInventoryIcons.png", mipmaps: true, FilterMode.Trilinear, TextureWrapMode.Clamp, "ImmersiveTrader_EnhancementScrollAtlas", "Enhancement scroll inventory atlas missing from DLL: ImmersiveTrader.Assets.EnhancementScrollInventoryIcons.png", missingIsError: true);
	}
}
