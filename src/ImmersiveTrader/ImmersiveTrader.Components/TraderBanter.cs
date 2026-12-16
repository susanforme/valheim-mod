using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderBanter : MonoBehaviour
{
	private sealed record Lines(string[] Greeting, string[] Idle, string[] Sale);

	public string TraderId = "";

	internal static bool Emitting;

	private float _nextCheck;

	private float _nextIdle;

	private float _lastLine = -100f;

	private bool _greeted;

	private int _previousIdle = -1;

	private static readonly Dictionary<string, Lines> Scripts = new Dictionary<string, Lines>
	{
		["midka"] = new Lines(new string[3]
		{
			Tr.N("Gather your party before you set out."),
			Tr.N("Stay close. I have bandages for everyone."),
			Tr.N("A healer checks on the ones who say they're fine.")
		}, new string[5]
		{
			Tr.N("Someone always forgets the healing mead."),
			Tr.N("A calm camp can save a life."),
			Tr.N("Keep your shield up. I can mend the rest."),
			Tr.N("I packed herbs for three days. You packed what?"),
			Tr.N("Gather your party before you set out.")
		}, new string[3]
		{
			Tr.N("Take care of yourself out there."),
			Tr.N("Good. Keep the others alive too."),
			Tr.N("Take one for the road. You look like you need it.")
		}),
		["troldad"] = new Lines(new string[3]
		{
			Tr.N("Uh... well... uh... the thing is..."),
			Tr.N("Oh... hello. Jackie saw you first."),
			Tr.N("Back again? I was just... thinking.")
		}, new string[5]
		{
			Tr.N("Uh... well... uh... the thing is..."),
			Tr.N("Jackie, where did I put that crate?"),
			Tr.N("I had a thought. Lost it somewhere in the woods."),
			Tr.N("Was I telling you a story? No? Good."),
			Tr.N("The forest feels familiar today. That's probably good.")
		}, new string[3]
		{
			Tr.N("Good choice. I think."),
			Tr.N("Jackie approves. Probably."),
			Tr.N("I meant to put that on the shelf.")
		}),
		["grimvald"] = new Lines(new string[2]
		{
			Tr.N("Watch the roots. The forest claims careless feet."),
			Tr.N("You came through the pines in one piece. Impressive.")
		}, new string[9]
		{
			Tr.N("Every road through these trees has a price."),
			Tr.N("The greydwarfs took my last delivery."),
			Tr.N("A quiet forest is never empty."),
			Tr.N("Don't trade with the shadows. They never pay."),
			Tr.N("I crept up behind a troll once. It never saw the axe coming."),
			Tr.N("Trolls sleep standing up. That's when you strike."),
			Tr.N("Caught a fish this long in the river. Well, longer. It got away."),
			Tr.N("The troll behind the ridge? Mine. Its hide is in my bed."),
			Tr.N("Biggest fish I ever landed pulled my boat halfway across the lake.")
		}, new string[2]
		{
			Tr.N("Keep it dry on the road."),
			Tr.N("May the trees let you pass.")
		}),
		["rudy_warg"] = new Lines(new string[2]
		{
			Tr.N("Tracks are fresh. Something passed here at dawn."),
			Tr.N("Walk lightly. The forest is listening.")
		}, new string[4]
		{
			Tr.N("Never turn your back on a troll."),
			Tr.N("A good bow is quieter than a good excuse."),
			Tr.N("That branch didn't snap itself."),
			Tr.N("Even hunters need a warm fire.")
		}, new string[2]
		{
			Tr.N("Aim true, traveler."),
			Tr.N("Bring it back in one piece.")
		}),
		["mokra_dzika"] = new Lines(new string[2]
		{
			Tr.N("The swamp gives medicine and poison in equal measure."),
			Tr.N("I found the dry ground. Stay close.")
		}, new string[4]
		{
			Tr.N("Those roots are useful. Mind the leeches."),
			Tr.N("My herbs dislike bright sunlight."),
			Tr.N("The marsh has a cure for most things. The rest are dinner."),
			Tr.N("I trust my remedies more than a clear sky.")
		}, new string[2]
		{
			Tr.N("Keep the lid shut until you leave the marsh."),
			Tr.N("I prepared this myself. Use it wisely.")
		}),
		["encek"] = new Lines(new string[3]
		{
			Tr.N("Have you tried Dreadborne Dungeon? Those dungeons are like a spa..."),
			Tr.N("One more run. What could possibly go wrong?"),
			Tr.N("You here for loot or another wipe?")
		}, new string[5]
		{
			Tr.N("Have you tried Dreadborne Dungeon? Those dungeons are like a spa..."),
			Tr.N("One more run. This time, no one dies."),
			Tr.N("I know every shortcut. Most of them are traps."),
			Tr.N("If it glows, don't touch it until I say so."),
			Tr.N("The last dungeon was easy. Ignore the gravestones.")
		}, new string[3]
		{
			Tr.N("Good purchase. Your build is getting somewhere."),
			Tr.N("Take that. We pull on my mark."),
			Tr.N("Now you're almost ready for the next dungeon.")
		}),
		["hrothgar"] = new Lines(new string[2]
		{
			Tr.N("The mountain remembers every careless step."),
			Tr.N("Come in before the snow takes your tracks.")
		}, new string[9]
		{
			Tr.N("Storm's coming. I can smell it."),
			Tr.N("Wolves make better neighbors than drakes."),
			Tr.N("Never trust a clear sky up here."),
			Tr.N("Snow hides every mistake until spring."),
			Tr.N("I've hunted drakes on every peak you can see from here."),
			Tr.N("Once I stole three eggs from the biggest drake on the mountain."),
			Tr.N("That drake still hunts for me. Listen - it's screaming again."),
			Tr.N("A drake never forgets a thief. Neither do I forget a good omelette."),
			Tr.N("The big one circles my fortress every night. It wants its eggs back.")
		}, new string[2]
		{
			Tr.N("Stay warm on the climb."),
			Tr.N("Keep your footing out there.")
		}),
		["ylva_frost"] = new Lines(new string[2]
		{
			Tr.N("Come to the fire before the frost finds you."),
			Tr.N("I saved a place by the fire for you.")
		}, new string[4]
		{
			Tr.N("Even crystal cracks in this cold."),
			Tr.N("The onions survived. So will we."),
			Tr.N("I've weathered colder nights than this."),
			Tr.N("The mountain can keep its silence. I prefer company.")
		}, new string[2]
		{
			Tr.N("Wrap it well. The wind is cruel today."),
			Tr.N("Take this and get home before dark.")
		}),
		["bjarki_goldtooth"] = new Lines(new string[2]
		{
			Tr.N("A full cart is a happy cart."),
			Tr.N("Coins or stories? I'll take either.")
		}, new string[4]
		{
			Tr.N("Never trust a lox with your lunch."),
			Tr.N("The barley grows faster than my debts."),
			Tr.N("That cart's worth more than my hut."),
			Tr.N("If it shines, someone wants to steal it.")
		}, new string[2]
		{
			Tr.N("Gold well spent. Come back with the cart."),
			Tr.N("A fair deal is a deal we'll both remember.")
		}),
		["ragnar_turnipson"] = new Lines(new string[2]
		{
			Tr.N("Mind the lox. It thinks the farm is its own."),
			Tr.N("Fresh from the fields. Mostly.")
		}, new string[4]
		{
			Tr.N("Barley today, bread tomorrow."),
			Tr.N("Nothing grows without a little stubbornness."),
			Tr.N("A lox can smell fear and fresh turnips."),
			Tr.N("I grew that myself. Don't ask what it ate.")
		}, new string[2]
		{
			Tr.N("Fresh stock for a hungry journey."),
			Tr.N("Bring me news when you return.")
		}),
		["cmok"] = new Lines(new string[3]
		{
			Tr.N("Damn it... all the dungeons are occupied again."),
			Tr.N("Dungeon Hunter reporting for the next run."),
			Tr.N("You're late. The dungeon isn't going to clear itself.")
		}, new string[5]
		{
			Tr.N("I pull, you hit. What's so hard to understand?"),
			Tr.N("Damn it... all the dungeons are occupied again."),
			Tr.N("Who marked that room as cleared?"),
			Tr.N("If you hear the gjall, that's the start signal."),
			Tr.N("I brought a shield. Did you bring a plan?")
		}, new string[3]
		{
			Tr.N("Gear up. There won't be time to shop inside."),
			Tr.N("Good. Now let's find a dungeon."),
			Tr.N("Keep the shield close. I'm pulling first.")
		}),
		["grelka"] = new Lines(new string[2]
		{
			Tr.N("If you hear a gjall, do not look up. Run."),
			Tr.N("Follow my voice through the mist.")
		}, new string[4]
		{
			Tr.N("The mist hides the best mushrooms."),
			Tr.N("I can find a road with my eyes closed."),
			Tr.N("I marked the path. The mist moved the marks."),
			Tr.N("Trust my map. I drew it this morning.")
		}, new string[2]
		{
			Tr.N("May the mist let you pass."),
			Tr.N("I picked this out for you. Stay safe.")
		}),
		["spalony_zenek"] = new Lines(new string[2]
		{
			Tr.N("Everything burns here. Some things burn twice."),
			Tr.N("Welcome. Keep your boots out of the embers.")
		}, new string[4]
		{
			Tr.N("I have survived worse. Probably."),
			Tr.N("The ash gets into every lock."),
			Tr.N("The ground is warmer than my bed."),
			Tr.N("If it starts smoking, leave it outside.")
		}, new string[2]
		{
			Tr.N("Do not leave that beside the fire."),
			Tr.N("Carry it carefully. Ashlands won't.")
		}),
		["skjold_cinderborn"] = new Lines(new string[2]
		{
			Tr.N("I forge shelter where the earth is fire."),
			Tr.N("Stand near the forge, away from the lava.")
		}, new string[4]
		{
			Tr.N("A shield is only as good as the hand behind it."),
			Tr.N("The forge does not sleep."),
			Tr.N("Steel tells me when it's ready."),
			Tr.N("Cinders are part of the trade.")
		}, new string[2]
		{
			Tr.N("Put it to work before the ash settles."),
			Tr.N("If it breaks, bring me the pieces.")
		})
	};

	private static readonly string[] ContractPrompts = new string[5]
	{
		Tr.N("Have you checked my contracts yet?"),
		Tr.N("There's work on my board, if you're up for it."),
		Tr.N("My contracts won't finish themselves. Take a look at the board."),
		Tr.N("Looking for work? The board has my contracts."),
		Tr.N("Finish one of my contracts and I'll remember it.")
	};

	private void Awake()
	{
		MonoBehaviour[] componentsInChildren = GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (monoBehaviour != null && monoBehaviour != this && (monoBehaviour.GetType().Name == "NpcTalk" || monoBehaviour.GetType().Name == "RandomSpeak"))
			{
				Object.Destroy(monoBehaviour);
			}
		}
	}

	private void Update()
	{
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 1f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !Scripts.TryGetValue(TraderId, out Lines value))
		{
			return;
		}
		float num = Vector3.Distance(localPlayer.transform.position, transform.position);
		if (num > 20f)
		{
			_greeted = false;
		}
		else if (num < 9f && !_greeted)
		{
			_greeted = true;
			_nextIdle = Time.time + Random.Range(17f, 28f);
			Speak((Random.value < 0.25f) ? ContractPrompts : value.Greeting);
		}
		else
		{
			if (!(num < 15f) || !_greeted || !(Time.time >= _nextIdle))
			{
				return;
			}
			_nextIdle = Time.time + Random.Range(24f, 38f);
			if (Random.value < 0.34f)
			{
				Speak(ContractPrompts);
				return;
			}
			int num2 = Random.Range(0, value.Idle.Length);
			if (value.Idle.Length > 1 && num2 == _previousIdle)
			{
				num2 = (num2 + 1) % value.Idle.Length;
			}
			_previousIdle = num2;
			Speak(value.Idle[num2]);
		}
	}

	internal void Say(string line)
	{
		_lastLine = -100f;
		_nextIdle = Time.time + 25f;
		Speak(line);
	}

	internal void SayLater(string line, float delay)
	{
		StartCoroutine(SayAfter(line, delay));
	}

	private IEnumerator SayAfter(string line, float delay)
	{
		yield return new WaitForSeconds(delay);
		Say(line);
	}

	public void Purchase()
	{
		if (Scripts.TryGetValue(TraderId, out Lines value))
		{
			Speak(value.Sale);
		}
	}

	public static void PurchaseAtShop()
	{
		GameObject activeNpc = NativeTraderWindow.ActiveNpc;
		if (activeNpc != null)
		{
			activeNpc.GetComponent<TraderBanter>()?.Purchase();
		}
	}

	private void Speak(string[] options)
	{
		if (options.Length != 0)
		{
			Speak(options[Random.Range(0, options.Length)]);
		}
	}

	private void Speak(string line)
	{
		if (Chat.instance == null || Time.time - _lastLine < 3f)
		{
			return;
		}
		_lastLine = Time.time;
		Emitting = true;
		try
		{
			Chat.instance.SetNpcText(gameObject, new Vector3(0f, 2f, 0f), 22f, 7f, "", Tr.T(line), large: false);
		}
		finally
		{
			Emitting = false;
		}
	}
}
