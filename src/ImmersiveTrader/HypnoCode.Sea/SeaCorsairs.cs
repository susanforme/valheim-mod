using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaCorsairs
{
	internal const int MaxTier = 7;

	private static readonly float[] HpMul = new float[7] { 0f, 0f, 0f, 1f, 1.5f, 2f, 2.6f };

	private static readonly float[] DmgMul = new float[7] { 0f, 0f, 0f, 1f, 1.4f, 1.9f, 2.5f };

	private static readonly float[] CoinMul = new float[7] { 0f, 0f, 0f, 1f, 1.6f, 2.4f, 3.4f };

	internal static readonly float[] CaptainHealth = new float[8] { 0f, 190f, 390f, 590f, 790f, 990f, 1290f, 1590f };

	private static readonly float[] RaiderBase = new float[8] { 0f, 0f, 33f, 47.4f, 70.9f, 90.4f, 113.8f, 138f };

	private static readonly float[] CaptainBase = new float[8] { 0f, 0f, 41.4f, 56.7f, 80.4f, 96.6f, 113.8f, 138f };

	private static readonly float[] BossBase = new float[8] { 0f, 0f, 49f, 67.1f, 95.1f, 114.3f, 134.7f, 159f };

	private static readonly Dictionary<int, string[]> LightSets = new Dictionary<int, string[]>
	{
		{
			2,
			new string[3] { "TD_BlackForestHood", "TD_BlackForestJerkin", "TD_BlackForestLegs" }
		},
		{
			3,
			new string[3] { "TD_SwampLightHood", "TD_SwampLightJerkin", "TD_SwampLightLegs" }
		},
		{
			4,
			new string[3] { "TD_MountainFurHelm", "TD_MountainFurJerkin", "TD_MountainFurLegs" }
		},
		{
			5,
			new string[3] { "TD_PlainsStuddedHelm", "TD_PlainsStuddedJerkin", "TD_PlainsStuddedLegs" }
		},
		{
			6,
			new string[3] { "TD_MistlandsScaleHelm", "TD_MistlandsScaleJerkin", "TD_MistlandsScaleLegs" }
		},
		{
			7,
			new string[3] { "IT_AshlandsDrakeHelm", "IT_AshlandsEmberJerkin", "IT_AshlandsEmberLegs" }
		}
	};

	private static readonly Dictionary<int, string[]> HeavySets = new Dictionary<int, string[]>
	{
		{
			2,
			new string[3] { "TDG_WhiteBronzeHelmet", "TDG_WhiteBronzeChest", "TDG_WhiteBronzeLegs" }
		},
		{
			3,
			new string[3] { "TDG_IronSentinelHelmet", "TDG_IronSentinelChest", "TDG_IronSentinelLegs" }
		},
		{
			4,
			new string[3] { "TDG_FrostboundWarlordHelmet", "TDG_FrostboundWarlordChest", "TDG_FrostboundWarlordLegs" }
		},
		{
			5,
			new string[3] { "TDG_EmeraldWarlordHelmet", "TDG_EmeraldWarlordChest", "TDG_EmeraldWarlordLegs" }
		},
		{
			6,
			new string[3] { "TDG_VoidforgedWarlordHelmet", "TDG_VoidforgedWarlordChest", "TDG_VoidforgedWarlordLegs" }
		},
		{
			7,
			new string[3] { "IT_MoltenWarlordHelmet", "IT_MoltenWarlordChest", "IT_MoltenWarlordLegs" }
		}
	};

	private static readonly Dictionary<int, string[]> MagicSets = new Dictionary<int, string[]>
	{
		{
			4,
			new string[3] { "TDG_FrostboundWandererHelmet", "TDG_FrostboundWandererChest", "TDG_FrostboundWandererLegs" }
		},
		{
			5,
			new string[3] { "NomadMageHood", "NomadMageChest", "NomadMageLegs" }
		},
		{
			6,
			new string[3] { "VioletRavenHat", "VioletRavenChest", "VioletRavenLegs" }
		},
		{
			7,
			new string[3] { "IT_EmberboneHelmet", "IT_EmberboneChest", "IT_EmberboneLegs" }
		}
	};

	internal static readonly Dictionary<string, CorsairDef> Defs = new Dictionary<string, CorsairDef>();

	internal static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

	private const string Group = "sea_corsairs";

	internal static string PickRanged(int tier)
	{
		tier = Mathf.Clamp(tier, 1, 7);
		bool flag = false;
		bool flag2 = false;
		List<string> list = new List<string>();
		foreach (CorsairDef value in Defs.Values)
		{
			if (value.Tier != tier)
			{
				continue;
			}
			if (value.Role == CorsairRole.Mage && ReachesFromAShip(value))
			{
				list.Add(value.Id);
			}
			if (value.Role != CorsairRole.Archer)
			{
				continue;
			}
			string[] array = value.Weapons ?? new string[1] { value.WeaponSource };
			foreach (string text in array)
			{
				if (text != null && text.StartsWith("Crossbow", StringComparison.Ordinal))
				{
					flag2 = true;
				}
				else
				{
					flag = true;
				}
			}
		}
		int num = (flag ? 1 : 0) + (flag2 ? 1 : 0);
		if (list.Count <= 0 || UnityEngine.Random.Range(0, num + 1) != num)
		{
			return Pick(tier, CorsairRole.Archer);
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	private static bool ReachesFromAShip(CorsairDef mage)
	{
		if (mage.Tier == 7)
		{
			return true;
		}
		string[] array = mage.Weapons ?? new string[1] { mage.WeaponSource };
		for (int i = 0; i < array.Length; i++)
		{
			if (SeaWeapons.Of(array[i]).Reach <= 12f)
			{
				return false;
			}
		}
		return true;
	}

	private static void Kit(int tier, CorsairRole role, string variant, string name, string[] weapons, string chest, string legs, string helmet, string cape, string[] shields, float hpFactor = 1f, float dmgFactor = 1f)
	{
		float num;
		float oldBase;
		float speed;
		float num2;
		switch (role)
		{
		case CorsairRole.Archer:
			num = 240f;
			oldBase = 42f;
			speed = 4.8f;
			num2 = 32f;
			break;
		case CorsairRole.Captain:
			num = 1000f;
			oldBase = 74f;
			speed = 5.2f;
			num2 = 160f;
			break;
		case CorsairRole.Axeman:
			num = 370f;
			oldBase = 62f;
			speed = 5.1f;
			num2 = 44f;
			break;
		case CorsairRole.Brute:
			num = 520f;
			oldBase = 100f;
			speed = 4.8f;
			num2 = 60f;
			break;
		case CorsairRole.Mage:
			num = 200f;
			oldBase = 50f;
			speed = 4.6f;
			num2 = 36f;
			break;
		case CorsairRole.Boss:
			num = 2000f;
			oldBase = 92.5f;
			speed = 5f;
			num2 = 400f;
			break;
		default:
			num = 330f;
			oldBase = 56f;
			speed = 5f;
			num2 = 40f;
			break;
		}
		string[] loot;
		if (tier < 4)
		{
			loot = ((role != CorsairRole.Captain && role != CorsairRole.Boss) ? new string[1] { "Ruby" } : new string[2] { "Ruby", "AmberPearl" });
		}
		else
		{
			loot = ((role != CorsairRole.Captain && role != CorsairRole.Boss) ? new string[2] { "Ruby", "SilverNecklace" } : new string[3] { "Ruby", "SilverNecklace", "AmberPearl" });
		}
		string text = SeaNames.Corsair(tier, role, variant);
		Defs[text] = new CorsairDef
		{
			Id = text,
			Name = name,
			Tier = tier,
			Role = role,
			Variant = (variant ?? ""),
			Health = role switch
			{
				CorsairRole.Captain => CaptainHealth[tier],
				CorsairRole.Boss => (new float[8] { 0f, 0f, 0f, 830f, 1150f, 1520f, 1990f, 2490f })[tier],
				_ => num * SeaTiers.Of(tier).Hp,
			} * hpFactor,
			Damage = HitBase(tier, role, oldBase) * dmgFactor,
			Speed = speed,
			WeaponSource = ((role == CorsairRole.Archer && weapons != null && weapons.Length != 0) ? weapons[0] : "kit"),
			Weapons = weapons,
			Chest = chest,
			Legs = legs,
			Helmet = helmet,
			Cape = cape,
			Shields = shields,
			Scale = 1f,
			Coins = Mathf.RoundToInt(num2 * SeaTiers.Of(tier).Coin),
			Loot = loot,
			LootChance = ((role == CorsairRole.Captain || role == CorsairRole.Boss) ? 1f : 0.4f),
			Core = ((role == CorsairRole.Boss) ? (new string[8] { "", "", "", "IT_SwampCore", "IT_MountainsCore", "IT_PlainsCore", "IT_MistlandsCore", "IT_AshlandsCore" })[tier] : null)
		};
	}

	private static float HitBase(int tier, CorsairRole role, float oldBase)
	{
		tier = Mathf.Clamp(tier, 2, 7);
		return role switch
		{
			CorsairRole.Captain => CaptainBase[tier],
			CorsairRole.Boss => BossBase[tier],
			_ => RaiderBase[tier] * oldBase / 56f,
		};
	}

	private static void SetVariant(int tier, CorsairRole role, string variant, string helmet, string chest, string legs, string from = "")
	{
		if (Defs.TryGetValue(SeaNames.Corsair(tier, role, from), out var value))
		{
			string text = SeaNames.Corsair(tier, role, variant);
			Defs[text] = new CorsairDef
			{
				Id = text,
				Name = value.Name,
				Variant = variant,
				Weapons = value.Weapons,
				Shields = value.Shields,
				Scale = value.Scale,
				Tier = tier,
				Role = role,
				Health = value.Health,
				Damage = value.Damage,
				Speed = value.Speed,
				WeaponSource = value.WeaponSource,
				Chest = chest,
				Legs = legs,
				Helmet = helmet,
				Cape = value.Cape,
				Shield = value.Shield,
				Coins = value.Coins,
				Loot = value.Loot,
				LootChance = value.LootChance,
				Core = value.Core
			};
		}
	}

	internal static List<string> SetPieces(int tier)
	{
		List<string> list = new List<string>();
		Dictionary<int, string[]>[] array = new Dictionary<int, string[]>[3] { LightSets, HeavySets, MagicSets };
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].TryGetValue(tier, out var value))
			{
				list.AddRange(value);
			}
		}
		return list;
	}

	private static Humanoid.ItemSet[] BossSets(ZNetScene scene, CorsairDef def)
	{
		List<Humanoid.ItemSet> list = new List<Humanoid.ItemSet>();
		Dictionary<int, string[]>[] array = new Dictionary<int, string[]>[2] { LightSets, HeavySets };
		foreach (Dictionary<int, string[]> dictionary in array)
		{
			if ((def.Variant == "Light" && dictionary != LightSets) || (def.Variant == "Heavy" && dictionary != HeavySets) || !dictionary.TryGetValue(def.Tier, out var value))
			{
				continue;
			}
			List<GameObject> list2 = new List<GameObject>();
			string[] array2 = value;
			foreach (string text in array2)
			{
				GameObject prefab = scene.GetPrefab(Host.ItemId(text));
				if (prefab != null && prefab.GetComponent<ItemDrop>() != null)
				{
					list2.Add(prefab);
				}
				else
				{
					SeaLog.Warn(def.Id + ": the item " + text + " is not in the game.");
				}
			}
			if (list2.Count == value.Length)
			{
				list.Add(new Humanoid.ItemSet
				{
					m_name = value[0],
					m_items = list2.ToArray()
				});
			}
		}
		return list.ToArray();
	}

	private static void DefineSets()
	{
		for (int i = 2; i <= 6; i++)
		{
			string[] array = LightSets[i];
			string[] array2 = HeavySets[i];
			SetVariant(i, CorsairRole.Raider, "Light", array[0], array[1], array[2]);
			SetVariant(i, CorsairRole.Raider, "Heavy", array2[0], array2[1], array2[2]);
			SetVariant(i, CorsairRole.Archer, "Light", array[0], array[1], array[2]);
		}
		Kit(4, CorsairRole.Mage, "Rime", Host.N("Rime Mage Corsair"), W("TD_RimeclawPaws"), "TDG_FrostboundWandererChest", "TDG_FrostboundWandererLegs", "TDG_FrostboundWandererHelmet", "CapeWolf", null);
		Kit(5, CorsairRole.Mage, "Storm", Host.N("Storm Mage Corsair"), W("TD_BjornStormchain"), "NomadMageChest", "NomadMageLegs", "NomadMageHood", "CapeLinen", null);
		SetVariant(6, CorsairRole.Mage, "Raven", "VioletRavenHat", "VioletRavenChest", "VioletRavenLegs");
		SetVariant(6, CorsairRole.Mage, "FrostRaven", "VioletRavenHat", "VioletRavenChest", "VioletRavenLegs", "Frost");
	}

	private static string[] W(params string[] weapons)
	{
		return weapons;
	}

	private static void DefineKits()
	{
		string[] weapons = W("SwordIron", "AxeIron", "MaceIron", "SpearElderbark", "AtgeirIron");
		string[] weapons2 = W("SwordIron", "AxeIron", "MaceIron", "SpearElderbark", "AtgeirIron", "SledgeIron");
		string[] shields = W("ShieldBanded", "ShieldIronBuckler", "ShieldIronTower");
		string[] weapons3 = W("BowHuntsman");
		Kit(3, CorsairRole.Raider, "", Host.N("Corsair Raider"), weapons, "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeTrollHide", shields);
		Kit(3, CorsairRole.Archer, "", Host.N("Corsair Archer"), weapons3, "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeTrollHide", null);
		Kit(3, CorsairRole.Captain, "", Host.N("Corsair Captain"), weapons, "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeTrollHide", shields);
		Kit(3, CorsairRole.Archer, "Root", Host.N("Corsair Root Archer"), weapons3, "ArmorRootChest", "ArmorRootLegs", "HelmetRoot", "CapeTrollHide", null);
		Kit(3, CorsairRole.Boss, "", Host.N("Bog Warlord"), weapons2, "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeTrollHide", shields);
		string[] weapons4 = W("SwordSilver", "KnifeSilver", "SpearWolfFang");
		string[] shields2 = W("ShieldSilver", "ShieldSerpentscale");
		string[] weapons5 = W("BowDraugrFang");
		Kit(4, CorsairRole.Raider, "", Host.N("Corsair Raider"), weapons4, "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf", shields2);
		Kit(4, CorsairRole.Archer, "", Host.N("Corsair Archer"), weapons5, "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf", null);
		Kit(4, CorsairRole.Captain, "", Host.N("Corsair Captain"), weapons4, "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf", shields2);
		Kit(4, CorsairRole.Brute, "Fenris", Host.N("Corsair Brute"), W("FistFenrirClaw"), "ArmorFenringChest", "ArmorFenringLegs", "HelmetFenring", "CapeWolf", null);
		Kit(4, CorsairRole.Boss, "", Host.N("Frost Warlord"), weapons4, "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf", shields2);
		string[] weapons6 = W("SwordBlackmetal", "AxeBlackMetal", "MaceNeedle", "KnifeBlackMetal", "AtgeirBlackmetal");
		string[] shields3 = W("ShieldBlackmetal", "ShieldBlackmetalTower");
		Kit(5, CorsairRole.Raider, "", Host.N("Corsair Raider"), weapons6, "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen", shields3);
		Kit(5, CorsairRole.Archer, "", Host.N("Corsair Archer"), weapons5, "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen", null);
		Kit(5, CorsairRole.Captain, "", Host.N("Corsair Captain"), weapons6, "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen", shields3);
		Kit(5, CorsairRole.Archer, "Lox", Host.N("Corsair Lox Archer"), weapons5, "ArmorLoxChest", "ArmorLoxLegs", "HelmetLox", "CapeLox", null);
		Kit(5, CorsairRole.Brute, "Vilebone", Host.N("Corsair Brute"), W("FistBjornUndeadClaw"), "ArmorBerserkerUndeadChest", "ArmorBerserkerUndeadLegs", "HelmetBerserkerUndead", "CapeLinen", null);
		Kit(5, CorsairRole.Boss, "", Host.N("Plains Warlord"), weapons6, "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen", shields3);
		string[] weapons7 = W("SwordMistwalker", "AxeJotunBane", "SpearCarapace", "THSwordKrom", "AtgeirHimminAfl", "KnifeSkollAndHati");
		string[] shields4 = W("ShieldCarapace", "ShieldCarapaceBuckler");
		Kit(6, CorsairRole.Raider, "", Host.N("Corsair Raider"), weapons7, "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather", shields4);
		Kit(6, CorsairRole.Archer, "", Host.N("Corsair Archer"), W("BowSpineSnap", "CrossbowArbalest"), "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather", null);
		Kit(6, CorsairRole.Captain, "", Host.N("Corsair Captain"), weapons7, "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather", shields4);
		Kit(6, CorsairRole.Mage, "", Host.N("Ember Mage Corsair"), W("StaffFireball"), "ArmorMageChest", "ArmorMageLegs", "HelmetMage", "CapeFeather", null);
		Kit(6, CorsairRole.Mage, "Frost", Host.N("Frost Mage Corsair"), W("StaffIceShards"), "ArmorMageChest", "ArmorMageLegs", "HelmetMage", "CapeFeather", null);
		Kit(6, CorsairRole.Boss, "", Host.N("Mist Warlord"), weapons7, "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather", shields4);
		string[] weapons8 = W("SwordNiedhogg", "SpearSplitner", "MaceEldner", "AxeBerzerkr", "THSwordSlayer");
		string[] shields5 = W("ShieldFlametal", "ShieldFlametalTower");
		CorsairRole[] array = new CorsairRole[3]
		{
			CorsairRole.Raider,
			CorsairRole.Captain,
			CorsairRole.Boss
		};
		foreach (CorsairRole corsairRole in array)
		{
			Kit(7, corsairRole, "", corsairRole switch
			{
				CorsairRole.Boss => Host.N("Ash Warlord"),
				CorsairRole.Captain => Host.N("Corsair Captain"),
				_ => Host.N("Corsair Raider"),
			}, weapons8, "ArmorFlametalChest", "ArmorFlametalLegs", "HelmetFlametal", null, shields5);
			SetVariant(7, corsairRole, "Ask", "HelmetAshlandsMediumHood", "ArmorAshlandsMediumChest", "ArmorAshlandsMediumlegs");
			SetVariant(7, corsairRole, "Light", "IT_AshlandsDrakeHelm", "IT_AshlandsEmberJerkin", "IT_AshlandsEmberLegs");
			SetVariant(7, corsairRole, "Heavy", "IT_MoltenWarlordHelmet", "IT_MoltenWarlordChest", "IT_MoltenWarlordLegs");
		}
		Kit(7, CorsairRole.Archer, "", Host.N("Corsair Archer"), W("BowAshlands", "CrossbowRipper"), "ArmorAshlandsMediumChest", "ArmorAshlandsMediumlegs", "HelmetAshlandsMediumHood", null, null);
		SetVariant(7, CorsairRole.Archer, "Light", "IT_AshlandsDrakeHelm", "IT_AshlandsEmberJerkin", "IT_AshlandsEmberLegs");
		Kit(7, CorsairRole.Mage, "", Host.N("Ember Mage Corsair"), W("StaffClusterbomb", "StaffLightning"), "ArmorMageChest_Ashlands", "ArmorMageLegs_Ashlands", "HelmetMage_Ashlands", null, null);
		SetVariant(7, CorsairRole.Mage, "Emberbone", "IT_EmberboneHelmet", "IT_EmberboneChest", "IT_EmberboneLegs");
	}

	internal static string Pick(int tier, CorsairRole role)
	{
		tier = Mathf.Clamp(tier, 1, 7);
		List<CorsairDef> list = new List<CorsairDef>();
		bool flag = false;
		foreach (CorsairDef value in Defs.Values)
		{
			if (value.Tier == tier && value.Role == role && (value.Variant == "Light" || value.Variant == "Heavy"))
			{
				flag = true;
			}
		}
		foreach (CorsairDef value2 in Defs.Values)
		{
			if (value2.Tier == tier && value2.Role == role)
			{
				list.Add(value2);
				if (value2.Variant.Length == 0 && (!flag || (role != CorsairRole.Raider && role != CorsairRole.Boss)) && role != CorsairRole.Mage)
				{
					list.Add(value2);
				}
			}
		}
		if (list.Count == 0 && role == CorsairRole.Mage)
		{
			return Pick(tier, CorsairRole.Archer);
		}
		if (list.Count != 0)
		{
			return list[UnityEngine.Random.Range(0, list.Count)].Id;
		}
		return IdOf(tier, role);
	}

	internal static string ForTier(string prefab, int tier, ref bool bossMade)
	{
		if (!Defs.TryGetValue(prefab, out var value))
		{
			return prefab;
		}
		if (value.Role == CorsairRole.Captain && !bossMade && tier >= 2)
		{
			string text = SeaNames.Corsair(Mathf.Clamp(tier, 1, 7), CorsairRole.Boss);
			if (Defs.ContainsKey(text))
			{
				bossMade = true;
				if (tier != 7)
				{
					return text;
				}
				return Pick(tier, CorsairRole.Boss);
			}
		}
		if (value.Role == CorsairRole.Boss)
		{
			return prefab;
		}
		return Pick(tier, value.Role);
	}

	internal static string IdWithVariant(int tier, CorsairRole role, string variant)
	{
		tier = Mathf.Clamp(tier, 1, 7);
		foreach (CorsairDef value in Defs.Values)
		{
			if (value.Tier == tier && value.Role == role && value.Variant.Length > 0 && value.Variant.StartsWith(variant, StringComparison.OrdinalIgnoreCase))
			{
				return value.Id;
			}
		}
		return null;
	}

	internal static string Listing()
	{
		List<string> list = new List<string>();
		foreach (CorsairDef value in Defs.Values)
		{
			list.Add(value.Tier.ToString("0") + " " + value.Role.ToString().ToLowerInvariant().PadRight(8) + ((value.Variant.Length > 0) ? value.Variant.ToLowerInvariant() : "-").PadRight(9) + value.Name + " [" + ((value.Weapons != null) ? string.Join(",", value.Weapons) : value.WeaponSource) + "]");
		}
		list.Sort(StringComparer.Ordinal);
		return string.Join("\n", list.ToArray());
	}

	private static void DefineAll()
	{
		if (Defs.Count <= 0)
		{
			Add(1, CorsairRole.Raider, Host.N("Corsair Raider"), 95f, 22f, 4.6f, "random", "ArmorLeatherChest", "ArmorLeatherLegs", "HelmetLeather", null, "ShieldWood", 10, new string[1] { "Amber" }, 0.35f);
			Add(1, CorsairRole.Archer, Host.N("Corsair Archer"), 70f, 16f, 4.4f, "BowFineWood", "ArmorLeatherChest", "ArmorLeatherLegs", null, null, null, 8, new string[1] { "Amber" }, 0.35f);
			Add(1, CorsairRole.Captain, Host.N("Corsair Captain"), CaptainHealth[1], 30f, 4.8f, "random", "ArmorLeatherChest", "ArmorLeatherLegs", "HelmetLeather", "CapeDeerHide", "ShieldWood", 45, new string[2] { "AmberPearl", "Amber" }, 0.9f);
			Add(2, CorsairRole.Raider, Host.N("Corsair Raider"), 190f, 33f, 4.8f, "random", "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", null, "ShieldBronzeBuckler", 22, new string[2] { "AmberPearl", "Ruby" }, 0.35f);
			Add(2, CorsairRole.Archer, Host.N("Corsair Archer"), 140f, 24f, 4.6f, "BowFineWood", "ArmorBronzeChest", "ArmorBronzeLegs", null, null, null, 18, new string[1] { "AmberPearl" }, 0.35f);
			Add(2, CorsairRole.Captain, Host.N("Corsair Captain"), CaptainHealth[2], 41.4f, 5f, "random", "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "CapeLinen", "ShieldBronzeBuckler", 90, new string[2] { "Ruby", "AmberPearl" }, 0.9f);
			Add(1, CorsairRole.Axeman, Host.N("Corsair Axeman"), 130f, 28f, 4.7f, "axe", "ArmorBerserkerChest", "ArmorBerserkerLegs", "HelmetBerserkerHood", null, "ShieldWood", 14, new string[1] { "Amber" }, 0.35f);
			Add(2, CorsairRole.Axeman, Host.N("Corsair Axeman"), 230f, 38f, 4.9f, "axe", "ArmorBerserkerChest", "ArmorBerserkerLegs", "HelmetBerserkerHood", null, "ShieldBronzeBuckler", 26, new string[2] { "AmberPearl", "Ruby" }, 0.35f);
			DefineKits();
			Add(2, CorsairRole.Boss, Host.N("Forest Warlord"), 580f, 49f, 5f, "random", "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "CapeLinen", "ShieldBronzeBuckler", 180, new string[2] { "Ruby", "AmberPearl" }, 1f, "", "IT_BlackForestCore");
			Add(2, CorsairRole.Boss, Host.N("Meadows Warlord"), 580f, 49f, 5f, "random", "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "CapeLinen", "ShieldBronzeBuckler", 180, new string[2] { "Ruby", "AmberPearl" }, 1f, "Meadows", "IT_MeadowsCore");
			Add(1, CorsairRole.Brute, Host.N("Corsair Brute"), 190f, 44f, 4.4f, "bear", "ArmorBerserkerChest", "ArmorBerserkerLegs", "HelmetBerserkerHood", null, null, 18, new string[1] { "Amber" }, 0.4f);
			Add(2, CorsairRole.Brute, Host.N("Corsair Brute"), 320f, 60.8f, 4.6f, "bear", "ArmorBerserkerChest", "ArmorBerserkerLegs", "HelmetBerserkerHood", null, null, 34, new string[2] { "AmberPearl", "Ruby" }, 0.4f);
			DefineSets();
		}
	}

	private static GameObject RandomWeapon(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, CorsairDef def, string source)
	{
		string name = def.Id + "_" + source;
		WeaponSpec spec = SeaWeapons.Of(source);
		return SeaItems.Weapon(scene, storage, named, source, name, (ItemDrop.ItemData.SharedData s) =>
		{
			s.m_damages = spec.Damages(def.Damage);
			s.m_damagesPerLevel = default;
			float num = 1f;
			s.m_useDurability = false;
			s.m_aiAttackRange = spec.Reach * num;
			s.m_aiAttackRangeMin = 0f;
			s.m_aiAttackInterval = ((def.Role == CorsairRole.Captain || def.Role == CorsairRole.Boss) ? Mathf.Min(1.5f, spec.Interval) : spec.Interval);
			s.m_aiAttackMaxAngle = 25f;
			s.m_attack.m_attackStamina = 0f;
			if (num > 1f)
			{
				s.m_attack.m_attackRange *= num;
			}
		});
	}

	private static GameObject MageStaff(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, CorsairDef def, string source)
	{
		WeaponSpec spec = SeaWeapons.Of(source);
		return SeaItems.Weapon(scene, storage, named, source, def.Id + "_Staff" + ((def.Weapons != null && def.Weapons.Length > 1) ? source : ""), (ItemDrop.ItemData.SharedData s) =>
		{
			s.m_damages = spec.Damages(def.Damage);
			s.m_damagesPerLevel = default;
			s.m_useDurability = false;
			s.m_aiAttackRangeMin = 0f;
			s.m_aiAttackRange = ((def.Tier == 7 && def.Role == CorsairRole.Mage) ? 34f : spec.Reach);
			s.m_aiAttackInterval = spec.Interval;
			s.m_aiAttackMaxAngle = 25f;
			s.m_attack.m_attackStamina = 0f;
			s.m_attack.m_attackEitr = 0f;
			s.m_attack.m_attackHealth = 0f;
			if (source == "StaffLightning")
			{
				s.m_attack.m_requiresReload = false;
			}
			if (s.m_attack.m_projectileBursts > 3)
			{
				s.m_attack.m_projectileBursts = 3;
				s.m_attack.m_burstInterval = 0.4f;
				s.m_attack.m_perBurstResourceUsage = false;
			}
			if (source == "TD_RimeclawPaws")
			{
				s.m_attack.m_projectileBursts = 3;
				s.m_attack.m_burstInterval = 0.3f;
				s.m_attack.m_perBurstResourceUsage = false;
				s.m_attack.m_attackEitr = 0f;
			}
		});
	}

	private static void Add(int tier, CorsairRole role, string name, float health, float damage, float speed, string weapon, string chest, string legs, string helmet, string cape, string shield, int coins, string[] loot, float lootChance, string variant = "", string core = null)
	{
		string text = SeaNames.Corsair(tier, role, variant);
		Defs[text] = new CorsairDef
		{
			Id = text,
			Name = name,
			Variant = variant,
			Tier = tier,
			Role = role,
			Health = health,
			Damage = damage,
			Speed = speed,
			WeaponSource = weapon,
			Chest = chest,
			Legs = legs,
			Helmet = helmet,
			Cape = cape,
			Shield = shield,
			Coins = coins,
			Loot = loot,
			LootChance = lootChance,
			Core = core
		};
	}

	internal static string IdOf(int tier, CorsairRole role)
	{
		tier = Mathf.Clamp(tier, 1, 7);
		string text = SeaNames.Corsair(tier, role, "");
		if (Defs.Count == 0 || Defs.ContainsKey(text))
		{
			return text;
		}
		return IdOf(tier, (role == CorsairRole.Mage) ? CorsairRole.Archer : CorsairRole.Raider);
	}

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		DefineAll();
		Prefabs.Clear();
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		int num = 0;
		foreach (CorsairDef value in Defs.Values)
		{
			GameObject gameObject = null;
			try
			{
				gameObject = Build(scene, storage, dictionary, value);
			}
			catch (Exception ex)
			{
				SeaLog.Error("the corsair " + value.Id + " could not be made from the player: " + ex);
			}
			if (gameObject == null)
			{
				try
				{
					gameObject = BuildFallback(scene, storage, value);
					if (gameObject != null)
					{
						num++;
					}
				}
				catch (Exception ex2)
				{
					SeaLog.Error("the corsair " + value.Id + " could not be made at all: " + ex2);
				}
			}
			if (!(gameObject == null))
			{
				dictionary[value.Id.GetStableHashCode()] = gameObject;
				if (!scene.m_prefabs.Contains(gameObject))
				{
					scene.m_prefabs.Add(gameObject);
				}
				Prefabs[value.Id] = gameObject;
			}
		}
		if (num > 0)
		{
			SeaLog.Warn(num + " corsair(s) are dvergr in disguise: the player's body did not work (see the errors above).");
		}
		SeaLog.Info(Prefabs.Count + " of " + Defs.Count + " corsairs are made.");
		SeaItems.AddToDatabase(ObjectDB.instance);
	}

	internal static void Release()
	{
		Prefabs.Clear();
		SeaItems.Release();
	}

	private static GameObject BuildFallback(ZNetScene scene, GameObject storage, CorsairDef def)
	{
		GameObject gameObject = scene.GetPrefab("Dverger") ?? scene.GetPrefab("Draugr");
		if (gameObject == null || gameObject.GetComponent<Humanoid>() == null)
		{
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
		gameObject2.name = def.Id;
		Humanoid component = gameObject2.GetComponent<Humanoid>();
		component.m_name = Host.T(def.Name);
		component.m_group = "sea_corsairs";
		component.m_faction = Character.Faction.PlainsMonsters;
		component.m_boss = false;
		component.m_health = def.Health;
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
			component2.m_distant = false;
		}
		MonsterAI component3 = gameObject2.GetComponent<MonsterAI>();
		if (component3 != null)
		{
			component3.m_alertRange = 16f;
			component3.m_avoidWater = true;
			component3.m_aggravatable = false;
			component3.m_maxChaseDistance = 45f;
		}
		CharacterDrop characterDrop = gameObject2.GetComponent<CharacterDrop>() ?? gameObject2.AddComponent<CharacterDrop>();
		characterDrop.m_drops = new List<CharacterDrop.Drop>();
		GameObject prefab = scene.GetPrefab("Coins");
		if (prefab != null)
		{
			characterDrop.m_drops.Add(new CharacterDrop.Drop
			{
				m_prefab = prefab,
				m_amountMin = 1,
				m_amountMax = 4,
				m_chance = 1f,
				m_levelMultiplier = false
			});
		}
		if (def.Role == CorsairRole.Boss && !string.IsNullOrEmpty(def.Core))
		{
			GameObject prefab2 = scene.GetPrefab(def.Core);
			if (prefab2 != null)
			{
				characterDrop.m_drops.Add(new CharacterDrop.Drop
				{
					m_prefab = prefab2,
					m_amountMin = 1,
					m_amountMax = 1,
					m_chance = 1f,
					m_levelMultiplier = false
				});
			}
			else
			{
				SeaLog.Warn(def.Id + ": its guaranteed biome core " + def.Core + " is unavailable.");
			}
		}
		gameObject2.AddComponent<SeaCorsair>().Role = def.Role;
		gameObject2.AddComponent<DeckPost>();
		return gameObject2;
	}

	private static GameObject Build(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, CorsairDef def)
	{
		GameObject prefab = scene.GetPrefab("Player");
		if (prefab == null || prefab.GetComponent<Player>() == null)
		{
			SeaLog.Warn("the game has no Player prefab: " + def.Id + " is not made.");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = def.Id;
		Player component = gameObject.GetComponent<Player>();
		List<KeyValuePair<FieldInfo, object>> list = new List<KeyValuePair<FieldInfo, object>>();
		Type[] array = new Type[2]
		{
			typeof(Character),
			typeof(Humanoid)
		};
		for (int i = 0; i < array.Length; i++)
		{
			FieldInfo[] fields = array[i].GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (!fieldInfo.IsLiteral && !typeof(Delegate).IsAssignableFrom(fieldInfo.FieldType))
				{
					list.Add(new KeyValuePair<FieldInfo, object>(fieldInfo, fieldInfo.GetValue(component)));
				}
			}
		}
		MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
		foreach (MonoBehaviour monoBehaviour in components)
		{
			if (!(monoBehaviour == null))
			{
				switch (monoBehaviour.GetType().Name)
				{
				case "PlayerController":
				case "Skills":
				case "Talker":
					UnityEngine.Object.DestroyImmediate(monoBehaviour);
					break;
				}
			}
		}
		UnityEngine.Object.DestroyImmediate(component);
		Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform != null && transform.gameObject != gameObject && transform.name == "DevEffects")
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
				break;
			}
		}
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
			component2.m_distant = false;
			component2.m_syncInitialScale = false;
		}
		Humanoid humanoid = gameObject.AddComponent<Humanoid>();
		foreach (KeyValuePair<FieldInfo, object> item in list)
		{
			try
			{
				item.Key.SetValue(humanoid, item.Value);
			}
			catch (Exception ex)
			{
				SeaLog.Warn("field " + item.Key.Name + " not copied: " + ex.Message);
			}
		}
		Configure(scene, storage, named, gameObject, humanoid, def);
		return gameObject;
	}

	private static void Configure(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, GameObject go, Humanoid human, CorsairDef def)
	{
		human.m_name = Host.T(def.Name);
		human.m_group = "sea_corsairs";
		human.m_faction = Character.Faction.PlainsMonsters;
		human.m_boss = false;
		human.m_health = def.Health;
		human.m_speed = def.Speed * 0.55f;
		human.m_walkSpeed = 1.7f;
		human.m_runSpeed = def.Speed;
		human.m_turnSpeed = 220f;
		human.m_runTurnSpeed = 260f;
		human.m_acceleration = 1f;
		human.m_canSwim = true;
		human.m_tolerateWater = true;
		human.m_staggerWhenBlocked = true;
		human.m_staggerDamageFactor = 0.4f;
		human.m_randomWeapon = new GameObject[0];
		human.m_randomArmor = new GameObject[0];
		human.m_randomShield = new GameObject[0];
		human.m_randomSets = new Humanoid.ItemSet[0];
		human.m_randomItems = new Humanoid.RandomItem[0];
		VisEquipment component = go.GetComponent<VisEquipment>();
		if (component != null)
		{
			component.m_isPlayer = true;
			component.m_playerComponent = null;
			component.m_randomModelIndex = true;
			component.m_hairPrefabPrefix = "Hair";
			component.m_hairPrefabCount = 38;
			component.m_npcHairChance = 0.9f;
			component.m_beardPrefabPrefix = "Beard";
			component.m_beardPrefabCount = 26;
			component.m_npcBeardChance = ((def.Role == CorsairRole.Archer) ? 0.35f : 0.7f);
		}
		else
		{
			SeaLog.Warn(def.Id + " has no VisEquipment: it will look bare.");
		}
		GameObject gameObject = scene.GetPrefab("Player_ragdoll");
		if (gameObject != null)
		{
			string text = Host.Id("TD_SeaRagdoll");
			if (!named.TryGetValue(text.GetStableHashCode(), out var value))
			{
				value = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
				value.name = text;
				Ragdoll component2 = value.GetComponent<Ragdoll>();
				if (component2 != null)
				{
					GameObject prefab = scene.GetPrefab("deer_ragdoll");
					Ragdoll ragdoll = ((prefab != null) ? prefab.GetComponent<Ragdoll>() : null);
					if (ragdoll != null)
					{
						component2.m_ttl = ragdoll.m_ttl;
						component2.m_removeEffect = ragdoll.m_removeEffect;
					}
					else
					{
						component2.m_ttl = 4f;
						SeaLog.Warn("the game has no deer_ragdoll: the pirates' bodies stay 4 s and vanish without a puff.");
					}
					SeaLog.Info("ragdoll of the pirates: stays " + component2.m_ttl.ToString("0.#") + " s" + ((ragdoll != null) ? " (the deer's, with its puff)" : " (no deer ragdoll found)") + ".");
				}
				named[text.GetStableHashCode()] = value;
				if (!scene.m_prefabs.Contains(value))
				{
					scene.m_prefabs.Add(value);
				}
			}
			gameObject = value;
		}
		if (gameObject != null && human.m_deathEffects != null)
		{
			List<EffectList.EffectData> list = new List<EffectList.EffectData>();
			EffectList.EffectData[] array = human.m_deathEffects.m_effectPrefabs ?? new EffectList.EffectData[0];
			foreach (EffectList.EffectData effectData in array)
			{
				if (effectData != null && (effectData.m_prefab == null || effectData.m_prefab.GetComponent<Ragdoll>() == null))
				{
					list.Add(effectData);
				}
			}
			list.Add(new EffectList.EffectData
			{
				m_prefab = gameObject,
				m_enabled = true,
				m_variant = -1
			});
			human.m_deathEffects.m_effectPrefabs = list.ToArray();
		}
		List<GameObject> list2 = new List<GameObject>();
		List<GameObject> list3 = new List<GameObject>();
		string text2 = def.Id + ((def.Role == CorsairRole.Archer) ? "Bow" : "Sword");
		string[] array3;
		if (def.Role == CorsairRole.Archer)
		{
			string[] array2 = ((def.Weapons != null && def.Weapons.Length > 1) ? def.Weapons : new string[1] { def.WeaponSource });
			array3 = array2;
			foreach (string text3 in array3)
			{
				bool crossbow = text3.StartsWith("Crossbow", StringComparison.Ordinal);
				float mult = SeaWeapons.Of(text3).Mult;
				GameObject gameObject2 = SeaItems.Weapon(scene, storage, named, text3, (array2.Length > 1) ? (def.Id + "_" + text3) : text2, (ItemDrop.ItemData.SharedData s) =>
				{
					s.m_damages = new HitData.DamageTypes
					{
						m_pierce = def.Damage * mult
					};
					s.m_damagesPerLevel = default;
					s.m_useDurability = false;
					s.m_aiAttackRange = 26f;
					s.m_aiAttackRangeMin = 0f;
					s.m_aiAttackInterval = (crossbow ? 5f : 3.5f);
					s.m_aiAttackMaxAngle = 12f;
					s.m_attack.m_bowDraw = false;
					s.m_attack.m_drawDurationMin = 0f;
					s.m_attack.m_attackStamina = 0f;
					s.m_attack.m_requiresReload = crossbow;
					s.m_attack.m_projectileVel = 44f;
					s.m_attack.m_projectileVelMin = 44f;
					s.m_attack.m_projectileAccuracy = 3.5f;
					s.m_attack.m_projectileAccuracyMin = 3.5f;
				});
				if (!(gameObject2 == null))
				{
					if (array2.Length > 1)
					{
						list3.Add(gameObject2);
					}
					else
					{
						list2.Add(gameObject2);
					}
				}
			}
		}
		else if (def.Role == CorsairRole.Mage)
		{
			string[] array4 = def.Weapons ?? new string[1] { "StaffFireball" };
			array3 = array4;
			foreach (string source in array3)
			{
				GameObject gameObject3 = MageStaff(scene, storage, named, def, source);
				if (gameObject3 != null)
				{
					((array4.Length > 1) ? list3 : list2).Add(gameObject3);
				}
			}
		}
		else if (def.Weapons != null)
		{
			Dictionary<string, GameObject> dictionary = new Dictionary<string, GameObject>();
			array3 = def.Weapons;
			foreach (string text4 in array3)
			{
				if (!dictionary.TryGetValue(text4, out var value2))
				{
					value2 = (dictionary[text4] = RandomWeapon(scene, storage, named, def, text4));
				}
				if (value2 != null)
				{
					list3.Add(value2);
				}
			}
		}
		else
		{
			bool flag = def.WeaponSource == "bear";
			bool flag2 = def.WeaponSource == "axe";
			array3 = new string[6] { "SwordBronze", "AtgeirBronze", "AxeBronze", "MaceBronze", "SpearBronze", "FistBjornClaw" };
			foreach (string text5 in array3)
			{
				if (flag2 && text5 != "AxeBronze" && text5 != "AtgeirBronze")
				{
					continue;
				}
				GameObject gameObject5 = RandomWeapon(scene, storage, named, def, text5);
				if (!(gameObject5 == null))
				{
					int num = ((!(text5 == "FistBjornClaw")) ? 1 : (flag ? 5 : 0));
					for (int num2 = 0; num2 < num; num2++)
					{
						list3.Add(gameObject5);
					}
				}
			}
		}
		Humanoid.ItemSet[] array5 = ((def.Role == CorsairRole.Boss) ? BossSets(scene, def) : new Humanoid.ItemSet[0]);
		array3 = new string[5] { def.Chest, def.Legs, def.Helmet, def.Cape, def.Shield };
		foreach (string text6 in array3)
		{
			if (!string.IsNullOrEmpty(text6) && (array5.Length == 0 || (!(text6 == def.Chest) && !(text6 == def.Legs) && !(text6 == def.Helmet))))
			{
				GameObject prefab2 = scene.GetPrefab(Host.ItemId(text6));
				if (prefab2 == null || prefab2.GetComponent<ItemDrop>() == null)
				{
					SeaLog.Warn(def.Id + ": the item " + text6 + " is not in the game, left out.");
				}
				else
				{
					list2.Add(prefab2);
				}
			}
		}
		if (def.Tier == 7)
		{
			human.m_randomArmor = new GameObject[2]
			{
				scene.GetPrefab("CapeAsh"),
				scene.GetPrefab("CapeAsksvin")
			};
		}
		human.m_defaultItems = list2.ToArray();
		human.m_randomWeapon = list3.ToArray();
		if (array5.Length != 0)
		{
			human.m_randomSets = array5;
		}
		if (def.Shields != null)
		{
			List<GameObject> list4 = new List<GameObject>();
			array3 = def.Shields;
			foreach (string text7 in array3)
			{
				GameObject prefab3 = scene.GetPrefab(text7);
				if (prefab3 != null && prefab3.GetComponent<ItemDrop>() != null)
				{
					list4.Add(prefab3);
				}
				else
				{
					SeaLog.Warn(def.Id + ": the shield " + text7 + " is not in the game, left out.");
				}
			}
			human.m_randomShield = list4.ToArray();
		}
		BaseAI component3 = go.GetComponent<BaseAI>();
		if (component3 != null)
		{
			UnityEngine.Object.DestroyImmediate(component3);
		}
		MonsterAI monsterAI = go.AddComponent<MonsterAI>();
		ref float viewRange = ref monsterAI.m_viewRange;
		float num3;
		if (def.Role == CorsairRole.Archer)
		{
			num3 = 26f;
		}
		else
		{
			num3 = ((def.Role == CorsairRole.Mage) ? 22f : 16f);
		}
		viewRange = num3;
		monsterAI.m_viewAngle = 110f;
		monsterAI.m_mistVision = false;
		bool flag3 = def.Role != CorsairRole.Archer && def.Role != CorsairRole.Mage;
		monsterAI.m_hearRange = (flag3 ? 9999f : 9f);
		monsterAI.m_alertRange = 16f;
		monsterAI.m_pathAgentType = Pathfinding.AgentType.Humanoid;
		monsterAI.m_moveMinAngle = 90f;
		monsterAI.m_smoothMovement = true;
		monsterAI.m_avoidFire = false;
		monsterAI.m_afraidOfFire = false;
		monsterAI.m_avoidWater = true;
		monsterAI.m_aggravatable = false;
		monsterAI.m_passiveAggresive = false;
		monsterAI.m_randomMoveRange = 4f;
		monsterAI.m_randomMoveInterval = 14f;
		monsterAI.m_jumpInterval = 0f;
		monsterAI.m_enableHuntPlayer = false;
		monsterAI.m_attackPlayerObjects = false;
		monsterAI.m_fleeIfLowHealth = 0f;
		monsterAI.m_fleeIfNotAlerted = false;
		monsterAI.m_circulateWhileCharging = def.Role != CorsairRole.Archer && def.Role != CorsairRole.Mage;
		monsterAI.m_maxChaseDistance = 0f;
		monsterAI.m_minAttackInterval = 0f;
		monsterAI.m_alertedEffects = new EffectList();
		monsterAI.m_idleSound = new EffectList();
		CharacterDrop characterDrop = go.GetComponent<CharacterDrop>() ?? go.AddComponent<CharacterDrop>();
		characterDrop.m_drops = new List<CharacterDrop.Drop>();
		GameObject prefab4 = scene.GetPrefab("Coins");
		if (prefab4 != null)
		{
			characterDrop.m_drops.Add(new CharacterDrop.Drop
			{
				m_prefab = prefab4,
				m_amountMin = 3,
				m_amountMax = 6,
				m_chance = 1f,
				m_levelMultiplier = false
			});
		}
		if (def.Role == CorsairRole.Boss && !string.IsNullOrEmpty(def.Core))
		{
			GameObject prefab5 = scene.GetPrefab(def.Core);
			if (prefab5 != null)
			{
				characterDrop.m_drops.Add(new CharacterDrop.Drop
				{
					m_prefab = prefab5,
					m_amountMin = 1,
					m_amountMax = 1,
					m_chance = 1f,
					m_levelMultiplier = false
				});
			}
			else
			{
				SeaLog.Warn(def.Id + ": its guaranteed biome core " + def.Core + " is unavailable.");
			}
		}
		List<string> list5 = new List<string> { "Amber" };
		if (def.Tier >= 2)
		{
			list5.Add("AmberPearl");
		}
		if (def.Tier >= 3)
		{
			list5.Add("Ruby");
		}
		if (def.Tier >= 4)
		{
			list5.Add("SilverNecklace");
		}
		float num4;
		if (def.Role == CorsairRole.Boss)
		{
			num4 = 0.3f;
		}
		else
		{
			num4 = ((def.Role == CorsairRole.Captain) ? 0.14f : 0.06f);
		}
		foreach (string item in list5)
		{
			GameObject prefab6 = scene.GetPrefab(item);
			if (prefab6 != null)
			{
				characterDrop.m_drops.Add(new CharacterDrop.Drop
				{
					m_prefab = prefab6,
					m_amountMin = 1,
					m_amountMax = 1,
					m_chance = num4 / (float)list5.Count,
					m_levelMultiplier = false
				});
			}
		}
		go.AddComponent<SeaCorsair>().Role = def.Role;
		if (def.Role == CorsairRole.Boss)
		{
			go.AddComponent<BossFx>();
		}
		if (def.Role == CorsairRole.Boss)
		{
			go.AddComponent<SeaBossLoot>().Tier = def.Tier;
		}
		go.AddComponent<DeckPost>();
	}
}
