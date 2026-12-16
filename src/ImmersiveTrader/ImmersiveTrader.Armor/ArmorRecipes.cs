using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode.Crafting;

namespace ImmersiveTrader.Armor;

internal static class ArmorRecipes
{
	private sealed class Mat
	{
		public string Item;

		public int Base;

		public int Per;
	}

	private sealed class Set
	{
		public string Name;

		public int Tier;

		public string[] Pieces;

		public Mat[][] Costs;
	}

	internal const int MinReputation = 2;

	private static readonly Set[] Heavy = new Set[6]
	{
		S("White Bronze", 1, P("IT_WhiteBronzeHelmet", "IT_WhiteBronzeChest", "IT_WhiteBronzeLegs"), Same(M("Bronze", 7, 4), M("DeerHide", 2, 1), M("IT_BlackForestCore", 2))),
		S("Iron Sentinel", 2, P("IT_IronSentinelHelmet", "IT_IronSentinelChest", "IT_IronSentinelLegs"), Same(M("Iron", 24, 12), M("DeerHide", 3, 2), M("IT_SwampCore", 2))),
		S("Frostbound Warlord", 3, P("IT_FrostboundWarlordHelmet", "IT_FrostboundWarlordChest", "IT_FrostboundWarlordLegs"), Same(M("Silver", 25, 13), M("WolfPelt", 5, 3), M("WolfFang", 3, 2), M("IT_MountainsCore", 2))),
		S("Emerald Warlord", 4, P("IT_EmeraldWarlordHelmet", "IT_EmeraldWarlordChest", "IT_EmeraldWarlordLegs"), Same(M("BlackMetal", 20, 10), M("LinenThread", 15, 8), M("IT_PlainsCore", 2))),
		S("Voidforged Warlord", 5, P("IT_VoidforgedWarlordHelmet", "IT_VoidforgedWarlordChest", "IT_VoidforgedWarlordLegs"), Same(M("Carapace", 20, 10), M("ScaleHide", 3, 2), M("Eitr", 5, 3), M("IT_MistlandsCore", 2))),
		S("Molten Warlord", 6, P("IT_MoltenWarlordHelmet", "IT_MoltenWarlordChest", "IT_MoltenWarlordLegs"), Same(M("FlametalNew", 21, 11), M("AskHide", 3, 2), M("CharredBone", 5, 3), M("IT_AshlandsCore", 2)))
	};

	private static readonly Set[] Light = new Set[6]
	{
		S("Black Forest", 1, P("IT_BlackForestHood", "IT_BlackForestJerkin", "IT_BlackForestLegs"), Same(M("Bronze", 2, 1), M("BjornHide", 6, 3), M("IT_BlackForestCore", 2))),
		S("Swamp Light", 2, P("IT_SwampLightHood", "IT_SwampLightJerkin", "IT_SwampLightLegs"), Same(M("Iron", 5, 3), M("DeerHide", 9, 5), M("Root", 1, 1), M("IT_SwampCore", 2))),
		S("Mountain Fur", 3, P("IT_MountainFurHelm", "IT_MountainFurJerkin", "IT_MountainFurLegs"), Same(M("Silver", 5, 3), M("WolfPelt", 7, 4), M("WolfHairBundle", 3, 2), M("IT_MountainsCore", 2))),
		S("Horned Frostguard", 4, P("IT_HornedFrostguardHelmet", "IT_HornedFrostguardChest", "IT_HornedFrostguardLegs"), new Mat[3]
		{
			M("LoxPelt", 7, 4),
			M("LinenThread", 20, 10),
			M("IT_PlainsCore", 2)
		}, new Mat[4]
		{
			M("LoxPelt", 7, 4),
			M("LinenThread", 20, 10),
			M("UndeadBjornRibcage", 3, 2),
			M("IT_PlainsCore", 2)
		}, new Mat[3]
		{
			M("LoxPelt", 7, 4),
			M("LinenThread", 20, 10),
			M("IT_PlainsCore", 2)
		}),
		S("Amethyst Shadowplate", 5, P("IT_AmethystShadowplateHelmet", "IT_AmethystShadowplateChest", "IT_AmethystShadowplateLegs"), Same(M("LinenThread", 20, 10), M("Eitr", 12, 6), M("Feathers", 5, 3), M("ScaleHide", 5, 3), M("IT_MistlandsCore", 2))),
		S("Ashlands Ember", 6, P("IT_AshlandsDrakeHelm", "IT_AshlandsEmberJerkin", "IT_AshlandsEmberLegs"), Same(M("LinenThread", 22, 11), M("LoxPelt", 5, 3), M("AskHide", 12, 6), M("IT_AshlandsCore", 2)))
	};

	private static readonly Set[] Mage = new Set[4]
	{
		S("Frostbound Wanderer", 3, P("IT_FrostboundWandererHelmet", "IT_FrostboundWandererChest", "IT_FrostboundWandererLegs"), new Mat[5]
		{
			M("WolfPelt", 7, 4),
			M("WolfHairBundle", 10, 5),
			M("Root", 1, 1),
			M("TrophyCultist", 1, 1),
			M("IT_MountainsCore", 2)
		}, new Mat[4]
		{
			M("WolfPelt", 7, 4),
			M("WolfHairBundle", 10, 5),
			M("Root", 1, 1),
			M("IT_MountainsCore", 2)
		}, new Mat[4]
		{
			M("WolfPelt", 7, 4),
			M("WolfHairBundle", 10, 5),
			M("Root", 1, 1),
			M("IT_MountainsCore", 2)
		}),
		S("Nomad Mage", 4, P("IT_NomadMageHood", "IT_NomadMageChest", "IT_NomadMageLegs"), Same(M("LoxPelt", 8, 4), M("LinenThread", 25, 13), M("Feathers", 5, 3), M("IT_PlainsCore", 2))),
		S("Violet Raven", 5, P("IT_VioletRavenHat", "IT_VioletRavenChest", "IT_VioletRavenLegs"), Same(M("LinenThread", 20, 10), M("Eitr", 20, 10), M("Feathers", 10, 5), M("ScaleHide", 7, 4), M("IT_MistlandsCore", 2))),
		S("Emberbone", 6, P("IT_EmberboneHelmet", "IT_EmberboneChest", "IT_EmberboneLegs"), Same(M("LinenThread", 20, 10), M("Eitr", 25, 13), M("AskHide", 10, 5), M("FlametalNew", 5, 3), M("IT_AshlandsCore", 2)))
	};

	private static readonly Set[][] Rows = new Set[3][] { Heavy, Light, Mage };

	private static Mat M(string item, int amount, int perLevel = 0)
	{
		return new Mat
		{
			Item = item,
			Base = amount,
			Per = perLevel
		};
	}

	private static Set S(string name, int tier, string[] pieces, params Mat[][] costs)
	{
		return new Set
		{
			Name = name,
			Tier = tier,
			Pieces = pieces,
			Costs = costs
		};
	}

	private static Mat[][] Same(params Mat[] mats)
	{
		return new Mat[3][] { mats, mats, mats };
	}

	private static string[] P(string helmet, string chest, string legs)
	{
		return new string[3] { helmet, chest, legs };
	}

	internal static IEnumerable<string> AllPieces()
	{
		return Rows.SelectMany((Set[] r) => r).SelectMany((Set s) => s.Pieces);
	}

	internal static IEnumerable<RecipeDef> All(ObjectDB db)
	{
		Set[][] rows = Rows;
		foreach (Set[] row in rows)
		{
			for (int s = 0; s < row.Length; s++)
			{
				Set set = row[s];
				Set before = ((s > 0) ? row[s - 1] : null);
				for (int p = 0; p < 3; p++)
				{
					ItemDrop itemDrop = Item(set.Pieces[p]);
					if (itemDrop == null)
					{
						continue;
					}
					List<KeyValuePair<ItemDrop, int[]>> list = new List<KeyValuePair<ItemDrop, int[]>>();
					bool flag = true;
					Mat[] array = set.Costs[p];
					foreach (Mat mat in array)
					{
						ItemDrop itemDrop2 = Item(mat.Item);
						if (itemDrop2 == null)
						{
							Missing(set.Pieces[p], mat.Item);
							flag = false;
							break;
						}
						list.Add(new KeyValuePair<ItemDrop, int[]>(itemDrop2, mat.Item.EndsWith("Core", StringComparison.Ordinal) ? new int[4] { mat.Base, 1, 2, 3 } : new int[4] { mat.Base, mat.Per, mat.Per, mat.Per }));
					}
					if (!flag)
					{
						continue;
					}
					if (before != null)
					{
						ItemDrop itemDrop3 = Item(before.Pieces[p]);
						if (itemDrop3 == null)
						{
							Missing(set.Pieces[p], before.Pieces[p]);
							continue;
						}
						list.Insert(0, new KeyValuePair<ItemDrop, int[]>(itemDrop3, new int[4] { 1, 0, 0, 0 }));
					}
					int tier = set.Tier;
					yield return new RecipeDef
					{
						Key = "Armor_" + set.Pieces[p],
						Result = itemDrop,
						CostsByQuality = list.ToArray(),
						Known = true,
						MinLevel = 2,
						Allowed = (Player player) => TraderTable.ArmorBiomeAllowed(player, tier)
					};
				}
			}
		}
		ItemDrop Item(string prefab)
		{
			return db.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
		}
	}

	private static void Missing(string what, string prefab)
	{
		string text = what + ": the item '" + prefab + "' of its cost does not exist; the recipe is left out.";
		if (ZNetScene.instance != null)
		{
			Plugin.Log.LogWarning(text);
		}
		else
		{
			Plugin.Log.LogDebug(text + " (the main menu's database: made again when a world is entered)");
		}
	}
}
