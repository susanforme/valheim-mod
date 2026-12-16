using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestMarkers
{
	private struct Spec
	{
		internal ObjectFx.Kind Kind;

		internal Color Colour;

		internal float Size;

		internal float Centre;

		internal Spec(ObjectFx.Kind kind, float r, float g, float b, float size, float centre)
		{
			Kind = kind;
			Colour = new Color(r, g, b);
			Size = size;
			Centre = centre;
		}
	}

	internal const float WishboneRange = 40f;

	internal static readonly List<QuestMarker> All = new List<QuestMarker>();

	private static readonly Dictionary<string, Spec> Looks = new Dictionary<string, Spec>
	{
		{
			"satchel",
			new Spec(ObjectFx.Kind.Hunter, 0.85f, 0.58f, 0.3f, 0.35f, 0.2f)
		},
		{
			"sign",
			new Spec(ObjectFx.Kind.Blades, 0.62f, 0.34f, 1f, 0.55f, 0.35f)
		},
		{
			"hide",
			new Spec(ObjectFx.Kind.Blades, 0.45f, 0.7f, 1f, 0.55f, 0.3f)
		},
		{
			"toy",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.82f, 0.45f, 0.4f, 0f)
		},
		{
			"home",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.85f, 0.5f, 0.55f, 0f)
		},
		{
			"figurine",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.82f, 0.45f, 0.35f, 0.35f)
		},
		{
			"deer",
			new Spec(ObjectFx.Kind.Swirl, 1f, 0.4f, 0.3f, 0.7f, 0.4f)
		},
		{
			"bait spot",
			new Spec(ObjectFx.Kind.Blades, 1f, 0.3f, 0.18f, 0.7f, 1.2f)
		},
		{
			"tombstone",
			new Spec(ObjectFx.Kind.Swirl, 0.55f, 0.9f, 0.75f, 0.7f, 0.6f)
		},
		{
			"banner",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.45f, 0.12f, 0.6f, 0f)
		},
		{
			"tyrronbanner",
			new Spec(ObjectFx.Kind.Blades, 1f, 0.62f, 0.12f, 0.7f, 1.1f)
		},
		{
			"tablet",
			new Spec(ObjectFx.Kind.Swirl, 0.5f, 1f, 0.6f, 1f, 1.1f)
		},
		{
			"inscription",
			new Spec(ObjectFx.Kind.Swirl, 0.45f, 1f, 0.55f, 0.45f, 1f)
		},
		{
			"stash",
			new Spec(ObjectFx.Kind.Hunter, 0.6f, 0.95f, 0.4f, 0.45f, 0.4f)
		},
		{
			"note",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.9f, 0.55f, 0.3f, 0f)
		},
		{
			"refuse",
			new Spec(ObjectFx.Kind.Spiral, 0.5f, 1f, 0.3f, 0.6f, 0f)
		},
		{
			"diarystone",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.88f, 0.55f, 0.35f, 0.3f)
		},
		{
			"cultivator",
			new Spec(ObjectFx.Kind.Blades, 0.9f, 0.62f, 0.35f, 0.6f, 0.6f)
		},
		{
			"tarbook",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.75f, 0.4f, 0.35f, 0f)
		},
		{
			"blackfur",
			new Spec(ObjectFx.Kind.Spiral, 0.75f, 0.82f, 1f, 0.4f, 0.25f)
		},
		{
			"library",
			new Spec(ObjectFx.Kind.Blades, 0.55f, 0.8f, 1f, 0.9f, 1.1f)
		},
		{
			"nest",
			new Spec(ObjectFx.Kind.Spiral, 0.55f, 0.95f, 1f, 0.8f, 0f)
		},
		{
			"woodstack",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.78f, 0.45f, 0.6f, 0.5f)
		},
		{
			"moonshine",
			new Spec(ObjectFx.Kind.Spiral, 0.7f, 0.85f, 1f, 0.35f, 1.05f)
		},
		{
			"moonshine bottle",
			new Spec(ObjectFx.Kind.Spiral, 0.7f, 0.85f, 1f, 0.35f, 0.2f)
		},
		{
			"runetablet",
			new Spec(ObjectFx.Kind.Swirl, 0.5f, 0.75f, 1f, 0.9f, 0.8f)
		},
		{
			"stove",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.5f, 0.15f, 0.8f, 0f)
		},
		{
			"beacon",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.7f, 0.3f, 0.5f, 0.4f)
		},
		{
			"root",
			new Spec(ObjectFx.Kind.Swirl, 0.5f, 0.9f, 0.5f, 0.6f, 0.4f)
		},
		{
			"dwarf",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.85f, 0.45f, 0.6f, 0f)
		}
	};

	private static readonly Dictionary<string, Spec> Items = new Dictionary<string, Spec>
	{
		{
			"IT_MidkaSupplies",
			new Spec(ObjectFx.Kind.Blades, 0.9f, 0.4f, 0.32f, 0.4f, 0.25f)
		},
		{
			"IT_ZenekSupplies",
			new Spec(ObjectFx.Kind.Blades, 0.9f, 0.4f, 0.32f, 0.4f, 0.25f)
		},
		{
			"IT_MikiLetter",
			new Spec(ObjectFx.Kind.Spiral, 0.95f, 0.5f, 0.4f, 0.25f, 0f)
		},
		{
			"IT_GrelkaGrandfatherLetter",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.45f, 0.35f, 0.25f, 0f)
		},
		{
			"IT_FishermanBook",
			new Spec(ObjectFx.Kind.Blades, 0.92f, 0.76f, 0.5f, 0.3f, 0.2f)
		},
		{
			"IT_RagnarBook",
			new Spec(ObjectFx.Kind.Spiral, 0.9f, 0.68f, 0.4f, 0.3f, 0f)
		},
		{
			"IT_KelpBarrel",
			new Spec(ObjectFx.Kind.Hunter, 0.45f, 0.9f, 0.55f, 0.45f, 0.4f)
		},
		{
			"IT_BjarkiBarrel",
			new Spec(ObjectFx.Kind.Hunter, 0.45f, 0.9f, 0.55f, 0.45f, 0.4f)
		},
		{
			"IT_Satchel",
			new Spec(ObjectFx.Kind.Hunter, 0.8f, 0.55f, 0.28f, 0.3f, 0.15f)
		},
		{
			"IT_ClanSign",
			new Spec(ObjectFx.Kind.Blades, 0.62f, 0.34f, 1f, 0.4f, 0.2f)
		},
		{
			"IT_WarBanner",
			new Spec(ObjectFx.Kind.Blades, 0.62f, 0.34f, 1f, 0.4f, 0.2f)
		},
		{
			"IT_TyrronBanner",
			new Spec(ObjectFx.Kind.Spiral, 0.62f, 0.34f, 1f, 0.4f, 0f)
		},
		{
			"IT_TornHide",
			new Spec(ObjectFx.Kind.Blades, 0.45f, 0.7f, 1f, 0.4f, 0.15f)
		},
		{
			"IT_JackieToy",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.82f, 0.45f, 0.3f, 0f)
		},
		{
			"IT_Figurine",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.82f, 0.45f, 0.3f, 0.2f)
		},
		{
			"IT_BaitFly",
			new Spec(ObjectFx.Kind.Hunter, 0.95f, 0.75f, 0.3f, 0.2f, 0.1f)
		},
		{
			"IT_EncekNotes",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.65f, 0.25f, 0.25f, 0f)
		},
		{
			"IT_TroldadRecipe",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.62f, 0.25f, 0.25f, 0f)
		},
		{
			"IT_EncekOrder",
			new Spec(ObjectFx.Kind.Spiral, 0.7f, 0.8f, 1f, 0.25f, 0f)
		},
		{
			"IT_MokraSalve",
			new Spec(ObjectFx.Kind.Blades, 0.55f, 0.9f, 0.35f, 0.25f, 0.12f)
		},
		{
			"IT_YlvaObsidian",
			new Spec(ObjectFx.Kind.Blades, 0.6f, 0.5f, 1f, 0.25f, 0.12f)
		},
		{
			"IT_StolenPlans",
			new Spec(ObjectFx.Kind.Spiral, 0.6f, 0.8f, 1f, 0.25f, 0f)
		},
		{
			"IT_CultistMap",
			new Spec(ObjectFx.Kind.Spiral, 0.95f, 0.55f, 0.45f, 0.25f, 0f)
		},
		{
			"IT_CultistRoutes",
			new Spec(ObjectFx.Kind.Spiral, 0.4f, 0.78f, 0.85f, 0.25f, 0f)
		},
		{
			"IT_MerchantBanner",
			new Spec(ObjectFx.Kind.Blades, 1f, 0.78f, 0.25f, 0.4f, 0.2f)
		},
		{
			"IT_TreasureBrass",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.72f, 0.25f, 0.6f, 0f)
		},
		{
			"IT_TreasureSilver",
			new Spec(ObjectFx.Kind.Spiral, 0.75f, 0.86f, 1f, 0.6f, 0f)
		},
		{
			"IT_TreasureCopper",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.46f, 0.22f, 0.6f, 0f)
		},
		{
			"IT_TreasureTankard",
			new Spec(ObjectFx.Kind.Spiral, 0.55f, 1f, 0.6f, 0.45f, 0f)
		},
		{
			"IT_CalmingRecipe",
			new Spec(ObjectFx.Kind.Spiral, 0.9f, 0.85f, 0.6f, 0.25f, 0f)
		},
		{
			"IT_HrothgarEgg",
			new Spec(ObjectFx.Kind.Blades, 0.5f, 0.9f, 1f, 0.45f, 0.25f)
		},
		{
			"IT_YlvaFrostMead",
			new Spec(ObjectFx.Kind.Hunter, 0.6f, 0.85f, 1f, 0.25f, 0.15f)
		},
		{
			"IT_RagnarMoonshine",
			new Spec(ObjectFx.Kind.Spiral, 0.7f, 0.85f, 1f, 0.25f, 0.15f)
		},
		{
			"IT_RiteHerbs",
			new Spec(ObjectFx.Kind.Hunter, 0.6f, 1f, 0.5f, 0.25f, 0.12f)
		},
		{
			"IT_BjarkiHerbs",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.9f, 0.5f, 0.25f, 0.12f)
		},
		{
			"IT_RottenLetter",
			new Spec(ObjectFx.Kind.Spiral, 0.5f, 0.9f, 0.25f, 0.25f, 0f)
		},
		{
			"IT_SmugglerLetters",
			new Spec(ObjectFx.Kind.Spiral, 0.4f, 0.65f, 1f, 0.25f, 0f)
		},
		{
			"IT_GossipDiary",
			new Spec(ObjectFx.Kind.Spiral, 0.3f, 0.85f, 0.75f, 0.25f, 0f)
		},
		{
			"IT_StinkAmulet",
			new Spec(ObjectFx.Kind.Spiral, 0.5f, 0.9f, 0.3f, 0.25f, 0.12f)
		},
		{
			"IT_MokraFlyTrap",
			new Spec(ObjectFx.Kind.Hunter, 0.75f, 0.92f, 0.5f, 0.35f, 0.2f)
		},
		{
			"IT_BjarkiCultivator",
			new Spec(ObjectFx.Kind.Blades, 0.7f, 0.5f, 0.3f, 0.5f, 0.2f)
		},
		{
			"IT_TyrronLetter",
			new Spec(ObjectFx.Kind.Spiral, 0.6f, 0.85f, 1f, 0.25f, 0f)
		},
		{
			"IT_RagnarLetter",
			new Spec(ObjectFx.Kind.Spiral, 1f, 0.6f, 0.72f, 0.25f, 0f)
		},
		{
			"IT_DragonRepellent",
			new Spec(ObjectFx.Kind.Blades, 1f, 0.55f, 0.3f, 0.25f, 0.12f)
		},
		{
			"IT_MeasuringCylinder",
			new Spec(ObjectFx.Kind.Spiral, 0.6f, 0.85f, 1f, 0.25f, 0.15f)
		},
		{
			"IT_GrelkaSapCollector",
			new Spec(ObjectFx.Kind.Spiral, 0.6f, 0.9f, 0.4f, 0.3f, 0.15f)
		},
		{
			"IT_GrelkaMistCore",
			new Spec(ObjectFx.Kind.Hunter, 0.4f, 0.9f, 1f, 0.2f, 0.12f)
		},
		{
			"IT_GrelkaFirebug",
			new Spec(ObjectFx.Kind.Blades, 1f, 0.55f, 0.2f, 0.25f, 0.12f)
		},
		{
			"IT_SeaPackage",
			new Spec(ObjectFx.Kind.Hunter, 1f, 0.82f, 0.45f, 0.6f, 0.5f)
		},
		{
			"IT_SeaBarrel",
			new Spec(ObjectFx.Kind.Swirl, 0.45f, 0.9f, 0.75f, 0.6f, 0.5f)
		}
	};

	private static readonly Dictionary<GameObject, GameObject> rootMarks = new Dictionary<GameObject, GameObject>();

	private const string OwnerKey = "it_owner";

	private static readonly List<GameObject> Spawned = new List<GameObject>();

	internal static string ItemKey(string prefab)
	{
		if (prefab == null || !Items.ContainsKey(prefab))
		{
			return null;
		}
		return prefab;
	}

	private static bool Taken(Vector3 at)
	{
		foreach (QuestMarker item in All)
		{
			if ((bool)item && (item.transform.position - at).sqrMagnitude < 2.25f)
			{
				return true;
			}
		}
		return false;
	}

	private static void Put(GameObject go, Spec spec, string who, bool beacon = true)
	{
		if (!go || (bool)go.GetComponent<QuestMarker>())
		{
			return;
		}
		QuestMarker questMarker = go.AddComponent<QuestMarker>();
		try
		{
			questMarker.Vfx = ObjectFx.Attach(go.transform, spec.Kind, spec.Colour, spec.Size, Vector3.zero);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest marker " + who + ": vfx failed: " + ex.Message);
		}
		if (!beacon)
		{
			return;
		}
		try
		{
			Beacon beacon2 = go.AddComponent<Beacon>();
			beacon2.m_range = 40f;
			questMarker.Wish = beacon2;
		}
		catch (Exception ex2)
		{
			Plugin.Instance.LoggerGarden("Quest marker " + who + ": Wishbone beacon failed: " + ex2.Message);
		}
	}

	internal static void ForSign(GameObject go)
	{
		if ((bool)go && Looks.TryGetValue("home", out var value))
		{
			Put(go, value, "sign of the old home", beacon: false);
		}
	}

	internal static void ForInteract(QuestInteract it)
	{
		if (!it)
		{
			return;
		}
		GameObject gameObject = it.gameObject;
		string text = gameObject.GetComponent<QuestScenery>()?.Look;
		if (string.IsNullOrEmpty(text) && gameObject.name == "IT quest dwarf talk")
		{
			text = "dwarf";
		}
		if (string.IsNullOrEmpty(text))
		{
			switch (gameObject.name)
			{
			case "IT quest furnace":
				text = "stove";
				break;
			case "IT quest tar book":
				text = "tarbook";
				break;
			case "IT quest root spot":
				text = "root";
				break;
			}
		}
		if (!string.IsNullOrEmpty(text) && Looks.TryGetValue(text, out var value) && !Taken(gameObject.transform.position))
		{
			Put(gameObject, value, text);
		}
	}

	internal static void ForRoot(GameObject root)
	{
		if (!root || !Looks.TryGetValue("root", out var value) || rootMarks.ContainsKey(root))
		{
			return;
		}
		GameObject gameObject = new GameObject("IT quest root spot");
		gameObject.transform.position = root.transform.position;
		rootMarks[root] = gameObject;
		try
		{
			Put(gameObject, value, "root");
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest root marker failed: " + ex.Message);
		}
	}

	internal static void ReleaseRoot(GameObject root)
	{
		if (!(root == null) && rootMarks.TryGetValue(root, out GameObject value))
		{
			rootMarks.Remove(root);
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
	}

	internal static void Released(QuestInteract it)
	{
		if (!it)
		{
			return;
		}
		Vector3 position = it.transform.position;
		QuestMarker[] array = All.ToArray();
		foreach (QuestMarker questMarker in array)
		{
			if ((bool)questMarker && (questMarker.transform.position - position).sqrMagnitude < 2.25f)
			{
				questMarker.Stop();
			}
		}
	}

	internal static long OwnerOf(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if (!zNetView || !zNetView.IsValid())
		{
			return 0L;
		}
		return zNetView.GetZDO().GetLong("it_owner", 0L);
	}

	internal static void Stamp(GameObject go)
	{
		Player localPlayer = Player.m_localPlayer;
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if ((bool)localPlayer && (bool)zNetView && zNetView.IsValid() && zNetView.IsOwner())
		{
			ZDO zDO = zNetView.GetZDO();
			if (zDO.GetLong("it_owner", 0L) == 0L)
			{
				zDO.Set("it_owner", localPlayer.GetPlayerID());
			}
		}
	}

	private static Spec AnyQuestEffect(ItemDrop drop, Spec own)
	{
		ZNetView component = drop.GetComponent<ZNetView>();
		if (!component || !component.IsValid())
		{
			return own;
		}
		ZDOID uid = component.GetZDO().m_uid;
		List<Spec> list = (from p in Items.Where((KeyValuePair<string, Spec> p) => p.Key != "IT_SeaPackage" && p.Key != "IT_SeaBarrel").OrderBy((KeyValuePair<string, Spec> p) => p.Key, StringComparer.Ordinal)
			select p.Value).ToList();
		Spec spec = list[new System.Random((int)(uid.ID * 397) ^ uid.UserID.GetHashCode()).Next(list.Count)];
		return new Spec(spec.Kind, spec.Colour.r, spec.Colour.g, spec.Colour.b, own.Size, (spec.Kind == ObjectFx.Kind.Spiral) ? 0f : own.Centre);
	}

	internal static void ForItem(ItemDrop drop)
	{
		if (!drop)
		{
			return;
		}
		string text = ItemKey(Utils.GetPrefabName(drop.gameObject));
		if (text == null)
		{
			return;
		}
		Stamp(drop.gameObject);
		if (text.StartsWith("IT_Treasure", StringComparison.Ordinal) || text == "IT_MerchantBanner")
		{
			if (!drop.GetComponent<QuestTreasureSight>())
			{
				drop.gameObject.AddComponent<QuestTreasureSight>();
			}
			if (!drop.GetComponent<QuestItemTake>())
			{
				drop.gameObject.AddComponent<QuestItemTake>();
			}
			if (QuestTreasureSight.Others(drop.gameObject))
			{
				return;
			}
		}
		Spec spec = Items[text];
		if (text == "IT_SeaPackage" || text == "IT_SeaBarrel")
		{
			spec = AnyQuestEffect(drop, spec);
		}
		if (!drop.GetComponent<QuestBeacon>())
		{
			try
			{
				QuestVisuals.ItemGlow(drop.gameObject, spec.Colour, Mathf.Max(0.15f, spec.Centre));
			}
			catch (Exception ex)
			{
				Plugin.Instance.LoggerGarden("Quest marker " + text + ": glow failed: " + ex.Message);
			}
		}
		Put(drop.gameObject, spec, text);
		if (!drop.GetComponent<QuestItemRest>())
		{
			drop.gameObject.AddComponent<QuestItemRest>();
		}
		switch (text)
		{
		case "IT_FishermanBook":
		case "IT_KelpBarrel":
		case "IT_MidkaSupplies":
		case "IT_MikiLetter":
			if (!drop.GetComponent<QuestItemTake>())
			{
				drop.gameObject.AddComponent<QuestItemTake>();
			}
			break;
		}
	}

	private static string LookOf(string name)
	{
		if (!(name == "baitspot"))
		{
			if (!(name == "bottle"))
			{
				return name;
			}
			return "moonshine bottle";
		}
		return "bait spot";
	}

	private static string NameOf(string look)
	{
		if (!(look == "bait spot"))
		{
			if (!(look == "moonshine bottle"))
			{
				return look;
			}
			return "bottle";
		}
		return "baitspot";
	}

	internal static string[] SceneryNames()
	{
		List<string> list = new List<string>();
		foreach (string key in Looks.Keys)
		{
			list.Add(NameOf(key));
		}
		list.Sort();
		return list.ToArray();
	}

	internal static void Command(string[] args, Terminal c)
	{
		string sub = ((args.Length > 1) ? args[1].ToLowerInvariant() : "list");
		if (sub == "list")
		{
			c.AddString("it scenery <name> puts the object in front of you (a local copy, [E] only says it is a test); it scenery clear removes them. Names: " + string.Join(", ", SceneryNames()));
			return;
		}
		if (sub == "clear")
		{
			GameObject[] array = Spawned.ToArray();
			foreach (GameObject gameObject in array)
			{
				if ((bool)gameObject)
				{
					UnityEngine.Object.Destroy(gameObject);
				}
			}
			Spawned.Clear();
			c.AddString("Test scenery removed.");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || ZoneSystem.instance == null)
		{
			c.AddString("No player yet.");
			return;
		}
		string text = LookOf(sub);
		if (!Looks.ContainsKey(text))
		{
			c.AddString("No scenery called '" + sub + "'. it scenery list");
			return;
		}
		Spawned.RemoveAll((GameObject g) => !g);
		Vector3 vector = localPlayer.transform.position + localPlayer.transform.forward * 3f + localPlayer.transform.right * (Spawned.Count % 5 - 2) * 2.2f;
		vector.y = ZoneSystem.instance.GetGroundHeight(vector);
		GameObject gameObject2;
		if (text == "inscription" || text == "root")
		{
			gameObject2 = new GameObject((text == "root") ? "IT quest root spot" : "IT quest spot");
			gameObject2.transform.position = vector;
			gameObject2.AddComponent<QuestScenery>().Look = text;
		}
		else
		{
			gameObject2 = QuestVisuals.Build(text, vector);
		}
		gameObject2.layer = LayerMask.NameToLayer("piece_nonsolid");
		BoxCollider boxCollider = gameObject2.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(2.2f, 1.4f, 2.2f);
		boxCollider.center = new Vector3(0f, 0.7f, 0f);
		QuestInteract questInteract = gameObject2.AddComponent<QuestInteract>();
		questInteract.Title = "Test: " + sub;
		questInteract.Prompt = "Test";
		questInteract.Action = (Player p) =>
		{
			p.Message(MessageHud.MessageType.Center, "Test object " + sub + ": the effect and the Wishbone beacon stay until 'it scenery clear'.");
			return true;
		};
		Spawned.Add(gameObject2);
		c.AddString("Scenery '" + sub + "' stands in front of you; the effect appears in a moment. 'it scenery clear' removes it.");
	}
}
