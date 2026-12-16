using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using HypnoCode.ItIsle;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestHideout
{
	internal sealed class Treasure
	{
		internal string Item;

		internal string Source;

		internal string Name;

		internal string Where;

		internal float Weight;

		internal float Yaw;

		internal Vector3 At;

		internal Color Glow;
	}

	internal const string Quest = "hrothgar_04_firewood";

	internal const int ReadStep = 0;

	internal const int SailStep = 1;

	internal const int LandStep = 2;

	internal const int FindStep = 3;

	internal const int BackStep = 4;

	private const float Nearest = 1000f;

	private const float Farthest = 3000f;

	private const float Arrive = 150f;

	private const float Ask = 300f;

	private const float Circle = 150f;

	private const float SnowFull = 200f;

	private const float SnowNone = 300f;

	private const float OnIsle = 110f;

	internal static readonly Treasure[] Treasures = new Treasure[4]
	{
		new Treasure
		{
			Item = "IT_TreasureBrass",
			Source = "chest_hildir1",
			Name = Tr.N("Vhal-Sol, the Yellow Coffer"),
			Weight = 10f,
			Where = "at the foot of tower 3",
			At = new Vector3(-19.7f, 4f, -25.7f),
			Yaw = 0f,
			Glow = new Color(1f, 0.72f, 0.25f)
		},
		new Treasure
		{
			Item = "IT_TreasureSilver",
			Source = "chest_hildir2",
			Name = Tr.N("Vhal-Isa, the Pale Coffer"),
			Weight = 10f,
			Where = "at the foot of tower 4",
			At = new Vector3(-20.3f, 4f, 23.5f),
			Yaw = 190f,
			Glow = new Color(0.75f, 0.86f, 1f)
		},
		new Treasure
		{
			Item = "IT_TreasureCopper",
			Source = "chest_hildir3",
			Name = Tr.N("Vhal-Rauk, the Red Coffer"),
			Weight = 10f,
			Where = "up in tower 2",
			At = new Vector3(28.1f, 12f, -17.9f),
			Yaw = 100f,
			Glow = new Color(1f, 0.46f, 0.22f)
		},
		new Treasure
		{
			Item = "IT_TreasureTankard",
			Source = "TankardAnniversary",
			Name = Tr.N("Vhal-Ruun, the Horn of the First Winter"),
			Weight = 5f,
			Where = "up in tower 3",
			At = new Vector3(-18.3f, 12f, -28.3f),
			Yaw = 40f,
			Glow = new Color(0.55f, 1f, 0.6f)
		}
	};

	private static readonly Dictionary<string, GameObject> things = new Dictionary<string, GameObject>();

	private static Minimap.PinData pin;

	private static Minimap pinOwner;

	private static float nextAsk;

	private static float nextThings;

	private static float nextPlace;

	private static float bare;

	private static string asked;

	private static Sprite map;

	private static Sprite routes;

	internal static float Snow { get; private set; }

	internal static void Tick(Player player)
	{
		QuestDef questDef = QuestCatalog.Get("hrothgar_04_firewood");
		if (player == null || questDef == null || QuestProgress.GetState(questDef) != QuestState.Active)
		{
			if (player != null && asked != null)
			{
				SeaEventNet.ContractEnd(asked);
			}
			asked = null;
			Unpin();
			Clear();
			if (player != null && questDef != null && QuestProgress.GetState(questDef) == QuestState.Done)
			{
				DropAll(player, "IT_CultistMap");
			}
			Snow = ((player == null) ? 0f : Mathf.MoveTowards(Snow, 0f, 0.05f));
			return;
		}
		if (QuestProgress.Var(questDef, "v2") != "1")
		{
			QuestProgress.SetStep(questDef, 0);
			QuestProgress.SetVar(questDef, "v2", "1");
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("IT_CultistMap") : null);
			if (gameObject != null && QuestObjectives.ItemCount("IT_CultistMap") == 0)
			{
				player.GetInventory().AddItem(gameObject, 1);
			}
			ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_04_firewood: the run of the old quest begins again with the cultists' map.");
		}
		int num = QuestProgress.Step(questDef);
		if (num == 0)
		{
			Unpin();
			Clear();
			Snow = Mathf.MoveTowards(Snow, 0f, 0.05f);
			return;
		}
		Vector2? vector = QuestProgress.Vec(questDef, "isle");
		if (!vector.HasValue)
		{
			if (Time.time < nextPlace)
			{
				return;
			}
			nextPlace = Time.time + 10f;
			if (!ItBridge.TryTraderPosition("hrothgar", out var position))
			{
				position = player.transform.position;
			}
			if (!Place(position, "hrothgar_04_firewood", out var at))
			{
				ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_04_firewood: no open sea found for the island yet.");
				return;
			}
			QuestProgress.SetVec(questDef, "isle", new Vector2(at.x, at.z));
			vector = QuestProgress.Vec(questDef, "isle");
			ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_04_firewood: the island is marked at " + at.x.ToString("F0") + ", " + at.z.ToString("F0") + ", " + Flat(at, position).ToString("F0") + " m from Hrothgar's camp.");
		}
		Vector3 vector2 = new Vector3(vector.Value.x, SeaWater.Level, vector.Value.y);
		float num2 = ((player.transform.position.y > 3000f) ? float.MaxValue : Flat(vector2, player.transform.position));
		Snow = Mathf.MoveTowards(Snow, Mathf.Clamp01((300f - num2) / 100f), 0.05f);
		bool flag = num == 4 && !QuestObjectives.NeedsMet(questDef.Objectives[4]);
		if ((num <= 3) | flag)
		{
			Pin(vector2, 150f, ref pin, ref pinOwner);
		}
		else
		{
			Unpin();
		}
		if (((num <= 3) | flag) && num2 <= 300f)
		{
			AskForIsland(player, questDef, vector2, num2);
		}
		LevCastle levCastle = LevCastle.QuestIsle(vector2, 110f);
		if (num == 1 && num2 <= 150f)
		{
			QuestObjectives.Done(questDef);
		}
		else if (num == 2 && levCastle != null && Ashore(player, levCastle))
		{
			QuestObjectives.Done(questDef);
		}
		else if ((num == 3) | flag)
		{
			Lay(player, levCastle);
		}
		else
		{
			Clear();
		}
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	internal static bool Way(QuestDef q, int step, out Vector3 at, out float edge)
	{
		at = Vector3.zero;
		edge = 0f;
		if (q != null && q.Id == "hrothgar_05_a_thief_dresses_warm")
		{
			return QuestMerchants.Way(step, out at, out edge);
		}
		if (q == null || q.Id != "hrothgar_04_firewood" || step < 1 || step > 3)
		{
			return false;
		}
		Vector2? vector = QuestProgress.Vec(q, "isle");
		if (!vector.HasValue)
		{
			return false;
		}
		at = new Vector3(vector.Value.x, SeaWater.Level, vector.Value.y);
		edge = step switch
		{
			3 => 110f,
			1 => 150f,
			_ => 0f,
		};
		return true;
	}

	internal static bool Place(Vector3 from, string except, out Vector3 at)
	{
		List<ZDO> leviathans = SeaEventServer.Leviathans();
		List<Vector3> list = WaterSpots.Occupied(Player.m_localPlayer, except);
		float[] array = new float[4] { 1000f, 3000f, 6000f, 9000f };
		for (int i = 0; i + 1 < array.Length; i++)
		{
			for (int j = 0; j < 400; j++)
			{
				float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num = UnityEngine.Random.Range(array[i], array[i + 1]);
				at = from + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
				at.y = SeaWater.Level;
				if (DenPart.GoodPlace(at, ashlands: false) && !SeaEventServer.NearLeviathan(leviathans, at) && !WaterSpots.Near(list, at, 600f))
				{
					return true;
				}
			}
		}
		at = Vector3.zero;
		return false;
	}

	private static void AskForIsland(Player player, QuestDef q, Vector3 target, float far)
	{
		if (!int.TryParse(QuestProgress.Var(q, "n"), out var result))
		{
			result = 0;
		}
		string key = "itq:" + player.GetPlayerID().ToString(CultureInfo.InvariantCulture) + ":hrothgar4:" + result.ToString(CultureInfo.InvariantCulture);
		if (far <= 100f && LevCastle.QuestIsle(target, 110f) == null)
		{
			if (bare <= 0f)
			{
				bare = Time.time;
			}
		}
		else
		{
			bare = 0f;
		}
		if (bare > 0f && Time.time - bare > 45f)
		{
			bare = 0f;
			SeaEventNet.ContractEnd(key);
			QuestProgress.SetVar(q, "n", (result + 1).ToString(CultureInfo.InvariantCulture));
		}
		else if (!(Time.time < nextAsk))
		{
			nextAsk = Time.time + 5f;
			asked = key;
			SeaEventNet.Contract(new SeaContractWish
			{
				Key = key,
				Owner = player.GetPlayerID(),
				Target = target,
				From = player.transform.position,
				Kind = SeaKind.Den,
				Island = 2,
				Tier = 4,
				Storm = SeaSettings.Storms,
				Discharges = false,
				Fog = false,
				Drowned = false,
				Fader = false,
				Barrel = false,
				Ships = new int[0]
			});
		}
	}

	private static bool Ashore(Player player, LevCastle castle)
	{
		if (!player.IsSwimming() && player.GetStandingOnShip() == null && player.IsOnGround() && player.transform.position.y > SeaWater.Level + 0.3f)
		{
			return Flat(castle.transform.position, player.transform.position) <= 110f;
		}
		return false;
	}

	internal static void Pin(Vector3 target, float radius, ref Minimap.PinData pin, ref Minimap owner)
	{
		Minimap instance = Minimap.instance;
		if (instance == null)
		{
			pin = null;
			owner = null;
			return;
		}
		List<Minimap.PinData> list = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(instance) as List<Minimap.PinData>;
		if (pin == null || !(owner == instance) || (list != null && !list.Contains(pin)))
		{
			pin = instance.AddPin(target, Minimap.PinType.EventArea, Tr.T("Destination"), save: false, isChecked: false, 0L);
			pin.m_worldSize = radius * 2f;
			owner = instance;
		}
	}

	internal static void Unpin(ref Minimap.PinData pin, ref Minimap owner)
	{
		if (pin != null)
		{
			if (Minimap.instance != null && owner == Minimap.instance)
			{
				Minimap.instance.RemovePin(pin);
			}
			pin = null;
		}
	}

	private static void Unpin()
	{
		Unpin(ref pin, ref pinOwner);
	}

	private static void Lay(Player player, LevCastle castle)
	{
		if (castle == null)
		{
			Clear();
		}
		else
		{
			if (Time.time < nextThings)
			{
				return;
			}
			nextThings = Time.time + 1f;
			HashSet<string> hashSet = Lying(player);
			Treasure[] treasures = Treasures;
			foreach (Treasure treasure in treasures)
			{
				things.TryGetValue(treasure.Item, out var value);
				if (value != null)
				{
					if (value.transform.position.y < SeaWater.Level + 0.5f)
					{
						Remove(value);
						things.Remove(treasure.Item);
					}
					continue;
				}
				things.Remove(treasure.Item);
				if (QuestObjectives.ItemCount(treasure.Item) > 0 || hashSet.Contains(treasure.Item))
				{
					continue;
				}
				GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(treasure.Item) : null);
				if (!(gameObject == null) && castle.QuestSpot(treasure.At, 0.9f, out var world, out var turn))
				{
					GameObject gameObject2 = Dropped(player, gameObject, world + Vector3.up * 0.5f, Quaternion.Euler(0f, turn + treasure.Yaw, 0f));
					if (!(gameObject2 == null))
					{
						things[treasure.Item] = gameObject2;
						ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_04_firewood: " + treasure.Name + " lies " + treasure.Where + " (" + world.x.ToString("F1") + ", " + world.y.ToString("F1") + ", " + world.z.ToString("F1") + ").");
					}
				}
			}
		}
	}

	internal static GameObject Dropped(Player player, GameObject prefab, Vector3 at, Quaternion turn)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, at, turn);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		if (component == null || component2 == null || !component2.IsValid())
		{
			UnityEngine.Object.Destroy(gameObject);
			return null;
		}
		QuestItemPurge.Mark(component.m_itemData, player);
		component.SetStack(1);
		component2.GetZDO().Persistent = false;
		QuestMarkers.Stamp(gameObject);
		return gameObject;
	}

	internal static HashSet<string> Lying(Player player)
	{
		HashSet<string> hashSet = new HashSet<string>();
		long playerID = player.GetPlayerID();
		string value = playerID.ToString(CultureInfo.InvariantCulture) + "|";
		foreach (ItemDrop item in QuestItemPurge.Dropped())
		{
			if (!(item == null) && item.gameObject.activeInHierarchy)
			{
				long num = QuestMarkers.OwnerOf(item.gameObject);
				if (num == 0L || num == playerID)
				{
					hashSet.Add(Utils.GetPrefabName(item.gameObject));
				}
			}
		}
		foreach (Container item2 in Alive<Container>.All())
		{
			Inventory inventory = ((item2 != null) ? item2.GetInventory() : null);
			if (inventory == null)
			{
				continue;
			}
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				if (!(allItem.m_dropPrefab == null) && (allItem.m_customData == null || !allItem.m_customData.TryGetValue("it_qs", out var value2) || value2.StartsWith(value, StringComparison.Ordinal)))
				{
					hashSet.Add(allItem.m_dropPrefab.name);
				}
			}
		}
		return hashSet;
	}

	internal static void DropAll(Player player, string prefab)
	{
		Inventory inventory = player.GetInventory();
		foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
		{
			if (item.m_dropPrefab != null && item.m_dropPrefab.name == prefab)
			{
				inventory.RemoveItem(item);
			}
		}
	}

	internal static void Remove(GameObject thing)
	{
		ZNetView component = thing.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && ZNetScene.instance != null)
		{
			component.ClaimOwnership();
			ZNetScene.instance.Destroy(thing);
		}
		else
		{
			UnityEngine.Object.Destroy(thing);
		}
	}

	private static void Clear()
	{
		if (things.Count == 0)
		{
			return;
		}
		foreach (GameObject value in things.Values)
		{
			if (value != null)
			{
				Remove(value);
			}
		}
		things.Clear();
	}

	internal static Sprite Picture(string item)
	{
		if (item == "IT_CultistMap")
		{
			if (!(map != null))
			{
				return map = Load("cultist-map");
			}
			return map;
		}
		if (item == "IT_CultistRoutes")
		{
			if (!(routes != null))
			{
				return routes = Load("routes-map");
			}
			return routes;
		}
		return null;
	}

	private static Sprite Load(string name)
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.QuestLetters." + name + ".png");
			using MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
			if (!texture2D.LoadImage(memoryStream.ToArray()))
			{
				return null;
			}
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Quest map picture " + name + " could not be read: " + ex.Message);
			return null;
		}
	}
}
