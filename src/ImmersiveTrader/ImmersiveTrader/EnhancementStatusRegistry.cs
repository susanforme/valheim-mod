using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal static class EnhancementStatusRegistry
{
	internal const float DefaultDuration = 1800f;

	private static readonly Dictionary<string, StatusEffect> Effects = new Dictionary<string, StatusEffect>(StringComparer.OrdinalIgnoreCase);

	private static Texture2D? IconAtlas;

	private static readonly Dictionary<string, int> IconIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		["embers"] = 0,
		["frost"] = 1,
		["storm"] = 2,
		["venom"] = 3,
		["spirit"] = 4,
		["lumberjack"] = 5,
		["miner"] = 6,
		["burden"] = 7,
		["vitality"] = 8,
		["endurance"] = 9,
		["focus"] = 10,
		["craftsman"] = 11,
		["wanderer"] = 12,
		["pathfinder"] = 13,
		["hunter"] = 14
	};

	internal static readonly string[] Ids = new string[17]
	{
		"embers", "frost", "storm", "venom", "spirit", "lumberjack", "miner", "burden", "vitality", "endurance",
		"focus", "craftsman", "wanderer", "pathfinder", "hunter", "rested", "nokidding"
	}.Concat(WardScrolls.Ids).ToArray();

	internal const float RestedDuration = 1200f;

	internal static bool RestedGrantedByEnhancement { get; private set; }

	internal static bool IsRegistered(string id)
	{
		return Effects.ContainsKey(id);
	}

	internal static void Register()
	{
		if (!(ObjectDB.instance == null))
		{
			AddDamage("embers", Tr.T("+5-10 Fire per hit"), SE_EnhancementDamage.Kind.Fire);
			AddDamage("frost", Tr.T("+5-10 Frost per hit"), SE_EnhancementDamage.Kind.Frost);
			AddDamage("storm", Tr.T("+5-10 Lightning per hit"), SE_EnhancementDamage.Kind.Lightning);
			AddDamage("venom", Tr.T("+5-10 Poison per hit"), SE_EnhancementDamage.Kind.Poison);
			AddDamage("spirit", Tr.T("+5-10 Spirit per hit"), SE_EnhancementDamage.Kind.Spirit);
			AddDamage("lumberjack", Tr.T("+20% Chop"), SE_EnhancementDamage.Kind.Chop);
			AddDamage("miner", Tr.T("+20% Pickaxe"), SE_EnhancementDamage.Kind.Pickaxe);
			AddStats("burden", Tr.T("+10% max carry weight")).m_addMaxCarryWeight = 0f;
			AddStats("vitality", Tr.T("+10% max health"));
			AddStats("endurance", Tr.T("+20% stamina regeneration; -10% stamina for melee attacks")).m_staminaRegenMultiplier = 1.2f;
			AddStats("focus", Tr.T("+15% max Eitr"));
			AddStats("craftsman", Tr.T("-20% stamina when using tools")).m_homeItemStaminaUseModifier = -0.2f;
			AddStats("wanderer", Tr.T("-15% stamina while running")).m_runStaminaDrainModifier = -0.15f;
			AddStats("pathfinder", Tr.T("-15% stamina when jumping")).m_jumpStaminaUseModifier = -0.15f;
			AddStats("hunter", Tr.T("-10% stamina when using a bow"));
			StatusEffect statusEffect = Add("nokidding", "");
			statusEffect.m_ttl = 1200f;
			statusEffect.m_icon = LoadStandaloneIcon("ImmersiveTrader.Assets.ItAintFunny_Status.png", "ImmersiveTrader_StatusIcon_nokidding");
			WardScrolls.Ward[] all = WardScrolls.All;
			for (int i = 0; i < all.Length; i++)
			{
				AddWard(all[i]);
			}
		}
	}

	private static void AddWard(WardScrolls.Ward ward)
	{
		SE_EnhancementWard sE_EnhancementWard = ScriptableObject.CreateInstance<SE_EnhancementWard>();
		sE_EnhancementWard.WardKind = ward.Kind;
		Setup(sE_EnhancementWard, ward.Id, "");
		int value;
		if (ward.Emblem != WardScrolls.Weapon.None)
		{
			sE_EnhancementWard.m_icon = WardScrolls.HudWeapon(ward.Emblem, ward.Shield, "ImmersiveTrader_StatusIcon_" + ward.Id);
		}
		else if (IconIndex.TryGetValue(ward.BaseArt, out value))
		{
			if ((object)IconAtlas == null)
			{
				IconAtlas = LoadTexture("ImmersiveTrader.Assets.EnhancementStatusIcons.png");
			}
			sE_EnhancementWard.m_icon = WardScrolls.WithShield(IconAtlas, value, ward.Shield, "ImmersiveTrader_StatusIcon_" + ward.Id, mipmaps: false, FilterMode.Bilinear) ?? LoadIcon(ward.BaseArt);
		}
		ObjectDB.instance.m_StatusEffects.Add(sE_EnhancementWard);
		Effects[ward.Id] = sE_EnhancementWard;
	}

	private static SE_EnhancementDamage AddDamage(string id, string tooltip, SE_EnhancementDamage.Kind kind)
	{
		SE_EnhancementDamage sE_EnhancementDamage = ScriptableObject.CreateInstance<SE_EnhancementDamage>();
		sE_EnhancementDamage.DamageKind = kind;
		Setup(sE_EnhancementDamage, id, tooltip);
		ObjectDB.instance.m_StatusEffects.Add(sE_EnhancementDamage);
		Effects[id] = sE_EnhancementDamage;
		return sE_EnhancementDamage;
	}

	private static StatusEffect Add(string id, string tooltip)
	{
		StatusEffect statusEffect = ScriptableObject.CreateInstance<StatusEffect>();
		Setup(statusEffect, id, tooltip);
		ObjectDB.instance.m_StatusEffects.Add(statusEffect);
		Effects[id] = statusEffect;
		return statusEffect;
	}

	private static SE_Stats AddStats(string id, string tooltip)
	{
		SE_Stats sE_Stats = ScriptableObject.CreateInstance<SE_Stats>();
		Setup(sE_Stats, id, tooltip);
		ObjectDB.instance.m_StatusEffects.Add(sE_Stats);
		Effects[id] = sE_Stats;
		return sE_Stats;
	}

	private static void Setup(StatusEffect se, string id, string tooltip)
	{
		se.name = "ImmersiveTrader_" + id;
		se.m_name = DisplayName(id);
		se.m_tooltip = "";
		se.m_icon = LoadIcon(id);
		se.m_ttl = 1800f;
		se.m_flashIcon = false;
		se.m_cooldownIcon = false;
	}

	internal static bool Apply(Player player, string id, float seconds, out string message)
	{
		id = id.ToLowerInvariant();
		if (TryRefresh(player, id))
		{
			if (id != "rested" && seconds > 0f)
			{
				SetRemaining(player, id, seconds);
			}
			message = Tr.F("{0} refreshed.", DisplayName(id));
			return true;
		}
		if (id == "rested")
		{
			StatusEffect statusEffect = RestedTemplate();
			if (statusEffect == null)
			{
				message = Tr.T("Vanilla Rested status was not found.");
				return false;
			}
			StatusEffect statusEffect2 = player.GetSEMan().AddStatusEffect(statusEffect, resetTime: true, 0, 0f, -1);
			if (statusEffect2 == null)
			{
				message = Tr.T("Could not apply Rested.");
				return false;
			}
			statusEffect2.m_ttl = 1200f;
			EnhancementStatusTime.Reset(statusEffect2);
			RestedGrantedByEnhancement = true;
			message = Tr.T("Rested applied for 20 minutes.");
			return true;
		}
		if (!Effects.TryGetValue(id, out StatusEffect value))
		{
			message = Tr.T("Unknown buff. Use: it buff list");
			return false;
		}
		StatusEffect statusEffect3 = player.GetSEMan().AddStatusEffect(value, resetTime: true, 0, 0f, -1);
		if (statusEffect3 == null)
		{
			message = Tr.T("Could not apply buff.");
			return false;
		}
		statusEffect3.m_ttl = ((seconds > 0f) ? seconds : 1800f);
		EnhancementStatusTime.Reset(statusEffect3);
		message = Tr.F("{0} applied for {1} seconds.", DisplayName(id), Mathf.RoundToInt(statusEffect3.m_ttl));
		return true;
	}

	internal static void Clear(Player player)
	{
		if (RestedGrantedByEnhancement)
		{
			player.GetSEMan().RemoveStatusEffect("Rested".GetStableHashCode(), quiet: true);
		}
		RestedGrantedByEnhancement = false;
		string[] ids = Ids;
		foreach (string text in ids)
		{
			if (!(text == "rested") && Effects.TryGetValue(text, out StatusEffect value))
			{
				player.GetSEMan().RemoveStatusEffect(value.NameHash(), quiet: true);
			}
		}
	}

	internal static StatusEffect? RestedTemplate()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null)
		{
			return null;
		}
		StatusEffect statusEffect = instance.GetStatusEffect("Rested".GetStableHashCode());
		if (statusEffect != null)
		{
			return statusEffect;
		}
		foreach (StatusEffect statusEffect2 in instance.m_StatusEffects)
		{
			if (statusEffect2 != null && (statusEffect2 is SE_Rested || string.Equals(statusEffect2.name, "Rested", StringComparison.OrdinalIgnoreCase)))
			{
				return statusEffect2;
			}
		}
		return null;
	}

	internal static bool TryRefresh(Player player, string id)
	{
		StatusEffect statusEffect = (id.Equals("rested", StringComparison.OrdinalIgnoreCase) ? RestedTemplate() : Template(id));
		if (statusEffect == null)
		{
			return false;
		}
		StatusEffect statusEffect2 = player.GetSEMan().GetStatusEffect(statusEffect.NameHash());
		if (statusEffect2 == null)
		{
			return false;
		}
		statusEffect2.m_ttl = ((id.Equals("rested", StringComparison.OrdinalIgnoreCase) || id.Equals("nokidding", StringComparison.OrdinalIgnoreCase)) ? 1200f : 1800f);
		EnhancementStatusTime.Reset(statusEffect2);
		if (id.Equals("rested", StringComparison.OrdinalIgnoreCase))
		{
			RestedGrantedByEnhancement = true;
		}
		return true;
	}

	internal static bool Has(Character character, string id)
	{
		if (Effects.TryGetValue(id, out StatusEffect value))
		{
			return character.GetSEMan().HaveStatusEffect(value.NameHash());
		}
		return false;
	}

	internal static StatusEffect? Template(string id)
	{
		if (!Effects.TryGetValue(id, out StatusEffect value))
		{
			return null;
		}
		return value;
	}

	private static Sprite? LoadIcon(string id)
	{
		if (!IconIndex.TryGetValue(id, out var value))
		{
			return null;
		}
		if ((object)IconAtlas == null)
		{
			IconAtlas = LoadTexture("ImmersiveTrader.Assets.EnhancementStatusIcons.png");
		}
		if (IconAtlas == null || IconAtlas.width < (value + 1) * 128 || IconAtlas.height < 128)
		{
			return null;
		}
		Sprite sprite = Sprite.Create(IconAtlas, new Rect(value * 128, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = "ImmersiveTrader_StatusIcon_" + id;
		return sprite;
	}

	private static Sprite? LoadStandaloneIcon(string resource, string name)
	{
		Texture2D texture2D = LoadTexture(resource);
		if (texture2D == null)
		{
			return null;
		}
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		sprite.name = name;
		return sprite;
	}

	private static Texture2D? LoadTexture(string resource)
	{
		return EmbeddedAssets.LoadTexture(resource, mipmaps: false, FilterMode.Bilinear, null, null, "Enhancement status icon atlas missing.");
	}

	internal static void SetRemaining(Player player, string id, float seconds)
	{
		if (id.Equals("rested", StringComparison.OrdinalIgnoreCase))
		{
			StatusEffect statusEffect = RestedTemplate();
			StatusEffect statusEffect2 = ((statusEffect == null) ? null : player.GetSEMan().GetStatusEffect(statusEffect));
			if (statusEffect2 != null)
			{
				statusEffect2.m_ttl = seconds;
				EnhancementStatusTime.Reset(statusEffect2);
			}
		}
		else
		{
			StatusEffect statusEffect3 = Template(id);
			StatusEffect statusEffect4 = ((statusEffect3 == null) ? null : player.GetSEMan().GetStatusEffect(statusEffect3));
			if (statusEffect4 != null)
			{
				statusEffect4.m_ttl = seconds;
				EnhancementStatusTime.Reset(statusEffect4);
			}
		}
	}

	internal static void MarkRestedEnhancement(bool value)
	{
		RestedGrantedByEnhancement = value;
	}

	internal static string DisplayName(string id)
	{
		if (!id.Equals("nokidding", StringComparison.OrdinalIgnoreCase))
		{
			WardScrolls.Ward ward = WardScrolls.Get(id);
			if ((object)ward == null)
			{
				return Tr.T(char.ToUpperInvariant(id[0]) + id.Substring(1));
			}
			return Tr.T(ward.Name);
		}
		return Tr.T("It ain't funny");
	}
}
