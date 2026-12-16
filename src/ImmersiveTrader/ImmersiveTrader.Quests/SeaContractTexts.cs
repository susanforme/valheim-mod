using System.Collections.Generic;

namespace ImmersiveTrader.Quests;

internal static class SeaContractTexts
{
	private static readonly Dictionary<string, string[]> texts = new Dictionary<string, string[]>
	{
		{
			"midka",
			new string[8]
			{
				Tr.N("Bandages for Ransom"),
				Tr.N("Raiders took my medicines and now sell them back by the spoonful. I do not pay for what is mine. Neither will you."),
				Tr.N("Blood in the Water"),
				Tr.N("Three fishermen came to me with bites no wolf could leave. Make sure there is no fourth."),
				Tr.N("The Healer's Convoy"),
				Tr.N("Friends of mine are bringing herbs across the water. They asked for one more blade beside them."),
				Tr.N("The Sickbay Raiders"),
				Tr.N("Those raiders keep a den out on the water, and every cut they give lands on my table. Take the den and let their keeper trouble nobody again.")
			}
		},
		{
			"troldad",
			new string[8]
			{
				Tr.N("They Stole My Other Sock"),
				Tr.N("Pirates have something of mine. Maybe it is socks. Maybe it is treasure. Since the stroke, who can tell?"),
				Tr.N("The Thing That Winked"),
				Tr.N("Something big winked at me from the sea. I did not like it. Go and wink it dead."),
				Tr.N("Cousin's Little Trip"),
				Tr.N("My cousin sails with the traders today. He swears it is safe, so take your best weapon."),
				Tr.N("The Island of Lost Socks"),
				Tr.N("I saw an island that was not there yesterday. Pirates sit on it, probably on my other things too. Take it and bonk the one who holds the keys.")
			}
		},
		{
			"grimvald",
			new string[8]
			{
				Tr.N("Unpaid Supplies"),
				Tr.N("A load from my stores never reached the quay. The men who have it fly no banner. Take it back."),
				Tr.N("Teeth Under the Keel"),
				Tr.N("My timber barges will not leave harbour while something gnaws at their keels. Clear the lane."),
				Tr.N("The Quartermaster's Run"),
				Tr.N("A supply run is under way and I count every crate twice. Go and see that it arrives."),
				Tr.N("Clear the Anchorage"),
				Tr.N("Pirates have made a den where my barges used to ride out the night. Storm it and put down the one who guards their chest.")
			}
		},
		{
			"rudy_warg",
			new string[8]
			{
				Tr.N("A Cold Trail"),
				Tr.N("I tracked the thieves to the shore. Water keeps no footprints, so you finish the hunt."),
				Tr.N("The Old Hunger"),
				Tr.N("The forest has its wargs and the sea has worse. One pack is circling our fishing grounds."),
				Tr.N("Lanterns at Sea"),
				Tr.N("Some good people signal with lanterns on their way home. Find them before something else does."),
				Tr.N("The Den on the Water"),
				Tr.N("Every pack has a lair, and these two-legged ones keep theirs on an island. Go in and bring down the one who guards the hoard.")
			}
		},
		{
			"mokra_dzika",
			new string[8]
			{
				Tr.N("Poisoned Profit"),
				Tr.N("Those fools stole my roots and think they are spice. Get them back before someone tastes them."),
				Tr.N("Rot Beneath the Waves"),
				Tr.N("The tide smells like the bog after rain. Something foul is feeding out there."),
				Tr.N("Herbs on the Tide"),
				Tr.N("Traders carry seeds I have waited a whole year for. Sail out and keep them company."),
				Tr.N("Pull the Weed"),
				Tr.N("A nest of pirates grows on an island out there, and weeds go out by the root. Their keeper is the root.")
			}
		},
		{
			"encek",
			new string[8]
			{
				Tr.N("No Second Run"),
				Tr.N("Boss fight on water: pirates, loot, no save point. Bring back the drop."),
				Tr.N("Wave Clear"),
				Tr.N("A whole spawn has gathered at sea. Clear the wave, all of it, no stragglers."),
				Tr.N("Escort Mission"),
				Tr.N("I know, everyone hates these. Friendly ships are waiting and they cannot fight."),
				Tr.N("Raid Boss Island"),
				Tr.N("A whole island, adds on every floor and a boss on the chest. Clear it and drop the keeper.")
			}
		},
		{
			"hrothgar",
			new string[8]
			{
				Tr.N("Sea Wolves"),
				Tr.N("Wolves of the peaks take only what they eat. The wolves of the sea took my silver. Hunt them."),
				Tr.N("The Greater Prey"),
				Tr.N("I have hung every kind of pelt on my wall. Bring me the tale of a beast with scales."),
				Tr.N("Furs for the Far Shore"),
				Tr.N("A ship loaded with my furs travels with friends. Another hunter on watch would do no harm."),
				Tr.N("Hunt the Lair"),
				Tr.N("A beast in its lair fights hardest, and pirates are no different. Take their island and kill the one who keeps their gold.")
			}
		},
		{
			"ylva_frost",
			new string[8]
			{
				Tr.N("The Frozen Parcel"),
				Tr.N("What the pirates carry off must stay cold. If it thaws in their hands, we all regret it."),
				Tr.N("Still Waters"),
				Tr.N("The sea has gone too quiet, and the birds have left. Wake what hides there and end it."),
				Tr.N("Herbs of the High Snow"),
				Tr.N("My herbs are sailing south with kind people. Go and greet them on the way."),
				Tr.N("Smoke on the Island"),
				Tr.N("Fires burn on an island where nobody should live. End their keeper before those pirates settle in for the winter.")
			}
		},
		{
			"bjarki_goldtooth",
			new string[8]
			{
				Tr.N("The Golden Toll"),
				Tr.N("Nobody collects a toll on my routes but me. Teach them, and bring my cargo home."),
				Tr.N("Bad for Business"),
				Tr.N("Every beast out there costs me a gold tooth a day. I am running out of teeth."),
				Tr.N("Goldtooth's Caravan"),
				Tr.N("My finest caravan has taken to the water. Join it and look important."),
				Tr.N("Hostile Takeover"),
				Tr.N("Some pirates run a rival business from an island. Close it. Their treasurer will not agree, so close him first.")
			}
		},
		{
			"ragnar_turnipson",
			new string[8]
			{
				Tr.N("Hands Off My Spices"),
				Tr.N("Pirates took the only spice that makes turnips worth eating. This is war."),
				Tr.N("Too Big for the Pot"),
				Tr.N("Something out there eats my fish before I catch them. I want it gone, not cooked."),
				Tr.N("Seeds for Spring"),
				Tr.N("Friends are bringing me seed grain by sea. A farmer cannot sow worries, so go to them."),
				Tr.N("Raid Their Pantry"),
				Tr.N("Pirates hoard on an island while honest cooks go short. Take the place and deal with the brute sitting on the chest.")
			}
		},
		{
			"cmok",
			new string[8]
			{
				Tr.N("Plunder of the Deep Vaults"),
				Tr.N("I risked my neck for that relic and pirates lifted it off the dock. Get it back."),
				Tr.N("A Dungeon Without Walls"),
				Tr.N("The sea is one great dungeon and its guardians are awake. Cut them down."),
				Tr.N("The Silent Expedition"),
				Tr.N("Fellow delvers sail toward an old ruin. They asked for a sword they can trust."),
				Tr.N("The Keeper of the Hoard"),
				Tr.N("An island keep, a locked chest and a keeper who answers when it is touched. My kind of place. Take it.")
			}
		},
		{
			"grelka",
			new string[8]
			{
				Tr.N("Spores in Wrong Hands"),
				Tr.N("My glowing caps are in a pirate hold. They should not be shaken. Please hurry."),
				Tr.N("Shapes in the Mist"),
				Tr.N("The dwarves will not row past the shapes in the mist. Make the shapes go away."),
				Tr.N("The Dwarven Ferry"),
				Tr.N("Dvergr friends are carrying my baskets across the sea. They would feel better with you there."),
				Tr.N("The Lair in the Mist"),
				Tr.N("Pirates hide in a keep where the mist lies thick. The dwarves will not go near, so you take it and end its keeper.")
			}
		},
		{
			"spalony_zenek",
			new string[8]
			{
				Tr.N("Finders Keepers"),
				Tr.N("I found it first, they stole it second, you take it third. That makes it mine again."),
				Tr.N("Boiling Appetite"),
				Tr.N("Things from the hot waters have wandered out looking for supper. Do not be supper."),
				Tr.N("Scrap Fleet"),
				Tr.N("The scrap boys are out collecting. Share their wind for a while."),
				Tr.N("The Burnt Keep"),
				Tr.N("They built a den under the ash and filled it with things I very nearly owned. Take it, and tell their keeper he is out of business.")
			}
		},
		{
			"skjold_cinderborn",
			new string[8]
			{
				Tr.N("Stolen Steel"),
				Tr.N("Those ingots were meant for shields that save lives. Take them from the thieves."),
				Tr.N("Shields Up"),
				Tr.N("No hull of mine survives what swims out there. Raise your shield and clear the water."),
				Tr.N("The Iron Escort"),
				Tr.N("My ore ships sail in company today. Add your shield to the wall."),
				Tr.N("The Cinder Den"),
				Tr.N("Raiders arm themselves in a den where the ash falls on the water. Break it, and bring their keeper down before they sharpen another blade.")
			}
		}
	};

	internal static string Name(string trader, SeaJob job)
	{
		return Of(trader, (int)job * 2, job.ToString());
	}

	internal static string Lore(string trader, SeaJob job)
	{
		return Of(trader, (int)job * 2 + 1, "");
	}

	private static string Of(string trader, int at, string otherwise)
	{
		if (trader == null || !texts.TryGetValue(trader, out var value) || at >= value.Length)
		{
			return otherwise;
		}
		return Tr.T(value[at]);
	}
}
