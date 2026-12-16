using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestItems
{
	internal const string Book = "IT_FishermanBook";

	internal const string Barrel = "IT_KelpBarrel";

	internal const string BjarkiBarrel = "IT_BjarkiBarrel";

	internal const string Trophy = "TrophySerpent";

	internal const string WyrmTrophy = "IT_TrophyBrinewyrm";

	internal const string Supplies = "IT_MidkaSupplies";

	internal const string Letter = "IT_MikiLetter";

	internal const string Satchel = "IT_Satchel";

	internal const string ClanSign = "IT_ClanSign";

	internal const string TornHide = "IT_TornHide";

	internal const string JackieToy = "IT_JackieToy";

	internal const string Figurine = "IT_Figurine";

	internal const string BaitFly = "IT_BaitFly";

	internal const string StoneStag = "IT_StoneStag";

	internal const string StoneGreyling = "IT_StoneGreyling";

	internal const string EncekNotes = "IT_EncekNotes";

	internal const string WarBanner = "IT_WarBanner";

	internal const string TroldadRecipe = "IT_TroldadRecipe";

	internal const string MokraSalve = "IT_MokraSalve";

	internal const string EncekOrder = "IT_EncekOrder";

	internal const string YlvaObsidian = "IT_YlvaObsidian";

	internal const string CultistMap = "IT_CultistMap";

	internal const string CultistRoutes = "IT_CultistRoutes";

	internal const string MerchantBanner = "IT_MerchantBanner";

	internal const string TreasureBrass = "IT_TreasureBrass";

	internal const string TreasureSilver = "IT_TreasureSilver";

	internal const string TreasureCopper = "IT_TreasureCopper";

	internal const string TreasureTankard = "IT_TreasureTankard";

	internal const string StolenPlans = "IT_StolenPlans";

	internal const string MountainSpirit = "IT_MountainSpirit";

	internal const string QuestEgg = "IT_HrothgarEgg";

	internal const string YlvaFrostMead = "IT_YlvaFrostMead";

	internal const string RagnarMoonshine = "IT_RagnarMoonshine";

	internal const string RiteHerbs = "IT_RiteHerbs";

	internal const string CalmingRecipe = "IT_CalmingRecipe";

	internal const string BjarkiHerbs = "IT_BjarkiHerbs";

	internal const string RottenLetter = "IT_RottenLetter";

	internal const string CryptLetters = "IT_SmugglerLetters";

	internal const string StinkAmulet = "IT_StinkAmulet";

	internal const string GossipDiary = "IT_GossipDiary";

	internal const string FlyTrap = "IT_MokraFlyTrap";

	internal const string BjarkiCultivator = "IT_BjarkiCultivator";

	internal const string TyrronLetter = "IT_TyrronLetter";

	internal const string DragonRepellent = "IT_DragonRepellent";

	internal const string MeasuringCylinder = "IT_MeasuringCylinder";

	internal const string RagnarBook = "IT_RagnarBook";

	internal const string RagnarLetter = "IT_RagnarLetter";

	internal const string TyrronBanner = "IT_TyrronBanner";

	internal const string ZenekSupplies = "IT_ZenekSupplies";

	internal const string GrelkaSapCollector = "IT_GrelkaSapCollector";

	internal const string GrelkaMistCore = "IT_GrelkaMistCore";

	internal const string GrelkaGrandfatherLetter = "IT_GrelkaGrandfatherLetter";

	internal const string GrelkaFirebug = "IT_GrelkaFirebug";

	internal const string BronzeMace = "MaceBronze";

	internal const string BronzeShield = "ShieldBronzeBuckler";

	internal const string BronzeHelmet = "HelmetBronze";

	internal const string BronzeArmor = "ArmorBronzeChest";

	internal const string BronzeLegs = "ArmorBronzeLegs";

	internal const string RottenText = "My dearest T.,\n\nI write this by the wet light of the stinking lamp. You said the cellar under the water is no place for a letter, and you were right. It is no place for anything. Still, I will hide this one in the old stash by the hut, because I no longer trust my own hands.\n\nThe rest of what we wrote lies in the Sunken Crypt, behind the bones. Read it if you must. But remember what we agreed: nobody is to learn what is truly in the barrels. If anyone asks, we were lovers. Let them think what they like.\n\nBurn this when you have read it.\n\n(He did not.)\n\n- M.";

	internal const string SmugglerText = "T. and M.,\n\nThe goods came in on the cold tide: eleven barrels of salted fish and six of the black ale. The Draugr at the door think they are for the dead. They are not. The barrels are in the east wall, behind the bones. Nobody ever looks behind the bones.\n\nDo not write dearest again, someone will get ideas. But dearest is the safest word we have: anyone who reads this will take it for a love letter and look away. That is the whole plan. Keep the ale cold.\n\nThe trade is done. The last cargo leaves with the thaw, and the crypt can go back to being a crypt. All the longing and the secret marks were only so that nobody would ask what was in the barrels. It was the best joke we ever played.\n\nIf somebody has read this far, I hope they are disappointed.\n\n- M.";

	internal const string DiaryText = "Day 3. Old Grima still owes me a fish. I have not forgotten.\n\nDay 9. Sigrun says Torvald's wife left him again. Third time this year. He just waits by the door with the soup. Poor soup.\n\nDay 14. The Draugr by the well have started to talk in their sleep. I do not want to know about what.\n\nDay 21. That wet girl, Mokra, was by the hut again, picking through my rubbish and laughing like a rusty hinge. She smells of old cheese and she has never once been unkind. Good for her.\n\nLast page. If she finds this, tell her the fish was never mine. And tell her I would have told her everything, if she had only asked me instead of the neighbours.";

	internal const string NotesText = "Run 14. Sunken Crypt, third chamber.\nThe draugr come in threes. The third one always flanks. Do not stand in the water, it slows you and they know it.\nTorches burn out faster underground. Bring double.\nThe gold in the side room is bait. The skeleton behind the door is not.\nThe stairs down are loud. Take them slowly or take them with a shield.\n\nIf you are reading this, I died again. Do not look for my gear. Look for the exit.\n\n- Encek";

	internal static readonly Dictionary<string, KeyValuePair<string, string>> Readable = new Dictionary<string, KeyValuePair<string, string>>
	{
		{
			"IT_MikiLetter",
			new KeyValuePair<string, string>(Tr.N("Miki Ninety's Final Letter"), Tr.T("If you're reading this, then either I killed the troll and dropped this letter, or something has gone terribly wrong.\nProbably the first one.\n\nMy name is Miki Ninety, the greatest archer Valheim has ever known. Some say there are better archers. Those people are wrong. Most of them are also dead.\n\nThey call me Ninety because I once killed ninety warriors with a single arrow. Some claim this is impossible. Those people clearly do not understand archery.\n\nMidka keeps telling everyone I have a lazy eye. I do not. My eyes simply watch two targets at once. It's an advantage.\n\nThe trolls hurt Troldad. That was their final mistake.\n\nI intend to kill every troll I find until either there are no trolls left in Valheim or I run out of arrows.\n\nI have brought twenty-seven arrows.\nThat should be more than enough.\n\n— Miki Ninety\nThe greatest archer Valheim has ever known."))
		},
		{
			"IT_EncekNotes",
			new KeyValuePair<string, string>(Tr.T("Encek's Expedition Notes"), Tr.T("Run 14. Sunken Crypt, third chamber.\nThe draugr come in threes. The third one always flanks. Do not stand in the water, it slows you and they know it.\nTorches burn out faster underground. Bring double.\nThe gold in the side room is bait. The skeleton behind the door is not.\nThe stairs down are loud. Take them slowly or take them with a shield.\n\nIf you are reading this, I died again. Do not look for my gear. Look for the exit.\n\n- Encek"))
		},
		{
			"IT_TroldadRecipe",
			new KeyValuePair<string, string>(Tr.T("Troldad's Fish Stew"), Tr.T("Mother's Fish Stew\n\nOne fish, any fish, as long as it was alive this morning. Do not wash it. The river has already done that.\nA fistful of berries, the sour ones, crushed with the thumb. A pinch of salt, one pinch, I said ONE.\nWater from the pot you did not boil yesterday. Patience, a whole hand of it.\n\nLet it sit by the fire until the smell stops arguing with the smoke. Eat it slowly, with someone you owe a barrel to.\n\n(smear of berries in the corner)"))
		},
		{
			"IT_EncekOrder",
			new KeyValuePair<string, string>(Tr.T("Encek's Order"), Tr.T("To Hrothgar, keeper of the mountain fortress.\n\nThe dead are gathering under the stone. I count more of them every night and I do not count twice.\nWe will be besieged before the moon turns. I have men, shields and a banner. I do not have arrows.\n\nYou have a fortress full of them and nobody to shoot at but snow. Send what you can spare: wood, flint, whatever flies straight. I will pay in iron, and iron is the only coin a thief like you cannot forge.\n\nDo not make me climb your mountain to ask twice.\n\nEncek"))
		},
		{
			"IT_StolenPlans",
			new KeyValuePair<string, string>(Tr.T("The Cultists' Plans"), Tr.T("To the howlers of the lower cave.\n\nThe egg-thief smells of troll and dog. He lives where the forest is black.\n\nThe Mother has given the word: when the next snow falls, the howlers go down and bring her his heart.\n\nThe fortress-man is to be watched, not touched. He knows where the egg sleeps."))
		},
		{
			"IT_CultistMap",
			new KeyValuePair<string, string>("Tann-ka Vhal", Tr.T("Hraa'th vel. Mother-Frost hear. We count.\n\nSalt-ulv go water. Salt-ulv take shine-thing.\nHide on white tann in water.\nUlv-ka sen. Ulv-ka sen.\n\nThree vhal of cloth-woman. One horn of first cold.\n\nVhal-Sol sleep low. Many dead head look.\nVhal-Isa sleep low. Tann most high.\nVhal-Rauk sit up. Red path no join. You join.\nVhal-Ruun hear all. Over Vhal-Sol. Up, up.\n\nGo red road. Sky scream. Snow no lie down.\nThere nest.\n\nHowler no go. Howler drink sea. Die.\n\nVhal-ruun. Vhal-ruun."))
		},
		{
			"IT_CultistRoutes",
			new KeyValuePair<string, string>("Naa-ka Vhal", Tr.T("Hraa'th vel. Mother-Frost hear. We watch water.\n\nFat wood-belly swim. Many. One road, one moon.\nFirst belly carry smooth skin. Cloth-woman want.\nSecond belly carry shine-stone and yellow metal.\nThird belly carry sweet water in round wood.\n\nRoad meet at cold teeth. Belly stand there. Sleep there.\nFat man, no axe. Much coin.\n\nSalt-ulv not know yet. We know.\nWe take after long night.\n\nVhal-ruun. Vhal-ruun."))
		},
		{
			"IT_CalmingRecipe",
			new KeyValuePair<string, string>(Tr.T("The Rite of Calm"), Tr.T("The Rite of Calm, as it was sung above the tree line.\n\nTen onions for tears.\nFifteen turnips for the earth.\nThree of the green rot, for what sleeps below.\nFifteen hides of the deer, for the beasts must know what was taken from them.\n\nBurn the herbs last.\nDo not burn them first.\nDo not."))
		},
		{
			"IT_RottenLetter",
			new KeyValuePair<string, string>(Tr.T("Rotten Letter"), Tr.T("My dearest T.,\n\nI write this by the wet light of the stinking lamp. You said the cellar under the water is no place for a letter, and you were right. It is no place for anything. Still, I will hide this one in the old stash by the hut, because I no longer trust my own hands.\n\nThe rest of what we wrote lies in the Sunken Crypt, behind the bones. Read it if you must. But remember what we agreed: nobody is to learn what is truly in the barrels. If anyone asks, we were lovers. Let them think what they like.\n\nBurn this when you have read it.\n\n(He did not.)\n\n- M."))
		},
		{
			"IT_SmugglerLetters",
			new KeyValuePair<string, string>(Tr.T("Smuggler's Letter"), Tr.T("T. and M.,\n\nThe goods came in on the cold tide: eleven barrels of salted fish and six of the black ale. The Draugr at the door think they are for the dead. They are not. The barrels are in the east wall, behind the bones. Nobody ever looks behind the bones.\n\nDo not write dearest again, someone will get ideas. But dearest is the safest word we have: anyone who reads this will take it for a love letter and look away. That is the whole plan. Keep the ale cold.\n\nThe trade is done. The last cargo leaves with the thaw, and the crypt can go back to being a crypt. All the longing and the secret marks were only so that nobody would ask what was in the barrels. It was the best joke we ever played.\n\nIf somebody has read this far, I hope they are disappointed.\n\n- M."))
		},
		{
			"IT_GossipDiary",
			new KeyValuePair<string, string>(Tr.T("Old Swamp Diary"), Tr.T("Day 3. Old Grima still owes me a fish. I have not forgotten.\n\nDay 9. Sigrun says Torvald's wife left him again. Third time this year. He just waits by the door with the soup. Poor soup.\n\nDay 14. The Draugr by the well have started to talk in their sleep. I do not want to know about what.\n\nDay 21. That wet girl, Mokra, was by the hut again, picking through my rubbish and laughing like a rusty hinge. She smells of old cheese and she has never once been unkind. Good for her.\n\nLast page. If she finds this, tell her the fish was never mine. And tell her I would have told her everything, if she had only asked me instead of the neighbours."))
		},
		{
			"IT_RagnarLetter",
			new KeyValuePair<string, string>(Tr.T("Ragnar's Letter to Grelka"), Tr.T("My dearest Grelka,\n\nO lovely Grelka, *hic*, shall I compare thee to a summer's day? Thou art more lovely, and more armed, and I am more drunk (but only a little). To be, or not to be, that is the question, and the answer is: ale.\n\nI have watched thee from afar (a telescope, a very good one) and my turnips wilt with longing. Thy axe, thy axe! It is a thing of beauty. I should like to be that axe. Or the one it is aimed at. Either.\n\n:) ;) :3 <3 <3 <3 (these are little faces, I have been told they work)\n\nCome to the plains. I have a tub. It is a fine tub. Two can sit in it if one holds his breath. I will hold mine.\n\nForever (or until the barrel is empty),\nthy Ragnar Turnipson\n\nP.S. Do not tell Hrothgar.\nP.P.S. If thou dost not love me, kindly say so in a kind way.\nP.P.P.S. Is 'thou' right? I have a feeling it is 'thee'."))
		},
		{
			"IT_TyrronLetter",
			new KeyValuePair<string, string>(Tr.T("Tyrron's Strategy Against Mosquitoes"), Tr.T("Strategy Against Mosquitoes\nby Tyrron, Dungeon Hunter\n\n1. A mosquito dives in a straight line. Do not stand in a straight line.\n2. It goes for the face. Keep a shield where your face is.\n3. They hate fire. It is also fun.\n4. Kill the queen first. If there is no queen, you are doing it wrong.\n5. Do not run. They are faster. You knew that.\n6. Do not scratch. Scratching is for the bitten.\n\nI have solved harder problems before breakfast. This one took ten seconds.\n\nDo not write to me again.\n\n- T."))
		},
		{
			"IT_GrelkaGrandfatherLetter",
			new KeyValuePair<string, string>(Tr.T("A Weekly Letter"), Tr.T("Weekly word for Grelka, same as always.\n\nThe things that come out of the mist are more numerous than they were, child, but your old grandfather still holds the line here. Do not trouble yourself over me.\n\nRemember our trips out on the boat, and the sweets I used to slip you when your grandmother wasn't looking. A man likes to think some things outlast him.\n\nKiss the whole family for me. I hope to write again soon, and that it is not long before we see each other."))
		}
	};

	internal const string LoveLetterText = "My dearest Grelka,\n\nO lovely Grelka, *hic*, shall I compare thee to a summer's day? Thou art more lovely, and more armed, and I am more drunk (but only a little). To be, or not to be, that is the question, and the answer is: ale.\n\nI have watched thee from afar (a telescope, a very good one) and my turnips wilt with longing. Thy axe, thy axe! It is a thing of beauty. I should like to be that axe. Or the one it is aimed at. Either.\n\n:) ;) :3 <3 <3 <3 (these are little faces, I have been told they work)\n\nCome to the plains. I have a tub. It is a fine tub. Two can sit in it if one holds his breath. I will hold mine.\n\nForever (or until the barrel is empty),\nthy Ragnar Turnipson\n\nP.S. Do not tell Hrothgar.\nP.P.S. If thou dost not love me, kindly say so in a kind way.\nP.P.P.S. Is 'thou' right? I have a feeling it is 'thee'.";

	internal const string TyrronText = "Strategy Against Mosquitoes\nby Tyrron, Dungeon Hunter\n\n1. A mosquito dives in a straight line. Do not stand in a straight line.\n2. It goes for the face. Keep a shield where your face is.\n3. They hate fire. It is also fun.\n4. Kill the queen first. If there is no queen, you are doing it wrong.\n5. Do not run. They are faster. You knew that.\n6. Do not scratch. Scratching is for the bitten.\n\nI have solved harder problems before breakfast. This one took ten seconds.\n\nDo not write to me again.\n\n- T.";

	internal const string RagnarShout = "HEY! HEY! HEY! Put that DOWN!\n\nThat is CONFIDENTIAL! You do not open that where I can hear you breathe!\n\nTwo hundred paces! At least! Go on! Shoo! I will know if you cheat, I have a telescope!";

	internal const string CultistMapText = "Hraa'th vel. Mother-Frost hear. We count.\n\nSalt-ulv go water. Salt-ulv take shine-thing.\nHide on white tann in water.\nUlv-ka sen. Ulv-ka sen.\n\nThree vhal of cloth-woman. One horn of first cold.\n\nVhal-Sol sleep low. Many dead head look.\nVhal-Isa sleep low. Tann most high.\nVhal-Rauk sit up. Red path no join. You join.\nVhal-Ruun hear all. Over Vhal-Sol. Up, up.\n\nGo red road. Sky scream. Snow no lie down.\nThere nest.\n\nHowler no go. Howler drink sea. Die.\n\nVhal-ruun. Vhal-ruun.";

	internal const string CultistMapName = "Tann-ka Vhal";

	internal const string CultistRoutesName = "Naa-ka Vhal";

	internal const string CultistRoutesText = "Hraa'th vel. Mother-Frost hear. We watch water.\n\nFat wood-belly swim. Many. One road, one moon.\nFirst belly carry smooth skin. Cloth-woman want.\nSecond belly carry shine-stone and yellow metal.\nThird belly carry sweet water in round wood.\n\nRoad meet at cold teeth. Belly stand there. Sleep there.\nFat man, no axe. Much coin.\n\nSalt-ulv not know yet. We know.\nWe take after long night.\n\nVhal-ruun. Vhal-ruun.";

	internal const string PlansText = "To the howlers of the lower cave.\n\nThe egg-thief smells of troll and dog. He lives where the forest is black.\n\nThe Mother has given the word: when the next snow falls, the howlers go down and bring her his heart.\n\nThe fortress-man is to be watched, not touched. He knows where the egg sleeps.";

	internal const string CalmingText = "The Rite of Calm, as it was sung above the tree line.\n\nTen onions for tears.\nFifteen turnips for the earth.\nThree of the green rot, for what sleeps below.\nFifteen hides of the deer, for the beasts must know what was taken from them.\n\nBurn the herbs last.\nDo not burn them first.\nDo not.";

	internal const string GrandfatherLetterText = "Weekly word for Grelka, same as always.\n\nThe things that come out of the mist are more numerous than they were, child, but your old grandfather still holds the line here. Do not trouble yourself over me.\n\nRemember our trips out on the boat, and the sweets I used to slip you when your grandmother wasn't looking. A man likes to think some things outlast him.\n\nKiss the whole family for me. I hope to write again soon, and that it is not long before we see each other.";

	internal const string GrelkaRunesText = "A standing stone of Dvergr runes, cracked along one edge where the tunnel came down. A faint cyan light sits in a hollow near its base.\n\nWe do not dig for gold. Gold does not dig back.\nWe dig for what is already shaped: the vein remembers the blow before the pick lands.\nA debt owed to stone is paid in stone. A debt owed to a Dvergr is paid in full, or not at all.\n\nIf you who read this are not one of us: take only what the stone gives up on its own, and leave the rest standing. We will know if you did not.";

	internal const string OrderText = "To Hrothgar, keeper of the mountain fortress.\n\nThe dead are gathering under the stone. I count more of them every night and I do not count twice.\nWe will be besieged before the moon turns. I have men, shields and a banner. I do not have arrows.\n\nYou have a fortress full of them and nobody to shoot at but snow. Send what you can spare: wood, flint, whatever flies straight. I will pay in iron, and iron is the only coin a thief like you cannot forge.\n\nDo not make me climb your mountain to ask twice.\n\nEncek";

	internal const string RecipeText = "Mother's Fish Stew\n\nOne fish, any fish, as long as it was alive this morning. Do not wash it. The river has already done that.\nA fistful of berries, the sour ones, crushed with the thumb. A pinch of salt, one pinch, I said ONE.\nWater from the pot you did not boil yesterday. Patience, a whole hand of it.\n\nLet it sit by the fire until the smell stops arguing with the smoke. Eat it slowly, with someone you owe a barrel to.\n\n(smear of berries in the corner)";

	internal const string LetterText = "If you're reading this, then either I killed the troll and dropped this letter, or something has gone terribly wrong.\nProbably the first one.\n\nMy name is Miki Ninety, the greatest archer Valheim has ever known. Some say there are better archers. Those people are wrong. Most of them are also dead.\n\nThey call me Ninety because I once killed ninety warriors with a single arrow. Some claim this is impossible. Those people clearly do not understand archery.\n\nMidka keeps telling everyone I have a lazy eye. I do not. My eyes simply watch two targets at once. It's an advantage.\n\nThe trolls hurt Troldad. That was their final mistake.\n\nI intend to kill every troll I find until either there are no trolls left in Valheim or I run out of arrows.\n\nI have brought twenty-seven arrows.\nThat should be more than enough.\n\n— Miki Ninety\nThe greatest archer Valheim has ever known.";

	private static GameObject remainsPrefab;

	private static bool remainsSearched;

	internal static void Register()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		try
		{
			try
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab("TrophySerpent");
				if ((bool)prefab)
				{
					AddFloating(prefab);
				}
			}
			catch (Exception ex)
			{
				Plugin.Instance.LoggerGarden("Serpent trophy float failed: " + ex);
			}
			try
			{
				RegisterTrophy();
			}
			catch (Exception ex2)
			{
				Plugin.Instance.LoggerGarden("Brinewyrm trophy failed: " + ex2);
			}
			try
			{
				RegisterMidka();
			}
			catch (Exception ex3)
			{
				Plugin.Instance.LoggerGarden("Midka quest items failed: " + ex3);
			}
			try
			{
				RegisterWorldItems();
			}
			catch (Exception ex4)
			{
				Plugin.Instance.LoggerGarden("Troldad/Rudy quest items failed: " + ex4);
			}
			try
			{
				RegisterEncekItems();
			}
			catch (Exception ex5)
			{
				Plugin.Instance.LoggerGarden("Encek quest items failed: " + ex5);
			}
			try
			{
				RegisterMokraItems();
			}
			catch (Exception ex6)
			{
				Plugin.Instance.LoggerGarden("Mokra quest items failed: " + ex6);
			}
			try
			{
				RegisterFriendshipItems();
			}
			catch (Exception ex7)
			{
				Plugin.Instance.LoggerGarden("Recipe and salve items failed: " + ex7);
			}
			try
			{
				RegisterGrelkaItems();
			}
			catch (Exception ex8)
			{
				Plugin.Instance.LoggerGarden("Grelka quest items failed: " + ex8);
			}
			try
			{
				QuestRite.Register();
			}
			catch (Exception ex9)
			{
				Plugin.Instance.LoggerGarden("Ylva's rite (statue and drakes) could not be registered: " + ex9);
			}
			try
			{
				CaravanSceneHost.Register();
			}
			catch (Exception ex10)
			{
				Plugin.Instance.LoggerGarden("The shared caravan scene could not be registered (the caravan is then built for the quester only): " + ex10);
			}
			RegisterBook();
			Action<GameObject, Material> visual = (GameObject obj, Material mat) =>
			{
				if (!CopyVisual(obj, new string[2] { "barrell", "barrel" }, 0.8f))
				{
					Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.55f, 0.4f, 0.55f), new Vector3(0f, 0.4f, 0f), new Color(0.45f, 0.3f, 0.15f), mat);
					Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.58f, 0.025f, 0.58f), new Vector3(0f, 0.2f, 0f), new Color(0.15f, 0.12f, 0.1f), mat);
					Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.58f, 0.025f, 0.58f), new Vector3(0f, 0.6f, 0f), new Color(0.15f, 0.12f, 0.1f), mat);
				}
			};
			Make("IT_KelpBarrel", Tr.T("Barrel of Deep-Sea Kelp"), Tr.T("A small wooden barrel, sealed against the sea. The old fisherman kept his kelp fresh in these."), 3, 2f, LoadIcon("KelpBarrel") ?? Texture(book: false), visual);
			Make("IT_BjarkiBarrel", Tr.T("Barrel of Deep-Sea Kelp") + " ", Tr.T("A small wooden barrel, sealed against the sea. The old fisherman kept his kelp fresh in these."), 3, 2f, LoadIcon("KelpBarrel") ?? Texture(book: false), visual);
			Plugin.Instance.LoggerGarden("Quest items registered: book + barrel (+ trophy, see above)");
		}
		catch (Exception ex11)
		{
			Plugin.Instance.LoggerGarden("Quest items failed: " + ex11);
		}
	}

	private static void RegisterMidka()
	{
		if (!CrateFromCargo())
		{
			Make("IT_MidkaSupplies", Tr.T("Midka's Medical Supplies"), Tr.T("A sealed crate of bandages, herbs and salves that Midka buried for a darker day."), 1, 1f, Icon(2), (GameObject obj, Material mat) =>
			{
				if (!CopyVisual(obj, new string[2] { "piece_chest_wood", "piece_chest" }, 0.5f))
				{
					Primitive(obj, PrimitiveType.Cube, new Vector3(0.5f, 0.3f, 0.35f), new Vector3(0f, 0.15f, 0f), new Color(0.5f, 0.33f, 0.16f), mat);
					Primitive(obj, PrimitiveType.Cube, new Vector3(0.52f, 0.04f, 0.37f), new Vector3(0f, 0.3f, 0f), new Color(0.3f, 0.2f, 0.1f), mat);
				}
				QuestVisuals.ItemGlow(obj, new Color(0.9f, 0.4f, 0.32f), 0.28f);
			}, questItem: true);
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_EnhancementScroll_burden");
		if ((bool)prefab && (bool)prefab.GetComponent<ItemDrop>())
		{
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_MikiLetter", prefab);
			WorldItemPhysics.NormalizeClone(gameObject);
			ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
			FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
			}
			gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
			{
				m_shared = sharedData,
				m_dropPrefab = gameObject
			};
			sharedData.m_name = Tr.T("Miki Ninety's Final Letter");
			sharedData.m_description = Tr.T("A folded letter in a shaky hand. Use it to read it.");
			sharedData.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			sharedData.m_consumeStatusEffect = null;
			sharedData.m_maxStackSize = 1;
			sharedData.m_weight = 0.1f;
			sharedData.m_value = 0;
			ItemKit.Apply(sharedData, gameObject.name, ItemRole.Quest);
			Texture2D texture2D = LoadIcon("MikiLetter") ?? Icon(3);
			sharedData.m_icons = new Sprite[1] { Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f) };
			ScrollGlow(gameObject, new Color(0.95f, 0.5f, 0.4f), new Color(1f, 0.45f, 0.35f));
			if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
			{
				throw new Exception("Registration rejected: IT_MikiLetter");
			}
		}
		else
		{
			Make("IT_MikiLetter", Tr.T("Miki Ninety's Final Letter"), Tr.T("A folded letter in a shaky hand. Use it to read it."), 1, 0.1f, LoadIcon("MikiLetter") ?? Icon(3), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.07f, 0.16f, 0.07f), new Vector3(0f, 0.07f, 0f), new Color(0.85f, 0.78f, 0.55f), mat).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
			}, questItem: true);
		}
		Plugin.Instance.LoggerGarden("Quest items registered: Midka's supplies + Miki's letter");
	}

	private static bool CrateFromCargo()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_midka_field_medicine");
		if (!prefab || !prefab.GetComponent<ItemDrop>())
		{
			return false;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_MidkaSupplies", prefab);
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = Tr.T("Midka's Medical Supplies");
		sharedData.m_description = Tr.T("A sealed crate of bandages, herbs and salves that Midka buried for a darker day.");
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
		sharedData.m_maxStackSize = 1;
		sharedData.m_weight = 1f;
		sharedData.m_value = 0;
		ItemKit.Apply(sharedData, gameObject.name, ItemRole.Quest);
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			if (gameObject.transform.GetChild(num).name == "ImmersiveTrader_HildirCargo")
			{
				UnityEngine.Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
			}
		}
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		GardenVisual.PlaceModel(gameObject, "crate", 1f, Vector3.zero, Vector3.zero);
		QuestVisuals.ItemGlow(gameObject, new Color(0.9f, 0.4f, 0.32f), 0.28f);
		if (!gameObject.GetComponentInChildren<Collider>(includeInactive: true))
		{
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.center = new Vector3(0f, 0.14f, 0f);
			boxCollider.size = new Vector3(0.7f, 0.28f, 0.48f);
		}
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Registration rejected: IT_MidkaSupplies");
		}
		Plugin.Instance.LoggerGarden("Quest crate: cloned the Field Medicine cargo, ground model = our crate.");
		return true;
	}

	private static void RegisterWorldItems()
	{
		Texture2D texture2D = QuestVisuals.RenderIcon((GameObject g) =>
		{
			GardenVisual.PlaceModel(g, "satchel", 1f, Vector3.zero, Vector3.zero);
		}, 18f, 6f);
		Make("IT_Satchel", Tr.T("Troldad's Old Satchel"), Tr.T("A weathered leather pouch, tied up and forgotten. It smells of the Meadows and of a very small troll's childhood."), 1, 0.3f, LoadIcon("Satchel") ?? texture2D ?? SolidIcon(new Color(0.77f, 0.63f, 0.4f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "satchel", 0.2f, new Vector3(-78f, 0f, 0f), new Vector3(0f, 0.08f, 0f));
			QuestVisuals.ItemGlow(obj, new Color(0.8f, 0.55f, 0.28f), 0.2f);
		}, questItem: true);
		Texture2D texture2D2 = QuestVisuals.RenderIcon((GameObject g) =>
		{
			GardenVisual.PlaceModel(g, "clansign", 1f, Vector3.zero, Vector3.zero);
		}, 0f, 4f);
		Make("IT_ClanSign", Tr.T("Clan Banner"), Tr.T("A dark banner with the mark of a troll clan, cut loose from its rod. It glows faintly violet."), 1, 0.5f, LoadIcon("ClanSign") ?? texture2D2 ?? SolidIcon(new Color(0.35f, 0.2f, 0.55f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "clansign", 0.375f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.05f, 0f));
			QuestVisuals.Beacon(obj, new Color(0.62f, 0.34f, 1f), 1.3f, 5f, 0.55f);
		}, questItem: true);
		if (!CloneFrom("TrollHide", "IT_TornHide", Tr.T("Torn Troll Hide"), Tr.T("A torn, sun-bleached troll hide. It gives off a faint cold light."), (GameObject obj) =>
		{
			QuestVisuals.Tatter(obj);
			QuestVisuals.ItemGlow(obj, new Color(0.45f, 0.7f, 1f));
		}, (Sprite s) => QuestVisuals.TearIcon(s)))
		{
			Simple("IT_TornHide", Tr.T("Torn Troll Hide"), Tr.T("A torn, sun-bleached troll hide."), new Color(0.55f, 0.42f, 0.28f), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cube, new Vector3(0.4f, 0.04f, 0.3f), new Vector3(0f, 0.04f, 0f), new Color(0.5f, 0.38f, 0.25f), mat);
			});
		}
		if (!CloneFrom("GoblinTotem", "IT_JackieToy", Tr.T("Jackie's Toy"), Tr.T("An ugly little totem, chewed all over. Jackie would give his life for it."), (GameObject obj) =>
		{
			Light[] componentsInChildren = obj.GetComponentsInChildren<Light>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			ParticleSystemRenderer[] componentsInChildren2 = obj.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = false;
			}
			ParticleSystem[] componentsInChildren3 = obj.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren3.Length; i++)
			{
				ParticleSystem.EmissionModule emission = componentsInChildren3[i].emission;
				emission.enabled = false;
			}
			QuestVisuals.ItemGlow(obj, new Color(1f, 0.82f, 0.45f));
		}))
		{
			Simple("IT_JackieToy", Tr.T("Jackie's Toy"), Tr.T("An ugly little chewed thing."), new Color(0.6f, 0.35f, 0.35f), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Sphere, new Vector3(0.18f, 0.14f, 0.18f), new Vector3(0f, 0.1f, 0f), new Color(0.55f, 0.3f, 0.3f), mat);
			});
		}
		float toyHeight = QuestVisuals.PrefabHeight("GoblinTotem", 0.3f);
		Make("IT_Figurine", Tr.T("Troldad's Figurine"), Tr.T("A small clay figure with a face worn smooth by many hands. It is for the place where Troldad once lived."), 1, 0.3f, LoadIcon("Figurine") ?? SolidIcon(new Color(0.75f, 0.5f, 0.35f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "figurine", toyHeight, Vector3.zero, Vector3.zero);
			QuestVisuals.ItemGlow(obj, new Color(1f, 0.82f, 0.45f), Mathf.Max(0.15f, toyHeight * 0.5f));
		}, questItem: true);
		Make("IT_BaitFly", Tr.T("Hunter's Bait"), Tr.T("A fat fly rolled in pine resin. Greydwarfs can't resist it."), 1, 0.1f, LoadIcon("Fly") ?? SolidIcon(new Color(0.2f, 0.18f, 0.1f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "fly", 1f, Vector3.zero, Vector3.zero);
			QuestVisuals.ItemGlow(obj, new Color(0.95f, 0.75f, 0.3f), 0.15f);
		}, questItem: true);
		Plugin.Instance.LoggerGarden("Quest items registered: Troldad and Rudy items");
		static void Simple(string id, string name, string desc, Color color, Action<GameObject, Material> visual)
		{
			Make(id, name, desc, 1, 0.3f, SolidIcon(color), visual, questItem: true);
		}
	}

	private static Sprite IconSprite(string name)
	{
		Texture2D texture2D = LoadIcon(name);
		if (!(texture2D == null))
		{
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		}
		return null;
	}

	internal static void ScrollGlow(GameObject obj, Color tint, Color glow)
	{
		QuestVisuals.Tint(obj, tint, glow * 0.5f);
		Light[] componentsInChildren = obj.GetComponentsInChildren<Light>(includeInactive: true);
		Light[] array = componentsInChildren;
		foreach (Light obj2 in array)
		{
			obj2.color = glow;
			obj2.intensity = Mathf.Max(obj2.intensity, 0.6f);
		}
		if (componentsInChildren.Length == 0)
		{
			QuestVisuals.Glow(obj, glow, new Vector3(0f, 0.25f, 0f), 3f, 0.5f);
		}
	}

	private static void RegisterBook()
	{
		Color beige = new Color(0.92f, 0.76f, 0.5f);
		Make("IT_FishermanBook", Tr.T("Old Fisherman's Recipe Book"), Tr.T("A stained old book full of margin notes. Every page smells of smoke and fish."), 1, 0.2f, LoadIcon("Book") ?? Texture(book: true), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "book", 0.2f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.13f, 0f));
			QuestVisuals.Glow(obj, beige, new Vector3(0f, 0.3f, 0f), 3.5f);
			QuestVisuals.Beacon(obj, beige, 1.8f, 4f, 0.35f);
		});
	}

	private static void RegisterMokraItems()
	{
		Page("IT_RottenLetter", Tr.T("Rotten Letter"), Tr.T("More mould than paper. The ink has run into green clouds. Use it to read."), new Color(0.55f, 0.9f, 0.3f), new Color(0.5f, 0.9f, 0.25f), "RottenLetter");
		Page("IT_SmugglerLetters", Tr.T("Smuggler's Letter"), Tr.T("A damp letter, folded small. Use it to read."), new Color(0.5f, 0.7f, 0.95f), new Color(0.4f, 0.65f, 1f), "SmugglerLetter");
		Page("IT_GossipDiary", Tr.T("Old Swamp Diary"), Tr.T("A swollen little diary that spent years under a stone. Use it to read."), new Color(0.35f, 0.7f, 0.65f), new Color(0.3f, 0.85f, 0.75f), "SwampDiary");
		if (!CloneFrom("SilverNecklace", "IT_StinkAmulet", Tr.T("Foul Old Necklace"), Tr.T("Green, sticky and unspeakable. Somebody died wearing it. Mokra Dzika will adore it."), (GameObject obj) =>
		{
			ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
			shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			shared.m_equipStatusEffect = null;
			shared.m_setStatusEffect = null;
			QuestVisuals.Tint(obj, new Color(0.4f, 0.58f, 0.25f), new Color(0.08f, 0.22f, 0.04f));
			QuestVisuals.ItemGlow(obj, new Color(0.5f, 0.9f, 0.3f), 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, new Color(0.6f, 0.85f, 0.4f))))
		{
			Make("IT_StinkAmulet", Tr.T("Foul Old Necklace"), Tr.T("Green, sticky and unspeakable."), 1, 0.2f, SolidIcon(new Color(0.4f, 0.58f, 0.25f)), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Sphere, new Vector3(0.15f, 0.15f, 0.15f), new Vector3(0f, 0.1f, 0f), new Color(0.4f, 0.58f, 0.25f), mat);
			}, questItem: true);
		}
		Plugin.Instance.LoggerGarden("Quest items registered: Mokra Dzika items");
		static void Page(string id, string name, string desc, Color tint, Color glow, string iconFile)
		{
			if (!CloneFrom("ImmersiveTrader_EnhancementScroll_embers", id, name, desc, (GameObject obj) =>
			{
				ScrollGlow(obj, tint, glow);
			}, (Sprite s) => IconSprite(iconFile) ?? QuestVisuals.TintIcon(s, tint)))
			{
				Make(id, name, desc, 1, 0.1f, SolidIcon(tint), (GameObject obj, Material mat) =>
				{
					Primitive(obj, PrimitiveType.Cube, new Vector3(0.3f, 0.03f, 0.2f), new Vector3(0f, 0.04f, 0f), tint, mat);
				}, questItem: true);
			}
		}
	}

	private static void RegisterFriendshipItems()
	{
		Color warm = new Color(1f, 0.7f, 0.35f);
		if (!CloneFrom("ImmersiveTrader_EnhancementScroll_embers", "IT_TroldadRecipe", Tr.T("Troldad's Fish Stew"), Tr.T("A page in a big, careful hand, with a smear of berries in the corner. Use it to read."), (GameObject obj) =>
		{
			ScrollGlow(obj, warm, new Color(1f, 0.62f, 0.25f));
		}, (Sprite s) => LetterIcon(warm, s)))
		{
			Make("IT_TroldadRecipe", Tr.T("Troldad's Fish Stew"), Tr.T("A page in a big, careful hand, with a smear of berries in the corner. Use it to read."), 1, 0.1f, SolidIcon(warm), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cube, new Vector3(0.3f, 0.03f, 0.2f), new Vector3(0f, 0.04f, 0f), warm, mat);
			}, questItem: true);
		}
		Color moss = new Color(0.45f, 0.7f, 0.3f);
		if (!CloneFrom("MeadHealthMinor", "IT_MokraSalve", Tr.T("Mokra's Jar of Salve"), Tr.T("Half moss, half secrets. It smells like a wet grave and it does wonders for an old knee."), (GameObject obj) =>
		{
			QuestVisuals.Tint(obj, moss, new Color(0.1f, 0.2f, 0.05f));
			QuestVisuals.ItemGlow(obj, new Color(0.55f, 0.9f, 0.35f), 0.12f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, moss)))
		{
			Make("IT_MokraSalve", Tr.T("Mokra's Jar of Salve"), Tr.T("Half moss, half secrets. It smells like a wet grave and it does wonders for an old knee."), 1, 0.3f, SolidIcon(moss), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.14f, 0.1f, 0.14f), new Vector3(0f, 0.1f, 0f), moss, mat);
			}, questItem: true);
		}
		Color iron = new Color(0.75f, 0.8f, 0.9f);
		if (!CloneFrom("ImmersiveTrader_EnhancementScroll_embers", "IT_EncekOrder", Tr.T("Encek's Order"), Tr.T("A sealed order in a soldier's square hand, smelling of swamp and lamp oil. Use it to read."), (GameObject obj) =>
		{
			ScrollGlow(obj, iron, new Color(0.7f, 0.8f, 1f));
		}, (Sprite s) => LetterIcon(iron, s)))
		{
			Make("IT_EncekOrder", Tr.T("Encek's Order"), Tr.T("A sealed order in a soldier's square hand, smelling of swamp and lamp oil. Use it to read."), 1, 0.1f, SolidIcon(iron), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cube, new Vector3(0.3f, 0.03f, 0.2f), new Vector3(0f, 0.04f, 0f), iron, mat);
			}, questItem: true);
		}
		if (!CloneFrom("MeadTrollPheromones", "IT_MountainSpirit", Tr.T("Spirit of the Mountain"), Tr.T("Ylva's draught for the old altar on the summit. Use it on the statue.")))
		{
			Plugin.Instance.LoggerGarden("Ylva's draught: the game's MeadTrollPheromones is missing.");
		}
		Color glass = new Color(0.25f, 0.2f, 0.35f);
		if (!CloneFrom("Obsidian", "IT_YlvaObsidian", Tr.T("Ylva's Obsidian Shard"), Tr.T("A shard of mountain glass, knapped to an edge by a patient hand. It cuts before it touches."), (GameObject obj) =>
		{
			QuestVisuals.ItemGlow(obj, new Color(0.6f, 0.5f, 1f), 0.12f);
		}))
		{
			Make("IT_YlvaObsidian", Tr.T("Ylva's Obsidian Shard"), Tr.T("A shard of mountain glass, knapped to an edge by a patient hand. It cuts before it touches."), 1, 0.5f, SolidIcon(glass), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cube, new Vector3(0.2f, 0.06f, 0.1f), new Vector3(0f, 0.05f, 0f), glass, mat);
			}, questItem: true);
		}
		Plugin.Instance.LoggerGarden("Quest items registered: Troldad's recipe, Mokra's salve, Encek's order, Ylva's obsidian");
		Scroll("IT_StolenPlans", Tr.T("The Cultists' Plans"), Tr.T("A stiff sheet in a cramped hand, cold to the touch. Use it to read."), new Color(0.6f, 0.8f, 1f));
		Scroll("IT_CultistMap", "Tann-ka Vhal", Tr.T("The last page of their plans: a road, the sea and a chest. Their tongue is hard to make out. Luckily there are pictures. Use it to read."), new Color(0.95f, 0.55f, 0.45f));
		Scroll("IT_CultistRoutes", "Naa-ka Vhal", Tr.T("Another page of theirs: ships, their roads and what they carry. Their tongue is hard to make out. Luckily there are pictures. Use it to read."), new Color(0.4f, 0.78f, 0.85f));
		Color gold = new Color(1f, 0.78f, 0.25f);
		Texture2D texture2D = LoadIcon("ClanSign");
		Make("IT_MerchantBanner", Tr.T("Merchant Banner"), Tr.T("The banner of the merchant ships, gold under the salt. It is all that is left of them."), 1, 0.5f, (texture2D != null) ? QuestVisuals.Gild(texture2D, gold) : SolidIcon(gold), (GameObject obj, Material mat) =>
		{
			QuestVisuals.Gild(GardenVisual.PlaceModel(obj, "clansign", 0.375f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.05f, 0f)), gold);
			QuestVisuals.Beacon(obj, gold, 1.3f, 5f, 0.55f);
		}, questItem: true);
		QuestHideout.Treasure[] treasures = QuestHideout.Treasures;
		foreach (QuestHideout.Treasure treasure in treasures)
		{
			QuestHideout.Treasure treasure2 = treasure;
			if (!CloneFrom(treasure2.Source, treasure2.Item, Tr.T(treasure2.Name), Tr.T("Taken from the pirates' hideout. Hrothgar is waiting for it."), (GameObject obj) =>
			{
				ItemDrop component = obj.GetComponent<ItemDrop>();
				component.m_autoPickup = true;
				ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
				shared.m_weight = treasure2.Weight;
				shared.m_maxStackSize = 1;
				shared.m_dlc = "";
				QuestVisuals.ItemGlow(obj, treasure2.Glow, 0.15f);
			}))
			{
				Make(treasure2.Item, Tr.T(treasure2.Name), Tr.T("Taken from the pirates' hideout. Hrothgar is waiting for it."), 1, treasure2.Weight, SolidIcon(treasure2.Glow), (GameObject obj, Material mat) =>
				{
					Primitive(obj, PrimitiveType.Cube, new Vector3(0.4f, 0.3f, 0.3f), new Vector3(0f, 0.15f, 0f), treasure2.Glow, mat);
				}, questItem: true);
			}
		}
		Scroll("IT_CalmingRecipe", Tr.T("The Rite of Calm"), Tr.T("An old parchment, brittle with frost. The last lines are faint. Use it to read."), new Color(0.9f, 0.85f, 0.6f));
		Copy("DragonEgg", "IT_HrothgarEgg", Tr.T("Hrothgar's Dragon Egg"), Tr.T("Troldad sold it for a barrel of fish and a rope toy, thinking it a pretty stone for his dog. The Mother is counting her eggs. Get it home before she finishes."), new Color(0.5f, 0.9f, 1f), 50f, 1, portal: false);
		Copy("MeadFrostResist", "IT_YlvaFrostMead", Tr.T("Ylva's Frost Brew"), Tr.T("Brewed so that a certain man can leave the mountain. Not for you."), new Color(0.6f, 0.85f, 1f), 1f, 1, portal: true);
		Color moon = QuestVisuals.Moonshine;
		if (!CloneFrom("BarleyWine", "IT_RagnarMoonshine", Tr.T("Ragnar's Moonshine"), Tr.T("It could strip the paint off a longship. Stolen, so it tastes right."), (GameObject obj) =>
		{
			ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
			shared.m_weight = 1f;
			shared.m_maxStackSize = 1;
			shared.m_teleportable = true;
			QuestVisuals.Tint(obj, moon, QuestVisuals.MoonshineDeep);
			QuestVisuals.ItemGlow(obj, moon, 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, moon)))
		{
			Copy("MeadTasty", "IT_RagnarMoonshine", Tr.T("Ragnar's Moonshine"), Tr.T("It could strip the paint off a longship. Stolen, so it tastes right."), moon, 1f, 1, portal: true);
		}
		Copy("Thistle", "IT_RiteHerbs", Tr.T("Rite Herbs"), Tr.T("Midka's herbs for Ylva's rite. Their smell pulls the worst things out of their sleep. They will not pass through a portal."), new Color(0.6f, 1f, 0.5f), 0.3f, 5, portal: false);
		Copy("Dandelion", "IT_BjarkiHerbs", Tr.T("Bjarki's Calming Herbs"), Tr.T("Dried in the shade, never in the sun. There is no hunger in their smell."), new Color(1f, 0.9f, 0.5f), 0.3f, 1, portal: true);
		Plugin.Instance.LoggerGarden("Quest items registered: Mountains (plans, egg, frost brew, moonshine, rite herbs, rite parchment, Bjarki's herbs)");
		Scroll("IT_RagnarLetter", Tr.T("Ragnar's Love Letter"), Tr.T("A sealed letter that smells of moonshine and bad decisions. Ragnar says it is confidential. Use it to read it, but not within earshot of him."), new Color(1f, 0.6f, 0.72f), rotten: false);
		Color netGreen = new Color(0.75f, 0.92f, 0.5f);
		Make("IT_MokraFlyTrap", Tr.T("Mokra's Fly-Eater"), Tr.T("A fat green plant in a lump of swamp earth, with a hungry grip. Mokra Dzika lent it to a moonshine man on the plains, and would like it back."), 1, 0.6f, TightTex(LoadIcon("MokraFlyEater")) ?? Texture(book: false), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "flytrap", 1f, Vector3.zero, Vector3.zero);
			QuestVisuals.ItemGlow(obj, netGreen, 0.15f);
		}, questItem: true);
		Color ember = new Color(1f, 0.55f, 0.3f);
		if (!CloneFrom("TrinketCarapaceEitr", "IT_DragonRepellent", Tr.T("Hrothgar's Dragon Repellent"), Tr.T("A charm that smells of burnt dragon. Hrothgar lent it to a swamp woman for one night, in the spring."), (GameObject obj) =>
		{
			Plain(obj);
			QuestVisuals.ItemGlow(obj, ember, 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, ember)))
		{
			Copy("Carapace", "IT_DragonRepellent", Tr.T("Hrothgar's Dragon Repellent"), Tr.T("A charm that smells of burnt dragon. Hrothgar lent it to a swamp woman for one night, in the spring."), ember, 0.5f, 1, portal: true);
		}
		Color glassBlue = new Color(0.6f, 0.85f, 1f);
		if (!CloneFrom("BlobVial", "IT_MeasuringCylinder", Tr.T("Ragnar's Measuring Cylinder"), Tr.T("Glass, with little lines on it. Ragnar lent it years ago and has been going on about it ever since."), (GameObject obj) =>
		{
			Plain(obj);
			QuestVisuals.ItemGlow(obj, glassBlue, 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, glassBlue)))
		{
			Copy("MeadHealthMinor", "IT_MeasuringCylinder", Tr.T("Ragnar's Measuring Cylinder"), Tr.T("Glass, with little lines on it. Ragnar lent it years ago and has been going on about it ever since."), glassBlue, 0.5f, 1, portal: true);
		}
		Color tarBrown = new Color(0.9f, 0.68f, 0.4f);
		Make("IT_RagnarBook", Tr.T("Ragnar's Lost Book"), Tr.T("A fat little book, black with tar at one corner. It smells of moonshine. Ragnar never let it out of his sight, until he did."), 1, 0.3f, LoadIcon("Book") ?? Texture(book: true), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "book", 0.2f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.13f, 0f));
			QuestVisuals.Glow(obj, tarBrown, new Vector3(0f, 0.3f, 0f), 3.5f);
			QuestVisuals.Beacon(obj, tarBrown, 1.8f, 4f, 0.35f);
		}, questItem: true);
		Color tillBrown = new Color(0.7f, 0.5f, 0.3f);
		if (!CloneFrom("Cultivator", "IT_BjarkiCultivator", Tr.T("Bjarki's Old Cultivator"), Tr.T("A cultivator that has been in the Goldtooth family for generations. Grey wood, sound teeth, a lifetime of furrows. It tills nothing for you."), (GameObject obj) =>
		{
			Plain(obj);
			QuestVisuals.ItemGlow(obj, tillBrown, 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, tillBrown)))
		{
			Copy("Flax", "IT_BjarkiCultivator", Tr.T("Bjarki's Old Cultivator"), Tr.T("A cultivator that has been in the Goldtooth family for generations. It tills nothing for you."), tillBrown, 2f, 1, portal: true);
		}
		Scroll("IT_TyrronLetter", Tr.T("Tyrron's Strategy Letter"), Tr.T("A short letter in a hurried hand. A strategy against mosquitoes, ten seconds long. Use it to read."), new Color(0.6f, 0.85f, 1f));
		Plugin.Instance.LoggerGarden("Quest items registered: Plains (love letter, fly-eater, dragon repellent, measuring cylinder, Ragnar's book, Bjarki's cultivator, Tyrron's letter)");
		Make("IT_TyrronBanner", Tr.T("Tyrron's War Banner"), Tr.T("A war banner Tyrron borrowed from Encek and planted on a rock top, to see who would climb up for it. It glows faintly violet."), 3, 0.5f, LoadIcon("ClanSign") ?? SolidIcon(new Color(0.35f, 0.2f, 0.55f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "clansign", 0.375f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.05f, 0f));
			QuestVisuals.Beacon(obj, new Color(0.62f, 0.34f, 1f), 1.3f, 5f, 0.55f);
		}, questItem: true);
		if (!CloneFrom("IT_MidkaSupplies", "IT_ZenekSupplies", Tr.T("Medical Supplies for Zenek"), "Bandages, burn salve and something for the head, packed by Midka for Zenek in the Ashlands. Tied with Midka's own knot."))
		{
			Make("IT_ZenekSupplies", Tr.T("Medical Supplies for Zenek"), "Bandages, burn salve and something for the head, packed by Midka for Zenek in the Ashlands. Tied with Midka's own knot.", 1, 1f, Icon(2), (GameObject obj, Material mat) =>
			{
				GardenVisual.PlaceModel(obj, "crate", 1f, Vector3.zero, Vector3.zero);
			}, questItem: true);
		}
		Plugin.Instance.LoggerGarden("Quest items registered: Mistlands (Tyrron's war banner, medical supplies for Zenek)");
		static void Copy(string source, string id, string name, string desc, Color tint, float weight, int stack, bool portal)
		{
			if (!CloneFrom(source, id, name, desc, (GameObject obj) =>
			{
				ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
				shared.m_weight = weight;
				shared.m_maxStackSize = stack;
				shared.m_teleportable = portal;
				QuestVisuals.ItemGlow(obj, tint, 0.15f);
			}))
			{
				Make(id, name, desc, stack, weight, SolidIcon(tint), (GameObject obj, Material mat) =>
				{
					Primitive(obj, PrimitiveType.Sphere, new Vector3(0.25f, 0.25f, 0.25f), new Vector3(0f, 0.15f, 0f), tint, mat);
				}, questItem: true);
			}
		}
		static void Plain(GameObject obj)
		{
			ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
			shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			shared.m_equipStatusEffect = null;
			shared.m_setStatusEffect = null;
		}
		static void Scroll(string id, string name, string desc, Color tint, bool rotten = true)
		{
			if (!CloneFrom("ImmersiveTrader_EnhancementScroll_embers", id, name, desc, (GameObject obj) =>
			{
				ScrollGlow(obj, tint, tint);
			}, (Sprite s) => (!rotten) ? QuestVisuals.TintIcon(s, tint) : LetterIcon(tint, s)))
			{
				Make(id, name, desc, 1, 0.1f, SolidIcon(tint), (GameObject obj, Material mat) =>
				{
					Primitive(obj, PrimitiveType.Cube, new Vector3(0.3f, 0.03f, 0.2f), new Vector3(0f, 0.04f, 0f), tint, mat);
				}, questItem: true);
			}
		}
	}

	private static void RegisterGrelkaItems()
	{
		Color sapGreen = new Color(0.6f, 0.9f, 0.4f);
		Make("IT_GrelkaSapCollector", Tr.T("Sap Extractor"), Tr.T("A small Dvergr sap extractor, light enough to carry. Set it on a root of the great tree."), 1, 2f, SolidIcon(sapGreen), (GameObject obj, Material mat) =>
		{
			if (!CopyVisual(obj, new string[1] { "piece_sapcollector" }, 0.3f))
			{
				Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.16f, 0.22f, 0.16f), new Vector3(0f, 0.11f, 0f), new Color(0.55f, 0.4f, 0.22f), mat);
			}
			QuestVisuals.ItemGlow(obj, sapGreen, 0.15f);
		});
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("piece_sapcollector");
			Piece piece = (prefab ? prefab.GetComponent<Piece>() : null);
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("IT_GrelkaSapCollector");
			ItemDrop itemDrop = (prefab2 ? prefab2.GetComponent<ItemDrop>() : null);
			if (piece != null && piece.m_icon != null && itemDrop != null)
			{
				itemDrop.m_itemData.m_shared.m_icons = new Sprite[1] { piece.m_icon };
			}
			else
			{
				Plugin.Instance.LoggerGarden("Sap Extractor: the game's piece icon was not found; a flat icon is used.");
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Sap Extractor: the game's piece icon could not be used: " + ex.Message);
		}
		Color coreCyan = new Color(0.4f, 0.9f, 1f);
		string english = Tr.N("Mistland Core");
		string english2 = Tr.N("A small core the Dvergr use to power their defenses. It hums faintly, as if it were thinking.");
		Action<GameObject> post = (GameObject obj) =>
		{
			ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
			StripWeapon(shared);
			shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			shared.m_weight = 0.4f;
			shared.m_maxStackSize = 1;
			shared.m_teleportable = true;
			ItemKit.Apply(shared, obj.name, ItemRole.Quest);
		};
		if (!CloneFrom("StaffFrostOrbs", "IT_GrelkaMistCore", Tr.T(english), Tr.T(english2), post) && !CloneFrom("Wisp", "IT_GrelkaMistCore", Tr.T(english), Tr.T(english2), post))
		{
			Make("IT_GrelkaMistCore", Tr.T(english), Tr.T(english2), 1, 0.4f, SolidIcon(coreCyan), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Sphere, new Vector3(0.11f, 0.11f, 0.11f), new Vector3(0f, 0.11f, 0f), new Color(0.25f, 0.55f, 0.7f), mat);
				QuestVisuals.ItemGlow(obj, coreCyan, 0.18f);
			}, questItem: true);
		}
		GameObject prefab3 = PrefabManager.Instance.GetPrefab("ImmersiveTrader_EnhancementScroll_burden");
		if ((bool)prefab3 && (bool)prefab3.GetComponent<ItemDrop>())
		{
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_GrelkaGrandfatherLetter", prefab3);
			WorldItemPhysics.NormalizeClone(gameObject);
			ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
			FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab3.GetComponent<ItemDrop>().m_itemData.m_shared));
			}
			gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
			{
				m_shared = sharedData,
				m_dropPrefab = gameObject
			};
			sharedData.m_name = Tr.T("A Weekly Letter");
			sharedData.m_description = Tr.T("A folded letter in a steady, careful hand. Use it to read it.");
			sharedData.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			sharedData.m_consumeStatusEffect = null;
			sharedData.m_maxStackSize = 1;
			sharedData.m_weight = 0.1f;
			sharedData.m_value = 0;
			ItemKit.Apply(sharedData, gameObject.name, ItemRole.Quest);
			Texture2D texture2D = LetterTex(new Color(1f, 0.5f, 0.35f)) ?? LoadIcon("GrelkaGrandfatherLetter") ?? Icon(3);
			sharedData.m_icons = new Sprite[1] { Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f) };
			ScrollGlow(gameObject, new Color(0.95f, 0.5f, 0.4f), new Color(1f, 0.45f, 0.35f));
			if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
			{
				throw new Exception("Registration rejected: IT_GrelkaGrandfatherLetter");
			}
		}
		else
		{
			Make("IT_GrelkaGrandfatherLetter", Tr.T("A Weekly Letter"), Tr.T("A folded letter in a steady, careful hand. Use it to read it."), 1, 0.1f, LoadIcon("GrelkaGrandfatherLetter") ?? Icon(3), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cylinder, new Vector3(0.07f, 0.16f, 0.07f), new Vector3(0f, 0.07f, 0f), new Color(0.85f, 0.78f, 0.55f), mat).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
			}, questItem: true);
		}
		Color fireOrange = new Color(1f, 0.55f, 0.2f);
		if (!CloneFrom("BombBlob_Lava", "IT_GrelkaFirebug", Tr.T("Grelka's Firebug"), Tr.T("A sealed lava-blob charm from an Ashlands trader. One touch and it wants to burn."), (GameObject obj) =>
		{
			ItemDrop.ItemData.SharedData shared = obj.GetComponent<ItemDrop>().m_itemData.m_shared;
			shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
			shared.m_maxStackSize = 1;
			ItemKit.Apply(shared, obj.name, ItemRole.Quest);
			shared.m_consumeStatusEffect = null;
			shared.m_attackStatusEffect = null;
			shared.m_damageModifiers?.Clear();
			QuestVisuals.ItemGlow(obj, fireOrange, 0.15f);
		}, (Sprite s) => QuestVisuals.TintIcon(s, fireOrange)))
		{
			Make("IT_GrelkaFirebug", Tr.T("Grelka's Firebug"), Tr.T("A sealed lava-blob charm from an Ashlands trader. One touch and it wants to burn."), 1, 0.5f, SolidIcon(fireOrange), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Sphere, new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0f, 0.12f, 0f), fireOrange, mat);
			}, questItem: true);
		}
		Plugin.Instance.LoggerGarden("Quest items registered: Grelka (sap collector, Mistland Core, grandfather's letter, firebug)");
	}

	private static void RegisterEncekItems()
	{
		if (!CloneFrom("ImmersiveTrader_EnhancementScroll_embers", "IT_EncekNotes", Tr.T("Encek's Expedition Notes"), Tr.T("Smudged pages, coffee-brown with swamp water. Use them to read."), (GameObject obj) =>
		{
			ScrollGlow(obj, new Color(1f, 0.72f, 0.3f), new Color(1f, 0.65f, 0.25f));
		}, (Sprite s) => IconSprite("EncekNotes") ?? s))
		{
			Make("IT_EncekNotes", Tr.T("Encek's Expedition Notes"), Tr.T("Smudged pages, coffee-brown with swamp water. Use them to read."), 1, 0.1f, SolidIcon(new Color(0.8f, 0.7f, 0.5f)), (GameObject obj, Material mat) =>
			{
				Primitive(obj, PrimitiveType.Cube, new Vector3(0.3f, 0.03f, 0.2f), new Vector3(0f, 0.04f, 0f), new Color(0.8f, 0.7f, 0.5f), mat);
			}, questItem: true);
		}
		Make("IT_WarBanner", Tr.T("Encek's War Banner"), Tr.T("A dark banner with the mark of a battle-scarred clan, cut loose from its rod. It glows faintly violet."), 1, 0.5f, LoadIcon("ClanSign") ?? SolidIcon(new Color(0.35f, 0.2f, 0.55f)), (GameObject obj, Material mat) =>
		{
			GardenVisual.PlaceModel(obj, "clansign", 0.375f, new Vector3(-90f, 0f, 0f), new Vector3(0f, 0.05f, 0f));
			QuestVisuals.Beacon(obj, new Color(0.62f, 0.34f, 1f), 1.3f, 5f, 0.55f);
		}, questItem: true);
		Plugin.Instance.LoggerGarden("Quest items registered: Encek notes and war banner");
	}

	private static void StripWeapon(ItemDrop.ItemData.SharedData s)
	{
		ItemDrop.ItemData.SharedData obj = new ItemDrop.ItemData.SharedData();
		HashSet<string> hashSet = new HashSet<string>
		{
			"m_name", "m_description", "m_icons", "m_maxStackSize", "m_weight", "m_value", "m_teleportable", "m_questItem", "m_hoverOffset", "m_variants",
			"m_autoStack"
		};
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (!fieldInfo.IsStatic && !hashSet.Contains(fieldInfo.Name))
			{
				object obj2 = fieldInfo.GetValue(obj);
				if (obj2 == null && (fieldInfo.FieldType == typeof(Attack) || fieldInfo.FieldType == typeof(EffectList)))
				{
					obj2 = Activator.CreateInstance(fieldInfo.FieldType);
				}
				fieldInfo.SetValue(s, obj2);
			}
		}
		s.m_itemType = ItemDrop.ItemData.ItemType.Misc;
		s.m_skillType = Skills.SkillType.None;
		s.m_animationState = ItemDrop.ItemData.AnimationState.Unarmed;
		s.m_useDurability = false;
		s.m_canBeReparied = false;
		s.m_destroyBroken = false;
		s.m_maxDurability = 0f;
		s.m_durabilityPerLevel = 0f;
		s.m_useDurabilityDrain = 0f;
		s.m_durabilityDrain = 0f;
	}

	private static bool CloneFrom(string sourceName, string id, string name, string description, Action<GameObject> post = null, Func<Sprite, Sprite> icon = null)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(sourceName);
		if (!prefab || !prefab.GetComponent<ItemDrop>())
		{
			return false;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(id, prefab);
		if (sourceName.StartsWith("ImmersiveTrader_EnhancementScroll_"))
		{
			WorldItemPhysics.NormalizeClone(gameObject);
		}
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = name;
		sharedData.m_description = description;
		sharedData.m_maxStackSize = 1;
		ItemKit.Apply(sharedData, id, ItemRole.Quest);
		sharedData.m_value = 0;
		sharedData.m_consumeStatusEffect = null;
		if (sharedData.m_itemType == ItemDrop.ItemData.ItemType.Consumable)
		{
			sharedData.m_itemType = ItemDrop.ItemData.ItemType.Misc;
		}
		if (icon != null && sharedData.m_icons != null && sharedData.m_icons.Length != 0)
		{
			sharedData.m_icons = new Sprite[1] { icon(sharedData.m_icons[0]) };
		}
		post?.Invoke(gameObject);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Registration rejected: " + id);
		}
		return true;
	}

	private static Texture2D SolidIcon(Color color)
	{
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			filterMode = FilterMode.Point
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = Vector2.Distance(new Vector2(j, i), new Vector2(31.5f, 31.5f));
				int x = j;
				int y = i;
				Color color2;
				if (num < 22f)
				{
					color2 = ((num < 18f) ? color : (color * 0.6f));
				}
				else
				{
					color2 = new Color(0f, 0f, 0f, 0f);
				}
				texture2D.SetPixel(x, y, color2);
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	private static Texture2D Icon(int kind)
	{
		Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			filterMode = FilterMode.Point
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				t.SetPixel(j, i, new Color(0f, 0f, 0f, 0f));
			}
		}
		if (kind == 2)
		{
			Rect(10, 14, 54, 48, new Color(0.3f, 0.18f, 0.08f));
			Rect(12, 16, 52, 46, new Color(0.52f, 0.35f, 0.18f));
			Rect(10, 30, 54, 34, new Color(0.3f, 0.18f, 0.08f));
			Rect(28, 20, 36, 42, new Color(0.85f, 0.1f, 0.1f));
			Rect(20, 28, 44, 36, new Color(0.85f, 0.1f, 0.1f));
		}
		else
		{
			Rect(12, 24, 52, 42, new Color(0.88f, 0.8f, 0.6f));
			Rect(12, 22, 52, 26, new Color(0.7f, 0.6f, 0.4f));
			Rect(12, 40, 52, 44, new Color(0.7f, 0.6f, 0.4f));
			Rect(8, 20, 14, 46, new Color(0.5f, 0.33f, 0.16f));
			Rect(50, 20, 56, 46, new Color(0.5f, 0.33f, 0.16f));
			Rect(20, 30, 44, 32, new Color(0.25f, 0.2f, 0.15f));
			Rect(20, 35, 40, 37, new Color(0.25f, 0.2f, 0.15f));
		}
		t.Apply();
		return t;
		void Rect(int x0, int y0, int x1, int y1, Color c)
		{
			for (int k = y0; k < y1; k++)
			{
				for (int l = x0; l < x1; l++)
				{
					t.SetPixel(l, k, c);
				}
			}
		}
	}

	private static bool BookFromScroll()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_EnhancementScroll_frost");
		if (!prefab || !prefab.GetComponent<ItemDrop>())
		{
			return false;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_FishermanBook", prefab);
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = Tr.T("Old Fisherman's Recipe Book");
		sharedData.m_description = Tr.T("A stained blue book full of margin notes. Every page smells of smoke and fish.");
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
		sharedData.m_consumeStatusEffect = null;
		sharedData.m_maxStackSize = 1;
		sharedData.m_weight = 0.2f;
		sharedData.m_value = 0;
		Texture2D texture2D = Texture(book: true);
		sharedData.m_icons = new Sprite[1] { Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f) };
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Registration rejected: IT_FishermanBook");
		}
		Plugin.Instance.LoggerGarden("Quest book: cloned the ImmersiveTrader scroll model.");
		return true;
	}

	private static void AddFloating(GameObject obj)
	{
		if ((bool)obj.GetComponent<Floating>())
		{
			return;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Wood");
		Floating floating = (prefab ? prefab.GetComponent<Floating>() : null);
		if ((bool)floating)
		{
			Floating obj2 = obj.AddComponent<Floating>();
			FieldInfo[] fields = typeof(Floating).GetFields(BindingFlags.Instance | BindingFlags.Public);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(obj2, fieldInfo.GetValue(floating));
			}
		}
	}

	private static void RegisterTrophy()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("TrophySerpent");
		if (!prefab)
		{
			throw new Exception("TrophySerpent not found");
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_TrophyBrinewyrm", prefab);
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = Tr.T("Brinewyrm Trophy");
		sharedData.m_description = Tr.T("The head of a Brinewyrm, still dripping brine. Not even the old Fisherman's tales were this big.");
		Texture2D texture2D = LoadIcon("TrophyBrinewyrm");
		if (texture2D != null)
		{
			sharedData.m_icons = new Sprite[1] { Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f) };
		}
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		Color teal = new Color(0.16f, 0.55f, 0.52f);
		Color color = new Color(0.85f, 0.18f, 0.1f);
		Renderer[] array = componentsInChildren;
		foreach (Renderer obj in array)
		{
			Material[] sharedMaterials = obj.sharedMaterials.Select((Material m) =>
			{
				Material material2 = new Material(m);
				if (material2.HasProperty("_Color"))
				{
					material2.SetColor("_Color", teal);
				}
				return material2;
			}).ToArray();
			obj.sharedMaterials = sharedMaterials;
		}
		Material material = ((componentsInChildren.Length != 0) ? componentsInChildren[0].sharedMaterial : null);
		Bounds bounds = ((componentsInChildren.Length != 0) ? componentsInChildren[0].bounds : new Bounds(Vector3.zero, Vector3.one * 0.4f));
		array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		if ((bool)material)
		{
			Vector3 extents = bounds.extents;
			Vector3 center = bounds.center;
			for (int num = -1; num <= 1; num++)
			{
				Primitive(gameObject, PrimitiveType.Cube, new Vector3(extents.x * 0.12f, extents.y * 0.55f, extents.z * 0.14f), center + new Vector3(0f, extents.y * 0.95f, (float)num * extents.z * 0.5f), color, material).transform.localRotation = Quaternion.Euler((float)num * 18f, 0f, 0f);
			}
			float[] array2 = new float[2] { -1f, 1f };
			foreach (float num2 in array2)
			{
				Primitive(gameObject, PrimitiveType.Cube, new Vector3(extents.x * 0.1f, extents.y * 0.6f, extents.z * 0.55f), center + new Vector3(num2 * extents.x * 0.95f, extents.y * 0.1f, (0f - extents.z) * 0.2f), color, material).transform.localRotation = Quaternion.Euler(0f, 0f, num2 * 28f);
			}
		}
		AddFloating(gameObject);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Registration rejected: IT_TrophyBrinewyrm");
		}
		ItemKit.Apply(sharedData, "IT_TrophyBrinewyrm", ItemRole.Quest);
	}

	internal static void DropTrophy(Vector3 pos, string questId)
	{
		GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab("TrophySerpent") : null);
		if ((bool)gameObject)
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, pos + Vector3.up * 1.5f, Quaternion.identity);
			ItemDrop component = gameObject2.GetComponent<ItemDrop>();
			if ((bool)component)
			{
				component.SetStack(1);
			}
			QuestLoot.Tag(gameObject2, questId);
		}
	}

	private static Texture2D LoadIcon(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("IT.QuestIcons." + name + ".png");
		if (stream == null)
		{
			return null;
		}
		byte[] array = new byte[stream.Length];
		stream.Read(array, 0, array.Length);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		texture2D.LoadImage(array);
		texture2D.filterMode = FilterMode.Point;
		return texture2D;
	}

	private static Texture2D LetterTex(Color target)
	{
		try
		{
			Texture2D texture2D = LoadIcon("RottenLetter");
			if (texture2D == null)
			{
				return null;
			}
			Color[] pixels = texture2D.GetPixels();
			Color.RGBToHSV(target, out var H, out var S, out var _);
			float num = Mathf.Clamp(S / 0.8f, 0.35f, 1f);
			bool flag = H > 0.05f && H < 0.16f;
			for (int i = 0; i < pixels.Length; i++)
			{
				Color rgbColor = pixels[i];
				if (!(rgbColor.a < 0.02f))
				{
					Color.RGBToHSV(rgbColor, out var H2, out var S2, out var V2);
					if (!(S2 < 0.15f) && (flag || !(H2 > 0.05f) || !(H2 < 0.16f)))
					{
						Color color = Color.HSVToRGB(H, Mathf.Clamp01(S2 * num), V2);
						pixels[i] = new Color(color.r, color.g, color.b, rgbColor.a);
					}
				}
			}
			Texture2D texture2D2 = new Texture2D(texture2D.width, texture2D.height, TextureFormat.RGBA32, mipChain: false);
			texture2D2.SetPixels(pixels);
			texture2D2.Apply();
			texture2D2.filterMode = FilterMode.Point;
			return texture2D2;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Letter icon failed: " + ex.Message);
			return null;
		}
	}

	internal static Sprite LetterIcon(Color target, Sprite fallback)
	{
		Texture2D texture2D = LetterTex(target);
		if (!(texture2D == null))
		{
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		}
		return QuestVisuals.TintIcon(fallback, target);
	}

	private static Texture2D TightTex(Texture2D src)
	{
		if (src == null)
		{
			return null;
		}
		try
		{
			Color[] pixels = src.GetPixels();
			int width = src.width;
			int height = src.height;
			int num = width;
			int num2 = height;
			int num3 = -1;
			int num4 = -1;
			for (int i = 0; i < height; i++)
			{
				for (int j = 0; j < width; j++)
				{
					if (pixels[i * width + j].a > 0.08f)
					{
						if (j < num)
						{
							num = j;
						}
						if (j > num3)
						{
							num3 = j;
						}
						if (i < num2)
						{
							num2 = i;
						}
						if (i > num4)
						{
							num4 = i;
						}
					}
				}
			}
			if (num3 < num)
			{
				return src;
			}
			int num5 = Mathf.Max(num3 - num + 1, num4 - num2 + 1) + Mathf.Max(4, (int)((float)Mathf.Max(num3 - num, num4 - num2) * 0.08f));
			Texture2D texture2D = new Texture2D(num5, num5, TextureFormat.RGBA32, mipChain: false);
			Color[] pixels2 = new Color[num5 * num5];
			texture2D.SetPixels(pixels2);
			int x = (num5 - (num3 - num + 1)) / 2;
			int y = (num5 - (num4 - num2 + 1)) / 2;
			texture2D.SetPixels(x, y, num3 - num + 1, num4 - num2 + 1, src.GetPixels(num, num2, num3 - num + 1, num4 - num2 + 1));
			texture2D.Apply();
			texture2D.filterMode = FilterMode.Point;
			return texture2D;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Icon crop failed: " + ex.Message);
			return src;
		}
	}

	private static bool CopyVisual(GameObject parent, string[] prefabNames, float scale)
	{
		GameObject gameObject = null;
		foreach (string name in prefabNames)
		{
			gameObject = PrefabManager.Instance.GetPrefab(name);
			if ((bool)gameObject)
			{
				break;
			}
		}
		if (!gameObject)
		{
			return false;
		}
		LODGroup component = gameObject.GetComponent<LODGroup>();
		MeshRenderer[] array = (component ? component.GetLODs()[0].renderers.OfType<MeshRenderer>().ToArray() : gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true));
		GameObject gameObject2 = new GameObject("barrel");
		gameObject2.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject2.transform.localScale = Vector3.one * scale;
		int num = 0;
		MeshRenderer[] array2 = array;
		foreach (MeshRenderer meshRenderer in array2)
		{
			MeshFilter component2 = meshRenderer.GetComponent<MeshFilter>();
			if ((bool)component2 && (bool)component2.sharedMesh)
			{
				GameObject gameObject3 = new GameObject(meshRenderer.name);
				gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
				gameObject3.transform.localPosition = gameObject.transform.InverseTransformPoint(meshRenderer.transform.position);
				gameObject3.transform.localRotation = Quaternion.Inverse(gameObject.transform.rotation) * meshRenderer.transform.rotation;
				gameObject3.transform.localScale = meshRenderer.transform.lossyScale;
				gameObject3.AddComponent<MeshFilter>().sharedMesh = component2.sharedMesh;
				gameObject3.AddComponent<MeshRenderer>().sharedMaterials = meshRenderer.sharedMaterials;
				num++;
			}
		}
		Plugin.Instance.LoggerGarden("Quest barrel: copied " + num + " mesh(es) from '" + gameObject.name + "'.");
		if (num == 0)
		{
			UnityEngine.Object.DestroyImmediate(gameObject2);
			return false;
		}
		return true;
	}

	internal static GameObject FindRemainsPrefab()
	{
		if (remainsSearched)
		{
			return remainsPrefab;
		}
		remainsSearched = true;
		GameObject prefab = ZNetScene.instance.GetPrefab("Pickable_ForestCryptRemains02");
		if ((bool)prefab)
		{
			remainsPrefab = prefab;
			Plugin.Instance.LoggerGarden("Quest remains: using Pickable_ForestCryptRemains02 (static copy).");
			return remainsPrefab;
		}
		List<GameObject> list = new List<GameObject>();
		foreach (GameObject prefab2 in ZNetScene.instance.m_prefabs)
		{
			if ((bool)prefab2)
			{
				string text = prefab2.name.ToLowerInvariant();
				if ((text.Contains("remains") || text.Contains("skeleton") || text.Contains("bonepile") || text.Contains("ribcage") || text.Contains("skull")) && !prefab2.GetComponent<Character>() && !prefab2.GetComponent<ItemDrop>() && !prefab2.GetComponent<Projectile>() && !prefab2.GetComponent<Aoe>())
				{
					list.Add(prefab2);
				}
			}
		}
		Plugin.Instance.LoggerGarden("Quest remains candidates: " + string.Join(", ", list.Select((GameObject c) => c.name)));
		string[] array = new string[5] { "remains", "skeleton", "bonepile", "ribcage", "skull" };
		foreach (string key in array)
		{
			remainsPrefab = list.FirstOrDefault((GameObject c) => c.name.ToLowerInvariant().Contains(key));
			if ((bool)remainsPrefab)
			{
				break;
			}
		}
		Plugin.Instance.LoggerGarden("Quest remains: using " + (remainsPrefab ? remainsPrefab.name : "drawn bones (no vanilla remains found)") + ".");
		return remainsPrefab;
	}

	internal static bool CopyMeshes(GameObject source, Transform parent, float scale)
	{
		LODGroup component = source.GetComponent<LODGroup>();
		MeshRenderer[] array = (component ? component.GetLODs()[0].renderers.OfType<MeshRenderer>().ToArray() : source.GetComponentsInChildren<MeshRenderer>(includeInactive: true));
		int num = 0;
		MeshRenderer[] array2 = array;
		foreach (MeshRenderer meshRenderer in array2)
		{
			MeshFilter component2 = meshRenderer.GetComponent<MeshFilter>();
			if ((bool)component2 && (bool)component2.sharedMesh)
			{
				Vector3 vector = source.transform.InverseTransformPoint(meshRenderer.transform.position);
				if (vector.magnitude > 10f)
				{
					Plugin.Instance.LoggerGarden("Scenery prefab " + source.name + ": part '" + meshRenderer.name + "' lies " + vector.magnitude.ToString("F0") + " m from the origin, left out.");
				}
				else
				{
					GameObject gameObject = new GameObject(meshRenderer.name);
					gameObject.transform.SetParent(parent, worldPositionStays: false);
					gameObject.transform.localPosition = vector * scale;
					gameObject.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * meshRenderer.transform.rotation;
					gameObject.transform.localScale = meshRenderer.transform.lossyScale * scale;
					gameObject.AddComponent<MeshFilter>().sharedMesh = component2.sharedMesh;
					gameObject.AddComponent<MeshRenderer>().sharedMaterials = meshRenderer.sharedMaterials;
					num++;
				}
			}
		}
		return num > 0;
	}

	private static GameObject Primitive(GameObject parent, PrimitiveType type, Vector3 scale, Vector3 pos, Color color, Material template)
	{
		GameObject gameObject = GameObject.CreatePrimitive(type);
		UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = scale;
		Material sharedMaterial = new Material(template)
		{
			color = color
		};
		gameObject.GetComponent<Renderer>().sharedMaterial = sharedMaterial;
		return gameObject;
	}

	private static void Make(string id, string name, string description, int stack, float weight, Texture2D icon, Action<GameObject, Material> visual, bool questItem = false)
	{
		GameObject gameObject = PrefabManager.Instance.GetPrefab("Wood") ?? PrefabManager.Instance.GetPrefab("Carrot");
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab(id, gameObject);
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(gameObject.GetComponent<ItemDrop>().m_itemData.m_shared));
		}
		gameObject2.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject2
		};
		sharedData.m_name = name;
		sharedData.m_description = description;
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
		sharedData.m_food = 0f;
		sharedData.m_foodStamina = 0f;
		sharedData.m_foodEitr = 0f;
		sharedData.m_foodBurnTime = 0f;
		sharedData.m_buildPieces = null;
		sharedData.m_appendToolTip = null;
		sharedData.m_maxStackSize = stack;
		sharedData.m_weight = weight;
		ItemKit.Apply(sharedData, id, ItemRole.Quest);
		sharedData.m_icons = new Sprite[1] { Sprite.Create(icon, new Rect(0f, 0f, icon.width, icon.height), new Vector2(0.5f, 0.5f), 100f) };
		Material sharedMaterial = gameObject.GetComponentInChildren<Renderer>(includeInactive: true).sharedMaterial;
		PlantModels.HideOriginal(gameObject2);
		visual(gameObject2, sharedMaterial);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject2, fixReference: false)))
		{
			throw new Exception("Registration rejected: " + id);
		}
	}

	private static Texture2D Texture(bool book)
	{
		Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			filterMode = FilterMode.Point
		};
		Color color = new Color(0f, 0f, 0f, 0f);
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				t.SetPixel(j, i, color);
			}
		}
		if (book)
		{
			Rect(14, 8, 50, 56, new Color(0.12f, 0.2f, 0.5f));
			Rect(16, 10, 48, 54, new Color(0.2f, 0.35f, 0.8f));
			Rect(14, 8, 20, 56, new Color(0.1f, 0.16f, 0.4f));
			Rect(26, 40, 44, 44, new Color(0.9f, 0.85f, 0.6f));
			Rect(26, 32, 44, 35, new Color(0.9f, 0.85f, 0.6f));
			Rect(26, 24, 38, 27, new Color(0.9f, 0.85f, 0.6f));
		}
		else
		{
			Rect(14, 10, 50, 54, new Color(0.3f, 0.18f, 0.08f));
			Rect(16, 10, 48, 54, new Color(0.5f, 0.33f, 0.16f));
			Rect(14, 18, 50, 22, new Color(0.15f, 0.12f, 0.1f));
			Rect(14, 42, 50, 46, new Color(0.15f, 0.12f, 0.1f));
			Rect(30, 10, 34, 54, new Color(0.42f, 0.27f, 0.12f));
		}
		t.Apply();
		return t;
		void Rect(int x0, int y0, int x1, int y1, Color c)
		{
			for (int k = y0; k < y1; k++)
			{
				for (int l = x0; l < x1; l++)
				{
					t.SetPixel(l, k, c);
				}
			}
		}
	}
}
