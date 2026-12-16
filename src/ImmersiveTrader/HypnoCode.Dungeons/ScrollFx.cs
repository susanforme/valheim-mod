using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class ScrollFx
{
	internal enum Where
	{
		None,
		Hands,
		Sides,
		Chest,
		Feet,
		Back
	}

	internal sealed class Def
	{
		internal string Name = "";

		internal string Scroll = "";

		internal string About = "";

		internal string Note = "";

		internal string WeaponLook = "";

		internal Where Place;

		internal Action<FxRig, Player, bool> Build;

		internal Func<Player, string> Play;

		internal string[] Also;

		internal bool Hidden;
	}

	[HarmonyPatch(typeof(Player), "OnJump")]
	internal static class JumpPatch
	{
		private static void Postfix(Player __instance)
		{
			try
			{
				OnJump(__instance);
			}
			catch (Exception ex)
			{
				if (!(Time.unscaledTime < nextWarning))
				{
					nextWarning = Time.unscaledTime + 5f;
					Host.Log.LogWarning("ScrollFx jump: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	internal static class ProjectilePatch
	{
		private static void Postfix(Projectile __instance, Character owner, ItemDrop.ItemData item)
		{
			try
			{
				OnProjectile(__instance, owner, item);
			}
			catch (Exception ex)
			{
				if (!(Time.unscaledTime < nextWarning))
				{
					nextWarning = Time.unscaledTime + 5f;
					Host.Log.LogWarning("ScrollFx projectile: " + ex);
				}
			}
		}
	}

	private static readonly List<Def> defs;

	internal static readonly List<string> Active;

	private static ScrollFxDriver driver;

	private static float nextWarning;

	private static readonly HashSet<string> driven;

	private static bool primed;

	private static Mesh shardMesh;

	private static Material shardMaterial;

	private static Vector3 shardScale;

	internal static Func<int> PlateCount;

	private static readonly int[] plateOrder;

	private static readonly Transform[] plateHolders;

	private static readonly float[] plateShown;

	static ScrollFx()
	{
		defs = new List<Def>();
		Active = new List<string>();
		driven = new HashSet<string>();
		shardScale = new Vector3(0.1f, 0.1f, 1f);
		plateOrder = new int[10] { 4, 5, 3, 6, 2, 7, 1, 8, 0, 9 };
		plateHolders = new Transform[10];
		plateShown = new float[10];
		Add("embers", "Embers (+5-10 fire per hit)", Where.Hands, Inferno, "burning hands: the inferno fire on both hands - a fire-coloured flame with golden sparks and a warm golden light, and ten microscopic fires that fly along the whole arm to the shoulder and back, each with a short thread of light");
		Add("frost", "Frost (+5-10 frost per hit)", Where.Sides, FrostHands, "the ice look: drifting dots and white squares born at your sides (one cloud on each side at hand height, fixed to you, left behind as you move) and a cyan glow that moves with your hands", "", new string[1] { "frostglow" });
		Add("frostglow", "(a part of frost)", Where.Hands, FrostGlow, "the cyan glow and light of the frost hands", "", null, hidden: true);
		Add("storm", "Storm (+5-10 lightning per hit)", Where.Hands, Storm, "lightning hands: the Rested effect (white ribbons flying round, sparks, a soft glow) round both hands, in the blue of lightning");
		Add("venom", "Venom (+5-10 poison per hit)", Where.Hands, Venom, "poison hands: a green potion swirl, toxic smoke, rising bubbles, a green light; smoke, bubbles and sparks are left behind as the hand moves");
		Add("spirit", "Spirit (+5-10 spirit per hit)", Where.Hands, SpiritHands, "the rainbow look on both hands, and a small rainbow of thin ribbons trailing behind each hand");
		Add("lumberjack", "Lumberjack (+20% chopping)", Where.None, null, "the gold weapon look on the tool in your hand (take an axe)", "gold");
		Add("miner", "Miner (+20% pickaxe)", Where.None, null, "the gold weapon look on the tool in your hand (take a pickaxe)", "gold");
		Add("slashward", "Slash Ward (-10% slash damage)", Where.Chest, SlashWard, "a soft silver glow round the chest and thin silver blades circling it");
		Add("pierceward", "Pierce Ward (-10% pierce damage)", Where.Chest, PierceWard, "the slash ward in ice cyan: a soft cyan glow round the chest and thin cyan blades circling it");
		Add("bluntward", "Blunt Ward (-10% blunt damage)", Where.Chest, BluntWard, "a soft amber glow round the chest and two heavy glowing orbs circling it slowly");
		Add("fireward", "Fire Ward (-10% fire damage)", Where.Chest, FireWard, "five thin orange streaks circling the chest (they trail up to ~2 m behind a running player), a soft glow, a few sparks");
		Add("frostward", "Frost Ward (-10% frost damage)", Where.Chest, FrostWard, "five thin cyan streaks circling the chest (they trail up to ~2 m behind a running player), a soft glow, a few sparks");
		Add("lightningward", "Lightning Ward (-10% lightning damage)", Where.Chest, LightningWard, "the Rested effect round the chest in the blue of lightning: white ribbons flying round, sparks, a soft glow");
		Add("poisonward", "Poison Ward (-10% poison damage)", Where.Chest, PoisonWard, "five thin green streaks circling the chest (they trail up to ~2 m behind a running player), a soft glow, a few sparks");
		Add("spiritward", "Spirit Ward (-10% spirit damage)", Where.Chest, SpiritWard, "five thin pale white-blue streaks circling the chest (they trail up to ~2 m behind a running player), a soft glow, a few sparks");
		Add("fallward", "Fall Ward (-10% fall damage)", Where.Feet, FallWard, "the rainbow look made small, on both feet only");
		AddUse("burden", "Burden (+10% max carry weight)", "vfx_MeadStrength", new Color(1f, 0.6f, 0.15f), new Color(0.96f, 0.49f, 0.0078f), 4.5f, 1.5f, "the strength mead's effect round you (orange ribbons, sparks, a flash), a ring of amber light on the ground, then an orange light stays on you");
		AddUse("vitality", "Vitality (+10% max HP)", "vfx_Potion_health_medium", new Color(1f, 0.2f, 0.3f), new Color(0.96f, 0.0091f, 0.092f), 4.5f, 1.5f, "the health potion's effect round you, a ring of red light on the ground, then a red light stays on you");
		AddUse("endurance", "Endurance (stamina)", "vfx_Potion_stamina_medium", new Color(1f, 0.85f, 0.2f), new Color(0.96f, 0.85f, 0.0078f), 4.5f, 1.5f, "the stamina potion's effect round you, a ring of yellow light on the ground, then a yellow light stays on you");
		AddUse("focus", "Focus (+15% max Eitr)", "vfx_Potion_eitr_minor", new Color(0.85f, 0.35f, 1f), new Color(0.93f, 0.34f, 1f), 5.5f, 1.8f, "the eitr potion's effect round you, a ring of violet light on the ground, then a violet light stays on you");
		AddUse("rested", "Rested (20 min)", "vfx_MeadHasty", new Color(1f, 0.9f, 0.6f), new Color(0.96f, 0.85f, 0.0078f), 4.5f, 1.5f, "a calm, warm white-gold effect round you, a ring of warm light on the ground, then a warm light stays on you");
		Add("wanderer", "Wanderer (-15% stamina running)", Where.Feet, Wanderer, "the Pathfinder look in yellow, orange and red: three ribbons spiralling up both legs, a pulsing ring on the ground, sparkles rising (no flash when you jump)");
		Add("pathfinder", "Pathfinder (-15% stamina jumping)", Where.Feet, Pathfinder, "sky-blue ribbons spiralling up both legs, a pulsing ring on the ground, sparkles rising - and a ring of light that spreads from your feet each time you jump");
		Add("hunter", "Hunter (-10% stamina with a bow)", Where.Hands, Hunter, "both hands: a small lime-green potion swirl and a gold-green ribbon, a bright pulse; three small arrows of sparks fly close round your body (shoulders, arms, legs, head) on fast loops, leaving a line of sparks; while it is on, every arrow or bolt you shoot leaves a long streak behind it, which stays for a moment after the hit", "", new string[1] { "hunterarrows" });
		Add("hunterarrows", "(a part of hunter)", Where.Chest, HunterArrows, "the arrows that fly round you", "", null, hidden: true);
		Add("inferno", "Inferno (a new hand fire, for trying)", Where.Hands, Inferno, "a fire-coloured flame rises off each hand with golden sparks and a warm golden light; ten microscopic fires fly along the whole arm to the shoulder and back, winding round it, each leaving a tiny flame, an ember and a short thread of light");
		Add("winterpaws", "Winter Paws (a weapon's own)", Where.Back, FrostPlate, "the frost plate for the Rimeclaw Paws: its shards are the weapon's ammunition, as many as the eitr you have", "", new string[3] { "shoulderspikes", "rime", "frostward" }, hidden: true);
		Add("shoulderspikes", "Shoulder Spikes (for trying)", Where.Hands, ShoulderSpikes, "three ice shards grow out of each shoulder like spikes (up, out and back) and two more stand out from each upper arm, held away from the body, with a cold glow and light");
		Add("rime", "Rime (for trying)", Where.Hands, Rime, "frost grows on your hands: six ice shards form around each one, away from the glove, stay a while and melt, one by one, with cold sparks rising");
		if ("IT dung".IndexOf("TestDung", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			Add("miasma", "Miasma (for trying)", Where.Chest, Miasma, "ten little clouds of the game's green poison smoke fly round you on fast loops close to the body, like the hunter's arrows, each leaving a long trail of smoke");
			Add("frostplate", "Frost Plate (for trying)", Where.Back, FrostPlate, "ten ice shards float behind your back, away from the body, drifting past one another and changing places, each with its own glow and a thin thread of light, and the snow of the frost ward coming from you; with it the shoulder spikes, the rime on your hands and the frost ward", "", new string[3] { "shoulderspikes", "rime", "frostward" });
			Add("bogveil", "Bog Veil (for trying)", Where.Feet, BogVeil, "a thick low green poison smoke at the ankles that stays in the air where you walked, a long trail, with green dots drifting up in it and a dim green light");
			Add("toxicarms", "Toxic Arms (for trying)", Where.Hands, ToxicArms, "a puff of green poison smoke slides slowly up and down each arm, from the hand to the shoulder, and stays in the air behind it as a trail");
			Add("heartward", "Heart Ward (for trying)", Where.Chest, HeartWard, "a warm light floats in front of you, away from the armour, swaying a little and beating like a heart (two beats and a pause); with every beat a ring of golden dots spreads out and fades");
			Add("aegis", "Aegis (for trying)", Where.Chest, Aegis, "a shell of 28 tiny ice shards lies round your body like scales on a ball, turning slowly, each glittering, with a faint cold glow inside; with it the frost ward's snow and sparks", "", new string[1] { "frostward" });
		}
		Defs("craftsman", "Craftsman (-20% stamina with tools)", "no effect was asked for, so none is made");
	}

	private static void Add(string name, string scroll, Where place, Action<FxRig, Player, bool> build, string about, string weaponLook = "", string[] also = null, bool hidden = false)
	{
		defs.Add(new Def
		{
			Name = name,
			Scroll = scroll,
			Place = place,
			Build = build,
			About = about,
			WeaponLook = weaponLook,
			Also = also,
			Hidden = hidden
		});
	}

	private static void AddUse(string name, string scroll, string effect, Color ring, Color light, float range, float intensity, string about)
	{
		defs.Add(new Def
		{
			Name = name,
			Scroll = scroll,
			Place = Where.Chest,
			About = about,
			Build = (FxRig rig, Player player, bool left) =>
			{
				FxKit.Try(name, "light", () =>
				{
					Px.Lamp(rig.transform, light, range, intensity, Vector3.zero, rig.Ticks);
				});
			},
			Play = (Player player) => Use(name, effect, ring)
		});
	}

	private static void Defs(string name, string scroll, string note)
	{
		defs.Add(new Def
		{
			Name = name,
			Scroll = scroll,
			Note = note
		});
	}

	internal static Def Find(string name)
	{
		foreach (Def def in defs)
		{
			if (def.Name == name)
			{
				return def;
			}
		}
		return null;
	}

	internal static string Command(string name, string second)
	{
		name = (name ?? "").Trim().ToLowerInvariant();
		second = (second ?? "").Trim().ToLowerInvariant();
		if (name.Length == 0 || name == "list")
		{
			return List();
		}
		if (name == "off")
		{
			if (second.Length == 0)
			{
				string[] array = Active.ToArray();
				for (int i = 0; i < array.Length; i++)
				{
					Deactivate(array[i]);
				}
				return "Scroll effects: all off.";
			}
			Def def = Find(second);
			if (def == null)
			{
				return "No effect called '" + second + "'. testdung fx list";
			}
			Deactivate(def.Name);
			return "Scroll effect " + def.Name + ": off.";
		}
		Def def2 = Find(name);
		if (def2 == null)
		{
			return "No effect called '" + name + "'. testdung fx list";
		}
		if (Player.m_localPlayer == null)
		{
			return "No player yet.";
		}
		if (def2.Note.Length > 0)
		{
			return def2.Scroll + ": " + def2.Note + ".";
		}
		string text = "";
		if (def2.Play != null)
		{
			try
			{
				text = def2.Play(Player.m_localPlayer);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("ScrollFx " + def2.Name + ": " + ex);
				text = def2.Name + ": the burst failed, see the log.";
			}
		}
		if (def2.Build == null && def2.WeaponLook.Length == 0)
		{
			return text;
		}
		Activate(def2);
		if (text.Length <= 0)
		{
			return def2.Scroll + ": " + def2.About + " (until 'testdung fx off " + def2.Name + "').";
		}
		return text + " " + def2.About + " (until 'testdung fx off " + def2.Name + "').";
	}

	private static string List()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Scroll and ward effects - testdung fx <name>; 'testdung fx off' takes them all off, 'testdung fx off <name>' one. Local player only, nothing is tied to a scroll.");
		foreach (Def def in defs)
		{
			if (!def.Hidden)
			{
				stringBuilder.Append('\n').Append("  ").Append(def.Name.PadRight(13))
					.Append(def.Scroll)
					.Append(" - ")
					.Append((def.Note.Length > 0) ? def.Note : def.About);
			}
		}
		return stringBuilder.ToString();
	}

	internal static void Sync(ICollection<string> wanted)
	{
		if (wanted == null || Player.m_localPlayer == null)
		{
			foreach (string item in new List<string>(driven))
			{
				Deactivate(item);
			}
			driven.Clear();
			primed = false;
			return;
		}
		foreach (string item2 in new List<string>(driven))
		{
			if (!wanted.Contains(item2))
			{
				Deactivate(item2);
				driven.Remove(item2);
			}
		}
		foreach (string item3 in wanted)
		{
			if (driven.Contains(item3))
			{
				continue;
			}
			Def def = Find(item3);
			if (def == null || def.Note.Length > 0)
			{
				continue;
			}
			driven.Add(item3);
			if (def.Play != null && primed)
			{
				try
				{
					def.Play(Player.m_localPlayer);
				}
				catch (Exception ex)
				{
					Host.Log.LogWarning("ScrollFx " + def.Name + ": " + ex);
				}
			}
			if (def.Build != null || def.WeaponLook.Length > 0)
			{
				Activate(def);
			}
		}
		primed = true;
	}

	private static void Activate(Def def)
	{
		if (def.WeaponLook.Length > 0)
		{
			WeaponVfx.Command(def.WeaponLook);
		}
		if (!Active.Contains(def.Name))
		{
			Active.Add(def.Name);
		}
		Ensure();
		driver.Forget(def.Name);
		if (def.Also == null)
		{
			return;
		}
		string[] also = def.Also;
		for (int i = 0; i < also.Length; i++)
		{
			Def def2 = Find(also[i]);
			if (def2 != null)
			{
				Activate(def2);
			}
		}
	}

	private static void Deactivate(string name)
	{
		Def def = Find(name);
		Active.Remove(name);
		if (driver != null)
		{
			driver.Forget(name);
		}
		if (def == null)
		{
			return;
		}
		if (def.WeaponLook.Length > 0)
		{
			WeaponVfx.Command("off");
		}
		if (def.Also != null)
		{
			string[] also = def.Also;
			for (int i = 0; i < also.Length; i++)
			{
				Deactivate(also[i]);
			}
		}
	}

	private static void Ensure()
	{
		if (!(driver != null))
		{
			GameObject gameObject = new GameObject("TD fx driver");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			driver = gameObject.AddComponent<ScrollFxDriver>();
		}
	}

	internal static List<FxRig> BuildRigs(Def def, Character player)
	{
		List<FxRig> list = new List<FxRig>();
		if (def.Build == null)
		{
			return list;
		}
		switch (def.Place)
		{
		case Where.Hands:
		{
			VisEquipment component = player.GetComponent<VisEquipment>();
			if (!(component == null))
			{
				if (component.m_leftHand != null)
				{
					list.Add(MakeRig(def, player, component.m_leftHand, Vector3.zero, yaw: false, left: true));
				}
				if (component.m_rightHand != null)
				{
					list.Add(MakeRig(def, player, component.m_rightHand, Vector3.zero, yaw: false, left: false));
				}
			}
			break;
		}
		case Where.Sides:
			list.Add(MakeRig(def, player, player.transform, new Vector3(-0.36f, 0.95f, 0.04f), yaw: true, left: true));
			list.Add(MakeRig(def, player, player.transform, new Vector3(0.36f, 0.95f, 0.04f), yaw: true, left: false));
			break;
		case Where.Feet:
		{
			Transform transform = FindBone(player, "LeftFoot");
			Transform transform2 = FindBone(player, "RightFoot");
			list.Add(MakeRig(def, player, transform ?? player.transform, (transform != null) ? new Vector3(0f, -0.03f, 0f) : new Vector3(-0.12f, 0.06f, 0f), yaw: false, left: true));
			list.Add(MakeRig(def, player, transform2 ?? player.transform, (transform2 != null) ? new Vector3(0f, -0.03f, 0f) : new Vector3(0.12f, 0.06f, 0f), yaw: false, left: false));
			break;
		}
		case Where.Chest:
			list.Add(MakeRig(def, player, player.transform, new Vector3(0f, 1.25f, 0f), yaw: false, left: false));
			break;
		case Where.Back:
			list.Add(MakeRig(def, player, player.transform, Vector3.zero, yaw: true, left: false));
			break;
		}
		return list;
	}

	private static Transform FindBone(Character player, string name)
	{
		Transform[] componentsInChildren = player.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == name)
			{
				return transform;
			}
		}
		return null;
	}

	private static FxRig MakeRig(Def def, Character player, Transform follow, Vector3 offset, bool yaw, bool left)
	{
		offset *= Mathf.Max(0.01f, player.transform.lossyScale.y);
		GameObject gameObject = new GameObject("TD fx " + def.Name + (left ? " (left)" : ""));
		gameObject.transform.SetParent(player.transform, worldPositionStays: false);
		gameObject.transform.position = follow.position + offset;
		FxRig fxRig = gameObject.AddComponent<FxRig>();
		fxRig.Owner = player;
		fxRig.Follow = follow;
		fxRig.Offset = offset;
		fxRig.Yaw = yaw;
		fxRig.Effect = def.Name;
		try
		{
			def.Build(fxRig, player as Player, left);
			Host.Log.LogInfo("ScrollFx " + def.Name + (left ? " (left or first)" : "") + ": built.");
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("ScrollFx " + def.Name + ": " + ex);
		}
		return fxRig;
	}

	private static void Embers(FxRig rig, Player p, bool left)
	{
		FxKit.Try("embers", "looks", () =>
		{
			BladeRig.CreateVirtual(rig.transform, new string[4] { "crimson", "goldtips", "goldembers", "goldribbons" }, 0.3f, 0.1f, local: false);
		});
	}

	private static void FrostHands(FxRig rig, Player p, bool left)
	{
		FxKit.Try("frost", "dots", () =>
		{
			BladeRig.CreateVirtual(rig.transform, new string[1] { "icedots" }, 0.38f, 0.12f, local: false);
		});
	}

	private static void FrostGlow(FxRig rig, Player p, bool left)
	{
		FxKit.Try("frost", "glow", () =>
		{
			BladeRig.CreateVirtual(rig.transform, new string[1] { "iceglow" }, 0.38f, 0.12f, local: false);
		});
	}

	private static void Storm(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		Transform lag = FxKit.Lag(a, 0.02f);
		HandPotion.Spec spec = HandPotion.Rested;
		spec.Radius = 0.06f;
		spec.Speed0 = 0.15f;
		spec.Speed1 = 0.27f;
		spec.Life0 = 1.1f;
		spec.Life1 = 1.5f;
		spec.Width = 0.014f;
		spec.GlowSize = 0.5f;
		spec.SparkSpeed = 0.5f;
		FxKit.Try("storm", "swirl", () =>
		{
			HandPotion.Swirl("vfx_MeadHasty", lag, spec, new Color(0.75f, 0.9f, 1f));
		});
		FxKit.Try("storm", "sparks", () =>
		{
			HandPotion.Sparks("vfx_MeadHasty", a, spec, new Color(0.6f, 0.85f, 1f));
		});
		FxKit.Try("storm", "glow", () =>
		{
			HandPotion.Glow("vfx_MeadHasty", a, spec, new Color(0.4f, 0.75f, 1f));
		});
		FxKit.Try("storm", "light", () =>
		{
			Px.Lamp(a, new Color(0.3f, 0.75f, 1f), 3f, 1.1f, Vector3.zero, rig.Ticks);
		});
		FxKit.Try("storm", "wake", () =>
		{
			FxKit.Wirek(a, FxKit.SoftRibbons(), FxKit.Soft(new Color(0.8f, 0.93f, 1f), 0.85f), 2, 0.05f, 0f, 6.5f, 0.4f, 0.024f, 0f, 0f);
		});
	}

	private static void Venom(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		Color green = new Color(0.3f, 1f, 0.2f);
		Transform lag = FxKit.Lag(a, 0.07f);
		HandPotion.Spec spec = HandPotion.Hand;
		spec.Rate = 21f;
		FxKit.Try("venom", "swirl", () =>
		{
			HandPotion.Swirl("vfx_Potion_stamina_medium", lag, spec, green);
		});
		FxKit.Try("venom", "sparks", () =>
		{
			HandPotion.Sparks("vfx_Potion_stamina_medium", a, HandPotion.Hand, green);
		});
		FxKit.Try("venom", "glow", () =>
		{
			HandPotion.Glow("vfx_Potion_stamina_medium", a, HandPotion.Hand, green);
		});
		FxKit.Try("venom", "smoke", () =>
		{
			ToxicSmoke(a, 0.09f, 8f, 0.28f, 0.42f, world: true);
		});
		FxKit.Try("venom", "bubbles", () =>
		{
			Motes(a, "venom bubbles", new Color(0.3f, 1f, 0.25f, 0.9f), new Color(0.75f, 1f, 0.5f, 0.9f), 0.1f, 1f, 10f, 0.45f, 0.02f, 0.05f, Vector3.zero, world: true);
		});
		FxKit.Try("venom", "light", () =>
		{
			Px.Lamp(a, new Color(0.3f, 1f, 0.25f), 4f, 1.4f, Vector3.zero, rig.Ticks);
		});
		FxKit.Try("venom", "wake", () =>
		{
			FxKit.Wirek(a, FxKit.SoftRibbons(), FxKit.Soft(new Color(0.45f, 1f, 0.3f), 0.85f), 2, 0.07f, 0f, 6f, 0.4f, 0.032f, 0f, 0f);
		});
	}

	internal static void ToxicSmoke(Transform anchor, float radius, float rate, float size0, float size1, bool world, float trailLife0 = 0f, float trailLife1 = 0f, float perMetre = 0f)
	{
		ParticleSystem particleSystem = HandPotion.Clone("vfx_Poison", "poison", "smoke_world", anchor);
		ParticleSystem.MainModule main = particleSystem.main;
		main.simulationSpace = (world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local);
		main.duration = 1f;
		ParticleSystem.MinMaxCurve startLifetime;
		if (trailLife0 > 0f)
		{
			startLifetime = new ParticleSystem.MinMaxCurve(trailLife0, Mathf.Max(trailLife0, trailLife1));
		}
		else
		{
			startLifetime = (world ? new ParticleSystem.MinMaxCurve(0.6f, 0.9f) : new ParticleSystem.MinMaxCurve(1f, 1.5f));
		}
		main.startLifetime = startLifetime;
		main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 1f, 0f, 0.4f), new Color(0.475f, 0.846f, 0.056f, 0.5f));
		main.maxParticles = ((trailLife0 > 0f) ? 200 : 40);
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = rate;
		emission.rateOverDistance = perMetre;
		emission.SetBursts(new ParticleSystem.Burst[0]);
		HandPotion.Ball(particleSystem, radius, 1.3f);
		Px.Drift(particleSystem, 0.25f);
		particleSystem.Play(withChildren: true);
	}

	internal static ParticleSystem Motes(Transform anchor, string name, Color c0, Color c1, float radius, float tall, float rate, float rise, float size0, float size1, Vector3 at, bool world = false)
	{
		ParticleSystem particleSystem = Px.Emitter(anchor, name, WeaponKit.Disc() ?? WeaponKit.Poof());
		particleSystem.transform.localPosition = at;
		Px.Configure(particleSystem, world, world ? 0.6f : 0.9f, world ? 1f : 1.5f, 0f, 0.1f, size0, size1, rate, 100);
		HandPotion.Ball(particleSystem, radius, tall);
		ParticleSystem.MainModule main = particleSystem.main;
		main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
		Px.Fade(particleSystem, 0.25f, 0.5f);
		Px.Drift(particleSystem, rise);
		particleSystem.Play(withChildren: true);
		return particleSystem;
	}

	private static void SpiritHands(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		FxKit.Try("spirit", "rainbow", () =>
		{
			BladeRig.CreateVirtual(a, new string[1] { "rainbow" }, 0.28f, 0.1f, local: false);
		});
		FxKit.Try("spirit", "ribbons", () =>
		{
			Material material = FxKit.SoftRibbons();
			float[] array = new float[7] { 0f, 0.08f, 0.16f, 0.33f, 0.52f, 0.66f, 0.8f };
			for (int i = 0; i < array.Length; i++)
			{
				GameObject gameObject = new GameObject("TD spirit ribbon " + i);
				gameObject.transform.SetParent(a, worldPositionStays: false);
				gameObject.transform.localPosition = new Vector3((float)(i - 3) * 0.018f, 0.02f, 0f);
				FxKit.Trail(gameObject.transform, material, FxKit.Soft(Color.HSVToRGB(array[i], 0.65f, 1f, hdr: true), 0.6f), 0.4f, 0.02f);
			}
		});
	}

	private static void WardGlow(FxRig rig, string who, Color colour, float size, float alpha, float range, float intensity)
	{
		FxKit.Try(who, "glow", () =>
		{
			Px.Flare(rig.transform, new Color(colour.r, colour.g, colour.b, alpha), size, Vector3.zero, "ward glow", rig.Ticks, flat: false, steady: true);
		});
		FxKit.Try(who, "light", () =>
		{
			Px.Lamp(rig.transform, colour, range, intensity, Vector3.zero, rig.Ticks, steady: true);
		});
	}

	private static void BladesWard(FxRig rig, string who, Color glow, Color blade)
	{
		Transform a = rig.transform;
		WardGlow(rig, who, glow, 1.3f, 0.1f, 3.5f, 0.7f);
		FxKit.Try(who, "blades", () =>
		{
			Gradient colour = FxKit.Soft(blade, 0.7f);
			Material material = FxKit.Ribbons();
			FxKit.Wirek(a, material, colour, 1, 0.36f, -0.12f, 2.6f, 0.7f, 0.024f, 22f, 0f);
			FxKit.Wirek(a, material, colour, 1, 0.38f, 0.02f, -3.1f, 0.7f, 0.024f, -18f, 0f);
			FxKit.Wirek(a, material, colour, 1, 0.34f, 0.16f, 3.6f, 0.6f, 0.02f, 8f, 0f);
		});
	}

	private static void SlashWard(FxRig rig, Player p, bool left)
	{
		BladesWard(rig, "slashward", new Color(0.8f, 0.9f, 1f), new Color(0.92f, 0.96f, 1f));
	}

	private static void PierceWard(FxRig rig, Player p, bool left)
	{
		BladesWard(rig, "pierceward", new Color(0.55f, 0.95f, 1f), new Color(0.55f, 0.95f, 1f));
	}

	private static void BluntWard(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		WardGlow(rig, "bluntward", new Color(1f, 0.7f, 0.3f), 1.3f, 0.1f, 3.5f, 0.7f);
		FxKit.Try("bluntward", "orbs", () =>
		{
			Transform parent = FxKit.Pivot(a, Vector3.zero, 0f, 1.5f);
			for (int i = 0; i < 2; i++)
			{
				GameObject gameObject = new GameObject("TD blunt orb " + i);
				gameObject.transform.SetParent(parent, worldPositionStays: false);
				gameObject.transform.localPosition = Quaternion.Euler(0f, (float)i * 180f, 0f) * new Vector3(0.34f, 0f, 0f);
				Px.Flare(gameObject.transform, new Color(1f, 0.7f, 0.3f, 0.5f), 0.26f, Vector3.zero, "blunt orb " + i, rig.Ticks, flat: false, steady: true);
				FxKit.Trail(gameObject.transform, FxKit.SoftRibbons(), FxKit.Soft(new Color(1f, 0.65f, 0.25f), 0.5f), 0.6f, 0.05f);
			}
		});
	}

	private static void WardStreaks(Transform anchor, Color colour)
	{
		Material material = FxKit.SoftRibbons();
		Gradient colour2 = FxKit.Soft(colour, 0.85f);
		float[] array = new float[5] { -0.2f, -0.08f, 0.04f, 0.16f, 0.28f };
		float[] array2 = new float[5] { 3f, -3.4f, 2.6f, -3.8f, 3.2f };
		float[] array3 = new float[5] { 14f, -16f, 8f, -10f, 18f };
		for (int i = 0; i < array.Length; i++)
		{
			FxKit.Wirek(anchor, material, colour2, 1, 0.34f + 0.02f * (float)i, array[i], array2[i], 0.32f, 0.022f, array3[i], 0f);
		}
	}

	private static void ElementWard(FxRig rig, string who, string effect, Color? tint, Color light, Color streaks)
	{
		Transform a = rig.transform;
		if (PlateCount == null || !(who == "frostward"))
		{
			FxKit.Try(who, "streaks", () =>
			{
				WardStreaks(a, streaks);
			});
		}
		FxKit.Try(who, "sparks", () =>
		{
			HandPotion.Sparks(effect, a, HandPotion.Chest, tint);
		});
		FxKit.Try(who, "glow", () =>
		{
			HandPotion.Glow(effect, a, HandPotion.Chest, tint, steady: true);
		});
		FxKit.Try(who, "light", () =>
		{
			Px.Lamp(a, light, 4f, 0.8f, Vector3.zero, rig.Ticks, steady: true);
		});
	}

	private static void FireWard(FxRig rig, Player p, bool left)
	{
		ElementWard(rig, "fireward", "fx_Potion_fireresist", null, new Color(1f, 0.51f, 0f), new Color(1f, 0.55f, 0.12f));
	}

	private static void FrostWard(FxRig rig, Player p, bool left)
	{
		ElementWard(rig, "frostward", "fx_Potion_frostresist", null, new Color(0.69f, 0.97f, 1f), new Color(0.35f, 0.85f, 1f));
	}

	private static void PoisonWard(FxRig rig, Player p, bool left)
	{
		ElementWard(rig, "poisonward", "vfx_Potion_stamina_medium", new Color(0.3f, 1f, 0.2f), new Color(0.3f, 1f, 0.25f), new Color(0.35f, 1f, 0.25f));
	}

	private static void SpiritWard(FxRig rig, Player p, bool left)
	{
		ElementWard(rig, "spiritward", "vfx_Potion_eitr_minor", new Color(0.82f, 0.92f, 1f), new Color(0.8f, 0.9f, 1f), new Color(0.85f, 0.9f, 1f));
	}

	private static void LightningWard(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		HandPotion.Spec spec = HandPotion.Rested;
		spec.Radius = 0.2f;
		spec.Tall = 1.25f;
		spec.SparkWorld = false;
		spec.GlowSize = 1.3f;
		spec.GlowCap = 0.28f;
		spec.Speed0 = 0.06f;
		spec.Speed1 = 0.14f;
		spec.Life0 = 1.2f;
		spec.Life1 = 1.8f;
		spec.SparkSpeed = 0.4f;
		FxKit.Try("lightningward", "swirl", () =>
		{
			HandPotion.Swirl("vfx_MeadHasty", a, spec, new Color(0.75f, 0.9f, 1f));
		});
		FxKit.Try("lightningward", "sparks", () =>
		{
			HandPotion.Sparks("vfx_MeadHasty", a, spec, new Color(0.6f, 0.85f, 1f));
		});
		FxKit.Try("lightningward", "glow", () =>
		{
			HandPotion.Glow("vfx_MeadHasty", a, spec, new Color(0.4f, 0.75f, 1f), steady: true);
		});
		FxKit.Try("lightningward", "light", () =>
		{
			Px.Lamp(a, new Color(0.3f, 0.8f, 1f), 4f, 0.8f, Vector3.zero, rig.Ticks, steady: true);
		});
	}

	private static void FallWard(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		float dir = (left ? 1f : (-1f));
		FxKit.Try("fallward", "rainbow", () =>
		{
			BladeRig.CreateVirtual(a, new string[1] { "rainbow" }, 0.24f, 0.1f);
		});
		FxKit.Try("fallward", "ribbons", () =>
		{
			Material material = FxKit.Ribbons();
			FxKit.Wirek(a, material, FxKit.Soft(new Color(0.4f, 0.9f, 1f), 0.8f), 1, 0.1f, 0.06f, 5f * dir, 0.6f, 0.02f, 0f, 0f);
			FxKit.Wirek(a, material, FxKit.Soft(new Color(0.9f, 0.4f, 1f), 0.8f), 1, 0.11f, 0.14f, -4.2f * dir, 0.6f, 0.02f, 0f, 0f);
		});
	}

	private static void LegSpiral(FxRig rig, bool left, string who, Gradient[] ribbons, Color ring, Color spark0, Color spark1)
	{
		Transform a = rig.transform;
		float dir = (left ? 1f : (-1f));
		FxKit.Try(who, "ribbons", () =>
		{
			FxKit.Wirek(a, FxKit.Ribbons(), ribbons, 0.1f, 0.25f, 6f * dir, 0.6f, 0.022f, 0f, 0.22f);
		});
		FxKit.Try(who, "ring", () =>
		{
			Px.Flare(a, ring, 0.8f, new Vector3(0f, 0.04f, 0f), who + " ring", rig.Ticks, flat: true);
		});
		FxKit.Try(who, "sparkles", () =>
		{
			Motes(a, who + " sparkles", spark0, spark1, 0.12f, 1.2f, 9f, 0.5f, 0.015f, 0.03f, new Vector3(0f, 0.1f, 0f));
		});
	}

	private static void Pathfinder(FxRig rig, Player p, bool left)
	{
		Gradient gradient = FxKit.Soft(new Color(0.6f, 0.9f, 1f), 0.8f);
		LegSpiral(rig, left, "pathfinder", new Gradient[3] { gradient, gradient, gradient }, new Color(0.6f, 0.9f, 1f, 0.2f), new Color(0.65f, 0.92f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f));
	}

	private static void Wanderer(FxRig rig, Player p, bool left)
	{
		Gradient[] ribbons = new Gradient[3]
		{
			FxKit.Soft(new Color(1f, 0.85f, 0.25f), 0.8f),
			FxKit.Soft(new Color(1f, 0.5f, 0.1f), 0.8f),
			FxKit.Soft(new Color(1f, 0.22f, 0.12f), 0.8f)
		};
		LegSpiral(rig, left, "wanderer", ribbons, new Color(1f, 0.55f, 0.15f, 0.2f), new Color(1f, 0.7f, 0.2f, 0.9f), new Color(1f, 0.95f, 0.6f, 0.9f));
	}

	internal static void OnJump(Player player)
	{
		if (player == null || player != Player.m_localPlayer || !Active.Contains("pathfinder"))
		{
			return;
		}
		GameObject host = new GameObject("TD jump ring");
		host.transform.position = player.transform.position + Vector3.up * 0.06f;
		FxKit.Try("pathfinder", "jump ring", () =>
		{
			ParticleSystem particleSystem = HandPotion.Clone("fx_DvergerMage_Nova_ring", "block_wave", "shockwave_plane fast", host.transform);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.6f;
			main.startLifetime = 0.45f;
			main.startSize = 3.2f;
			main.startColor = new Color(0.8f, 0.95f, 1f, 0.75f);
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			if (component != null)
			{
				component.maxParticleSize = 0.6f;
			}
			particleSystem.Play(withChildren: true);
		});
		UnityEngine.Object.Destroy(host, 1.5f);
	}

	private static void Hunter(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		Color lime = new Color(0.6f, 1f, 0.3f);
		Transform lag = FxKit.Lag(a, 0.07f);
		HandPotion.Spec spec = HandPotion.Hand;
		spec.Rate = 6.5f;
		FxKit.Try("hunter", "swirl", () =>
		{
			HandPotion.Swirl("vfx_Potion_stamina_medium", lag, spec, lime);
		});
		FxKit.Try("hunter", "sparks", () =>
		{
			HandPotion.Sparks("vfx_Potion_stamina_medium", a, HandPotion.Hand, new Color(1f, 0.9f, 0.4f));
		});
		FxKit.Try("hunter", "glow", () =>
		{
			HandPotion.Glow("vfx_Potion_stamina_medium", a, HandPotion.Hand, lime);
		});
		FxKit.Try("hunter", "light", () =>
		{
			Px.Lamp(a, new Color(0.6f, 1f, 0.4f), 4f, 1.3f, Vector3.zero, rig.Ticks);
		});
		FxKit.Try("hunter", "wake", () =>
		{
			FxKit.Wirek(a, FxKit.SoftRibbons(), FxKit.Soft(new Color(0.85f, 1f, 0.45f), 0.85f), 1, 0.08f, 0f, 6.5f, 0.2f, 0.03f, 0f, 0f);
		});
	}

	internal static List<FxRig> AttachTo(Character creature, string[] names, float scale)
	{
		List<FxRig> list = new List<FxRig>();
		if (creature == null || names == null)
		{
			return list;
		}
		for (int i = 0; i < names.Length; i++)
		{
			Def def = Find(names[i]);
			if (def == null)
			{
				continue;
			}
			if (def.Build != null)
			{
				list.AddRange(BuildRigs(def, creature));
			}
			if (def.Also == null)
			{
				continue;
			}
			string[] also = def.Also;
			for (int j = 0; j < also.Length; j++)
			{
				Def def2 = Find(also[j]);
				if (def2 != null && def2.Build != null)
				{
					list.AddRange(BuildRigs(def2, creature));
				}
			}
		}
		if (scale > 1.01f)
		{
			foreach (FxRig item in list)
			{
				if (item != null)
				{
					ScaleEffects(item.gameObject, scale);
				}
			}
		}
		return list;
	}

	private static void ScaleEffects(GameObject root, float scale)
	{
		ParticleSystem[] componentsInChildren = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			if (main.scalingMode == ParticleSystemScalingMode.Local)
			{
				main.startSizeMultiplier *= scale;
				ParticleSystem.ShapeModule shape = particleSystem.shape;
				if (shape.enabled)
				{
					shape.radius *= scale;
					shape.scale *= scale;
					shape.position *= scale;
				}
				ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
				if (component != null)
				{
					component.maxParticleSize *= scale;
				}
				ParticleSystem.TrailModule trails = particleSystem.trails;
				if (trails.enabled)
				{
					trails.widthOverTrailMultiplier *= scale;
				}
			}
		}
		TrailRenderer[] componentsInChildren2 = root.GetComponentsInChildren<TrailRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].widthMultiplier *= scale;
		}
		Light[] componentsInChildren3 = root.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].range *= scale;
		}
	}

	private static Gradient FireRamp(Color hot, Color mid, Color cool)
	{
		return HandFlames.Ramp(0f, hot, 0.9f, 0.22f, mid, 0.8f, 1f, cool, 0f);
	}

	private static ParticleSystem FireLayer(Transform parent, Gradient core, Gradient edge)
	{
		ParticleSystem particleSystem = Fx.CloneSystem("SwordDyrnwyn", "flameball_flipbook_gradient", "Burny vfx") ?? Fx.CloneSystem("fx_Torch_Basic", "flameball_flipbook_gradient");
		if (particleSystem == null)
		{
			return null;
		}
		for (int num = particleSystem.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(particleSystem.transform.GetChild(num).gameObject);
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		particleSystem.transform.SetParent(parent, worldPositionStays: false);
		particleSystem.transform.localPosition = Vector3.zero;
		particleSystem.transform.localRotation = Quaternion.identity;
		particleSystem.transform.localScale = Vector3.one;
		ParticleSystem.CustomDataModule customData = particleSystem.customData;
		customData.enabled = true;
		customData.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom1, new ParticleSystem.MinMaxGradient(core));
		customData.SetMode(ParticleSystemCustomData.Custom2, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom2, new ParticleSystem.MinMaxGradient(edge));
		return particleSystem;
	}

	private static void Inferno(FxRig rig, Player p, bool left)
	{
		Color hot = new Color(1f, 0.93f, 0.55f);
		Gradient white = HandFlames.Ramp(0f, Color.white, 0.9f, 0.22f, Color.white, 0.8f, 1f, Color.white, 0f);
		Gradient core = WeaponKit.Ramp(new Color(2f, 1.5f, 0.45f), new Color(1f, 0.3f, 0.02f));
		Gradient edge = WeaponKit.Ramp(new Color(1.9f, 0.45f, 0.02f), new Color(0.7f, 0.07f, 0f));
		FxKit.Try("inferno", "palm flame", () =>
		{
			ParticleSystem particleSystem = FireLayer(rig.transform, core, edge);
			if (particleSystem != null)
			{
				HandFlames.Setup(particleSystem, 0.15f, 0.35f, 0.7f, 18f, 0.05f, 0.7f, local: true, white, 0f, 0.1f, 0.5f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));
			}
			else
			{
				Host.Log.LogWarning("ScrollFx inferno: the game's gradient flame was not found.");
			}
		});
		FxKit.Try("inferno", "light", () =>
		{
			Px.Lamp(rig.transform, new Color(1f, 0.5f, 0.12f), 5f, 1.7f, Vector3.zero, rig.Ticks);
		});
		FxKit.Try("inferno", "gold light", () =>
		{
			Px.Lamp(rig.transform, new Color(1f, 0.72f, 0.22f), 3.5f, 1.2f, Vector3.zero, rig.Ticks);
		});
		FxKit.Try("inferno", "glow", () =>
		{
			Px.Flare(rig.transform, new Color(1f, 0.4f, 0.08f, 0.2f), 0.7f, Vector3.zero, "inferno glow", rig.Ticks);
		});
		FxKit.Try("inferno", "gold glow", () =>
		{
			Px.Flare(rig.transform, new Color(1f, 0.62f, 0.15f, 0.11f), 0.9f, Vector3.zero, "inferno gold glow", rig.Ticks);
		});
		FxKit.Try("inferno", "gold sparks", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(rig.transform, "inferno gold sparks", WeaponKit.Pixel());
			Px.Configure(particleSystem, world: true, 0.9f, 1.7f, 0.05f, 0.3f, 0.014f, 0.03f, 16f, 100);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.08f;
			shape.radiusThickness = 1f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.12f, 1f), new Color(1f, 0.88f, 0.38f, 1f));
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
			Px.Fade(particleSystem, 0.1f, 0.5f);
			Px.Drift(particleSystem, 0.4f);
			Px.Wander(particleSystem, 0.12f, 0.6f);
			particleSystem.Play(withChildren: true);
		});
		for (int num = 0; num < 10; num++)
		{
			int k = num;
			FxKit.Try("inferno", "wisp " + k, () =>
			{
				Transform wisp = new GameObject("TD inferno wisp " + k).transform;
				wisp.SetParent(rig.transform, worldPositionStays: false);
				ParticleSystem particleSystem = FireLayer(wisp, core, edge);
				if (particleSystem != null)
				{
					HandFlames.Setup(particleSystem, 0.03f + 0.002f * (float)(k % 3), 0.2f, 0.4f, 26f, 0.004f, 0.12f, local: false, white, 0f, 0.02f, 0.25f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.15f)));
				}
				ParticleSystem particleSystem2 = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", wisp);
				if (particleSystem2 != null)
				{
					HandFlames.Setup(particleSystem2, 0.01f, 0.3f, 0.6f, 14f, 0.006f, 0.2f, local: false, FireRamp(hot, new Color(1f, 0.55f, 0.1f), new Color(0.7f, 0.1f, 0.02f)), 0.02f, 0.2f, 0.5f, null);
				}
				FxKit.Try("inferno", "thread " + k, () =>
				{
					FxKit.Trail(wisp, FxKit.SoftRibbons(), FxKit.Soft(new Color(1f, 0.62f, 0.2f), 0.9f), 0.2f, 0.012f, guard: false);
				});
				float radius = 0.045f + 0.035f * (float)(k * 5 % 4) / 3f;
				float spin = (7f + 0.9f * (float)k) * ((k % 2 == 0) ? 1f : (-1f));
				float travel = 1.6f + 0.3f * (float)k;
				float phase = (float)k * 0.63f;
				rig.Ticks.Add((float t) =>
				{
					Transform follow = rig.Follow;
					if (!(follow == null) && !(wisp == null))
					{
						Transform parent = follow.parent;
						Transform transform = ((parent != null) ? parent.parent : null);
						Vector3 position = follow.position;
						Vector3 vector = ((parent != null) ? parent.position : (position + Vector3.down * 0.25f));
						Vector3 vector2 = ((transform != null) ? transform.position : (vector + Vector3.up * 0.3f));
						float magnitude = (vector - position).magnitude;
						float magnitude2 = (vector2 - vector).magnitude;
						if (!(magnitude < 0.0001f) && !(magnitude2 < 0.0001f))
						{
							float num2 = (0.5f + 0.5f * Mathf.Sin(t * travel + phase)) * (magnitude + magnitude2);
							Vector3 vector3;
							Vector3 vector4;
							if (num2 <= magnitude)
							{
								vector3 = (vector - position) / magnitude;
								vector4 = position + vector3 * num2;
							}
							else
							{
								vector3 = (vector2 - vector) / magnitude2;
								vector4 = vector + vector3 * (num2 - magnitude);
							}
							Vector3 vector5 = Vector3.Cross(vector3, Vector3.up);
							if (vector5.sqrMagnitude < 0.01f)
							{
								vector5 = Vector3.Cross(vector3, Vector3.right);
							}
							vector5.Normalize();
							Vector3 vector6 = Vector3.Cross(vector3, vector5);
							float f = t * spin + phase;
							float num3 = radius * rig.transform.lossyScale.y * (1f + 0.25f * Mathf.Sin(t * 2.1f + phase));
							wisp.position = vector4 + (vector5 * Mathf.Cos(f) + vector6 * Mathf.Sin(f)) * num3;
						}
					}
				});
			});
		}
	}

	private static void HunterArrows(FxRig rig, Player p, bool left)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? (instance.GetPrefab("bow_projectile_bronze") ?? instance.GetPrefab("ArrowBronze")) : null);
		List<Mesh> meshes = new List<Mesh>();
		List<Material[]> list = new List<Material[]>();
		List<Matrix4x4> parts = new List<Matrix4x4>();
		if (gameObject != null)
		{
			MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if (!(component == null) && !(meshFilter.sharedMesh == null))
				{
					meshes.Add(meshFilter.sharedMesh);
					list.Add(component.sharedMaterials);
					parts.Add(gameObject.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix);
				}
			}
		}
		if (meshes.Count == 0)
		{
			Host.Log.LogWarning("ScrollFx hunter: the game's arrow model (bow_projectile_bronze / ArrowBronze) was not found.");
			return;
		}
		Bounds bounds = default;
		bool flag = true;
		for (int j = 0; j < meshes.Count; j++)
		{
			Bounds bounds2 = meshes[j].bounds;
			for (int k = 0; k < 8; k++)
			{
				Vector3 vector = parts[j].MultiplyPoint3x4(bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((k & 1) == 0) ? (-1f) : 1f, ((k & 2) == 0) ? (-1f) : 1f, ((k & 4) == 0) ? (-1f) : 1f)));
				if (flag)
				{
					bounds = new Bounds(vector, Vector3.zero);
					flag = false;
				}
				else
				{
					bounds.Encapsulate(vector);
				}
			}
		}
		int num = ((!(bounds.size.x >= bounds.size.y) || !(bounds.size.x >= bounds.size.z)) ? ((bounds.size.y >= bounds.size.z) ? 1 : 2) : 0);
		Vector3 vector2 = num switch
		{
			1 => Vector3.up,
			0 => Vector3.right,
			_ => Vector3.forward,
		};
		float num2 = Mathf.Max(0.01f, bounds.size[num]);
		float num3 = 1f;
		string text = "assumed";
		try
		{
			float num4 = bounds.min[num];
			float num5 = bounds.max[num];
			float num6 = 0f;
			float num7 = 0f;
			int num8 = 0;
			int num9 = 0;
			Vector3 vector3 = bounds.center - vector2 * Vector3.Dot(bounds.center, vector2);
			for (int l = 0; l < meshes.Count; l++)
			{
				if (!meshes[l].isReadable)
				{
					continue;
				}
				Vector3[] vertices = meshes[l].vertices;
				foreach (Vector3 point in vertices)
				{
					Vector3 vector4 = parts[l].MultiplyPoint3x4(point);
					float num10 = Vector3.Dot(vector4, vector2);
					float magnitude = (vector4 - vector2 * num10 - vector3).magnitude;
					if (num10 < num4 + num2 * 0.12f)
					{
						num6 += magnitude;
						num8++;
					}
					else if (num10 > num5 - num2 * 0.12f)
					{
						num7 += magnitude;
						num9++;
					}
				}
			}
			if (num8 > 0 && num9 > 0)
			{
				num3 = ((num7 / (float)num9 <= num6 / (float)num8) ? 1f : (-1f));
				text = "measured";
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("ScrollFx hunter: the arrow's tip could not be measured: " + ex.Message);
		}
		float size = 0.16f / num2;
		Quaternion turn = Quaternion.FromToRotation(vector2 * num3, Vector3.forward);
		Host.Log.LogInfo("ScrollFx hunter: arrow model " + num2.ToString("0.000") + " m long along " + num switch
		{
			1 => "y",
			0 => "x",
			_ => "z",
		} + ", tip at the " + ((num3 > 0f) ? "+" : "-") + " end (" + text + "), made " + (num2 * size).ToString("0.000") + " m.");
		List<Material[]> greens = new List<Material[]>();
		foreach (Material[] item in list)
		{
			Material[] array = new Material[item.Length];
			for (int m = 0; m < item.Length; m++)
			{
				array[m] = ((item[m] != null) ? new Material(item[m]) : null);
				if (array[m] != null)
				{
					GreenGloss(array[m]);
				}
			}
			greens.Add(array);
		}
		float[] radius = new float[3] { 0.42f, 0.5f, 0.46f };
		float[] centre = new float[3] { -0.2f, -0.3f, -0.1f };
		float[] range = new float[3] { 0.75f, 0.7f, 0.65f };
		float[] climb = new float[3] { 1.1f, 1.55f, 0.85f };
		float[] speed = new float[3] { 6.4f, -7.6f, 5.6f };
		for (int n = 0; n < radius.Length; n++)
		{
			int k2 = n;
			FxKit.Try("hunter", "arrow " + k2, () =>
			{
				Transform arrow = new GameObject("TD hunter arrow " + k2).transform;
				arrow.SetParent(rig.transform, worldPositionStays: false);
				Transform transform = new GameObject("TD arrow model").transform;
				transform.SetParent(arrow, worldPositionStays: false);
				transform.localRotation = turn;
				transform.localScale = Vector3.one * size;
				transform.localPosition = -(turn * (bounds.center * size));
				for (int num11 = 0; num11 < meshes.Count; num11++)
				{
					Transform transform2 = new GameObject("TD arrow part").transform;
					transform2.SetParent(transform, worldPositionStays: false);
					transform2.localPosition = parts[num11].GetColumn(3);
					transform2.localRotation = Quaternion.LookRotation(parts[num11].GetColumn(2), parts[num11].GetColumn(1));
					transform2.localScale = new Vector3(parts[num11].GetColumn(0).magnitude, parts[num11].GetColumn(1).magnitude, parts[num11].GetColumn(2).magnitude);
					transform2.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[num11];
					MeshRenderer meshRenderer = transform2.gameObject.AddComponent<MeshRenderer>();
					meshRenderer.sharedMaterials = greens[num11];
					meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
					meshRenderer.receiveShadows = false;
				}
				Px.Flare(arrow, new Color(0.6f, 1f, 0.35f, 0.25f), 0.09f, Vector3.zero, "hunter arrow glow", rig.Ticks, flat: false, steady: true);
				ParticleSystem particleSystem = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", arrow);
				if (particleSystem != null)
				{
					HandFlames.Setup(particleSystem, 0.011f, 0.35f, 0.7f, 70f, 0.01f, 0.1f, local: false, HandFlames.Ramp(0f, new Color(1f, 1f, 0.7f), 1f, 0.3f, new Color(0.65f, 1f, 0.3f), 0.9f, 1f, new Color(0.2f, 0.6f, 0.1f), 0f), 0f, 0.1f, 0.5f, null);
				}
				float phase = (float)k2 * 2.09f;
				rig.Ticks.Add((float t) =>
				{
					if (!(arrow == null))
					{
						float y = rig.transform.lossyScale.y;
						Vector3 vector5 = Spot(t);
						Vector3 vector6 = Spot(t + 0.03f);
						arrow.localPosition = vector5 * y;
						Vector3 vector7 = vector6 - vector5;
						if (vector7.sqrMagnitude > 1E-08f)
						{
							arrow.localRotation = Quaternion.LookRotation(vector7.normalized, Vector3.up);
						}
					}
				});
				Vector3 Spot(float t)
				{
					float f = t * speed[k2] + phase;
					float num12 = radius[k2] * (1f + 0.1f * Mathf.Sin(t * 2.7f + phase));
					return new Vector3(Mathf.Cos(f) * num12, centre[k2] + range[k2] * Mathf.Sin(t * climb[k2] + phase * 1.3f), Mathf.Sin(f) * num12);
				}
			});
		}
	}

	private static void GreenGloss(Material m)
	{
		StringBuilder stringBuilder = new StringBuilder();
		string[] array = new string[3] { "_Color", "_BaseColor", "_TintColor" };
		foreach (string text in array)
		{
			if (m.HasProperty(text))
			{
				m.SetColor(text, new Color(1.1f, 2f, 0.7f, 1f));
				stringBuilder.Append(text).Append(' ');
				break;
			}
		}
		array = new string[2] { "_Glossiness", "_Smoothness" };
		foreach (string text2 in array)
		{
			if (m.HasProperty(text2))
			{
				m.SetFloat(text2, 0.65f);
				stringBuilder.Append(text2).Append(' ');
				break;
			}
		}
		if (m.HasProperty("_Metallic"))
		{
			m.SetFloat("_Metallic", 0.35f);
			stringBuilder.Append("_Metallic ");
		}
		if (m.HasProperty("_EmissionColor"))
		{
			m.EnableKeyword("_EMISSION");
			m.SetColor("_EmissionColor", new Color(0.12f, 0.4f, 0.05f));
			stringBuilder.Append("_EmissionColor ");
		}
		Host.Log.LogInfo("ScrollFx hunter: arrow material " + m.name + " (shader " + ((m.shader != null) ? m.shader.name : "?") + "), set: " + ((stringBuilder.Length > 0) ? stringBuilder.ToString().Trim() : "nothing, the shader has none of the usual properties") + ".");
	}

	internal static void OnProjectile(Projectile projectile, Character owner, ItemDrop.ItemData item)
	{
		if (projectile == null || owner == null || owner != Player.m_localPlayer || !Active.Contains("hunter"))
		{
			return;
		}
		Skills.SkillType skillType = ((item != null && item.m_shared != null) ? item.m_shared.m_skillType : Skills.SkillType.None);
		if (skillType == Skills.SkillType.Bows || skillType == Skills.SkillType.Crossbows)
		{
			FxKit.Try("hunter", "arrow streak", () =>
			{
				GameObject gameObject = new GameObject("TD arrow streak");
				gameObject.transform.position = projectile.transform.position;
				TrailFollower trailFollower = gameObject.AddComponent<TrailFollower>();
				trailFollower.Target = projectile.transform;
				trailFollower.Linger = 1.2f;
				FxKit.Trail(gameObject.transform, FxKit.SoftRibbons(), FxKit.Soft(new Color(0.75f, 1f, 0.4f), 0.9f), 1.2f, 0.06f, guard: false);
			});
		}
	}

	private static bool ShardSource()
	{
		if (shardMesh != null && shardMaterial != null)
		{
			return true;
		}
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("staff_iceshard_projectile") : null);
		if (gameObject == null)
		{
			return false;
		}
		MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
			if (!(component == null) && !(meshFilter.sharedMesh == null) && !(component.sharedMaterial == null))
			{
				shardMesh = meshFilter.sharedMesh;
				shardMaterial = component.sharedMaterial;
				shardScale = meshFilter.transform.localScale;
				return true;
			}
		}
		return false;
	}

	private static Vector3 ShardScale(float length)
	{
		return shardScale * (length / Mathf.Max(0.01f, shardScale.z));
	}

	private static Transform Shard(Transform parent, float length, string name)
	{
		if (!ShardSource())
		{
			throw new InvalidOperationException("the game's ice shard (staff_iceshard_projectile) was not found");
		}
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = shardMesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = shardMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		gameObject.transform.localScale = ShardScale(length);
		return gameObject.transform;
	}

	private static float Cycle(float t, float phase, float period)
	{
		float num = Mathf.Repeat(t + phase, period);
		return Mathf.Clamp01(num / 0.5f) * Mathf.Clamp01((period - num) / 0.7f);
	}

	private static bool ArmPoint(FxRig rig, float s, out Vector3 point, out Vector3 axis)
	{
		point = Vector3.zero;
		axis = Vector3.up;
		Transform follow = rig.Follow;
		if (follow == null)
		{
			return false;
		}
		Transform parent = follow.parent;
		Transform transform = ((parent != null) ? parent.parent : null);
		Vector3 position = follow.position;
		Vector3 vector = ((parent != null) ? parent.position : (position + Vector3.up * 0.25f));
		Vector3 vector2 = ((transform != null) ? transform.position : (vector + Vector3.up * 0.3f));
		float magnitude = (vector - position).magnitude;
		float magnitude2 = (vector2 - vector).magnitude;
		if (magnitude < 0.0001f || magnitude2 < 0.0001f)
		{
			return false;
		}
		float num = Mathf.Clamp01(s) * (magnitude + magnitude2);
		if (num <= magnitude)
		{
			axis = (vector - position) / magnitude;
			point = position + axis * num;
		}
		else
		{
			axis = (vector2 - vector) / magnitude2;
			point = vector + axis * (num - magnitude);
		}
		return true;
	}

	private static void Across(Vector3 axis, out Vector3 u, out Vector3 v)
	{
		u = Vector3.Cross(axis, Vector3.up);
		if (u.sqrMagnitude < 0.01f)
		{
			u = Vector3.Cross(axis, Vector3.right);
		}
		u.Normalize();
		v = Vector3.Cross(axis, u);
	}

	private static void Miasma(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		for (int i = 0; i < 10; i++)
		{
			int k = i;
			FxKit.Try("miasma", "cloud " + k, () =>
			{
				Transform puff = new GameObject("TD miasma cloud " + k).transform;
				puff.SetParent(a, worldPositionStays: false);
				ToxicSmoke(puff, 0.06f, 12f, 0.25f, 0.4f, world: true, 1.6f, 2.4f, 6f);
				if (k % 2 == 0)
				{
					Motes(puff, "miasma dots", new Color(0.3f, 1f, 0.25f, 0.8f), new Color(0.7f, 1f, 0.5f, 0.8f), 0.08f, 1f, 6f, 0.3f, 0.015f, 0.035f, Vector3.zero, world: true);
				}
				float radius = 0.4f + 0.022f * (float)(k * 7 % 9);
				float centre = -0.35f + 0.05f * (float)(k * 5 % 7);
				float range = 0.5f + 0.04f * (float)(k * 3 % 8);
				float climb = 0.8f + 0.13f * (float)k;
				float speed = (4.6f + 0.35f * (float)k) * ((k % 2 == 0) ? 1f : (-1f));
				float phase = (float)k * 0.628f;
				rig.Ticks.Add((float t) =>
				{
					if (!(puff == null))
					{
						float f = t * speed + phase;
						float num = radius * (1f + 0.1f * Mathf.Sin(t * 2.7f + phase));
						float y = rig.transform.lossyScale.y;
						puff.localPosition = new Vector3(Mathf.Cos(f) * num, centre + range * Mathf.Sin(t * climb + phase * 1.3f), Mathf.Sin(f) * num) * y;
					}
				});
			});
		}
		FxKit.Try("miasma", "light", () =>
		{
			Px.Lamp(a, new Color(0.35f, 1f, 0.25f), 3.5f, 0.8f, new Vector3(0f, -0.3f, 0f), rig.Ticks);
		});
	}

	internal static bool PlateShard(int rank, out Vector3 position, out float shown)
	{
		position = Vector3.zero;
		shown = 0f;
		rank = Mathf.Clamp(rank, 0, 9);
		Transform transform = plateHolders[plateOrder[rank]];
		if (transform == null)
		{
			return false;
		}
		position = transform.position;
		shown = plateShown[plateOrder[rank]];
		return true;
	}

	internal static Transform IceShard(Transform parent, float length, string name)
	{
		return Shard(parent, length, name);
	}

	private static void FrostPlate(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		int[] rankOf = new int[10];
		for (int i = 0; i < 10; i++)
		{
			rankOf[plateOrder[i]] = i;
		}
		for (int j = 0; j < 10; j++)
		{
			int k = j;
			plateHolders[k] = null;
			plateShown[k] = 1f;
			FxKit.Try("frostplate", "shard " + k, () =>
			{
				float length = 0.13f + 0.05f * (float)(k * 3 % 4) / 3f;
				Transform holder = new GameObject("TD frost plate " + k).transform;
				holder.SetParent(a, worldPositionStays: false);
				plateHolders[k] = holder;
				Transform shard = Shard(holder, length, "TD frost plate shard " + k);
				bool quiet = PlateCount != null;
				FxKit.Try("frostplate", "glow " + k, () =>
				{
					Px.Flare(holder, new Color(0.5f, 0.9f, 1f, quiet ? 0.08f : 0.2f), quiet ? 0.15f : 0.22f, Vector3.zero, "frost plate glow", rig.Ticks, flat: false, steady: true);
				});
				FxKit.Try("frostplate", "thread " + k, () =>
				{
					FxKit.Trail(holder, FxKit.SoftRibbons(), FxKit.Soft(new Color(0.55f, 0.92f, 1f), quiet ? 0.3f : 0.8f), quiet ? 0.1f : 0.4f, quiet ? 0.012f : 0.02f, guard: false);
				});
				float baseAngle = ((float)k / 9f - 0.5f) * 2.2f;
				float phase = (float)k * 1.37f;
				rig.Ticks.Add((float t) =>
				{
					if (!(holder == null))
					{
						float f = baseAngle + 0.55f * Mathf.Sin(t * 0.45f + phase);
						float num2 = 0.58f + 0.1f * Mathf.Sin(t * 0.8f + phase * 1.7f);
						float y = 1.38f + 0.2f * Mathf.Sin(t * 0.6f + phase * 0.7f) + 0.08f * Mathf.Cos(f);
						holder.localPosition = new Vector3(Mathf.Sin(f) * num2, y, (0f - Mathf.Cos(f)) * num2);
						holder.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(f), 0.45f + 0.25f * Mathf.Sin(t * 0.9f + phase), 0f - Mathf.Cos(f)).normalized);
						float num3 = 1f;
						if (PlateCount != null)
						{
							plateShown[k] = Mathf.MoveTowards(plateShown[k], (rankOf[k] < PlateCount()) ? 1f : 0f, Time.deltaTime * 4f);
							num3 = plateShown[k];
							bool flag = num3 > 0.02f;
							if (holder.gameObject.activeSelf != flag)
							{
								holder.gameObject.SetActive(flag);
							}
						}
						shard.localScale = ShardScale(length) * (0.94f + 0.06f * Mathf.Sin(t * 1.9f + phase)) * Mathf.Max(num3, 0.001f);
					}
				});
			});
		}
		for (int num = 0; num < 3; num++)
		{
			int k2 = num;
			FxKit.Try("frostplate", "light " + k2, () =>
			{
				Px.Lamp(a, new Color(0.45f, 0.85f, 1f), 3.5f, 0.8f, new Vector3((float)(k2 - 1) * 0.5f, 1.35f, -0.55f), rig.Ticks);
			});
		}
	}

	private static void ShoulderSpikes(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		float[] length = new float[5] { 0.18f, 0.13f, 0.11f, 0.12f, 0.1f };
		Transform[] spikes = new Transform[length.Length];
		for (int i = 0; i < spikes.Length; i++)
		{
			int k = i;
			FxKit.Try("shoulderspikes", "spike " + k, () =>
			{
				spikes[k] = Shard(a, length[k], "TD shoulder spike " + k);
			});
		}
		FxKit.Try("shoulderspikes", "glow", () =>
		{
			Px.Flare(a, new Color(0.5f, 0.9f, 1f, 0.14f), 0.4f, Vector3.zero, "shoulder glow", rig.Ticks, flat: false, steady: true);
		});
		FxKit.Try("shoulderspikes", "light", () =>
		{
			Px.Lamp(a, new Color(0.45f, 0.85f, 1f), 2.5f, 0.6f, new Vector3(0f, 0.1f, 0f), rig.Ticks);
		});
		rig.Ticks.Add((float t) =>
		{
			Transform follow = rig.Follow;
			Character owner = rig.Owner;
			if (!(follow == null) && !(owner == null) && !(follow.parent == null) && !(follow.parent.parent == null))
			{
				Vector3 position = follow.parent.parent.position;
				Vector3 position2 = owner.transform.position;
				Vector3 vector = new Vector3(position.x - position2.x, 0f, position.z - position2.z);
				vector = ((vector.sqrMagnitude < 0.0001f) ? (owner.transform.right * (left ? (-1f) : 1f)) : vector.normalized);
				Vector3 vector2 = -owner.transform.forward;
				float y = owner.transform.lossyScale.y;
				a.position = position + vector * 0.1f * y;
				Vector3 vector3 = position + (vector * 0.1f + Vector3.up * 0.06f) * y;
				bool flag = ArmPoint(rig, 0.75f, out var point, out var _);
				Vector3 vector4 = point + vector * 0.12f * y;
				Vector3[] array = new Vector3[5]
				{
					(vector * 0.5f + Vector3.up).normalized,
					(vector + Vector3.up * 0.35f).normalized,
					(vector * 0.7f + vector2 * 0.7f + Vector3.up * 0.2f).normalized,
					(vector + Vector3.up * 0.3f).normalized,
					(vector * 0.8f - Vector3.up * 0.1f + vector2 * 0.5f).normalized
				};
				for (int j = 0; j < spikes.Length; j++)
				{
					if (!(spikes[j] == null) && (j < 3 || flag))
					{
						Vector3 vector5 = ((j < 3) ? vector3 : vector4);
						spikes[j].position = vector5 + array[j] * (length[j] * 0.5f + 0.05f) * y;
						spikes[j].rotation = Quaternion.LookRotation(array[j]);
						spikes[j].localScale = ShardScale(length[j]) * (0.92f + 0.08f * Mathf.Sin(t * 1.6f + (float)j * 1.7f));
					}
				}
			}
		});
	}

	private static void BogVeil(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		FxKit.Try("bogveil", "smoke", () =>
		{
			ToxicSmoke(a, 0.1f, 10f, 0.35f, 0.6f, world: true, 2.2f, 3.2f, 8f);
		});
		FxKit.Try("bogveil", "dots", () =>
		{
			Motes(a, "bog veil dots", new Color(0.3f, 1f, 0.25f, 0.8f), new Color(0.75f, 1f, 0.5f, 0.8f), 0.12f, 1f, 6f, 0.25f, 0.015f, 0.04f, new Vector3(0f, 0.1f, 0f), world: true);
		});
		FxKit.Try("bogveil", "light", () =>
		{
			Px.Lamp(a, new Color(0.35f, 1f, 0.25f), 2f, 0.5f, new Vector3(0f, 0.1f, 0f), rig.Ticks);
		});
	}

	private static void ToxicArms(FxRig rig, Player p, bool left)
	{
		Transform puff = new GameObject("TD toxic arm puff").transform;
		puff.SetParent(rig.transform, worldPositionStays: false);
		FxKit.Try("toxicarms", "smoke", () =>
		{
			ToxicSmoke(puff, 0.04f, 9f, 0.25f, 0.4f, world: true, 2f, 3f, 8f);
		});
		FxKit.Try("toxicarms", "dots", () =>
		{
			Motes(puff, "toxic arm dots", new Color(0.3f, 1f, 0.25f, 0.8f), new Color(0.75f, 1f, 0.5f, 0.8f), 0.05f, 1f, 5f, 0.2f, 0.012f, 0.03f, Vector3.zero, world: true);
		});
		FxKit.Try("toxicarms", "light", () =>
		{
			Px.Lamp(rig.transform, new Color(0.35f, 1f, 0.25f), 2.5f, 0.6f, Vector3.zero, rig.Ticks);
		});
		float phase = (left ? 0f : 1.6f);
		rig.Ticks.Add((float t) =>
		{
			if (!(puff == null) && ArmPoint(rig, 0.5f + 0.5f * Mathf.Sin(t * 0.9f + phase), out var point, out var axis))
			{
				Across(axis, out var u, out var v);
				float f = t * 3f + phase;
				puff.position = point + (u * Mathf.Cos(f) + v * Mathf.Sin(f)) * 0.06f * rig.transform.lossyScale.y;
			}
		});
	}

	private static void HeartWard(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		ParticleSystem glow = null;
		ParticleSystem ring = null;
		ParticleSystem heart = null;
		Light lamp = null;
		FxKit.Try("heartward", "glow", () =>
		{
			glow = Px.Flare(a, new Color(1f, 0.3f, 0.4f, 0.3f), 0.45f, Vector3.zero, "heart glow", rig.Ticks, flat: false, steady: true);
		});
		FxKit.Try("heartward", "light", () =>
		{
			lamp = Px.Lamp(a, new Color(1f, 0.3f, 0.35f), 3.5f, 1f, Vector3.zero, rig.Ticks, steady: true);
		});
		FxKit.Try("heartward", "ring", () =>
		{
			ring = Px.Emitter(a, "heart ring", WeaponKit.Disc() ?? WeaponKit.Poof(), ParticleSystemRenderMode.Billboard, 0.05f);
			ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			ParticleSystem.MainModule main = ring.main;
			main.loop = true;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.1f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 0.9f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.25f, 0.35f, 0.9f), new Color(1f, 0.6f, 0.65f, 0.9f));
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.maxParticles = 80;
			ParticleSystem.EmissionModule emission = ring.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = ring.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Circle;
			shape.radius = 0.05f;
			shape.radiusThickness = 0f;
			shape.arc = 360f;
			Px.Fade(ring, 0.1f, 0.6f);
			ring.Play(withChildren: true);
		});
		FxKit.Try("heartward", "heart", () =>
		{
			heart = Fx.CloneSystem("fx_boar_pet", "love") ?? Fx.CloneSystem("fx_creature_tamed", "love");
			if (heart == null)
			{
				throw new InvalidOperationException("the game's heart (fx_boar_pet / fx_creature_tamed, material love) was not found");
			}
			heart.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			heart.transform.SetParent(a, worldPositionStays: false);
			heart.transform.localPosition = Vector3.zero;
			heart.transform.localRotation = Quaternion.identity;
			heart.transform.localScale = Vector3.one;
			HandFlames.Plain(heart);
			ParticleSystem.MainModule main = heart.main;
			main.loop = false;
			main.prewarm = false;
			main.startDelay = 0f;
			main.duration = 1f;
			main.startLifetime = 100000f;
			main.maxParticles = 1;
			main.startSpeed = 0f;
			main.startRotation = 0f;
			main.startSize3D = false;
			main.startSize = 0.32f;
			main.startColor = new Color(1f, 0.15f, 0.22f, 1f);
			main.gravityModifier = 0f;
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.scalingMode = ParticleSystemScalingMode.Local;
			ParticleSystem.EmissionModule emission = heart.emission;
			emission.enabled = true;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 1)
			});
			ParticleSystem.ShapeModule shape = heart.shape;
			shape.enabled = false;
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = heart.colorOverLifetime;
			colorOverLifetime.enabled = false;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = heart.sizeOverLifetime;
			sizeOverLifetime.enabled = false;
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = heart.velocityOverLifetime;
			velocityOverLifetime.enabled = false;
			ParticleSystem.NoiseModule noise = heart.noise;
			noise.enabled = false;
			heart.Play(withChildren: false);
		});
		float lastBeat = -1f;
		rig.Ticks.Add((float t) =>
		{
			Character owner = rig.Owner;
			if (!(owner == null))
			{
				float num = Mathf.Repeat(t, 1.7f);
				float num2 = Mathf.Exp(0f - Mathf.Pow(num / 0.1f, 2f)) + 0.7f * Mathf.Exp(0f - Mathf.Pow((num - 0.32f) / 0.1f, 2f));
				Vector3 localPosition = new Vector3(0f, 0.1f + 0.05f * Mathf.Sin(t * 1.1f), 0f) + owner.transform.forward * 0.5f + owner.transform.right * (0.08f * Mathf.Sin(t * 0.7f));
				if (glow != null)
				{
					glow.transform.localPosition = localPosition;
					glow.transform.localScale = Vector3.one * (1f + 0.4f * num2);
				}
				if (heart != null)
				{
					heart.transform.localPosition = localPosition;
					heart.transform.localScale = Vector3.one * (0.85f + 0.55f * num2);
				}
				if (lamp != null)
				{
					lamp.transform.localPosition = localPosition;
					lamp.intensity = 0.7f + 1.1f * num2;
				}
				if (ring != null)
				{
					ring.transform.localPosition = localPosition;
					float num3 = Mathf.Floor(t / 1.7f);
					if (num < 0.06f && num3 != lastBeat)
					{
						lastBeat = num3;
						ring.Emit(26);
					}
				}
			}
		});
	}

	private static void Aegis(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		Transform pivot = FxKit.Pivot(a, new Vector3(0f, -0.15f, 0f), 0f, 0.5f);
		for (int i = 0; i < 28; i++)
		{
			int k = i;
			FxKit.Try("aegis", "shard " + k, () =>
			{
				float num = 1f - 2f * ((float)k + 0.5f) / 28f;
				float num2 = Mathf.Sqrt(Mathf.Max(0f, 1f - num * num));
				float f = (float)k * 2.399963f;
				Vector3 vector = new Vector3(Mathf.Cos(f) * num2, num, Mathf.Sin(f) * num2);
				Vector3 vector2 = Vector3.Cross(vector, Vector3.up);
				if (vector2.sqrMagnitude < 0.01f)
				{
					vector2 = Vector3.right;
				}
				float length = 0.07f;
				Transform shard = Shard(pivot, length, "TD aegis shard " + k);
				shard.localPosition = vector * 0.6f;
				shard.localRotation = Quaternion.LookRotation(vector2.normalized, vector);
				rig.Ticks.Add((float t) =>
				{
					if (shard != null)
					{
						shard.localScale = ShardScale(length) * (0.3f + 0.7f * Mathf.PerlinNoise(t * 1.8f + (float)k * 3.1f, (float)k * 0.7f));
					}
				});
			});
		}
		FxKit.Try("aegis", "glow", () =>
		{
			Px.Flare(a, new Color(0.6f, 0.9f, 1f, 0.06f), 1.5f, new Vector3(0f, -0.15f, 0f), "aegis glow", rig.Ticks, flat: false, steady: true);
		});
		FxKit.Try("aegis", "light", () =>
		{
			Px.Lamp(a, new Color(0.55f, 0.88f, 1f), 3.5f, 0.5f, new Vector3(0f, -0.15f, 0f), rig.Ticks, steady: true);
		});
	}

	private static void Rime(FxRig rig, Player p, bool left)
	{
		Transform a = rig.transform;
		Transform[] shards = new Transform[6];
		Vector3[] dirs = new Vector3[6];
		float[] lens = new float[6];
		for (int i = 0; i < 6; i++)
		{
			int k = i;
			dirs[k] = new Vector3(Mathf.Cos((float)k * 2.4f) * 0.8f, Mathf.Sin((float)k * 1.7f) * 0.6f + 0.2f, Mathf.Sin((float)k * 2.4f) * 0.8f).normalized;
			lens[k] = 0.08f + 0.025f * (float)(k % 3);
			FxKit.Try("rime", "shard " + k, () =>
			{
				shards[k] = Shard(a, lens[k], "TD rime shard " + k);
			});
		}
		FxKit.Try("rime", "sparks", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(a, "rime sparks", WeaponKit.Cold() ?? WeaponKit.Pixel());
			Px.Configure(particleSystem, world: true, 0.8f, 1.4f, 0.02f, 0.12f, 0.012f, 0.025f, 10f, 60);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.06f;
			shape.radiusThickness = 1f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.9f, 1f, 1f), new Color(0.9f, 1f, 1f, 1f));
			Px.Fade(particleSystem, 0.1f, 0.5f);
			Px.Drift(particleSystem, 0.15f);
			particleSystem.Play(withChildren: true);
		});
		FxKit.Try("rime", "light", () =>
		{
			Px.Lamp(a, new Color(0.45f, 0.85f, 1f), 2f, 0.5f, Vector3.zero, rig.Ticks);
		});
		rig.Ticks.Add((float t) =>
		{
			Transform follow = rig.Follow;
			if (!(follow == null))
			{
				for (int j = 0; j < 6; j++)
				{
					if (!(shards[j] == null))
					{
						shards[j].position = follow.position + follow.rotation * (dirs[j] * (0.1f + lens[j] * 0.5f));
						shards[j].rotation = follow.rotation * Quaternion.LookRotation(dirs[j]);
						shards[j].localScale = ShardScale(lens[j]) * Mathf.Max(0.001f, Cycle(t, (float)j * 0.75f, 4.5f));
					}
				}
			}
		});
	}

	private static string Use(string name, string effect, Color ring)
	{
		Player player = Player.m_localPlayer;
		if (player == null)
		{
			return "No player yet.";
		}
		GameObject gameObject = Fx.Play(effect, player.transform.position + Vector3.up * 0.95f, Quaternion.identity);
		if (gameObject == null)
		{
			return name + ": the game's effect " + effect + " was not found.";
		}
		gameObject.transform.SetParent(player.transform, worldPositionStays: true);
		gameObject.AddComponent<Timed>().Setup(3.2f, 6f);
		FxKit.Try(name, "ring", () =>
		{
			UseRing(player, ring);
		});
		return name + ": the scroll-use effect plays (" + effect + " round you and a ring of light on the ground); type it again to see it again.";
	}

	private static void UseRing(Player player, Color colour)
	{
		GameObject gameObject = new GameObject("TD use ring");
		gameObject.transform.SetParent(player.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.07f, 0f);
		Material material = Fx.Borrow("fx_Torch_Basic", "light_glow");
		ParticleSystem particleSystem = Px.Emitter(gameObject.transform, "use ring", material, ParticleSystemRenderMode.HorizontalBillboard, 0.6f);
		Px.Configure(particleSystem, world: false, 1.5f, 1.5f, 0f, 0f, 3.4f, 3.4f, 0f, 4);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.startColor = new Color(colour.r, colour.g, colour.b, 0.55f);
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, 1)
		});
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = false;
		Px.Fade(particleSystem, 0.15f, 0.6f);
		Px.Grow(particleSystem, 0.2f, 0.85f, 1.2f);
		particleSystem.Play(withChildren: true);
		UnityEngine.Object.Destroy(gameObject, 3f);
	}
}
