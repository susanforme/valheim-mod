using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode.ItemKit;

namespace ImmersiveTrader.Armor;

internal static class SetPerks
{
	private sealed class Perk
	{
		public string Key;

		public string Set;

		public string[] Ids;

		public float Armor;

		public float[] Weight;

		public EffectDef Effect;

		public bool Mage;

		public bool NoMovementPenalty;
	}

	private static readonly Perk[] All = new Perk[11]
	{
		Light("BlackForest", "Black Forest", new string[3] { "IT_BlackForestHood", "IT_BlackForestJerkin", "IT_BlackForestLegs" }, 7f, new float[3] { 2.4f, 8f, 8f }, 3f, 3f, 0f, 2f, 0.02f, 0.03f),
		Light("SwampLight", "Swamp Light", new string[3] { "IT_SwampLightHood", "IT_SwampLightJerkin", "IT_SwampLightLegs" }, 9f, new float[3] { 2.4f, 12f, 12f }, 6f, 6f, 0f, 4f, 0.04f, 0.06f),
		Light("MountainFur", "Mountain Fur", new string[3] { "IT_MountainFurHelm", "IT_MountainFurJerkin", "IT_MountainFurLegs" }, 11f, new float[3] { 2.4f, 12f, 12f }, 9f, 9f, 0f, 6f, 0.06f, 0.09f),
		Light("HornedFrostguard", "Horned Frostguard", new string[3] { "IT_HornedFrostguardHelmet", "IT_HornedFrostguardChest", "IT_HornedFrostguardLegs" }, 16f, new float[3] { 2.4f, 8f, 8f }, 12f, 12f, 0f, 8f, 0.08f, 0.12f),
		Light("AmethystShadowplate", "Amethyst Shadowplate", new string[3] { "IT_AmethystShadowplateHelmet", "IT_AmethystShadowplateChest", "IT_AmethystShadowplateLegs" }, 24f, new float[3] { 2.4f, 8f, 8f }, 15f, 15f, 15f, 10f, 0.1f, 0.15f),
		Light("AshlandsEmber", "Ashlands Ember", new string[3] { "IT_AshlandsDrakeHelm", "IT_AshlandsEmberJerkin", "IT_AshlandsEmberLegs" }, 29f, new float[3] { 2.4f, 8f, 8f }, 18f, 18f, 15f, 12f, 0.1f, 0.15f),
		Mage("NomadMage", "Nomad Mage", new string[3] { "NomadMageHood", "NomadMageChest", "NomadMageLegs" }, 14f, new float[3] { 1.5f, 5f, 5f }, 0.15f),
		Mage("VioletRaven", "Violet Raven", new string[3] { "VioletRavenHat", "VioletRavenChest", "VioletRavenLegs" }, 22f, new float[3] { 1.5f, 5f, 5f }, 0.2f),
		Mage("Emberbone", "Emberbone", new string[3] { "EmberboneHelmet", "EmberboneChest", "EmberboneLegs" }, 27f, new float[3] { 1.5f, 5f, 5f }, 0.25f),
		Mage("FrostboundWanderer", "Frostbound Wanderer", new string[3] { "TDG_FrostboundWandererHelmet", "TDG_FrostboundWandererChest", "TDG_FrostboundWandererLegs" }, 9f, new float[3] { 1.5f, 7.5f, 7.5f }, 0.1f),
		Fisherman("Fisherman", "Fisherman", new string[3] { "TDG_FisherHelmet", "TDG_FisherChest", "TDG_FisherLegs" }, 8f, new float[3] { 1.5f, 5f, 5f }, 30f, 0.1f)
	};

	private static Perk Light(string key, string set, string[] ids, float armor, float[] weight, float sneak, float bows, float crossbows, float run, float staminaRegen, float lessStamina)
	{
		EffectDef effectDef = new EffectDef
		{
			Name = set + " set",
			StaminaRegen = staminaRegen,
			JumpStamina = 0f - lessStamina,
			AttackStamina = 0f - lessStamina
		};
		effectDef.Skills["Sneak"] = sneak;
		effectDef.Skills["Bows"] = bows;
		if (crossbows > 0f)
		{
			effectDef.Skills["Crossbows"] = crossbows;
		}
		effectDef.Skills["Run"] = run;
		effectDef.Resist["Pierce"] = "SlightlyWeak";
		return new Perk
		{
			Key = key,
			Set = set,
			Ids = ids,
			Armor = armor,
			Weight = weight,
			Effect = effectDef
		};
	}

	private static Perk Mage(string key, string set, string[] ids, float armor, float[] weight, float eitrRegen)
	{
		EffectDef effectDef = new EffectDef
		{
			Name = set + " set",
			EitrRegen = eitrRegen,
			RunStamina = -0.1f,
			JumpStamina = -0.05f
		};
		effectDef.Resist["Pierce"] = "Weak";
		return new Perk
		{
			Key = key,
			Set = set,
			Ids = ids,
			Armor = armor,
			Weight = weight,
			Effect = effectDef,
			Mage = true
		};
	}

	private static Perk Fisherman(string key, string set, string[] ids, float armor, float[] weight, float fishing, float staminaRegen)
	{
		EffectDef effectDef = new EffectDef
		{
			Name = set + " set",
			StaminaRegen = staminaRegen
		};
		effectDef.Skills["Fishing"] = fishing;
		return new Perk
		{
			Key = key,
			Set = set,
			Ids = ids,
			Armor = armor,
			Weight = weight,
			Effect = effectDef,
			NoMovementPenalty = true
		};
	}

	internal static bool Apply(ItemDrop.ItemData.SharedData shared, string id)
	{
		Perk[] all = All;
		foreach (Perk perk in all)
		{
			int num = Array.IndexOf(perk.Ids, id);
			if (num < 0)
			{
				continue;
			}
			shared.m_armor = perk.Armor;
			shared.m_weight = perk.Weight[num];
			if (perk.Mage)
			{
				shared.m_eitrRegenModifier = 0f;
			}
			if (perk.NoMovementPenalty)
			{
				shared.m_movementModifier = 0f;
			}
			if (id == "IT_MountainFurJerkin")
			{
				if (shared.m_damageModifiers == null)
				{
					shared.m_damageModifiers = new List<HitData.DamageModPair>();
				}
				shared.m_damageModifiers.RemoveAll((HitData.DamageModPair m) => m.m_type == HitData.DamageType.Frost);
				shared.m_damageModifiers.Add(new HitData.DamageModPair
				{
					m_type = HitData.DamageType.Frost,
					m_modifier = HitData.DamageModifier.Resistant
				});
			}
			shared.m_setName = perk.Set;
			shared.m_setSize = perk.Ids.Length;
			shared.m_setStatusEffect = Effects.Get("IT_SetEffect_" + perk.Key, perk.Effect, (shared.m_icons != null) ? shared.m_icons.FirstOrDefault() : null);
			return true;
		}
		return false;
	}
}
