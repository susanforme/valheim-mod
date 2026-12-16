using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader.Quests;

internal static class QuestCatalog
{
	private const string Long = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. ";

	internal static readonly List<QuestDef> All;

	static QuestCatalog()
	{
		All = new List<QuestDef>
		{
			new QuestDef
			{
				Id = "midka_q1_supplies",
				TraderId = "midka",
				Title = "For a Darker Day",
				Description = "Friend, I need a favor. A serious one this time.\n\nYears ago, during the war, I hid a crate of medical supplies in the Black Forest. Bandages, herbs, salves... enough to keep a few stubborn warriors alive when common sense had already failed them. I buried it away for a darker day.\n\nWell, that darker day has come.\n\nMy old friend Miki Ninety is fighting trolls again and he needs those supplies. Why Miki Ninety, you ask? Ah! That's a story! They say he once killed ninety warriors with a single arrow. Ninety! One arrow! And the man has been cross-eyed since birth! Nobody knows which of the ninety he was actually aiming at.\n\nHe went off to continue his war against the trolls, and knowing Miki, he'll need every bandage in that crate.\n\nI marked the old hiding place on your map. Look for a ruined stone house in the Black Forest. The supplies should still be there... unless the Greydwarfs have learned medicine.",
				LostEndText = Tr.N("You found the old hiding place, I believe you. But where is the crate? I cannot accept this without it. I want my crate back."),
				ProgressText = "The crate should be somewhere around that old stone house in the Black Forest. I hid it well. War teaches you that much.",
				CompleteText = "You found it! Still sealed too. Good. Very good.\n\nLet me look after it for now. Miki will need it more than I do, and knowing him, probably sooner rather than later. I will hand it back when you set out to find him.",
				Rewards =
				{
					new RewardDef("Coins", 100)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for Midka's old hiding place"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the ruined stone house"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the building for Midka's medical supplies"),
						Kind = ObjectiveKind.Pickup,
						Item = "IT_MidkaSupplies",
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Midka with the crate"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_MidkaSupplies", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "midka_q2_miki",
				TraderId = "midka",
				Title = Tr.N("Ninety to One"),
				PreReqId = "midka_q1_supplies",
				Description = Tr.N("Now about Miki.\n\nHe left early this morning. Said he had found the troll responsible for what happened to his friend Troldad and that he was going to settle the matter personally.\n\nYou know Troldad, yes? Miki always had a soft spot for him. When he heard how the trolls treated the poor bastard, he decided the entire species had offended him personally.\n\nTake the medical supplies and find Miki. He was tracking a troll toward one of their caves in the Black Forest.\n\nAnd don't worry too much. This is Miki Ninety we're talking about! Ninety warriors with one arrow! Cross-eyed!\n\nWhat could possibly go wrong?"),
				LostText = Tr.N("You are out there without the crate. Those supplies were meant for Miki, not for the forest floor. I want the crate back."),
				LostEndText = Tr.N("Thank you for finding Miki. It is a shame it had to end in that form.\n\nBut you do not have his crate, so I cannot accept this quest. I want the crate back."),
				ProgressText = Tr.N("Find Miki and give him the supplies. Look for the troll cave I marked. If you hear shouting, arrows, or someone loudly explaining how good an archer he is, you're probably close."),
				CompleteText = Tr.N("...He's dead?\nThe troll ate him?\nAnd this is his letter?\n...\nTypical Miki. Even dying wasn't enough to stop him from boasting about his aim.\n\nGive me the letter. And the crate too. He certainly won't be needing the bandages anymore.\n\nRest well, you cross-eyed lunatic."),
				Requirements = { Tr.N("A way past a 2-star Troll (fight it or outrun it)") },
				GiveOnAccept =
				{
					new RewardDef("IT_MidkaSupplies", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_Clay", 1),
					new RewardDef("Upgrader0Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go find Miki Ninety"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Look for the Troll Cave"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 60f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Enter the Troll Cave and find Miki"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Look for Miki"),
						Kind = ObjectiveKind.Pickup,
						Item = "IT_MikiLetter",
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Read Miki Ninety's letter"),
						Kind = ObjectiveKind.ReadLetter
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Midka with the letter and medical supplies"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_MikiLetter", 1),
							new RewardDef("IT_MidkaSupplies", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "midka_q3_rudy",
				TraderId = "midka",
				Title = Tr.N("Someone Who Can Still Use Them"),
				PreReqId = "midka_q2_miki",
				Description = Tr.N("I've been looking at that crate since you left.\n\nBandages, salves, herbs... I packed all of it for a man who is now bones in a troll cave.\n\nNo point letting good medicine gather dust because I feel sentimental.\n\nTake the crate to Rudy Warg. He hunts trolls too, though unlike Miki he usually remembers that trolls can hit back.\n\nAnd while you're at it, take him ten raspberries, ten mushrooms and two thistle from me. He says they come in handy against the greedy trolls. Nothing lures a glutton like a snack.\n\nRudy will put these supplies to better use than either of us. Give them to him, then come back and tell me they arrived safely."),
				LostText = Tr.N("Rudy Warg is waiting for those supplies and you carry nothing for him. I cannot count this without the crate. I want it back."),
				ProgressText = Tr.N("Take the medical supplies to Rudy Warg, along with ten raspberries, ten mushrooms and two thistle. He spends enough time hunting trolls that I'm sure he'll eventually need every last bandage."),
				CompleteText = Tr.N("Good. Rudy has them? Then Miki's preparations weren't entirely wasted after all.\n\nMedicine belongs with the living. The dead have very little use for bandages."),
				GiveOnAccept =
				{
					new RewardDef("IT_MidkaSupplies", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_SunflowerSeeds", 3),
					new RewardDef("Upgrader0Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather supplies and a crate for Rudy"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("IT_MidkaSupplies", 1),
							new RewardDef("Raspberry", 10),
							new RewardDef("Mushroom", 10),
							new RewardDef("Thistle", 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the supplies and gifts to Rudy Warg"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "rudy_warg",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give them to Rudy Warg"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "rudy_warg",
						Needs =
						{
							new RewardDef("IT_MidkaSupplies", 1),
							new RewardDef("Raspberry", 10),
							new RewardDef("Mushroom", 10),
							new RewardDef("Thistle", 2)
						},
						Dialogue = Tr.N("Midka sent this?\nHmph. Miki's supplies. Heard what happened.\nMan talked too much, shot too much and apparently stood too close to trolls.\n\nBerries, mushrooms and thistle too? Good bait for the greedy ones. I'll put them to use.\n\nI'll use the rest as well. Tell Midka they won't go to waste.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Midka"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "midka_q4_matcha",
				TraderId = "midka",
				Title = Tr.N("Midka's Yerba"),
				PreReqId = "midka_q3_rudy",
				Description = Tr.N("Enough war stories. All this talk of trolls, dead archers and old supplies has made me thirsty.\n\nI want my yerba.\n\nNot just any brew. Yerba mate. My way.\n\nPeople tell me that what I make technically isn't yerba mate. Those people are welcome to brew their own.\n\nBring me ten raspberries, ten mushrooms, five dandelions and three leather scraps.\n\nYes, leather scraps.\n\nNo, you may not ask why.\n\nA healer is entitled to some professional secrets."),
				ProgressText = Tr.N("Ten raspberries, ten mushrooms, five dandelions and three leather scraps.\nAnd before you ask again: yes, the leather is necessary."),
				CompleteText = Tr.N("Perfect. Berries, mushrooms, dandelions... and the leather.\n\nYou see? A balanced recipe.\n\nOne day I'll explain what the leather is for.\n\nToday is not that day."),
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_MugwortSeeds", 3),
					new RewardDef("Upgrader0Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Collect the ingredients for Midka"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Raspberry", 10),
							new RewardDef("Mushroom", 10),
							new RewardDef("Dandelion", 5),
							new RewardDef("LeatherScraps", 3)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the ingredients to Midka"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Raspberry", 10),
							new RewardDef("Mushroom", 10),
							new RewardDef("Dandelion", 5),
							new RewardDef("LeatherScraps", 3)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "midka_q5_ectoplasm",
				TraderId = "midka",
				Title = Tr.N("Medicine for the Dead"),
				PreReqId = "midka_q4_matcha",
				Description = Tr.N("I've been thinking about something. Dangerous habit, I know.\n\nGhosts.\n\nThey appear in old burial chambers and ruins, they pass through walls, they glow, they scream, and somehow they continue existing despite the fairly serious medical condition of being dead.\n\nThere must be something holding them together. Ectoplasm, spirit residue, whatever you want to call it.\n\nAnd if something can keep a corpse moving long after the body has failed... perhaps, in very small doses, it could teach us something about keeping living people alive.\n\nOr it could make my patients glow and scream.\n\nScience requires sacrifice. Preferably someone else's.\n\nI've heard of strange activity in an old Black Forest dungeon. Go there, find the source and bring me three samples of ectoplasm."),
				ProgressText = Tr.N("Three samples of ectoplasm. Look inside the dungeon I marked.\nAnd try not to become one of the specimens."),
				CompleteText = Tr.N("By the gods... look at this. It moves even when the bottle is still.\nCold too. Very cold.\n\nI have absolutely no idea whether this will revolutionize medicine or kill the first person I test it on.\n\nWhich means we're making progress.\n\nYou did well. Keep your distance while I experiment."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader0Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the haunted dungeon"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the Black Forest dungeon"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 60f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Enter the dungeon"),
						Kind = ObjectiveKind.EnterDungeon
					},
					new ObjectiveDef
					{
						Text = Tr.N("Kill the paranormal entities"),
						Kind = ObjectiveKind.KillTracked,
						TrackKeys = { "g0", "g1", "g2" }
					},
					new ObjectiveDef
					{
						Text = Tr.N("Collect ectoplasm"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Ectoplasm", 3)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Midka with the ectoplasm"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Ectoplasm", 3)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_01_jackies_supper",
				TraderId = "troldad",
				Title = Tr.N("Jackie's Supper"),
				Description = Tr.N("Sit down, friend. Mind the dog. That is Jackie, and he is not happy.\n\nJackie only eats boar. Not deer, not fish, not the nice stew I make. Boar. He has been sitting by that empty bowl since dawn, staring at me. I don't like the way he is staring. He has a very good nose, that dog, and he is not shy about telling me I am useless.\n\nI wasn't always like this, you know. I was a big troll once, with a clan and a name people feared. Then came the stroke, and now I am small, and half of what I knew is fog. But Jackie never forgot me. So I will not let him go hungry.\n\nBring me fresh boar meat. Enough for a proper supper. Before he decides I am the supper."),
				ProgressText = Tr.N("Still staring. Still waiting. Boar meat, friend. Fresh."),
				CompleteText = Tr.N("Ha! Look at him eat. That is the first time today he has looked at me like a friend."),
				Rewards =
				{
					new RewardDef("Coins", 100)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather fresh boar meat for Jackie"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("RawMeat", 6)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the meat to Troldad before Jackie loses patience"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("RawMeat", 6)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_02_dog_knows",
				TraderId = "troldad",
				Title = Tr.N("The Dog Knows"),
				PreReqId = "troldad_01_jackies_supper",
				Description = Tr.N("After supper Jackie ran off, sniffed, dug, came back. Ran off again. Again and again. I think I know what he smells. My old satchel.\n\nI hid it somewhere in the Meadows when I was young. A boy's treasure box, you could say, though I was never much of a boy. But since the stroke, that place is only fog in my head. I can see a rock, a tree, a feeling. Nothing I could walk to.\n\nJackie remembers better than I do. He remembers everything that smells of me. So I want you to follow him. Find the spot where he first dug, then follow the scent from there. Dogs are honest that way. They don't forget what matters.\n\nAnd when you find the satchel, dig it up gently. There are things in there I'd like to see again."),
				ProgressText = Tr.N("Trust the dog's nose. Mine forgot long ago."),
				CompleteText = Tr.N("My satchel... I can smell my childhood on it. Good dog. Good friend."),
				LostText = Tr.N("You came back without my satchel. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_SunflowerSeeds", 3),
					new RewardDef("Upgrader0Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find where Jackie started digging"),
						Kind = ObjectiveKind.Trail,
						Count = 1,
						TrailFrom = 0,
						Radius = 20f,
						Look = "pawsglow",
						Investigate = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Follow the scent Jackie picked up"),
						Kind = ObjectiveKind.Trail,
						Count = 5,
						TrailFrom = 1,
						Radius = 20f,
						Look = "pawsglow",
						Investigate = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Dig up Troldad's old satchel"),
						Kind = ObjectiveKind.Inspect,
						Look = "satchel",
						Prompt = Tr.N("Dig up the satchel"),
						GiveItem = "IT_Satchel"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the satchel back to Troldad"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_Satchel", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_03_clan_remains",
				TraderId = "troldad",
				Title = Tr.N("What Remains of the Clan"),
				PreReqId = "troldad_02_dog_knows",
				Description = Tr.N("These things in the satchel... they remind me where my clan lived.\n\nAfter the stroke they called me weak. Broken. A troll who couldn't lift a tree is no troll at all, they said. Then they threw me out. I walked a long way before I stopped being angry, and a longer way before I stopped being sad.\n\nThere was an old stone house in the Black Forest, about five hundred paces from here. We kept watch from it, once. Maybe something of them is still there. A sign. A scrap. Anything.\n\nBut the greydwarfs love old stone, friend. They will have made it theirs. Clear them out, and then look around the camp. I want to know what is left of the people who called me weak."),
				ProgressText = Tr.N("The stone house. Greydwarfs love old stone. Be careful."),
				CompleteText = Tr.N("The clan sign... and the hide. So this is all that is left of them. And they called me the weak one."),
				LostText = Tr.N("You came back without the clan sign and the hide. Go and look for them. If they are lost for good, you will have to do this task again."),
				LostSaid = true,
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_Clay", 1),
					new RewardDef("IT_MugwortSeeds", 3),
					new RewardDef("Upgrader0Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the Black Forest for the stone house Troldad remembers"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Drive the Greydwarfs out of the ruins"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "t",
						Radius = 40f,
						Wake = 15f,
						SpawnMin = 18f,
						SpawnMax = 30f,
						AnyKills = { "Greydwarf", "Greydwarf_Shaman", "Greydwarf_Elite" },
						Spawns =
						{
							new SpawnDef("Greydwarf", 2, 1),
							new SpawnDef("Greydwarf_Shaman", 1, 1),
							new SpawnDef("Greydwarf_Elite", 1, 1),
							new SpawnDef("Greydwarf", 2, 2),
							new SpawnDef("Greydwarf_Shaman", 1, 2),
							new SpawnDef("Greydwarf_Elite", 1, 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the clan sign"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site2",
						Look = "sign",
						Search = true,
						Prompt = Tr.N("Take the clan sign"),
						GiveItem = "IT_ClanSign"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the torn hide"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site3",
						Look = "hide",
						Search = true,
						Prompt = Tr.N("Take the torn hide"),
						GiveItem = "IT_TornHide"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Troldad what remains of his clan"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_ClanSign", 1),
							new RewardDef("IT_TornHide", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_04_lost_toy",
				TraderId = "troldad",
				Title = Tr.N("Jackie's Lost Toy"),
				PreReqId = "troldad_03_clan_remains",
				Description = Tr.N("Jackie lost his toy.\n\nHe carried it everywhere, slept next to it, growled at anyone who touched it. Me included. It is an ugly little thing. I don't even remember where it came from. But he loved it.\n\nLast time he still had it, we were walking past the abandoned houses in the Meadows. He sat down in one of them for a long while, and I thought he was only tired. Now he whines at the door every night and won't sleep.\n\nA dog who cannot sleep is a dog who cannot eat, and a dog who cannot eat... well, you know how that ends. Check the old houses. Find his toy and bring it back."),
				ProgressText = Tr.N("He hasn't slept. Just whines at the door. Check the old houses."),
				CompleteText = Tr.N("There it is! Look at him. Don't reach for it now, he will take your hand."),
				LostText = Tr.N("You came back without Jackie's toy. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_FoxgloveFlowers", 3),
					new RewardDef("Upgrader0Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Think like a dog, find his tracks"),
						Kind = ObjectiveKind.Trail,
						Count = 5,
						TrailFrom = 0,
						Radius = 20f,
						Look = "pawsglow",
						Investigate = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the abandoned houses where Jackie wandered"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find Jackie's lost toy"),
						Kind = ObjectiveKind.Inspect,
						Look = "toy",
						Search = true,
						Prompt = Tr.N("Pick up the toy"),
						GiveItem = "IT_JackieToy"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return the toy before Jackie growls at someone else"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_JackieToy", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_05_former_home",
				TraderId = "troldad",
				Title = Tr.N("Where Troldad Once Lived"),
				PreReqId = "troldad_04_lost_toy",
				Description = Tr.N("One more thing, friend, and then I will stop asking.\n\nI don't remember where I lived before they exiled me. Only that it was near the clan ruins. A house, or a cave, I cannot even tell you which. A place that was mine.\n\nFind it. And leave this figurine there. A small thing, but then something of who I was will stay where I was. Even if nobody remembers it. Even if I never do."),
				ProgressText = Tr.N("Near the ruins. Somewhere. My memory stops there."),
				CompleteText = Tr.N("So that is what is left. Thank you. Now that place remembers me, even if I don't remember it."),
				LostText = Tr.N("You came back without my figurine. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				GiveOnAccept =
				{
					new RewardDef("IT_Figurine", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader0Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Return to the grounds of Troldad's old clan"),
						Kind = ObjectiveKind.Marker,
						Radius = 20f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the area for signs of Troldad's old life"),
						Kind = ObjectiveKind.Trail,
						Count = 3,
						TrailFrom = 0,
						Radius = 20f,
						Look = "campglow",
						Spacing = 25f,
						Investigate = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the remains of Troldad's old home"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site",
						Look = "homeglow",
						Search = true,
						Prompt = Tr.N("Look through the remains"),
						KeepObject = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Leave the figurine where Troldad once lived"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site",
						Look = "figurine",
						Search = true,
						Prompt = Tr.N("Place the figurine"),
						NeedItem = "IT_Figurine",
						Persist = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Troldad what is left of his home"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "troldad_06_fish_recipe",
				TraderId = "troldad",
				MinReputation = 4,
				LockedText = Tr.N("You have helped me a great deal, more than I can say. But I do not trust you quite enough yet to put this one in your hands. Come back when we know each other better."),
				Title = Tr.N("A Dish Worth Carrying"),
				PreReqId = "troldad_05_former_home",
				Description = Tr.N("You knelt in the ashes of a place you never knew. Do you understand what that is worth to an old troll?\n\nJackie has not left my side all morning. That means something. Do not tell him I said so.\n\nThere is a man in the Black Forest, a friend from the days before the clan fell. Grimvald. A fisherman. He smells of kelp, talks about nothing but the sea, and cannot cook a fish to save his life. I would walk to him myself, but my legs remember that forest too well.\n\nHere is my mother's fish stew. Written down the old way, with a smear of berries in the corner. Take it to him. Show yourself too, so he can see who found my home. Tell him an old troll is still breathing, and still owes him a barrel."),
				ProgressText = Tr.N("Grimvald, in the Black Forest. The one who reeks of kelp. Put the recipe in his hand and make him read it twice before he touches a pan."),
				CompleteText = Tr.N("He read it twice? And then he said nothing for a long time? Good. That means it reached him. A fisherman who goes quiet over a recipe has understood it.\n\nTake this. It is not much. Neither was the stew."),
				LostText = Tr.N("You came back without my recipe. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				GiveOnAccept =
				{
					new RewardDef("IT_TroldadRecipe", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("IT_OysterMycelium", 1),
					new RewardDef("Upgrader1Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Take the recipe to Grimvald, the fisherman of the Black Forest"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "grimvald",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Troldad's recipe to Grimvald"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "grimvald",
						Needs =
						{
							new RewardDef("IT_TroldadRecipe", 1)
						},
						Dialogue = Tr.N("Troldad sent you? Troldad? The big grey one, with the hands like two boards? He is alive?\n\nHm. A recipe. In his own hand. Fish, berries, and a pinch of troll patience. Fish and berries, of course. For forty years I put salt on everything and he was sitting on the answer.\n\nTell him the barrel is forgiven. Tell him I will make it for the feast. And tell him he still stinks like a wet dog, wherever he is.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Troldad with Grimvald's answer"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_01_hunters_stock",
				TraderId = "rudy_warg",
				Title = Tr.N("Cutting the Nests"),
				Description = Tr.N("Sit. Not there, that is where the dog sleeps... no. Never mind. Listen.\n\nA good hunter starts the hunt before he leaves camp, and mine is going badly. Every game trail within a day's walk smells of greydwarf. The pines are crawling with them, and they keep coming because something keeps feeding them. Nests. Rotten piles of sticks and mud where the little beasts breed like rats.\n\nYou cannot stalk a stag with a pack of greydwarfs chewing your boots. So we thin the pack where it starts. Find three nests in the Black Forest and tear them down.\n\nI won't mark them for you. A hunter finds his own prey. Look where the trees crowd close, listen for the chatter, follow the mess they leave. Three nests. Then come and tell me the woods are quieter."),
				ProgressText = Tr.N("Three nests, friend. Look where the trees crowd together and the ground is trampled. A hunter reads the forest, he doesn't wait for it to introduce itself."),
				CompleteText = Tr.N("Quiet. Hear that? Nothing chattering. That is the sound of a forest ready to be hunted. Well done."),
				Rewards =
				{
					new RewardDef("Coins", 150),
					new RewardDef("IT_MugwortSeeds", 3)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Tear down the greydwarf nests in the Black Forest"),
						Kind = ObjectiveKind.DestroyNests,
						Count = 3,
						Biome = "BlackForest"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Rudy the woods are quieter"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_02_broken_trail",
				TraderId = "rudy_warg",
				Title = Tr.N("The Broken Trail"),
				PreReqId = "rudy_01_hunters_stock",
				Description = Tr.N("For three days I followed a big stag. Handsome beast, wide antlers, not a worry in the world. An easy trail, the kind you could follow blindfolded. And then it just stopped.\n\nAnimals don't vanish. Something scared it, or got it. I won't walk in circles with my pride in my hands, so I'll tell you where I lost it and you read the rest yourself.\n\nLook for the signs. Broken branches, scuffed ground, blood on the leaves. Each one points to the next. The forest tells you everything, if you bother to look.\n\nWhatever scared that stag is still there at the end of the trail. Be ready for a fight when you find it."),
				ProgressText = Tr.N("Blood, broken branches, antlers. The forest tells you everything if you look."),
				CompleteText = Tr.N("Greydwarfs. Of course. Shame. That stag deserved a better end. And a better hunter."),
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_FoxgloveFlowers", 3),
					new RewardDef("IT_OysterMycelium", 1),
					new RewardDef("Upgrader1Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find where Rudy lost the stag's trail"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Read the signs the stag left behind"),
						Kind = ObjectiveKind.Trail,
						Count = 5,
						TrailFrom = 0,
						Radius = 12f,
						Look = "stag",
						Investigate = true,
						LockMove = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Clear the Greydwarfs from the clearing"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "site",
						Radius = 35f,
						Wake = 15f,
						Look = "deer",
						Spawns =
						{
							new SpawnDef("Greydwarf_Elite", 1, 2),
							new SpawnDef("Greydwarf_Shaman", 1, 2),
							new SpawnDef("Greydwarf", 5, 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Examine the fallen stag"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site",
						NoModel = true,
						Prompt = Tr.N("Inspect the stag"),
						Seconds = 5f,
						LockMove = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Rudy what became of his quarry"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_03_bait",
				TraderId = "rudy_warg",
				Title = Tr.N("The Bait"),
				PreReqId = "rudy_02_broken_trail",
				Description = Tr.N("There is a huge Brute that walks the same stretch of forest every night, with a whole pack trailing it like children. I won't chase it around the trees. A good hunter doesn't chase the prey. He makes the prey come to him.\n\nTake this bait. It is a fly, but not one of the ordinary ones, and greydwarfs find it hard to resist. I have chosen a spot where the pack passes and driven a stake into the ground there, with a red banner on top so you cannot miss it, if you look like a hunter and not like a man looking for a market. At night there is a warm light on it.\n\nHang the bait on the stake. Then step back, crouch low and keep quiet, hold Ctrl and don't move. Count five breaths. They will come.\n\nAnd when they do, remember that a hunter who runs is only a different kind of prey."),
				ProgressText = Tr.N("Set it, step back, wait. Crouch and keep still. Patience kills more beasts than arrows."),
				LostText = Tr.N("You came back without my bait. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				CompleteText = Tr.N("Came right to you, didn't it? That is hunting."),
				GiveOnAccept =
				{
					new RewardDef("IT_BaitFly", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_LavenderFlowers", 3),
					new RewardDef("Upgrader1Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the forest for Rudy's hunting stake"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Hang the bait on the stake"),
						Kind = ObjectiveKind.PlaceBait,
						SiteKey = "site",
						Prompt = Tr.N("Hang the bait"),
						NeedItem = "IT_BaitFly",
						KeepObject = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Hide and keep still: sneak"),
						SneakWord = Tr.N("sneak"),
						Kind = ObjectiveKind.HideNear,
						SiteKey = "site",
						Radius = 25f,
						Seconds = 5f,
						Group = "bait",
						Spawns =
						{
							new SpawnDef("Greydwarf_Elite", 3, 2),
							new SpawnDef("Greydwarf_Shaman", 2, 2),
							new SpawnDef("Greydwarf", 5, 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring down the Brute and its pack"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "site",
						Radius = 80f,
						Group = "bait"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report the kill to Rudy Warg"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_04_no_arrow_wasted",
				TraderId = "rudy_warg",
				Title = Tr.N("No Arrow Wasted"),
				PreReqId = "rudy_03_bait",
				Description = Tr.N("A stag, a troll, a Brute. They fill half your view, and a child could hit them. A bird is another matter. Small, fast, gone at your first mistake.\n\nI don't trust a man's bow until I've seen him hit something that doesn't want to be hit. So show me. Birds over the open Meadows first, where there is nothing to hide behind and nothing to blame. Then in the Black Forest, between the trees, where every branch is a reason to miss.\n\nOne arrow, one bird. That is the rule. If you need two, you are practising, not hunting. Bring me the proof of your eye."),
				ProgressText = Tr.N("A good archer doesn't need many arrows. He needs the right one."),
				CompleteText = Tr.N("Clean shots. You have the eye. Don't let it go to your head."),
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_Clay", 1),
					new RewardDef("Upgrader1Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Bring down birds over the open Meadows"),
						Kind = ObjectiveKind.BirdKill,
						Count = 3,
						Biome = "Meadows"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring down birds among the Black Forest trees"),
						Kind = ObjectiveKind.BirdKill,
						Count = 3,
						Biome = "BlackForest"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Show Rudy that every arrow counted"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_05_hunted",
				TraderId = "rudy_warg",
				Title = Tr.N("The Hunter Becomes the Hunted"),
				PreReqId = "rudy_04_no_arrow_wasted",
				Description = Tr.N("For days now there have been tracks near my routes. Not from something running away. From something following me. Believe me, I know the difference.\n\nI laid false trails through the forest. Some end in the old burial chambers, in the dark among the skeletons, where nothing that is alive should want to sleep. You will walk the trails, and then you will go in. Stay inside a while, and listen. If I'm right, whatever is hunting me will show itself.\n\nI don't like being hunted. I like even less not knowing what is doing it. Go. Be slow, be quiet, and don't believe everything you hear in the dark."),
				ProgressText = Tr.N("Walk my route. Don't hurry. Let it think you are easy prey."),
				CompleteText = Tr.N("Stone? Walking stone? In my forest? I have tracked every animal under these trees, and you tell me the thing on my heels is a rock? ...Keep your eyes open. Where there is one, the forest makes another."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("IT_PressCrank", 1),
					new RewardDef("Upgrader1Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the first false trail Rudy laid"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Walk the hunter's route as bait"),
						Kind = ObjectiveKind.Trail,
						Count = 4,
						TrailFrom = 0,
						Radius = 12f,
						Look = "carcass",
						Investigate = true,
						LockMove = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Follow the trail into the burial chamber"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Listen for what stirs in the crypt"),
						Kind = ObjectiveKind.WaitInside,
						Seconds = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Get out: something is moving outside"),
						Kind = ObjectiveKind.LeaveDungeon
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defeat the strange monsters!"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "site",
						Radius = 300f,
						Spawns =
						{
							new SpawnDef("IT_StoneStag", 1, 1),
							new SpawnDef("IT_StoneGreyling", 1, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Rudy what you heard"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "rudy_06_swamp_salve",
				TraderId = "rudy_warg",
				MinReputation = 4,
				LockedText = Tr.N("You have been useful. I do not say that often. But this one needs a hunter I would trust at my back, and I am not there yet. Keep showing up."),
				Title = Tr.N("A Salve From the Swamp"),
				PreReqId = "rudy_05_hunted",
				Description = Tr.N("That stone thing kept me up all night. Not the fear. The knee. A troll hit me years ago and every cold night it remembers.\n\nThere is a woman in the swamp who makes salves out of things that should stay in the ground. Mokra Dzika. Talks without breathing, knows everyone's business, and I would sooner walk into a troll cave than into her kitchen. But her salve works.\n\nShe does not take coin for it. She takes things with a story, or things that stink. Take her the trophy of a Brute, and ten Greydwarf Eyes. She will like both. The eyes are for the pot. And if she asks about me, you know nothing. You were never here."),
				ProgressText = Tr.N("A Brute's trophy and ten Greydwarf Eyes. Mokra Dzika, in the swamp. Don't answer her questions about me, and don't touch anything in her kitchen."),
				LostText = Tr.N("You came back without Mokra's salve. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				CompleteText = Tr.N("Hmph. It smells like a wet grave. It works, though. Already the knee is quiet. Tell her... no. Don't tell her anything. She will make a story of it.\n\nTake this. You earned it, and you came back without the stink on you. Almost."),
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("IT_FoxgloveFlowers", 3),
					new RewardDef("Upgrader2Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather a Brute's trophy and ten Greydwarf Eyes for Mokra Dzika"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("TrophyGreydwarfBrute", 1),
							new RewardDef("GreydwarfEye", 10)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the gifts to Mokra Dzika in the swamp"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "mokra_dzika",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give them to Mokra Dzika and ask for Rudy's salve"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "mokra_dzika",
						Needs =
						{
							new RewardDef("TrophyGreydwarfBrute", 1),
							new RewardDef("GreydwarfEye", 10)
						},
						GiveItem = "IT_MokraSalve",
						Dialogue = Tr.N("A Brute's head! And eyes! Fresh ones, still looking at me! Ohoho, khh-khh-HA!\n\nFrom Rudy Warg, is it? The grumpy one who will not come in because 'the air is wet'. Hehe. Tell him the knee is a house, and the house has ghosts, and ghosts like to be rubbed.\n\nHere, dearie, one jar. Half moss, half secrets. Rub it where it hurts, three nights, no more, and tell him I know whom he talks to in his sleep. KHHH-HA-HA!")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring Mokra's salve back to Rudy Warg"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_MokraSalve", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "encek_01_man_who_came_back",
				TraderId = "encek",
				Title = Tr.N("The Man Who Came Back"),
				Description = Tr.N("Sit down, newcomer. You look like someone who dies a lot. Good. So do I.\n\nI went down into one of the Sunken Crypts in the swamp. My usual run: a few torches, a bad plan and a great deal of confidence. The draugr disagreed with all three. Dying is not the problem. I have died in that place more times than I have fingers, and I always get up again. The problem is that I never went back for what I left behind.\n\nSomebody has to go and fetch it. Find the crypt I explored. At the bottom of it stands my death totem, the same kind of marker the swamp leaves for every warrior it beats. I wrote notes on that expedition and kept them close, the way a man keeps his last good idea. Every trap, every ambush, every room that bites is in them.\n\nDon't bother with my old gear. It is scrap by now. The notes are what matter. Bring them back, and mind the draugr. They remember me."),
				ProgressText = Tr.N("The notes, newcomer. Down in the Sunken Crypt, in my death totem. Mind the draugr. They remember me."),
				CompleteText = Tr.N("There they are. Every smear of swamp water, every curse I scribbled in the margins. You have no idea what a good set of notes is worth. Welcome to the army, in the loosest sense of the word."),
				Rewards =
				{
					new RewardDef("Coins", 200),
					new RewardDef("IT_LiveFlytrap", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the swamps for the Sunken Crypt Encek explored"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the entrance to the Sunken Crypt"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go down into the crypt"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the crypt for Encek's death totem"),
						Kind = ObjectiveKind.Inspect,
						InDungeon = true,
						Look = "tombstone",
						Prompt = Tr.N("Search the death totem"),
						GiveItem = "IT_EncekNotes",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Encek with his expedition notes"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_EncekNotes", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "encek_02_stolen_standard",
				TraderId = "encek",
				Title = Tr.N("The Stolen Standard"),
				PreReqId = "encek_01_man_who_came_back",
				Description = Tr.N("While I was busy respawning, somebody went through the place where I died. Looted it to the last nail. Among the things that vanished was my war banner. Red cloth, black pole, carried through more battles than you have had warm meals.\n\nI have since heard that it was dragged deeper into the swamps and planted at one of the old stone shrines, a small chapel nobody has prayed in for a thousand years. I don't know which one. It may be on this stretch of swamp, or on another, across the water. Swamps are like that. They keep repeating themselves.\n\nFind that shrine and take my banner back. An army without a standard is just a crowd with weapons, and I will not lead a crowd."),
				ProgressText = Tr.N("Red cloth, black pole, planted at an old stone shrine. It may be farther than you think. Swamps repeat themselves."),
				CompleteText = Tr.N("My banner. Look at it, still red. Whoever took it didn't dare wash it. Good. Now it flies again, and so do I."),
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_Clay", 1),
					new RewardDef("Upgrader2Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the swamps for the old stone shrine"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Recover Encek's stolen war banner"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "t",
						Look = "banner",
						Prompt = Tr.N("Take the war banner"),
						GiveItem = "IT_WarBanner",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return the banner to Encek"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_WarBanner", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "encek_03_arm_the_living",
				TraderId = "encek",
				Title = Tr.N("Arm the Living"),
				PreReqId = "encek_02_stolen_standard",
				Description = Tr.N("I am preparing for war, and I will tell you something about wars. I can afford to make mistakes. If I fall, I get up. Sooner or later I come back, grumbling.\n\nMy men cannot. When they fall, they stay fallen. So before we march I want them wearing something better than hope.\n\nNothing fancy. Simple, honest bronze: three maces, three shields, and one full set of armor for the man who will stand in front. Helmet, armor, legs. Bring them to me and I will arm them myself.\n\nDon't look at me like that. Somebody has to care about the people who only get one life."),
				ProgressText = Tr.N("Three maces, three shields, a helmet, armor and legs, all bronze. My men only get one life. Be quick."),
				CompleteText = Tr.N("Solid work. Honest weight, honest edge. They will stand a little taller now. That is half of every battle."),
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_RosemaryRoot", 1),
					new RewardDef("Upgrader2Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Deliver arms for Encek's warriors"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("MaceBronze", 3),
							new RewardDef("ShieldBronzeBuckler", 3),
							new RewardDef("HelmetBronze", 1),
							new RewardDef("ArmorBronzeChest", 1),
							new RewardDef("ArmorBronzeLegs", 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Hand the arms over to Encek"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("MaceBronze", 3),
							new RewardDef("ShieldBronzeBuckler", 3),
							new RewardDef("HelmetBronze", 1),
							new RewardDef("ArmorBronzeChest", 1),
							new RewardDef("ArmorBronzeLegs", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "encek_04_name_on_stone",
				TraderId = "encek",
				Title = Tr.N("The Name on the Stone"),
				PreReqId = "encek_03_arm_the_living",
				Description = Tr.N("Somewhere in the swamps there is an old crypt that belongs to something far bigger than a draugr. I know it by reputation. I have never seen the inside, and I do not want to see it before I have to.\n\nI don't need a warrior yet. I need a scout. Someone who walks in quietly, looks around, and walks out with a name.\n\nDeep in that crypt stands a stone tablet. It carries the name or the sign of the thing that sleeps here. You do not have to fight anything. Find the tablet, read what it says, and come back and tell me where to point my army.\n\nThink of it as reading the enemy's save file before the run."),
				ProgressText = Tr.N("The tablet is deep in the crypt. Read it, remember it, and come back. Don't pick fights you don't need."),
				CompleteText = Tr.N("So that is its name. And that is where it sleeps. Now I know where to point the army. You did what a scout does: you came back with the truth."),
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_LavenderFlowers", 3),
					new RewardDef("Upgrader2Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the swamps for the old crypt Encek speaks of"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the entrance to the Sunken Crypt"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go down into the crypt"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the crypt for the stone tablet"),
						Kind = ObjectiveKind.NearSite,
						InDungeon = true,
						Look = "tablet",
						Observe = 7f,
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Read the inscription"),
						Kind = ObjectiveKind.Inspect,
						InDungeon = true,
						NoModel = true,
						Prompt = Tr.N("Read the inscription"),
						KeepObject = true,
						Radius = 30f,
						ReadTitle = Tr.N("The Stone Tablet"),
						ReadText = Tr.N("Here sleeps the Mass of Bones.\nWhere the swamp drowns the living, it is fed.\nBring fire, and bring many.\nThe stone above the marsh will wake it.\n\n(The tablet shows where the creature sleeps. The place is marked on your map.)")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Encek with the boss's location"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "encek_05_proof_of_worth",
				TraderId = "encek",
				Title = Tr.N("Proof of Worth"),
				PreReqId = "encek_04_name_on_stone",
				Description = Tr.N("I have everything now. Weapons. Shields. Men. A banner. The name of the enemy and the place where it sleeps. The war can begin.\n\nBut if you mean to fight beside us, I need to know whether you are worth the place. I don't care for words. I don't care how many draugr you have cut down. They die easily and there are always more.\n\nI want one proof. Bonemass.\n\nFind the thing in the swamp that sleeps under the stone, kill it, and bring me its trophy. Do that, and I will know you for a warrior who belongs in my army. Fail, and well, I know a lot about failing. It is not the end."),
				ProgressText = Tr.N("Bonemass. Its trophy in my hands. Words don't count, kills do. And the swamp has more room for graves."),
				CompleteText = Tr.N("You really did it. Look at that thing. Cold, heavy, still smelling of rot. You are no longer a stranger in my army. Welcome. And prepare, there is more where that came from."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader2Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search the swamp for Bonemass"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring Bonemass down"),
						Kind = ObjectiveKind.KillBoss,
						Creature = "Bonemass"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the Bonemass Trophy"),
						Kind = ObjectiveKind.Pickup,
						Item = "TrophyBonemass",
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the trophy to Encek"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("TrophyBonemass", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_01_something_that_stinks",
				TraderId = "mokra_dzika",
				Title = Tr.N("Something That Stinks"),
				Description = Tr.N("Come in, come in, mind the puddle. That is not a puddle. Hehe, khh-khh-khh-HA!\n\nYou know what I always say? The best things stink a little. A rose that does not smell of rot is just a weed with ambitions. Cheese is only good when it can walk by itself. And a proper soup should make a dog leave the room.\n\nSo I need things, dearie. The sort of things a normal person would never keep in the house. Entrails, nice and ripe, ten of them. Ooze, five, still wobbling. Bloodbags, five, the fat ones. And Guck, five lumps. Do not ask what kind, just bring it.\n\nSome of it goes into my 'medicines'. Some goes into the pot. The rest is my own private business. Hehehe. KHHH-HA-HA-HA! Don't look at me like that. The neighbours never complained. Not twice, anyway."),
				ProgressText = Tr.N("Ten Entrails, five Ooze, five Bloodbags, five Guck. Don't wrap them, they like the air. Hehe."),
				CompleteText = Tr.N("Ooooh, listen to it squelch! Smell that. SMELL it. Nobody ever believes me, but that is the smell of money. Hehehe, khh. You are a good one, you are. Come back soon, I will have more gossip than I can carry."),
				Rewards =
				{
					new RewardDef("Coins", 200),
					new RewardDef("IT_OysterMycelium", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Collect the foul supplies"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Entrails", 10),
							new RewardDef("Ooze", 5),
							new RewardDef("Bloodbag", 5),
							new RewardDef("Guck", 5)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the foul supplies to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Entrails", 10),
							new RewardDef("Ooze", 5),
							new RewardDef("Bloodbag", 5),
							new RewardDef("Guck", 5)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_02_juicy_rumor",
				TraderId = "mokra_dzika",
				Title = Tr.N("A Very Juicy Rumor"),
				PreReqId = "mokra_01_something_that_stinks",
				Description = Tr.N("Psst. Closer. Closer! I don't bite. Much. Hehehe.\n\nI heard a rumour, dearie. A juicy one. A Draugr, one of the old rotters out in the bog, hid his valuables from the rest of the dead and buried them near an abandoned hut. Imagine that. Hiding things from your own kind. That is a man with secrets.\n\nCoins? Pah. Coins don't even smell. I want whatever mattered so much that even a dead man would not share it. There is a stash, dearie. Poke around the hut and you will find it. And inside, a letter. A rotten old letter, half eaten by damp and worms. I want that letter more than the whole treasure.\n\nBring it to me, and don't read it on the way. Well. Read it a little. I won't know. KHHH-HA-HA-HA!"),
				ProgressText = Tr.N("An abandoned hut in the swamp, a hidden stash nearby and a rotten letter inside. Don't dawdle, gossip goes off faster than fish."),
				CompleteText = Tr.N("Look at it! Look at the stains! Is that mould or is that tears? Hehehe, both, I think. Oh, this is going to be delicious. You wait here while I... no, don't wait here. Come back later. Shoo!"),
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_LiveFlytrap", 1),
					new RewardDef("Upgrader2Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the abandoned swamp hut"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the area for the Draugr's hidden stash"),
						Kind = ObjectiveKind.NearSite,
						Look = "stash",
						Observe = 9f,
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the rotten letter"),
						Kind = ObjectiveKind.Inspect,
						NoModel = true,
						KeepObject = true,
						ReadTitle = Tr.N("Hidden stash"),
						Prompt = Tr.N("Open the stash"),
						GiveItem = "IT_RottenLetter",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return the letter to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_RottenLetter", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_03_who_slept",
				TraderId = "mokra_dzika",
				Title = Tr.N("Who Was Sleeping With Whom?"),
				PreReqId = "mokra_02_juicy_rumor",
				Description = Tr.N("Dearie, dearie, DEARIE. I read the letter. Twice. By candlelight. Twice more.\n\nTwo old swamp folk, writing to each other in secret, in the dead of night, signing with little marks instead of names. And do you know what that means? Hehehe. A ROMANCE. A forbidden one, I'd bet my last tooth. Not that I have any proof. I don't need proof. Proof is for people who don't enjoy themselves.\n\nThe letter mentions a Sunken Crypt, where the rest of the correspondence should be lying about. Go down, find it, and read it for me. Every word. I want every juicy word.\n\nAnd mind the Draugr. They hate it when somebody else reads their mail."),
				ProgressText = Tr.N("A letter lying somewhere in a Sunken Crypt. Find it, read it and bring it to me. I want every juicy word. Hehe."),
				CompleteText = Tr.N("Smuggling. SMUGGLING. Food and ale. Barrels of it. Hmph. All that sighing, all that secret signing, for a few sacks of salted fish... Tsk. Well. I will keep it anyway. A letter is a letter. Maybe the fish was a metaphor. Hehehe, khh... no? No. Pity. Go on, you have earned a rest."),
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_FoxgloveFlowers", 3),
					new RewardDef("Upgrader2Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the crypt mentioned in the letter"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the entrance to the Sunken Crypt"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 60f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go down into the crypt"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the crypt for the missing letter"),
						Kind = ObjectiveKind.Inspect,
						InDungeon = true,
						Look = "note",
						Prompt = Tr.N("Read the old letter"),
						ReadTitle = Tr.N("The Smugglers' Letter"),
						ReadText = "T. and M.,\n\nThe goods came in on the cold tide: eleven barrels of salted fish and six of the black ale. The Draugr at the door think they are for the dead. They are not. The barrels are in the east wall, behind the bones. Nobody ever looks behind the bones.\n\nDo not write dearest again, someone will get ideas. But dearest is the safest word we have: anyone who reads this will take it for a love letter and look away. That is the whole plan. Keep the ale cold.\n\nThe trade is done. The last cargo leaves with the thaw, and the crypt can go back to being a crypt. All the longing and the secret marks were only so that nobody would ask what was in the barrels. It was the best joke we ever played.\n\nIf somebody has read this far, I hope they are disappointed.\n\n- M.",
						GiveItem = "IT_SmugglerLetters",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return the letter to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_SmugglerLetters", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_04_beautiful_smell",
				TraderId = "mokra_dzika",
				Title = Tr.N("The Beautiful Smell"),
				PreReqId = "mokra_03_who_slept",
				Description = Tr.N("Sniff. SNIFF. Dearie, can you smell that? No? Don't worry, the wind will turn.\n\nSomething lovely has been drifting through my window these last few days. Like death, and bog, and something... expensive. I can't say what. I only know I want it, the way you want a second helping.\n\nThe smell comes from out in the swamp, from where somebody saw a gathering of Blobs and Oozers. Fat, slimy things, all sitting around a heap of rubbish and bones like a family round a stew. Cute, aren't they? Hehehe.\n\nGet rid of them. Then dig through the heap, as deep as you can bear, and bring me whatever is making that gorgeous stink. And don't breathe through your mouth. That is cheating."),
				ProgressText = Tr.N("Follow the smell out into the swamp. Blobs and Oozers around a heap of refuse. Clear them out, dig through, and bring me the prize."),
				CompleteText = Tr.N("Ohhh... oh my... Look at it. LOOK at it! Green, and sticky, and it SMELLS. Do you know what this is? A necklace. A real necklace. Somebody died wearing this, I just know it. Beautiful. Hehehe, KHHH-HA-HA-HA-HA! Don't touch it, dearie. Mine. Mine, mine, mine."),
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_RosemaryRoot", 1),
					new RewardDef("Upgrader2Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the source of the smell"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defeat the Blobs and Oozers"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "site",
						Radius = 35f,
						Group = "stench",
						Look = "refuse",
						Spawns =
						{
							new SpawnDef("Blob", 3, 1),
							new SpawnDef("BlobElite", 2, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the pile of refuse"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site",
						NoModel = true,
						KeepObject = true,
						ReadTitle = Tr.N("Pile of refuse"),
						Prompt = Tr.N("Investigate"),
						Seconds = 5f,
						GiveItem = "IT_StinkAmulet",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring it to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_StinkAmulet", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_05_gossip_of_the_dead",
				TraderId = "mokra_dzika",
				Title = Tr.N("The Gossip of the Dead"),
				PreReqId = "mokra_04_beautiful_smell",
				Description = Tr.N("The dead know more than the living, dearie. It is a known fact. People say things at graveside that they would never say to a living face. And the dead keep all of it. Every juicy word. Hehehe.\n\nThere is an old stone memorial out in the swamp, a lonely place with graves all round it. They say Wraiths come there at night, and I wonder what they guard so jealously. Gossip, if you ask me.\n\nGo after dark. Stand there and listen to what they are guarding. They won't like it, mind. When they have stopped objecting, look under the stone. A diary, they say. Old and damp. I want it. Don't ask me why. I just do."),
				ProgressText = Tr.N("The old stone memorial in the swamp. Go after dark, silence the Wraiths and look under the stone for a diary. Don't read it all. Well. Not before me."),
				CompleteText = Tr.N("No great secret in it. No treasure map, no curse, nothing. Hehehe. Just names. People. People I used to know. Funny. They never told me how it ended. Well. Never mind. It is mine now. Off with you. Not a word to anyone, or I will tell everyone what you did in the swamp. Hehehe. KHHH."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader2Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the old stone memorial in the swamp"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return there at night"),
						Kind = ObjectiveKind.ReachAtNight,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defeat the Wraiths"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "site",
						Radius = 40f,
						Group = "wraiths",
						Spawns =
						{
							new SpawnDef("Wraith", 1, 2),
							new SpawnDef("Wraith", 1, 3)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the old diary"),
						Kind = ObjectiveKind.Inspect,
						SiteKey = "site",
						Look = "diarystone",
						Prompt = Tr.N("Pick up the diary"),
						GiveItem = "IT_GossipDiary",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the gossip to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_GossipDiary", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q1_recipe",
				TraderId = "grimvald",
				Title = Tr.N("A Recipe Worth Stealing"),
				Description = Tr.N("Ah, traveler, come closer. Have you ever tasted the feasts of the old Fisherman? No? Then you haven't truly eaten. That man works miracles with a pot and a fire.\n\nBut the old miser keeps his recipes locked away. He'd sooner take them to his grave than share a single pinch of salt. And between you and me, he's so old he's probably already in that grave. Nobody has seen him in ages.\n\nHis house stands on this very island, an old stone building. Go there at night. If he still lives, he'll be asleep, and if he doesn't... well, he won't mind.\n\nFind his recipe book and bring it to me. And don't call it stealing! Think of it as... raising the culinary standards of the entire continent."),
				ProgressText = Tr.N("Still no book? Remember: night time. The old man's house won't give up its secrets in daylight."),
				CompleteText = Tr.N("By the gods... it's real! Look at these pages. Every stain, every note in the margins... Well done, friend. Here, you've earned this."),
				LostText = Tr.N("You came back without the recipe book. Go and look for it. If it is lost for good, you will have to do this task again."),
				LostSaid = true,
				Rewards =
				{
					new RewardDef("Coins", 150),
					new RewardDef("Fish1", 2),
					new RewardDef("FishingBait", 5)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the Old Fisherman's house"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the Old Fisherman's house at night"),
						Kind = ObjectiveKind.ReachAtNight,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go inside and search for the recipe book"),
						Kind = ObjectiveKind.Pickup,
						Item = "IT_FishermanBook",
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Grimvald with the recipe book"),
						Kind = ObjectiveKind.TurnIn,
						Item = "IT_FishermanBook",
						Count = 1
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q2_barrels",
				TraderId = "grimvald",
				Title = Tr.N("Barrels of the Deep"),
				PreReqId = "grimvald_q1_recipe",
				Description = Tr.N("So the old man is dead, and his hut abandoned? May his soul rest... and may his kitchen live on through us.\n\nI've been studying his recipes all night. Do you know the secret of that rich, aromatic fat in his feasts? Fish Troll. Who would have thought!\n\nBut that's not all. Half of his dishes are built on deep-sea kelp. The clever old fox kept it in wooden barrels floating on the water so it would never dry out, and he marked every one of them on his map.\n\nTake a boat and bring me three of those barrels. The sea won't wait forever, and neither will my stomach."),
				ProgressText = Tr.N("The barrels are out there on the water. Follow the old man's markings and bring me all three."),
				CompleteText = Tr.N("Ha! Still fresh, still glistening! The old man knew his craft. With this, the real cooking can begin. Take your reward, friend. And come back soon, I'll have more work for you."),
				Requirements = { Tr.N("A boat") },
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_Clay", 1),
					new RewardDef("Upgrader1Weapon", 1),
					new RewardDef("Fish2", 2),
					new RewardDef("FishingBait", 5)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail to the place of the barrels"),
						Kind = ObjectiveKind.Marker,
						Radius = 122f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the barrels:"),
						Kind = ObjectiveKind.Collect,
						Item = "IT_KelpBarrel",
						Count = 3,
						Radius = 122f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Grimvald with the barrels"),
						Kind = ObjectiveKind.TurnIn,
						Item = "IT_KelpBarrel",
						Count = 3
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q3_shoal",
				TraderId = "grimvald",
				Title = Tr.N("The Ink-Stained Shoal"),
				PreReqId = "grimvald_q2_barrels",
				Description = Tr.N("Friend, look at this. The old man marked a Fish Troll shoal on his map, right here, out in the open sea. That's where his precious fat came from!\n\nBut see this note beside it? Either it says 'sail there'... or 'DON'T sail there'. The old fool must have had a pen as ancient as himself, because he left a big fat ink blot right over the most important word.\n\nI'm a trader, not a sailor. Take your boat, find that shoal and come back to tell me what's out there. Just... look before you leap, yes?"),
				ProgressText = Tr.N("Any news about the shoal? Sail, look, and come back to me. That's all I ask."),
				CompleteText = Tr.N("Well? What did you find out there?"),
				CompleteVariants =
				{
					{
						"killed",
						Tr.N("You fought what? Three Serpents?! And you're standing here alive? By Njord's beard... So the blot said 'DON'T sail there'. The old man knew. Well, there are no Fish Trolls for us there, but there's a story worth more than gold. Take this, you've earned it twice over.")
					},
					{
						"fled",
						Tr.N("Fled? Good! A dead hero sells nothing and buys nothing. Three Serpents... So that's what the blot was hiding: 'DON'T sail there'. The old man wasn't greedy after all, he was protecting fools like us. Here, take this for your trouble. And thank you for coming back alive.")
					}
				},
				Requirements =
				{
					Tr.N("A boat"),
					Tr.N("Be ready to fight or run")
				},
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_PressCrank", 1),
					new RewardDef("Upgrader1Armor", 1),
					new RewardDef("Fish1", 2),
					new RewardDef("FishingBait", 5)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail to the shoal of Trollfish"),
						Kind = ObjectiveKind.Near,
						Radius = 50f,
						NearBuffer = 200f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Sail in and observe the shoal"),
						Kind = ObjectiveKind.EnterByBoat,
						Radius = 50f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("RUUUUUUUNNNN or fight!"),
						Kind = ObjectiveKind.Encounter,
						Radius = 30f,
						FleeDistance = 180f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report to Grimvald"),
						Kind = ObjectiveKind.TurnIn,
						TextByOutcome =
						{
							{
								"killed",
								Tr.N("Tell Grimvald what you killed out there")
							},
							{
								"fled",
								Tr.N("Tell Grimvald what you saw out there")
							}
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q4_brinewyrm",
				TraderId = "grimvald",
				Title = Tr.N("A Tale Come True"),
				PreReqId = "grimvald_q3_shoal",
				Description = Tr.N("Serpents... three of them. I still can't believe it. Do you know, my great-grandfather used to tell me about those beasts when I was a boy? Whenever I refused to get off his boat, he'd say: 'Stay out there then, and the Serpents will come for you.' I never slept a wink after that. I thought it was just an old man's tale...\n\nI think I understand now. Those monsters must have nested in the shoal after the old Fisherman passed. There's no one left to scare them away. And trust me, the old man looked so dreadful that even the monsters were probably afraid of him.\n\n(sighs) And without that shoal... I'll never cook like the old fart did. All those recipes, and I can't make half of them.\n\nUnless... tell me, friend. Are you brave enough to go back out there and face those beasts?\n\nNo, no, don't answer yet. I won't let you go unprepared. Here, take this healing mead. You'll need it more than I will.\n\nAnd if you do kill them, bring me a trophy from one. I want to see it with my own eyes. Maybe I'll show it off to my friends and tell them I slew it! (laughs) I'm joking, I'm joking! ...Mostly."),
				ProgressText = Tr.N("The beasts are still out there? Be careful, friend. And remember, drink that mead before you're half-dead, not after."),
				CompleteText = Tr.N("A dragon? A SEA DRAGON, spitting poison, under my shoal?\n\nFriend... forgive me. I sent you out there for a Serpent's trophy and a story to tell at the table. I did not know what was waiting down there, I swear it on the old man's book. If I had known, I would never have asked.\n\nTake this. It is not enough for what I dragged you into, but it is everything I can give. And the next time I say 'just one small thing', you have my leave to laugh in my face."),
				Requirements = { Tr.N("A boat") },
				GiveOnAccept =
				{
					new RewardDef("MeadHealthMedium", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_LavenderFlowers", 3),
					new RewardDef("Upgrader1Weapon", 1),
					new RewardDef("Fish2", 2),
					new RewardDef("FishingBait", 5),
					new RewardDef("FishingRod", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail back to the shoal of Trollfish"),
						Kind = ObjectiveKind.EnterByBoat,
						Radius = 50f,
						Observe = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Wait for the Serpents"),
						Kind = ObjectiveKind.EncounterWait,
						Radius = 30f,
						FleeDistance = 180f,
						FleeResetsTo = 0
					},
					new ObjectiveDef
					{
						Text = Tr.N("Kill the Sea Dragon"),
						Kind = ObjectiveKind.EncounterKill,
						Radius = 30f,
						FleeDistance = 180f,
						FleeResetsTo = 0
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Grimvald what rose from the deep"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q5_ingredients",
				TraderId = "grimvald",
				Title = Tr.N("A Smaller Favor"),
				PreReqId = "grimvald_q4_brinewyrm",
				Description = Tr.N("Listen, friend... I know I've asked a lot of you. Too much, maybe. You've done more for me than anyone on this whole island. So this time, just a small favor, I promise. Something simple and easy.\n\nI want to hold a feast. A real one, like the old Fisherman used to make. Will you help me prepare it?\n\nThere's a new recipe in the old man's book I'm dying to try. All I need are a few ingredients: three Ancient Seeds, fifteen Blueberries and ten Carrot Seeds. No sea, no monsters. Just a bit of gathering."),
				ProgressText = Tr.N("How's the gathering going? Ancient Seeds, Blueberries, Carrot Seeds. Bring them when you have them all, I'll keep the fire warm."),
				CompleteText = Tr.N("Everything I asked for! Ah, the forest smells on these seeds... The old man's recipe calls for exactly this. Now the feast can truly begin. Thank you, friend. Here, a reward for your patience with a greedy old trader."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader1Armor", 1),
					new RewardDef("Fish1", 2),
					new RewardDef("FishingBait", 5),
					new RewardDef("IT_Ship_lantern_1", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Collect ingredients for Grimvald"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("AncientSeed", 3),
							new RewardDef("Blueberries", 15),
							new RewardDef("CarrotSeeds", 10)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Grimvald and hand over the ingredients"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("AncientSeed", 3),
							new RewardDef("Blueberries", 15),
							new RewardDef("CarrotSeeds", 10)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grimvald_q6_rations",
				TraderId = "grimvald",
				MinReputation = 4,
				LockedText = Tr.N("You have done more for me than anyone on this island. Still, this errand goes to someone I would trust with my last barrel. Not yet, friend. Not quite yet."),
				Title = Tr.N("Rations for the Swamp"),
				PreReqId = "grimvald_q5_ingredients",
				Description = Tr.N("The feast is over and I am still thinking about the stew. A man cooks one fish properly and suddenly he sees armies.\n\nThink about it, friend. There is a man in the swamp who fights draugr all day and eats mud-coloured porridge all night. Encek. He calls it an army. I call it a hunger with a banner. A quartermaster cannot watch that in silence.\n\nTake him six cooked fish, done the way the stew taught me. If they keep a march, I will send him a barrel a week. If they don't, I want to hear exactly how they failed, in his words. He will complain. That is how I will know he ate.\n\nAnd you will see the swamp, which is a reward all by itself. Bring a clothes peg."),
				ProgressText = Tr.N("Six cooked fish, to Encek in the swamp. Cook them well, not crisp. He will pretend not to like it."),
				CompleteText = Tr.N("He ate them all and complained about the salt? Splendid. That is the best review I have had in years.\n\nA barrel a week it is. Thank you, friend. Go on, take it, I never could keep coin in my pocket anyway."),
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("IT_RosemaryRoot", 1),
					new RewardDef("Upgrader2Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather six cooked fish for Encek"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("FishCooked", 6)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the rations to Encek in the swamp"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "encek",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give the rations to Encek"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "encek",
						Needs =
						{
							new RewardDef("FishCooked", 6)
						},
						Dialogue = Tr.N("Fish. Cooked. In the swamp, where everything tastes of mud and regret. Who sent this?\n\nGrimvald. The fisherman. Of course. He has been telling me for years that a man can march on something better than porridge.\n\nHmph. It is... not bad. The salt is too much. Tell him the salt is too much. Tell him the rations are accepted. Tell him the army eats tonight, and if the army asks, I never said it was good.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report Encek's verdict to Grimvald"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "encek_06_arrows_for_the_siege",
				TraderId = "encek",
				MinReputation = 4,
				LockedText = Tr.N("You have bled for this army. I have seen it. But an order under my seal goes only with a man I would put on my own flank, and I am not there yet. Earn it."),
				Title = Tr.N("Arrows for the Siege"),
				PreReqId = "encek_05_proof_of_worth",
				Description = Tr.N("Bonemass is dead and the swamp has not gone quiet. It has gone careful. The dead gather under the stone again, more every night. I have seen a siege coming before. It looks exactly like this.\n\nI have men. I have shields. I have a banner. What I do not have is arrows, and you cannot hold a wall with speeches.\n\nThere is a man in the mountains who sits in a fortress full of them. Hrothgar. A thief, a liar and the best quartermaster I ever cursed at. He owes me nothing, which is why I am writing instead of asking.\n\nTake him this order. Put it in his hand, not at his gate. Then come back and tell me what he said, word for word. With Hrothgar the insult is the answer."),
				ProgressText = Tr.N("Hrothgar, in the mountain fortress. The order goes into his hand. Dress warm. A frozen courier delivers nothing."),
				CompleteText = Tr.N("He said that? 'Tell the swamp rat his arrows are coming, and that he pays double for the ones that miss.' Hah. Then they are coming.\n\nThat is the first good news this swamp has heard in a year. Take this. An army remembers who carried its orders."),
				GiveOnAccept =
				{
					new RewardDef("IT_EncekOrder", 1)
				},
				Requirements = { Tr.N("Protection against the cold") },
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("Upgrader3Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Carry Encek's order to Hrothgar's fortress in the mountains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "hrothgar",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Put the order in Hrothgar's hand"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "hrothgar",
						Needs =
						{
							new RewardDef("IT_EncekOrder", 1)
						},
						Dialogue = Tr.N("An order. Under a seal. From the swamp. Somebody down there still thinks I take orders.\n\nEncek. Of course. Only he writes a begging letter like a death sentence. A siege, is it? And no arrows. A general with a banner and nothing to throw. Hah.\n\nFine. He gets his arrows. Tell the swamp rat they are coming, and that he pays double for the ones that miss. And you, courier: you walked up my mountain and my wolves let you. I may have work for a pair of legs like that.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring Hrothgar's answer back to Encek"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "mokra_06_mountain_glass",
				TraderId = "mokra_dzika",
				MinReputation = 4,
				LockedText = Tr.N("Ooh, I have such an errand for you, dearie, such an errand! But not yet. I only send people I know everything about, and you still have two or three secrets left. Hehehe. Come back when I have them."),
				Title = Tr.N("Mountain Glass"),
				PreReqId = "mokra_05_gossip_of_the_dead",
				Description = Tr.N("Look at this knife, dearie. Look at it! Iron. It tears. A gut should open like a letter, in one line, so you can read what is inside. This one chews. Khh.\n\nThere is only one thing that cuts tripe the way I like it: mountain glass. Obsidian. Black, cold, and sharper than my tongue, which is saying something. Hehehe.\n\nA woman up in the snow knaps the best of it. Ylva Frost. Quiet one. Talks to goats and stones and never to me, which is very rude. Go up to her and ask for a shard for old Mokra. And while you are there, look around. Who visits her. What hangs on her walls. Whether she really lives alone. For the cutting, you understand. Purely for the cutting."),
				ProgressText = Tr.N("Ylva Frost, up in the mountains. One shard of her black glass. And keep your eyes open up there, dearie, I want every detail. Hehehe."),
				CompleteText = Tr.N("Ohh, look at it. Look at that edge! It cuts the light, dearie. The guts will sing.\n\nAnd? AND? What did she say? Nothing? She just looked at you? Khh-khh-HA! That means she is hiding something enormous. I knew it. Here, take this, you earned it twice: once for the glass and once for the silence."),
				Requirements = { Tr.N("Protection against the cold") },
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("IT_MugwortSeeds", 3),
					new RewardDef("Upgrader3Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Climb to Ylva Frost in the mountains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "ylva_frost",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Ylva Frost for a shard of obsidian"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "ylva_frost",
						GiveItem = "IT_YlvaObsidian",
						Dialogue = Tr.N("Mokra Dzika sent you. For glass.\n\nShe wants it for cutting. I know what she cuts, and I know what she asks while she does it. You will tell her nothing about this place. There is nothing to tell.\n\nHere. One shard. I knapped it this morning, before the wind turned. It is sharper than anything she owns and quieter than anything she says.\n\nYou climbed well. The mountain noticed. So did I.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the obsidian shard back to Mokra Dzika"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_YlvaObsidian", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_01_eyes_in_the_walls",
				TraderId = "hrothgar",
				Title = Tr.N("Eyes in the Walls"),
				Description = Tr.N("You. Courier. Sit. No, don't sit. Walk.\n\nEasy work. Go round my walls. Four corners. Somebody watches me at night, through the stone. I can feel it on the back of my neck. Don't tell me it's the wind. The wind doesn't breathe.\n\nLook at the ground, look at the rock. Whatever stands out there leaves something behind. Everything does. Then come back when it is dark, to the place where you found it, and see who comes calling.\n\nAnd mind my rule: no blood inside my walls. Kill it out there."),
				ProgressText = Tr.N("Four corners. Then come back when it's dark. Whatever watches me doesn't do it at noon."),
				CompleteText = Tr.N("Fenrings. Thinking wolves. They were men once, before something on this mountain changed them.\n\nMen remember faces. Men hold grudges. So somebody sent them. Wolves don't spy. Men do.\n\nTake your coin. I need to think, and I think better when I'm not being looked at."),
				Requirements =
				{
					Tr.N("Protection against the cold"),
					Tr.N("A way to kill three Fenrings at night")
				},
				Rewards =
				{
					new RewardDef("Coins", 250)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Walk round Hrothgar's fortress"),
						Kind = ObjectiveKind.Trail,
						Count = 4,
						Radius = 12f,
						Look = "fenristrace",
						Investigate = true
					},
					new ObjectiveDef
					{
						Text = Tr.N("Look at what was left on the rock"),
						Kind = ObjectiveKind.Inspect,
						Look = "blackfur",
						Search = true,
						Seconds = 5f,
						KeepObject = true,
						Prompt = Tr.N("Investigate"),
						ReadTitle = Tr.N("Black fur"),
						ReadText = Tr.N("Black fur, long and coarse, caught on the stone at the height of a man's shoulder.\n\nNo wolf stands that tall."),
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to that spot at night"),
						Kind = ObjectiveKind.ReachAtNight,
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Kill the Fenrings before they reach the fortress"),
						Kind = ObjectiveKind.KillGroup,
						Radius = 40f,
						Group = "fenrings",
						SpawnMin = 38f,
						SpawnMax = 52f,
						Spawns =
						{
							new SpawnDef("Fenring", 3, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report to Hrothgar"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_02_paper_cuts_deeper",
				TraderId = "hrothgar",
				Title = Tr.N("Paper Cuts Deeper"),
				PreReqId = "hrothgar_01_eyes_in_the_walls",
				Description = Tr.N("They watched me. Now I read them.\n\nThere is a frost cave not far from here where the howlers keep their dead and their paper. Cultists. They pray to the Mother on the peak and they write everything down, like all fanatics. Fulings carried half of that paper up from the plains for them; I have seen the tracks.\n\nGet in. Find their library. Bring me whatever is written about this fortress. I do not care what you kill on the way, as long as the paper stays dry."),
				ProgressText = Tr.N("The frost cave. Their library. Whatever is written down. And keep it dry, I can't read ice."),
				CompleteText = Tr.N("'The egg-thief smells of troll and dog.'\n\nThat's not me. That's Troldad. The old fool sold me that egg for a barrel of fish and a rope toy. He thought it was a pretty stone for his dog.\n\nThey think he robbed the nest. And they are going to kill him for my stock."),
				Requirements =
				{
					Tr.N("Protection against the cold"),
					Tr.N("A way through a frost cave")
				},
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("Upgrader3Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the cultists' frost cave"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Enter the frost cave"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the cultists' library"),
						Kind = ObjectiveKind.Inspect,
						InDungeon = true,
						Look = "library",
						Prompt = Tr.N("Search the wardrobe"),
						GiveItem = "IT_StolenPlans",
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Get out of the cave"),
						Kind = ObjectiveKind.LeaveDungeon
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the plans to Hrothgar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_StolenPlans", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_03_the_egg_goes_home",
				TraderId = "hrothgar",
				Title = Tr.N("The Egg Goes Home"),
				PreReqId = "hrothgar_02_paper_cuts_deeper",
				Description = Tr.N("I don't return goods. Ever. Write that down.\n\nBut a dead troll pays no debts, and that dog of his would never forgive me. I have looked at this from every side and there is only one way it ends without a funeral.\n\nTake the egg. It is heavy and it will not go through a portal, so you carry it like I did: on your back, swearing. There is a nest up the slope. Put the egg in it. Let the Mother count it and call off her howlers."),
				ProgressText = Tr.N("The nest, up the slope. Lay the egg in it and walk away. Don't stay to see who comes to count."),
				CompleteText = Tr.N("It's done? The howling stopped an hour ago.\n\nFirst time in years I gave something back. I feel sick.\n\nDon't tell Troldad. He would want to thank me, and I couldn't stand it."),
				GiveOnAccept =
				{
					new RewardDef("IT_HrothgarEgg", 1)
				},
				Requirements =
				{
					Tr.N("Protection against the cold"),
					Tr.N("A long walk: the egg is heavy and takes no portal")
				},
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_MugwortSeeds", 5),
					new RewardDef("Upgrader3Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Carry the egg up to the drake nest"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Lay the egg in the nest"),
						Kind = ObjectiveKind.PlaceBait,
						Look = "nest",
						Prompt = Tr.N("Lay the egg in the nest"),
						NeedItem = "IT_HrothgarEgg",
						KeepObject = true,
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Hrothgar"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_04_firewood",
				TraderId = "hrothgar",
				Title = Tr.N("The Last Page"),
				PreReqId = "hrothgar_03_the_egg_goes_home",
				Description = Tr.N("I read their plans. All of it, twice, with the shutters barred. I know what is coming now, and I did not sleep after.\n\nThat is not why I called you. The last page is not words. It is a map. Other camps, marked in their own hand, and beside one of them the sign they scratch for gold. Three coffers and a horn, if I read their chicken tracks right.\n\nI am not sure of it, mind. But I think it is an island. Out on the water, with the snow screaming round it.\n\nTake the page. Get into that camp and steal what they write about, before anyone else with sense reads it. I would go myself, but somebody has to guard the door."),
				ProgressText = Tr.N("Read the page, then find the water. Three coffers and an old horn. All four, or you counted wrong."),
				CompleteText = Tr.N("Three of the cloth-woman's coffers and the horn of the first winter. Look at them shine.\n\nCultists keeping count of pirate gold. Pirates keeping it in a blizzard. And me keeping it by my own fire, which is the only part of this that makes sense.\n\nNot a word to anyone. Especially not to a woman who sells dresses."),
				Requirements =
				{
					Tr.N("A ship"),
					Tr.N("Protection against the cold"),
					Tr.N("Room for four treasures: 35 weight")
				},
				GiveOnAccept =
				{
					new RewardDef("IT_CultistMap", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("Upgrader3Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Read the map"),
						Kind = ObjectiveKind.ReadLetter
					},
					new ObjectiveDef
					{
						Text = Tr.N("Sail to the marked place"),
						Kind = ObjectiveKind.Hideout
					},
					new ObjectiveDef
					{
						Text = Tr.N("You found a secret pirate hideout! Get ashore"),
						Kind = ObjectiveKind.Hideout
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the treasures Hrothgar spoke of"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("IT_TreasureBrass", 1),
							new RewardDef("IT_TreasureSilver", 1),
							new RewardDef("IT_TreasureCopper", 1),
							new RewardDef("IT_TreasureTankard", 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the treasures back to Hrothgar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_TreasureBrass", 1),
							new RewardDef("IT_TreasureSilver", 1),
							new RewardDef("IT_TreasureCopper", 1),
							new RewardDef("IT_TreasureTankard", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_05_a_thief_dresses_warm",
				TraderId = "hrothgar",
				Title = Tr.N("Buy Low, Sell High"),
				PreReqId = "hrothgar_04_firewood",
				Description = Tr.N("A second page! I read it till morning. Merchant ships, their roads, what they carry, all written down. Sail out there and talk their captains into working with us.\n\nBuy cheap, sell dear, heh heh. Clean business.\n\nStrike that deal and I stop caring about dragons. I will be stealing eggs by the cartload."),
				ProgressText = Tr.N("Captains, a deal, eggs. Go, before somebody else shakes their hands."),
				CompleteText = Tr.N("A banner. Just a banner...\n\nWhole holds on the bottom of the sea. A deal like that, and it slipped away from right under my nose. And I had already counted it."),
				Requirements = { Tr.N("A ship") },
				GiveOnAccept =
				{
					new RewardDef("IT_CultistRoutes", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("IT_LavenderFlowers", 3),
					new RewardDef("Upgrader3Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Read the second map"),
						Kind = ObjectiveKind.ReadLetter
					},
					new ObjectiveDef
					{
						Text = Tr.N("Sail to meet the captains"),
						Kind = ObjectiveKind.Hideout
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find what is left"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("IT_MerchantBanner", 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the banner to Hrothgar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_MerchantBanner", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "hrothgar_06_one_for_the_road",
				TraderId = "hrothgar",
				MinReputation = 4,
				LockedText = Tr.N("There is one more job. The kind I only give to people who have stolen for me before and kept quiet about it. You are close. Not there."),
				Title = Tr.N("To Forget"),
				PreReqId = "hrothgar_05_a_thief_dresses_warm",
				Description = Tr.N("Ragnar on the plains distils a moonshine that strips the paint off a longship.\n\nDon't ask him. Don't even try. Just take it.\n\nI want to get shit-faced and forget about this whole mess."),
				ProgressText = Tr.N("Ragnar's table. The bottle. Sneak to it while he's in his tub. If he catches you, wait a full day before you try again."),
				CompleteText = Tr.N("Give it here. To the ships. To the captains. To the eggs I will not steal."),
				Requirements =
				{
					Tr.N("A boat to the plains"),
					Tr.N("Light feet")
				},
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail to Ragnar on the plains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "ragnar_turnipson",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Sneak to Ragnar's table while he is in his tub and steal the moonshine"),
						SneakWord = Tr.N("Sneak"),
						Kind = ObjectiveKind.Inspect,
						TargetTrader = "ragnar_turnipson",
						Look = "moonshine",
						Prompt = Tr.N("Steal the moonshine"),
						GiveItem = "IT_RagnarMoonshine",
						NeedCrouch = true,
						ReadTitle = Tr.N("Ragnar"),
						FailText = Tr.N("Oi. That's my bottle.\n\nI can see you, you know. I am in a tub, not in a coma.\n\nHands off. And don't think I'll take my eyes off that table before tomorrow."),
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the moonshine to Hrothgar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_RagnarMoonshine", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_01_fire_that_should_not_burn",
				TraderId = "ylva_frost",
				Title = Tr.N("The Fire That Should Not Burn"),
				Description = Tr.N("Do not keep company with Hrothgar. He has broken enough of this mountain's quiet.\n\nBut that is not why I called you.\n\nThere is a camp in the snow that should not be there. Fulings. As cruel and as greedy as he is, come again to rob the mountain. Their fire burns day and night. It is not for warmth. It tells the others below where to climb.\n\nFind the camp. Kill them. Then break the fire, so that nobody follows its light."),
				ProgressText = Tr.N("The Fuling camp, in the snow. Kill them, then break their fire. A dead camp with a burning fire is still an invitation."),
				CompleteText = Tr.N("The smoke is gone. Others will look up tonight, see no fire and turn back.\n\nThank you. The mountain is a little quieter. It will notice."),
				Requirements =
				{
					Tr.N("Protection against the cold"),
					Tr.N("A way to kill three Fulings")
				},
				Rewards =
				{
					new RewardDef("Coins", 250)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the Fuling camp in the mountains"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Get close to the camp"),
						Kind = ObjectiveKind.NearSite,
						Observe = 35f,
						Radius = 40f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Kill the Fulings"),
						Kind = ObjectiveKind.KillGroup,
						Radius = 45f,
						Group = "fulings",
						SpawnMin = 3f,
						SpawnMax = 8f,
						Spawns =
						{
							new SpawnDef("Goblin", 2, 1),
							new SpawnDef("Goblin", 1, 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Smash their signal fire"),
						Kind = ObjectiveKind.DestroySite,
						Radius = 40f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_02_what_the_scent_wakes",
				TraderId = "ylva_frost",
				Title = Tr.N("What the Scent Wakes"),
				PreReqId = "ylva_01_fire_that_should_not_burn",
				Description = Tr.N("The beasts of this mountain are restless. Hrothgar's doing, and the Fulings', and perhaps mine for watching too long. There is an old rite that calms them.\n\nI need herbs for it, and they do not grow in snow. Midka has them, in the meadows. Go to her as you like, by portal if you must.\n\nBut the herbs must come back by sea. They will not pass through a portal, and that is a mercy. Midka will tell you why."),
				ProgressText = Tr.N("Midka has the herbs. Bring them back by sea. And if the water starts to move under you, do not stop to look."),
				CompleteText = Tr.N("You smell of salt, and of something older.\n\nThey came for it, then. I am sorry. I did not think they would wake so far out.\n\nBut the herbs are here, and whole. That is what matters. Rest. You have earned more than I can pay."),
				Requirements =
				{
					Tr.N("A ship"),
					Tr.N("A way to survive what the herbs call up")
				},
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_FoxgloveFlowers", 5),
					new RewardDef("Upgrader3Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go to Midka"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "midka",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Midka for Ylva's rite herbs"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "midka",
						GiveItem = "IT_RiteHerbs",
						GiveCount = 5,
						Dialogue = Tr.N("Ylva's rite herbs? I have them. Take them.\n\nAnd listen, friend: these draw trouble when they are handled wrong. The smell pulls the worst things out of their sleep. I have seen a field of them empty a forest.\n\nThey won't go through a portal, so it is the sea for you. Keep the bag shut and keep moving. If something big comes up beside the boat, you don't have to fight it. You have to be somewhere else.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Sail the herbs back to Ylva Frost"),
						Kind = ObjectiveKind.SeaGauntlet,
						Item = "IT_RiteHerbs",
						TargetTrader = "midka",
						Radius = 40f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give the herbs to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_RiteHerbs", 5)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_03_the_words_for_calm",
				TraderId = "ylva_frost",
				Title = Tr.N("The Words for Calm"),
				PreReqId = "ylva_02_what_the_scent_wakes",
				Description = Tr.N("I have the herbs. I do not have the words.\n\nThere was a library once, in a stone tower above the tree line. The rite that calms the beasts of the mountain was written there. I knew it as a girl. I do not know it now, and a rite half remembered is worse than none.\n\nThe tower is a ruin and the dead walk in it. But parchment outlasts stone, if it lies out of the wind. Look on the ground."),
				ProgressText = Tr.N("The ruined tower. A parchment, on the ground, out of the wind. Bring it to me unread, if you can. You cannot. Nobody can."),
				CompleteText = Tr.N("Yes. This is it. Onions, turnips, the green rot, the hides...\n\nAnd a warning at the end. They always put the warning at the end, where the ink is thin.\n\nNever mind. I know the order now."),
				Requirements = { Tr.N("Protection against the cold") },
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("Upgrader3Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the ruined tower"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Reach the ruined tower"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 60f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the old parchment"),
						Kind = ObjectiveKind.Inspect,
						Look = "note",
						Prompt = Tr.N("Pick up the parchment"),
						GiveItem = "IT_CalmingRecipe",
						ReadTitle = Tr.N("The Rite of Calm"),
						ReadText = "The Rite of Calm, as it was sung above the tree line.\n\nTen onions for tears.\nFifteen turnips for the earth.\nThree of the green rot, for what sleeps below.\nFifteen hides of the deer, for the beasts must know what was taken from them.\n\nBurn the herbs last.\nDo not burn them first.\nDo not.",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the parchment to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_CalmingRecipe", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_04_roots_for_the_rite",
				TraderId = "ylva_frost",
				Title = Tr.N("Roots for the Rite"),
				PreReqId = "ylva_03_the_words_for_calm",
				Description = Tr.N("The mountains are enraged.\n\nBring me these things and I will brew a draught that calms the spirit of the mountain.\n\nTen onions. Fifteen turnips. Three of the green rot that grows on the swamp trees. Ten hides of the deer. Five bundles of Fenris hair. And the trophy of a wraith."),
				ProgressText = Tr.N("Ten onions, fifteen turnips, three guck, ten deer hides, five bundles of Fenris hair and the trophy of a wraith. The draught needs all of it."),
				CompleteText = Tr.N("Everything it needs.\n\nI will brew it now. Come back to me for it: it has to be carried up to the summit."),
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_RosemaryRoot", 2),
					new RewardDef("Upgrader3Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather what the rite asks for"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Onion", 10),
							new RewardDef("Turnip", 15),
							new RewardDef("Guck", 3),
							new RewardDef("DeerHide", 10),
							new RewardDef("WolfHairBundle", 5),
							new RewardDef("TrophyWraith", 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring everything to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Onion", 10),
							new RewardDef("Turnip", 15),
							new RewardDef("Guck", 3),
							new RewardDef("DeerHide", 10),
							new RewardDef("WolfHairBundle", 5),
							new RewardDef("TrophyWraith", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_05_what_the_mountain_answered",
				TraderId = "ylva_frost",
				Title = Tr.N("Spirit of the Mountain"),
				PreReqId = "ylva_04_roots_for_the_rite",
				Description = Tr.N("The draught is ready. I call it the Spirit of the Mountain.\n\nHigh on a summit stands the old altar where I once paid homage to the mountains. The statue is still there.\n\nTake the draught up to it and offer it as you would at an altar of the old powers. Then kneel until the mountain has had its answer."),
				ProgressText = Tr.N("The old altar on the summit. Offer the draught to the statue and stay on your knees until it is over."),
				CompleteText = Tr.N("The mountains are calm.\n\nAfter all that Hrothgar has been up to lately, I hear nothing up there but the wind. You did it."),
				Requirements = { Tr.N("Protection against the cold") },
				GiveOnAccept =
				{
					new RewardDef("IT_MountainSpirit", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("Upgrader3Armor", 1),
					new RewardDef("IT_Ship_lantern_dn_1", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Climb toward the summit"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Reach the old altar on the summit"),
						Kind = ObjectiveKind.NearSite,
						Observe = 25f,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Use the Spirit of the Mountain on the statue"),
						Kind = ObjectiveKind.Rite,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "ylva_06_to_mend_what_i_woke",
				TraderId = "ylva_frost",
				MinReputation = 4,
				LockedText = Tr.N("I have one more thing to ask, and it is the hardest: to carry my mistake to a stranger. I only ask that of someone the mountain knows well. It does not know you well enough yet."),
				Title = Tr.N("To Mend What I Woke"),
				PreReqId = "ylva_05_what_the_mountain_answered",
				Description = Tr.N("I will not try the rite again with the same herbs. They did what Midka said they would.\n\nThere is a man on the plains, Bjarki, who grows what I should have used from the start. Gentle things. Things that put a beast to sleep instead of calling it.\n\nGo to him. Ask for his herbs. Tell him it is for the mountain, not for me. He owes me nothing, but he may owe the mountain something. Most people do."),
				ProgressText = Tr.N("Bjarki, on the plains. His herbs. Say it is for the mountain."),
				CompleteText = Tr.N("These are the right ones. I can tell by the smell: there is no hunger in it.\n\nI will do it properly this time. Last, not first.\n\nThank you. For all of it. The mountain will remember you kindly, which is more than it does for me."),
				Requirements = { Tr.N("A boat to the plains") },
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("IT_SunflowerSeeds", 5),
					new RewardDef("Upgrader4Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail to Bjarki on the plains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "bjarki_goldtooth",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Bjarki for his calming herbs"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "bjarki_goldtooth",
						GiveItem = "IT_BjarkiHerbs",
						Dialogue = Tr.N("For the mountain, eh? Not for the frost woman?\n\nHah. She would say that. Proud as a goat on a ledge.\n\nHere. Dried in the shade, never in the sun. They put my lox to sleep, they'll do for her drakes. Tell her to burn them last. She'll know what I mean.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring Bjarki's herbs to Ylva Frost"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_BjarkiHerbs", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_01_bubbles_and_dwarves",
				TraderId = "ragnar_turnipson",
				Title = Tr.N("Bubbles and Dwarves"),
				Description = Tr.N("Sit. Not there, that is the dog's chair. Here, next to the barrel.\n\nI am bored of my own moonshine. Yes, it is the best on the plains, maybe in all of Valheim. It just sits in the glass, flat and honest, like a priest. I want one that bites back. Fizzy. Thick as honey. A moonshine so strong it lays out a dwarf, and he thanks me for it.\n\nFor that I need things. Fifteen cloudberries from the plains and fifteen barley: the easy part. The rest does not grow here. Three magecaps and five guck, from some land across the sea that nobody has bothered to name, because nobody who went there came back to name it. Take a ship. Take a bucket.\n\nAnd understand, friend: I do not give my recipes to a pair of boots with opinions. Show me what you are made of, and I may treat you like a man worth doing business with."),
				ProgressText = Tr.N("Fifteen cloudberries, fifteen barley, three magecaps and five guck. The last two come from across the sea. Do not taste the guck. I did. Once."),
				CompleteText = Tr.N("Ha! All of it, and all of your fingers. That is more than the last fellow managed.\n\nLook at these magecaps. Look at the guck... no, do not look at the guck.\n\nTonight the still sings. And you, friend, are not a pair of boots anymore."),
				Requirements = { Tr.N("A ship to the land across the sea") },
				Rewards =
				{
					new RewardDef("Coins", 300)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather what Ragnar's new batch needs"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Cloudberry", 15),
							new RewardDef("Barley", 15),
							new RewardDef("MushroomMagecap", 3),
							new RewardDef("Guck", 5)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring everything to Ragnar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Cloudberry", 15),
							new RewardDef("Barley", 15),
							new RewardDef("MushroomMagecap", 3),
							new RewardDef("Guck", 5)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_02_borrowed_measure",
				TraderId = "ragnar_turnipson",
				Title = Tr.N("A Borrowed Measure"),
				PreReqId = "ragnar_01_bubbles_and_dwarves",
				Description = Tr.N("A batch like this cannot be measured by eye, or by thumb, or by the amount of swearing. It needs a measuring cylinder. A proper one, glass, with little lines on it.\n\nI had one. I lent it to Hrothgar, up in the mountains, years ago. He said he needed to measure something very precisely. I never asked what. I should have asked.\n\nGo up and ask for it back. He is a thief, a coward and a good customer, in that order, and he will make it difficult. Be polite. Bring a sword in case politeness does not work."),
				ProgressText = Tr.N("Hrothgar has my measuring cylinder. He will not give it up easily. He never gives up anything easily, except the truth, when he is frightened."),
				CompleteText = Tr.N("My cylinder! Look at the little lines! Not a scratch, and I would not put it past him to have drunk from it.\n\nYou walked a long way for a piece of glass. I will remember that. I remember very little, so it is a compliment."),
				Requirements = { Tr.N("A long way on foot or by ship: the mountains, the swamp and back") },
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_LavenderFlowers", 5),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go to Hrothgar in the mountains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "hrothgar",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Hrothgar for Ragnar's measuring cylinder"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "hrothgar",
						Dialogue = Tr.N("Ragnar's glass. Of course. Everything comes back to Ragnar's glassware.\n\nYes, I have it. No, you cannot have it. Not for nothing. There is a swamp woman, Mokra Dzika, who has my dragon repellent. I lent it to her for one night. That was in the spring.\n\nBring it back and the cylinder is yours. And do not tell Ragnar what I measured with it.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go to Mokra Dzika in the swamp"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "mokra_dzika",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Mokra Dzika for Hrothgar's dragon repellent"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "mokra_dzika",
						Dialogue = Tr.N("Hrothgar's repellent? Hehehe. Dearie, dearie. Yes, I have it, on the shelf with the other things people forget to take back.\n\nBut it is a trade, you see. Everything is a trade. I lent my fly-eater to that moonshine man on the plains, Ragnar, for his pretty flowers, and it has not come home since. Bring me my fly-eater and the repellent is yours.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go back to Ragnar on the plains"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "ragnar_turnipson",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Ragnar for Mokra's fly-eater"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "ragnar_turnipson",
						GiveItem = "IT_MokraFlyTrap",
						Dialogue = Tr.N("Mokra's fly-eater? Oh. Oh, is that where that went. It is in the shed. It is... a little full. I washed it. Mostly.\n\nTake it. Tell her I am sorry about the smell. Tell her it was the flowers.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the fly-eater to Mokra Dzika"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "mokra_dzika",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Mokra Dzika her fly-eater"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "mokra_dzika",
						Needs =
						{
							new RewardDef("IT_MokraFlyTrap", 1)
						},
						GiveItem = "IT_DragonRepellent",
						Dialogue = Tr.N("My fly-eater! My beautiful fly-eater! It is full of... khh. Do not tell me. Hehehe, I do not want to know. Ragnar always did have a way with flies.\n\nHere, dearie, Hrothgar's repellent, as promised. It smells of burnt dragon. Give it to the thief, and tell him he owes me a story.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the dragon repellent to Hrothgar"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "hrothgar",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Hrothgar his dragon repellent"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "hrothgar",
						Needs =
						{
							new RewardDef("IT_DragonRepellent", 1)
						},
						GiveItem = "IT_MeasuringCylinder",
						Dialogue = Tr.N("My repellent. She kept it. Of course she kept it.\n\nFine. A deal is a deal, even when it is shameful. Take your glass. Tell Ragnar we are even.\n\n...We are not even.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the measuring cylinder to Ragnar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_MeasuringCylinder", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_03_fine_wood",
				TraderId = "ragnar_turnipson",
				Title = Tr.N("Fine Wood for a Fine Fire"),
				PreReqId = "ragnar_02_borrowed_measure",
				Description = Tr.N("The still is thirsty and the three furnaces behind my house are cold. A batch like this wants clean, slow, even heat. Not pine. Not birch. Fine wood: the dear kind, that burns with manners.\n\nTwenty fine wood into each of the three furnaces. Sixty in all. Yes, I know. I never said it was cheap to be a genius.\n\nThey stand behind the house, in a row, the ones with the soot on. Throw it in and let it catch."),
				ProgressText = Tr.N("Twenty fine wood for each of the three furnaces behind my house. Sixty in all. Do not mix it up with the firewood, I can tell."),
				CompleteText = Tr.N("Three even glows in a row. Listen to the still... it is humming. It has not hummed since the war.\n\nI will say it once: you are good for the business, friend."),
				Requirements = { Tr.N("60 Fine Wood") },
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_SunflowerSeeds", 5),
					new RewardDef("Upgrader4Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Stoke the three furnaces behind Ragnar's house with Fine Wood"),
						Kind = ObjectiveKind.Stoke,
						Count = 3,
						NeedItem = "FineWood",
						GiveCount = 20,
						Radius = 45f,
						Prompt = Tr.N("Stoke with 20 Fine Wood")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Ragnar the furnaces are lit"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_04_the_smell_gets_out",
				TraderId = "ragnar_turnipson",
				Title = Tr.N("The Smell Gets Out"),
				PreReqId = "ragnar_03_fine_wood",
				Description = Tr.N("Remember the smell in the yard? It carries. All the way to the Fuling camp, and now every beast on the plains thinks my yard is a tavern. They arrive at night and stand there, sniffing. It is rude.\n\nThe worst of it is at the camp nearest my house. They keep sending two berserkers to look at my fence. Big ones, one star each. I want them dealt with.\n\nGo to the Fuling camp that lies nearest to me. I marked it on your map. And do not take anything to drink. Anything at all."),
				ProgressText = Tr.N("The Fuling camp nearest my house. Two berserkers will come out to meet you, and the rest of the camp will not be pleased. Do not drink the moonshine before you go."),
				CompleteText = Tr.N("Two berserkers. And you came back smelling of smoke instead of moonshine. I am almost impressed.\n\nThe yard is quiet. It is the first quiet night in a month."),
				Requirements = { Tr.N("A way to fight a Fuling camp and two berserkers") },
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_RosemaryRoot", 2),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the Fuling camp nearest to Ragnar"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Get close to the camp"),
						Kind = ObjectiveKind.NearSite,
						Observe = 55f,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Kill the two berserkers that come out of the camp"),
						Kind = ObjectiveKind.KillGroup,
						Radius = 70f,
						Group = "berserkers",
						SpawnMin = 14f,
						SpawnMax = 30f,
						Spawns =
						{
							new SpawnDef("GoblinBrute", 2, 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report to Ragnar"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_05_book_at_the_bottom",
				TraderId = "ragnar_turnipson",
				Title = Tr.N("The Book at the Bottom"),
				PreReqId = "ragnar_04_the_smell_gets_out",
				Description = Tr.N("Friend. I am in trouble. I lost the book.\n\nTHE book. The one I always carry. Never out of reach, never out of my sight, so that nobody could steal it. And now it is gone. And lately things have been vanishing from my house. A spoon. A barrel. A sock. But I may be exaggerating. I do that when I drink.\n\nI went to a meeting, you know. AAA. With the trolls and the greydwarfs. We sat in a circle and shared. It gave nothing, so I stopped going. I still drink. But I have a fine sauna now!\n\nThe last time I held the book, I was out walking, to clear my head, and I leaned over a tar pit. The nearest one. I think it fell in. Go and look. The tar does not leave by itself: it needs room. Dig round the pit, let it spread out, and the book will come up. Take a pickaxe. I do not care how long it takes."),
				ProgressText = Tr.N("The nearest tar pit. Dig round it with a pickaxe or a hoe, let the tar spread out, and the book will come up. Tar is slow. So is a man with a shovel."),
				CompleteText = Tr.N("My book! Black with tar and... it still smells of me. Oh, you beautiful, tar-stained book.\n\nI know the words by heart anyway. But it is mine. You do not know how much it is mine."),
				Requirements =
				{
					Tr.N("A pickaxe or a hoe to dig with"),
					Tr.N("Patience")
				},
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("IT_PressCrank", 1),
					new RewardDef("Upgrader4Armor", 1),
					new RewardDef("IT_Ship_lantern_hooded_1", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the tar pit nearest to Ragnar"),
						Kind = ObjectiveKind.Marker,
						Radius = 45f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Dig round the tar pit so that the tar spreads out and uncovers the book, then take it"),
						Kind = ObjectiveKind.TarBook,
						Prompt = Tr.N("Take the book"),
						GiveItem = "IT_RagnarBook",
						Radius = 45f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the book back to Ragnar"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_RagnarBook", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "ragnar_06_letter_for_grelka",
				TraderId = "ragnar_turnipson",
				MinReputation = 4,
				LockedText = Tr.N("There is one more thing I could ask. A delicate thing. The kind you only ask of a man who has seen you at your worst and did not laugh. You have not seen me at my worst yet. Come back later."),
				Title = Tr.N("A Letter for Grelka"),
				PreReqId = "ragnar_05_book_at_the_bottom",
				Description = Tr.N("(hic) Friend. FRIEND. Sit. No, I will stand. I stand very well.\n\nYou found my book. You pumped the pit. You are one of mine now, I trust you, I trust you with a thing.\n\nThere is a woman. In the Mistlands. Grelka. A warrior. Axes the size of a door. I have loved her from afar for a long time. Very far. With the aid of a telescope.\n\nI wrote her a letter. A love letter. I cannot give it to her, my knees do not work in that direction. So you will take it, and you will put it in her hand.\n\nBut you will NOT read it. It is confidential! If I see you open it, I will shout. I will shout very loudly. Go at least two hundred paces away before you even look at it."),
				ProgressText = Tr.N("Do not open the letter near me. Two hundred paces at least. Then give it to Grelka in the Mistlands, by hand. By HAND."),
				CompleteText = Tr.N("She... she what? She laughed? With joy?\n\nAnd three carapace. A trophy of valour and devotion. She gave them to you, for me?\n\n(hic) She feels the same! I KNEW it. I felt it in my turnips. Oh, friend. You do not know what this means.\n\nTake your reward. Take all of it. I am going to lie down by the tar pit and be happy."),
				Requirements =
				{
					Tr.N("A way to the Mistlands"),
					Tr.N("Three Carapace")
				},
				GiveOnAccept =
				{
					new RewardDef("IT_RagnarLetter", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go 200 m away from Ragnar and read the letter"),
						Kind = ObjectiveKind.ReadLetter
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the letter to Grelka in the Mistlands"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "grelka",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Ragnar's letter to Grelka"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "grelka",
						Needs =
						{
							new RewardDef("IT_RagnarLetter", 1)
						},
						Dialogue = Tr.N("A letter. From the turnip man. Hahaha... let me see.\n\n'Thou art more lovely and more drunk'... Is that Shakespeare? Is that supposed to be Shakespeare? There are little faces in it. Why are there little faces?\n\nI would sweep him off the plains with one hand, and I want nothing to do with that drunk and his tub. Nothing.\n\nNow go. Back to the plains with you, and leave me my axes.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Gather three Carapace and lie to Ragnar"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("Carapace", 3)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Lie to Ragnar: tell him Grelka is delighted and give him the Carapace"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("Carapace", 3)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_01_lost_runes",
				TraderId = "grelka",
				Title = Tr.N("The Lost Runes"),
				Description = Tr.N("You stand steadier than most who wander up here without an axe in each hand. Good. I have a use for that.\n\nThe Dvergr who still dig in the old mines owe me a favor, and favors are currency. But before any of them will speak business with me again, they want something done: there is a rune stone of theirs, lost when a tunnel collapsed, buried in one of the mines the Seekers have since claimed. Read it properly, the Dvergr way, and it will yield up the core sealed inside it.\n\nFind the entrance. Go down. Read the stone. Try not to die to something with too many legs."),
				ProgressText = Tr.N("Somewhere down in the mine, among the Seekers. The Dvergr do not forget what they are owed, and neither do I."),
				CompleteText = Tr.N("The runes. Still legible, even. They will be pleased, and a pleased Dvergr opens doors a sword cannot.\n\nThis is the start of something, friend. Do not waste it."),
				Requirements = { Tr.N("A way through an Infested Mine") },
				Rewards =
				{
					new RewardDef("Coins", 220)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the mine entrance the Dvergr spoke of"),
						Kind = ObjectiveKind.Marker,
						Radius = 55f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the entrance to the Infested Mine"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 55f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go down into the mine"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 55f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the mine for the Dvergr rune stone"),
						Kind = ObjectiveKind.Inspect,
						InDungeon = true,
						Look = "runetablet",
						Prompt = Tr.N("Read the rune stone"),
						GiveItem = "IT_GrelkaMistCore",
						ReadTitle = Tr.N("Weathered Rune Stone"),
						ReadText = "A standing stone of Dvergr runes, cracked along one edge where the tunnel came down. A faint cyan light sits in a hollow near its base.\n\nWe do not dig for gold. Gold does not dig back.\nWe dig for what is already shaped: the vein remembers the blow before the pick lands.\nA debt owed to stone is paid in stone. A debt owed to a Dvergr is paid in full, or not at all.\n\nIf you who read this are not one of us: take only what the stone gives up on its own, and leave the rest standing. We will know if you did not.",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the core back to Grelka"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_GrelkaMistCore", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_02_sap_collectors",
				TraderId = "grelka",
				Title = Tr.N("A Favor in Sap"),
				PreReqId = "grelka_01_lost_runes",
				Description = Tr.N("The runes bought you some goodwill. Now spend it.\n\nThe Dvergr at the excavation camp are holding a barrel of sap for me, and they will not just hand it over. Go and ask. They will give you three extractors and a simple enough task: find three different Yggdrasil roots and set up an extractor on each. Mist and sap gather there whether anyone is watching or not.\n\nCome back to the camp once they are placed, and the barrel is yours to carry."),
				ProgressText = Tr.N("Three different Yggdrasil roots, one extractor on each. The Dvergr of the excavation camp are waiting."),
				CompleteText = Tr.N("A barrel of sap, and not a drop spilled. The Dvergr keep their word when they are paid in work.\n\nThis is what I needed. Thank you."),
				Requirements = { Tr.N("Three different Yggdrasil roots to set extractors on") },
				Rewards =
				{
					new RewardDef("Coins", 260)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the dwarven excavation camp"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the excavation camp"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask the Dvergr about Grelka's sap"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "site",
						Creature = "Dverger",
						Prompt = Tr.N("Ask about Grelka's sap"),
						GiveItem = "IT_GrelkaSapCollector",
						GiveCount = 3,
						Dialogue = Tr.N("Sap? For the axe-woman? Hmph. Everything has a price.\n\nTake these three extractors. Find three different roots of the great tree and set one on each. Come back when they are placed, not before.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find 3 different Yggdrasil roots and set up an extractor on each"),
						Kind = ObjectiveKind.PlaceAtRoots,
						Count = 3,
						NeedItem = "IT_GrelkaSapCollector",
						SiteKey = "site",
						Radius = 160f,
						Prompt = Tr.N("Set up the extractor")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to the excavation camp"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Collect the sap barrel from the Dvergr"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "site",
						Creature = "Dverger",
						Prompt = Tr.N("Collect the barrel"),
						GiveItem = "ImmersiveTrader_grelka_sap",
						Dialogue = Tr.N("Already placed? Fast, for one with so few legs.\n\nOne barrel of sap, as promised. Tell the axe-woman the excavation camp remembers a debt paid.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the sap barrel to Grelka"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("ImmersiveTrader_grelka_sap", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_03_marble_caravan",
				TraderId = "grelka",
				Title = Tr.N("The Missing Caravan"),
				PreReqId = "grelka_02_sap_collectors",
				Description = Tr.N("I am still waiting on a shipment. Black marble, enough to finish the tower wall, and it should have been here days ago.\n\nThere are three guard towers along the road the caravan should have taken. Ask at each. The Dvergr there miss very little, and if something happened on that road, one of them will know."),
				ProgressText = Tr.N("Three guard towers along the road. Ask at each until one of them knows something."),
				CompleteText = Tr.N("Black marble. Finally.\n\nI will not ask what found that caravan first. I will only say: good work, and keep the road in mind next time you need coin."),
				Requirements = { Tr.N("A way to fight off Seekers and a Gjall") },
				Rewards =
				{
					new RewardDef("Coins", 320)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go to the first guard tower"),
						Kind = ObjectiveKind.ReachNear,
						SiteKey = "t1",
						Radius = 45f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask the Dvergr about Grelka's delivery"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "t1",
						Creature = "Dverger",
						Prompt = Tr.N("Ask about the delivery"),
						Dialogue = Tr.N("A delivery? Nothing has passed this tower. Try the others along the road.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go to the second guard tower"),
						Kind = ObjectiveKind.ReachNear,
						SiteKey = "t2",
						Radius = 45f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask the Dvergr about Grelka's delivery"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "t2",
						Creature = "DvergerMage",
						Prompt = Tr.N("Ask about the delivery"),
						Dialogue = Tr.N("Nothing here either. Keep going. If anyone saw it, it will be the third tower.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go to the third guard tower"),
						Kind = ObjectiveKind.ReachNear,
						SiteKey = "t3",
						Radius = 45f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask the Dvergr about Grelka's delivery"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "t3",
						Creature = "Dverger",
						Prompt = Tr.N("Ask about the delivery"),
						Dialogue = Tr.N("The caravan? Attacked, not far from here. Our own went out to guard what was left of it. Go. Before the Seekers finish what they started.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search for the attacked caravan"),
						Kind = ObjectiveKind.Marker,
						Radius = 70f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the caravan"),
						Kind = ObjectiveKind.RevealCaravan,
						SiteKey = "cv",
						Radius = 70f,
						Observe = 35f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Speak to the Dvergr at the caravan"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "cv",
						Creature = "Dverger",
						Prompt = Tr.N("Speak to the Dvergr"),
						Ambush = true,
						Group = "cvwave1",
						SpawnMin = 30f,
						SpawnMax = 45f,
						Dialogue = Tr.N("You found us. The Seekers hit the road two nights ago... wait. Something is wrong. The mist, the torches... we have walked into a trap!"),
						Shout = Tr.N("To arms! We are under attack!"),
						Spawns =
						{
							new SpawnDef("Seeker", 3, 1),
							new SpawnDef("SeekerBrute", 2, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defend the Dvergr: first wave"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "cv",
						Radius = 70f,
						Group = "cvwave1",
						SpawnMin = 30f,
						SpawnMax = 45f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Speak to the Dvergr again"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "cv",
						Creature = "Dverger",
						Prompt = Tr.N("Speak to the Dvergr"),
						Ambush = true,
						Group = "cvwave2",
						SpawnMin = 30f,
						SpawnMax = 45f,
						Dialogue = Tr.N("Thank you for the help... wait, wait... you hear that again?"),
						Shout = Tr.N("They are back! Hold the wagon!"),
						Spawns =
						{
							new SpawnDef("Seeker", 2, 2),
							new SpawnDef("SeekerBrute", 2, 2),
							new SpawnDef("Gjall", 1, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defend the Dvergr: second wave"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "cv",
						Radius = 70f,
						Group = "cvwave2",
						SpawnMin = 30f,
						SpawnMax = 45f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Speak to the Dvergr once more"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "cv",
						Creature = "Dverger",
						Prompt = Tr.N("Speak to the Dvergr"),
						Ambush = true,
						Group = "cvwave3",
						SpawnMin = 30f,
						SpawnMax = 45f,
						Dialogue = Tr.N("That is the last of them, surely. Thank you... wait. Wait. You hear that again?"),
						Shout = Tr.N("No... no, not again! They are everywhere! Gods, they are everywhere!"),
						Spawns =
						{
							new SpawnDef("Seeker", 2, 3),
							new SpawnDef("SeekerBrute", 2, 2),
							new SpawnDef("Gjall", 1, 1)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Defend the Dvergr: third wave"),
						Kind = ObjectiveKind.KillGroup,
						SiteKey = "cv",
						Radius = 70f,
						Group = "cvwave3",
						SpawnMin = 30f,
						SpawnMax = 45f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Collect the shipment from the Dvergr"),
						Kind = ObjectiveKind.AskDwarf,
						Radius = 45f,
						SiteKey = "cv",
						Creature = "Dverger",
						Prompt = Tr.N("Collect the shipment"),
						GiveItem = "ImmersiveTrader_grelka_marble",
						Dialogue = Tr.N("You came. Our thanks — the road would have taken the rest of the shipment too.\n\nTake it. It is Grelka's by right, and now by a wider margin than she paid for.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the shipment to Grelka"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("ImmersiveTrader_grelka_marble", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_04_grandfathers_outpost",
				TraderId = "grelka",
				Title = Tr.N("A Weekly Letter"),
				PreReqId = "grelka_03_marble_caravan",
				Description = Tr.N("Sit a moment. I want to tell you something, not ask for something — for once.\n\nMy grandfather fought the things that come out of the mist, back when half of what's now ruin was still standing. Every week, without fail, a letter came for me, and with it a little packet of sweets he made himself — out of Seeker slime, if you can believe it. Tasted better than it sounds.\n\nHe had a post out past the towers. I never went. I was too small, and then too busy, and then it was too late.\n\nGo and find it. See what is left of it."),
				ProgressText = Tr.N("His post stood near the old guard towers. Whatever is left of it, I want to know."),
				CompleteText = Tr.N("He wrote every week. Even then. Even with that many legs between him and home.\n\nThank you for this. I did not know I needed it until I had it."),
				Requirements = { Tr.N("A way through Mistlands ruins") },
				Rewards =
				{
					new RewardDef("Coins", 280)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the ruined outpost where Grelka's grandfather once stood watch"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the ruined outpost"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 50f,
						Observe = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Search the ruin for his letter"),
						Kind = ObjectiveKind.Inspect,
						Look = "note",
						Prompt = Tr.N("Take the letter"),
						GiveItem = "IT_GrelkaGrandfatherLetter",
						ReadTitle = Tr.N("A Weekly Letter"),
						ReadText = "Weekly word for Grelka, same as always.\n\nThe things that come out of the mist are more numerous than they were, child, but your old grandfather still holds the line here. Do not trouble yourself over me.\n\nRemember our trips out on the boat, and the sweets I used to slip you when your grandmother wasn't looking. A man likes to think some things outlast him.\n\nKiss the whole family for me. I hope to write again soon, and that it is not long before we see each other.",
						Radius = 30f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the letter to Grelka"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_GrelkaGrandfatherLetter", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_05_lighting_the_dark",
				TraderId = "grelka",
				Title = Tr.N("Lighting the Dark"),
				PreReqId = "grelka_04_grandfathers_outpost",
				Description = Tr.N("That letter stays with me. Do one more thing, and I will owe you for it properly.\n\nThe old watch-towers my grandfather's generation kept are dark now, every one of them, picked clean by Seekers. I have a firebug, bought off an Ashlands trader for exactly this: it does not burn out, and it does not care what it is asked to light.\n\nFind three of the old ruined towers. Light a signal fire on top of each. I do not know what it proves. I want it done anyway."),
				ProgressText = Tr.N("Three ruined towers, three signal fires, one firebug. It will not run out."),
				CompleteText = Tr.N("Three fires in the dark. From here you can almost see all three, if you squint and want to badly enough.\n\nKeep the firebug. You will need it once more before we are through."),
				Requirements = { Tr.N("A way into a ruined tower") },
				GiveOnAccept =
				{
					new RewardDef("IT_GrelkaFirebug", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 300)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Search for the nearest ruined watch-towers"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Light a signal fire in each of three ruined towers"),
						Kind = ObjectiveKind.LightBeacons,
						Count = 3,
						Prompt = Tr.N("Light the signal fire"),
						Radius = 90f
					}
				}
			},
			new QuestDef
			{
				Id = "grelka_06_a_letter_south",
				TraderId = "grelka",
				Title = Tr.N("A Letter South"),
				PreReqId = "grelka_05_lighting_the_dark",
				Description = Tr.N("One more trip for the firebug, then it is yours to keep.\n\nTake it to Skjold Cinderborn in the Ashlands, along with a crate of refined Eitr — he will know what both are worth. Tell him this, exactly: the Mistlands hold steady for now, but we are still hunting the Queen, and if he can spare himself from the Ashlands, his weight on that fight would tip it our way."),
				ProgressText = Tr.N("Skjold Cinderborn, in the Ashlands. The firebug, the Eitr, and the message about the Queen."),
				CompleteText = Tr.N("Delivered, and the message with it. If he comes, he comes. If he does not, we hunt her anyway.\n\nEither way, you have done more for Mistlands than most who were born here."),
				Requirements = { Tr.N("A way to the Ashlands") },
				GiveOnAccept =
				{
					new RewardDef("IT_GrelkaFirebug", 1),
					new RewardDef("ImmersiveTrader_grelka_eitr", 1)
				},
				Rewards =
				{
					new RewardDef("Coins", 350)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Take the firebug and the Eitr crate to Skjold Cinderborn"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "skjold_cinderborn",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Skjold the firebug and the crate"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "skjold_cinderborn",
						Needs =
						{
							new RewardDef("IT_GrelkaFirebug", 1),
							new RewardDef("ImmersiveTrader_grelka_eitr", 1)
						},
						Dialogue = Tr.N("A firebug that doesn't burn out, and good Eitr besides. Grelka pays her debts, I'll say that for her.\n\nStill hunting their Queen, is she? Tell her I heard. Tell her I'm thinking about it.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report back to Grelka"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_01_old_cultivator",
				TraderId = "bjarki_goldtooth",
				Title = Tr.N("The Old Cultivator"),
				Description = Tr.N("So. Where do you come from? The Meadows? The forest? It does not matter. Tell me, are you a farmer too? No? A pity. You have the hands for it.\n\nI had a plantation once. Rows of tulips to the horizon and the best tilled soil in the Meadows. Then the mosquitoes came. They tormented the whole of the Meadows, every farm, every child, every cow. Families gave up farming. I gave up the Meadows.\n\nI miss them, you know. A little. The green, the quiet, the smell of wet earth in the morning. I have been thinking about my old village. There is a cultivator there that has been in my family for generations: my father's, his father's, his grandfather's. Every furrow of my life was ploughed with that thing.\n\nGo to my old village in the Meadows and bring it to me. It should still be where I left it. Unless the mosquitoes took it. They take everything."),
				ProgressText = Tr.N("My old village, in the Meadows. The cultivator is old and heavy with memories, and it has been in the family for generations. Do not scratch it."),
				CompleteText = Tr.N("There it is. The wood has gone grey, but look at the teeth. Generations of Goldtooths ploughed with this. And now it stands on the plains, where the soil is warmer and the mosquitoes are bigger. Fitting.\n\nThank you. I will not say what it means to me. I will only say that I will plant something."),
				Requirements = { Tr.N("A long way to the Meadows") },
				Rewards =
				{
					new RewardDef("Coins", 300)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find Bjarki's old village in the Meadows"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Reach the old village"),
						Kind = ObjectiveKind.ReachNear,
						Radius = 60f,
						Observe = 40f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find Bjarki's old cultivator"),
						Kind = ObjectiveKind.Inspect,
						Look = "cultivator",
						Prompt = Tr.N("Take the cultivator"),
						GiveItem = "IT_BjarkiCultivator",
						Radius = 40f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the cultivator to Bjarki"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_BjarkiCultivator", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_02_fifteen_stings",
				TraderId = "bjarki_goldtooth",
				Title = Tr.N("Fifteen Stings"),
				PreReqId = "bjarki_01_old_cultivator",
				Description = Tr.N("If it were not for the mosquitoes, I would still be sitting under my own apple tree with a mug of something warm and a peaceful life. A quiet life. Roots in the ground, a fence, a dog.\n\nInstead I am here, killing them one by one like a lunatic with a club. And there are more. There are always more.\n\nFifteen. Kill fifteen of them for me. It will not change anything. It will feel wonderful."),
				ProgressText = Tr.N("Fifteen mosquitoes, anywhere on the plains. Wait for them to dive. They always dive."),
				CompleteText = Tr.N("Fifteen! Fifteen fewer mouths at my flowers. It will not change anything, I know. But look at my face. Look at how happy I am."),
				Requirements = { Tr.N("A way to kill 15 mosquitoes") },
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_SunflowerSeeds", 5),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Kill 15 mosquitoes"),
						Kind = ObjectiveKind.KillCount,
						Creature = "Deathsquito",
						Count = 15
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Bjarki it is done"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_03_kelp_barrels",
				TraderId = "bjarki_goldtooth",
				Title = Tr.N("Barrels Full of Kelp"),
				PreReqId = "bjarki_02_fifteen_stings",
				Description = Tr.N("Traps. I need more traps, and traps need bait, and the only bait a mosquito cannot resist is deep-sea kelp that stinks of the sea. I know where it is, more or less. The old fisherman, the one who left his hut to the crabs, hid barrels of it on the water not far from here. Sealed barrels, floating. Three of them.\n\nTake a ship. Bring me all three. And do not linger. The sea does not like being robbed, even for a good cause."),
				ProgressText = Tr.N("Three barrels of kelp, on the water, not far from here. A ship, a steady hand and no lingering."),
				CompleteText = Tr.N("Three barrels... and what is this on the staves? Scales? What lives out there? A serpent. A sea dragon. A... a worm with WINGS?\n\nI am a farmer. I wanted mosquito traps. Now I know what is in the sea. I will not sleep tonight."),
				Requirements =
				{
					Tr.N("A ship"),
					Tr.N("A way to fight sea monsters: they rise when a barrel is lifted")
				},
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_MosquitoNet", 1),
					new RewardDef("Upgrader4Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Sail to the place of the barrels"),
						Kind = ObjectiveKind.Marker,
						Radius = 122f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Find the barrels:"),
						Kind = ObjectiveKind.Collect,
						Item = "IT_BjarkiBarrel",
						Count = 3,
						Radius = 122f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Return to Bjarki with the barrels"),
						Kind = ObjectiveKind.TurnIn,
						Item = "IT_BjarkiBarrel",
						Count = 3
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_04_word_with_the_abomination",
				TraderId = "bjarki_goldtooth",
				Title = Tr.N("A Word with the Abomination"),
				PreReqId = "bjarki_03_kelp_barrels",
				Description = Tr.N("I have a plan, and it is brilliant. Do you know who really hates mosquitoes? The one on the hill with the ugly crown, who sits among his stones and never gets visitors. Yagluth. A creature that burns forests surely hates anything that bites.\n\nI am convinced we could come to an understanding. A crusade. The abomination and I, side by side, against the swarm.\n\nTo call him I need two Fuling totems. The little dolls the goblins carry, you know the ones. Bring me two. I will do the talking. I am very good at talking."),
				ProgressText = Tr.N("Two Fuling totems. The ugly dolls the goblins carry. I will do the rest. No, do not ask what the rest is."),
				CompleteText = Tr.N("Two totems! Lovely. Ugly. Perfect. I already know what I will say to him. I will open with the weather."),
				Requirements = { Tr.N("A way to take two totems from the Fulings") },
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_LiveFlytrap", 1),
					new RewardDef("Upgrader4Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather two Fuling totems"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("GoblinTotem", 2)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give the totems to Bjarki"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("GoblinTotem", 2)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_05_hut_for_the_crops",
				TraderId = "bjarki_goldtooth",
				Title = Tr.N("A Hut for the Crops"),
				PreReqId = "bjarki_04_word_with_the_abomination",
				Description = Tr.N("The Fulings keep finding the new crops. Last night they ate half of my sprouts and tried to carry off a barrel. I need a hut. A real one, a stout one, with a low door and a good lock, where they cannot reach in a hurry.\n\nFor a hut like that I need hide: fifty leather scraps, forty deer hide, twenty wolf pelt and ten lox pelt. Yes, it is a lot. A hut is a lot. And I will hang a bell on the door."),
				ProgressText = Tr.N("Fifty leather scraps, forty deer hide, twenty wolf pelt, ten lox pelt. All of it. The Fulings are quick."),
				CompleteText = Tr.N("All of it! The hut will be warm and dark and smell of lox. The sprouts will love it. The Fulings will take longer. A little longer. That is all I ask."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("IT_MosquitoNet", 1),
					new RewardDef("Upgrader4Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Gather the hide for the hut"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("LeatherScraps", 50),
							new RewardDef("DeerHide", 40),
							new RewardDef("WolfPelt", 20),
							new RewardDef("LoxPelt", 10)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the hide to Bjarki"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("LeatherScraps", 50),
							new RewardDef("DeerHide", 40),
							new RewardDef("WolfPelt", 20),
							new RewardDef("LoxPelt", 10)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "bjarki_06_ask_the_legend",
				TraderId = "bjarki_goldtooth",
				MinReputation = 4,
				LockedText = Tr.N("There is one more favour, the last, and a big one. It needs someone who has carried all of my troubles, and you have not carried them all yet. Come back when I trust you more."),
				Title = Tr.N("Ask the Legend"),
				PreReqId = "bjarki_05_hut_for_the_crops",
				Description = Tr.N("The last favour. I promise.\n\nThere is a man in the Mistlands. Tyrron. A legend of the PvE, they say, and they are right. He knows every dungeon, every mechanic, every attack before it begins. He is the Achilles of Valheim, only with the heel covered.\n\nIf anyone can tell me how to beat a swarm, it is him. Go to him. Ask for a strategy against the mosquitoes. Bring me whatever he says.\n\nAnd be polite. He has killed everything else."),
				ProgressText = Tr.N("Tyrron, in the Mistlands. Ask him for a strategy against the mosquitoes and bring it to me. Be polite."),
				CompleteText = Tr.N("...Is that it? 'Do not stand in a straight line'? 'Bring a shield'? 'Kill the queen first'? I have been doing it wrong for years!\n\nA legend, indeed. Take this. You have earned everything I have left."),
				Requirements = { Tr.N("A way to the Mistlands") },
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("Upgrader4Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go to Tyrron in the Mistlands"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "cmok",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Tyrron for a strategy against the mosquitoes"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "cmok",
						GiveItem = "IT_TyrronLetter",
						Dialogue = Tr.N("Mosquitoes? Hahaha. Wait. You are serious.\n\nI have killed things that eat mountains. Mosquitoes are not a challenge, they are weather. No problem at all. I will write it down for your farmer. It will take me ten seconds, and I want the ten seconds back.\n\nHere. It is all in the letter. Give it to him, and do not write to me again.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring Tyrron's letter to Bjarki"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("IT_TyrronLetter", 1)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_01_boosted",
				TraderId = "cmok",
				Title = Tr.N("Boosted, Are We?"),
				Description = Tr.N("Hm. Another one. I'm not even sure I should be talking to trash like you.\n\nDon't get me wrong, I respect that you made it this far. The Mistlands are no tourist trip. But let's be honest: you were carried. Some friends dragged you through the swamp, somebody else tanked the mountain for you, and you stood at the back pressing buttons. I've seen a thousand like you. You don't represent any level at all.\n\nSo prove me wrong. Ten Seekers. And not from a safe distance: no bow, no crossbow, no staff, no magic tricks. Steel only. On top of that I want five perfect blocks against Seeker attacks. Shield up at the last moment, the way the game is meant to be played. Anyone can kill a bug. Not everyone can read one.\n\nGo. I'll be here. Not holding my breath."),
				ProgressText = Tr.N("Ten Seekers, steel only, and five perfect blocks against their attacks. No bow, no magic. If you shoot them from a rock, it doesn't count, and I'll know."),
				CompleteText = Tr.N("Ten kills, five clean parries. Hm.\n\nFine. That wasn't completely embarrassing. Don't let it go to your head, it was the tutorial."),
				Requirements =
				{
					Tr.N("A melee weapon and something to block with"),
					Tr.N("Kills with a bow, crossbow or magic do not count")
				},
				Rewards =
				{
					new RewardDef("Coins", 300)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Prove yourself against the Seekers"),
						Kind = ObjectiveKind.KillTally,
						NoSkills = new string[4] { "Bows", "Crossbows", "ElementalMagic", "BloodMagic" },
						Tallies =
						{
							new TallyDef("Seeker", 10, Tr.N("Seekers killed without bow or magic")),
							new TallyDef("Seeker", 5, Tr.N("Perfect blocks against Seeker attacks"), parry: true)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Show Tyrron you are not a carry"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_02_quick_as_a_hare",
				TraderId = "cmok",
				Title = Tr.N("Quick as a Hare"),
				PreReqId = "tyrron_01_boosted",
				Description = Tr.N("Okay. Maybe there's something in you after all. Long way to go, though. A very long way.\n\nFighting isn't everything. Any brute can swing a sword. A real player has the extra sense: positioning, timing, knowing where the thing will be before it knows it itself. Awareness.\n\nSo here's the drill. Hunt ten hares in the Mistlands. They're fast, they're jumpy and they don't stand still to be killed. Bring me their meat as proof. If you can be as quick as a hare, you might keep up with me on a run. Might."),
				ProgressText = Tr.N("Ten hares in the Mistlands, and their meat in my hands. They zig, you zag. It's not that hard."),
				CompleteText = Tr.N("Ten hares. Not bad for someone who moves like a cart.\n\nI'll grill these. You can watch."),
				Rewards =
				{
					new RewardDef("Coins", 50),
					new RewardDef("IT_FoxgloveFlowers", 5),
					new RewardDef("Upgrader5Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Hunt hares in the Mistlands"),
						Kind = ObjectiveKind.KillCount,
						Creature = "Hare",
						Count = 10,
						Biome = "Mistlands"
					},
					new ObjectiveDef
					{
						Text = Tr.N("Collect the hare meat"),
						Kind = ObjectiveKind.Gather,
						Needs =
						{
							new RewardDef("HareMeat", 10)
						}
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the hare meat to Tyrron"),
						Kind = ObjectiveKind.TurnIn,
						Needs =
						{
							new RewardDef("HareMeat", 10)
						}
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_03_banners_on_the_rocks",
				TraderId = "cmok",
				Title = Tr.N("Banners on the Rocks"),
				PreReqId = "tyrron_02_quick_as_a_hare",
				Description = Tr.N("So you've got the basics and you can move. Congratulations, you've unlocked the next level.\n\nNow show me some fighting spirit. While you were chasing hares around in the mist, I went out and planted three war banners on the tops of the rocks around here. The same banner Encek drags through the swamp, before you ask. I borrowed a few. He won't notice.\n\nClimb up and bring all three back. Yes, climb. A banner on a rock top is a statement. Taking it down again is another one."),
				ProgressText = Tr.N("Three banners, three rock tops. Look up. If you're looking at the ground, you're doing it wrong."),
				CompleteText = Tr.N("All three, and not a scratch on you. Okay, I'll admit it: I didn't think you'd find the third one.\n\nGive them here. Encek can have them back. Eventually."),
				Requirements = { Tr.N("Climbing: the banners stand on the tops of rocks") },
				Rewards =
				{
					new RewardDef("Coins", 100),
					new RewardDef("IT_OysterMycelium", 1),
					new RewardDef("Upgrader5Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the first of Tyrron's banners"),
						Kind = ObjectiveKind.Marker,
						Radius = 50f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the war banners from the rock tops"),
						Kind = ObjectiveKind.Collect,
						Item = "IT_TyrronBanner",
						Count = 3,
						Radius = 50f,
						Look = "tyrronbanner",
						Prompt = Tr.N("Take the war banner")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Bring the three banners to Tyrron"),
						Kind = ObjectiveKind.TurnIn,
						Item = "IT_TyrronBanner",
						Count = 3
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_04_combat_test",
				TraderId = "cmok",
				Title = Tr.N("The Combat Test"),
				PreReqId = "tyrron_03_banners_on_the_rocks",
				Description = Tr.N("Huh. That went smoother than I expected. Way smoother.\n\nYou know how many times I thought 'this one gets it'? And then, halfway through my content, they pull the whole room, die in the first corridor and spend the rest of the run asking for a revive. I've lost more good evenings to people like that than to any boss.\n\nSo no more guessing. Combat test. There's an infested mine I marked on your map. Go in, kill ten Seekers and three Ticks, and come back to me. Alive. That part is not optional. If you die in there, or on the way back, the test starts over. Real content doesn't give second tries either."),
				ProgressText = Tr.N("Ten Seekers and three Ticks inside the mine I marked. Then back here, breathing. Die, and the test starts again."),
				CompleteText = Tr.N("You're back. And alive. Ten Seekers, three Ticks, no wipe.\n\nOkay. Okay. I've had worse people on my content. Much worse."),
				Requirements =
				{
					Tr.N("A way to fight through an Infested Mine"),
					Tr.N("Dying before you are back sends you into the mine again")
				},
				Rewards =
				{
					new RewardDef("Coins", 175),
					new RewardDef("IT_RosemaryRoot", 2),
					new RewardDef("Upgrader5Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Find the Infested Mine Tyrron marked"),
						Kind = ObjectiveKind.Marker,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go into the mine"),
						Kind = ObjectiveKind.EnterDungeon,
						Radius = 60f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Pass Tyrron's combat test in the mine"),
						Kind = ObjectiveKind.KillTally,
						InDungeon = true,
						TopUp = true,
						Radius = 60f,
						Tallies =
						{
							new TallyDef("Seeker", 10, Tr.N("Seekers killed in the mine")),
							new TallyDef("Tick", 3, Tr.N("Ticks killed in the mine"))
						},
						DeathBackTo = 1,
						DeathText = Tr.N("You died. Tyrron's combat test starts over: go back into the mine.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Get back to Tyrron alive"),
						Kind = ObjectiveKind.TurnIn,
						DeathBackTo = 1,
						DeathText = Tr.N("You died on the way back. Tyrron's combat test starts over: go back into the mine.")
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_05_things_that_fly",
				TraderId = "cmok",
				Title = Tr.N("Things That Fly"),
				PreReqId = "tyrron_04_combat_test",
				Description = Tr.N("People will make something of you yet. But there's one more thing I need to see: how you deal with things that fly.\n\nGjall. Big, ugly, spitting, and they come in from above while you're busy with something else. Half the players I know freeze the moment one shows up. The other half run. Neither is a strategy.\n\nKill three. Any way you like this time, bow included. I'm not a monster. Just don't come back and tell me one 'flew away'."),
				ProgressText = Tr.N("Three Gjall. Look up, keep moving, and don't stand in the acid."),
				CompleteText = Tr.N("Three Gjall down. You looked up. Most people never learn to look up.\n\nYou're getting close. Don't ruin it."),
				Rewards =
				{
					new RewardDef("Coins", 250),
					new RewardDef("IT_PressCrank", 1),
					new RewardDef("Upgrader5Armor", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Bring down three Gjall"),
						Kind = ObjectiveKind.KillCount,
						Creature = "Gjall",
						Count = 3
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Tyrron the sky is clear"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			},
			new QuestDef
			{
				Id = "tyrron_06_supply_run",
				TraderId = "cmok",
				MinReputation = 4,
				LockedText = Tr.N("There's one more thing. But it's the kind of job I only give to people I'd take on my own content, and I'm not there with you yet. Grind a bit more."),
				Title = Tr.N("Supply Run"),
				PreReqId = "tyrron_05_things_that_fly",
				Description = Tr.N("Finally. You've proven your worth. I mean it. From now on you can come with me on content. Don't make me regret it.\n\nFirst run is an easy one. Logistics. Zenek, the burnt one, a friend of mine, went to the Ashlands, got himself completely wrecked and now he can't get back. Stubborn idiot. He needs medical supplies before he turns into charcoal for good.\n\nMidka has them. My friend, the healer in the Meadows. She'll pack them if you tell her it's for me. Go to her, take the package, come back and tell me you've got it, so I know it didn't get lost on the way. Then take it to Zenek in the Ashlands, put it in his hands, and come back and tell me how he is."),
				ProgressText = Tr.N("Midka's package, then me, then Zenek in the Ashlands, then me again. It's a fetch quest. You can do a fetch quest."),
				CompleteText = Tr.N("He's alive? Still smoking, but alive? Good. That idiot owes me a run.\n\nYou did well. Welcome to the team. Bring a shield next time, we're pulling big."),
				Requirements = { Tr.N("A long way: the Meadows and the Ashlands") },
				Rewards =
				{
					new RewardDef("Coins", 350),
					new RewardDef("Upgrader5Weapon", 1)
				},
				Objectives =
				{
					new ObjectiveDef
					{
						Text = Tr.N("Go to Midka in the Meadows for the medical supplies"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "midka",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Ask Midka for the package for Zenek"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "midka",
						GiveItem = "IT_ZenekSupplies",
						Dialogue = Tr.N("Tyrron sent you? Hah. He never comes himself. Too busy being a legend.\n\nZenek, is it? The burnt one. Of course it's Zenek. That man treats fire like a friend and then acts surprised when it bites.\n\nHere. Bandages, burn salve, and something for the head, he'll need it. Tell Tyrron he owes me a jar of honey. And tell Zenek to stop standing in the lava.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Go back to Tyrron with the package"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "cmok",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Tell Tyrron you have the package"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "cmok",
						Needs =
						{
							new RewardDef("IT_ZenekSupplies", 1, keep: true)
						},
						Dialogue = Tr.N("You've got it? Show me. ...Yes, that's Midka's knot. Nobody else ties it like that.\n\nGood. No detours, no side quests, no stopping to loot every chest on the way. Straight to Zenek in the Ashlands. He's sitting in his camp feeling sorry for himself. Go.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Take the package to Zenek in the Ashlands"),
						Kind = ObjectiveKind.GoToTrader,
						TargetTrader = "spalony_zenek",
						Radius = 25f
					},
					new ObjectiveDef
					{
						Text = Tr.N("Give Midka's package to Zenek"),
						Kind = ObjectiveKind.Deliver,
						TargetTrader = "spalony_zenek",
						Needs =
						{
							new RewardDef("IT_ZenekSupplies", 1)
						},
						Dialogue = Tr.N("Is that... from Midka? Through Tyrron? Gods. I thought nobody was coming.\n\nI came here for one quick run. One. Then the ground caught fire, then my boots caught fire, then I caught fire. I've been sitting here ever since, smoking quietly.\n\nThank you. Truly. Bandages, salve... ow. Ow. That's good. Tell Tyrron I'm alive, and that I'll be back on his content as soon as my eyebrows grow back.")
					},
					new ObjectiveDef
					{
						Text = Tr.N("Report back to Tyrron"),
						Kind = ObjectiveKind.TurnIn
					}
				}
			}
		};
		foreach (QuestDef q in All)
		{
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == q.TraderId);
			if (traderDefinition != null && !traderDefinition.IsLegendary)
			{
				q.Rewards.Add(new RewardDef(ShardReward.PrefabOf(traderDefinition.Biome), 1));
			}
		}
	}

	internal static IEnumerable<QuestDef> ForTrader(string traderId)
	{
		return All.Where((QuestDef q) => q.TraderId == traderId);
	}

	internal static QuestDef Get(string id)
	{
		return All.FirstOrDefault((QuestDef q) => q.Id == id);
	}
}
