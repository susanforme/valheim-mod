using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using HypnoCode.Dungeons;
using Splatform;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

internal sealed class RowanFisher : MonoBehaviour
{
	private sealed class Reservation
	{
		internal long Ticket;

		internal int Fish;

		internal float Expires;
	}

	internal static class Patches
	{
		internal static Type[] All => new Type[8]
		{
			typeof(ShipStart),
			typeof(ShipHold),
			typeof(NoHelm),
			typeof(NoHelmHover),
			typeof(Interaction),
			typeof(Buy),
			typeof(Availability),
			typeof(NoSelling)
		};
	}

	[HarmonyPatch(typeof(Ship), "Start")]
	internal static class ShipStart
	{
		private static void Postfix(Ship __instance)
		{
			if (Is(__instance) && __instance.GetComponent<RowanFisher>() == null)
			{
				__instance.gameObject.AddComponent<RowanFisher>();
			}
		}
	}

	[HarmonyPatch(typeof(Ship), "CustomFixedUpdate")]
	internal static class ShipHold
	{
		private static void Postfix(Ship __instance)
		{
			RowanFisher component = __instance.GetComponent<RowanFisher>();
			if (component != null)
			{
				component.Hold();
			}
		}
	}

	[HarmonyPatch(typeof(ShipControlls), "Interact")]
	internal static class NoHelm
	{
		private static bool Prefix(ShipControlls __instance, ref bool __result)
		{
			if (!Is(__instance.m_ship))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ShipControlls), "GetHoverText")]
	internal static class NoHelmHover
	{
		private static bool Prefix(ShipControlls __instance, ref string __result)
		{
			if (!Is(__instance.m_ship))
			{
				return true;
			}
			__result = "";
			return false;
		}
	}

	[HarmonyPatch(typeof(Trader), "Interact")]
	internal static class Interaction
	{
		private static bool Prefix(Trader __instance, Humanoid character, bool hold, ref bool __result)
		{
			RowanFisher rowanFisher = For(__instance);
			if (rowanFisher == null)
			{
				return true;
			}
			if (!hold && character == Player.m_localPlayer)
			{
				rowanFisher.Open();
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(StoreGui), "BuySelectedItem")]
	internal static class Buy
	{
		private static bool Prefix(StoreGui __instance, Trader.TradeItem ___m_selectedItem)
		{
			RowanFisher rowanFisher = For(ActiveTrader(__instance));
			if (rowanFisher == null)
			{
				return true;
			}
			if (___m_selectedItem != null)
			{
				rowanFisher.Ask(___m_selectedItem);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(StoreGui), "CanAfford")]
	internal static class Availability
	{
		private static void Postfix(StoreGui __instance, Trader.TradeItem item, ref bool __result)
		{
			RowanFisher rowanFisher = For(ActiveTrader(__instance));
			if (!(rowanFisher == null) && item != null && rowanFisher.view.IsValid())
			{
				int num = rowanFisher.trader.m_items.IndexOf(item);
				if (num >= 0 && (rowanFisher.pending != 0L || (num < FishIds.Length && (rowanFisher.Stock(num) <= 0 || Time.time < rowanFisher.showSoldOutUntil[num]))))
				{
					__result = false;
				}
			}
		}
	}

	[HarmonyPatch(typeof(StoreGui), "GetSellableItem")]
	internal static class NoSelling
	{
		private static bool Prefix(StoreGui __instance, ref ItemDrop.ItemData __result)
		{
			if (For(ActiveTrader(__instance)) == null)
			{
				return true;
			}
			__result = null;
			return false;
		}
	}

	private const string Mark = "itsea_rowan";

	private const string AnchorKey = "itsea_rowan_anchor";

	private const string YawKey = "itsea_rowan_yaw";

	private static readonly string[] FishIds = new string[3] { "Fish5", "Fish2", "Fish1" };

	private static readonly int[] Prices = new int[3] { 40, 30, 50 };

	private const int FishQuality = 4;

	private const int RodPrice = 550;

	private const int BaitPrice = 250;

	private const int BaitStack = 20;

	private static readonly KeyValuePair<string, string>[] Baits = new KeyValuePair<string, string>[8]
	{
		new KeyValuePair<string, string>("FishingBait", ""),
		new KeyValuePair<string, string>("FishingBaitOcean", ""),
		new KeyValuePair<string, string>("FishingBaitForest", "defeated_gdking"),
		new KeyValuePair<string, string>("FishingBaitSwamp", "defeated_bonemass"),
		new KeyValuePair<string, string>("FishingBaitCave", "defeated_dragon"),
		new KeyValuePair<string, string>("FishingBaitPlains", "defeated_goblinking"),
		new KeyValuePair<string, string>("FishingBaitMistlands", "defeated_queen"),
		new KeyValuePair<string, string>("FishingBaitAshlands", "defeated_fader")
	};

	private static readonly string[] Clothes = new string[3]
	{
		Host.ItemId("TDG_FisherHelmet"),
		Host.ItemId("TDG_FisherChest"),
		Host.ItemId("TDG_FisherLegs")
	};

	private static readonly string[] Lines = new string[2]
	{
		Host.N("Good morning, nice day for fishing ain't it"),
		Host.N("He He")
	};

	private const int InitialStock = 3;

	private const float TradeRange = 6f;

	private const string Request = "itsea_Rowan_Request";

	private const string Result = "itsea_Rowan_Result";

	private const string Finish = "itsea_Rowan_Finish";

	private const string Hair = "Hair3";

	private static readonly Vector3 Brown = new Vector3(0.32f, 0.2f, 0.1f);

	private static readonly Vector3 DeckPost = new Vector3(-1.2f, 0.55f, -0.5f);

	private static readonly Quaternion Facing = Quaternion.Euler(0f, -90f, 0f);

	private const float CastDistance = 6f;

	private const float LineSag = 0.2f;

	private static readonly AccessTools.FieldRef<StoreGui, Trader> ActiveTrader = AccessTools.FieldRefAccess<StoreGui, Trader>("m_trader");

	private readonly Dictionary<long, Reservation> reservations = new Dictionary<long, Reservation>();

	private readonly float[] showSoldOutUntil = new float[FishIds.Length];

	private readonly List<long> expired = new List<long>();

	private static AudioClip voice;

	private static long nextTicket = DateTime.UtcNow.Ticks;

	private ZNetView view;

	private Rigidbody body;

	private GameObject man;

	private Trader trader;

	private Animator animator;

	private AudioSource speech;

	private Transform rodTop;

	private Transform bobber;

	private LineRenderer line;

	private Vector3 post;

	private long pending;

	private int pendingFish;

	private int phrase;

	private float nextLine;

	private float deadline;

	internal static bool Is(Ship ship)
	{
		if (ship == null)
		{
			return false;
		}
		ZNetView component = ship.GetComponent<ZNetView>();
		if (component != null && component.IsValid())
		{
			return component.GetZDO().GetInt("itsea_rowan") == 1;
		}
		return false;
	}

	internal static string Spawn(Player player)
	{
		ZNetScene scene = ZNetScene.instance;
		GameObject prefab = scene.GetPrefab("Raft");
		if (prefab == null)
		{
			return "The game has no Raft.";
		}
		if (FishIds.Any((string id) => scene.GetPrefab(id)?.GetComponent<ItemDrop>() == null))
		{
			return "A fish of Rowan's shop is missing in the game.";
		}
		string[] array = Clothes.Where((string id) => ObjectDB.instance.GetItemPrefab(id) == null).ToArray();
		if (array.Length != 0)
		{
			return "The fisherman's clothes are missing (" + string.Join(", ", array) + "): see the log.";
		}
		Vector3 vector = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
		if (vector.sqrMagnitude < 0.1f)
		{
			vector = Vector3.forward;
		}
		Quaternion quaternion = Quaternion.LookRotation(vector);
		for (int num = 5; num <= 24; num += 2)
		{
			Vector3 vector2 = player.transform.position + vector * num;
			float liquidLevel = Floating.GetLiquidLevel(new Vector3(vector2.x, 30f, vector2.z), 0f, LiquidType.Water);
			if (liquidLevel < -100f)
			{
				continue;
			}
			vector2.y = liquidLevel;
			Quaternion quaternion2 = quaternion;
			if (!FitsWater(vector2, quaternion2))
			{
				quaternion2 = quaternion * Quaternion.Euler(0f, 180f, 0f);
				if (!FitsWater(vector2, quaternion2))
				{
					continue;
				}
			}
			if (PrivateArea.CheckAccess(vector2, 0f, flash: false))
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector2 + Vector3.up * 0.4f, quaternion2);
				ZDO zDO = gameObject.GetComponent<ZNetView>().GetZDO();
				zDO.Set("itsea_rowan", 1);
				zDO.Set("itsea_rowan_anchor", vector2);
				zDO.Set("itsea_rowan_yaw", quaternion2.eulerAngles.y);
				if (gameObject.TryGetComponent<Piece>(out var component))
				{
					component.SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
				}
				return "The raft is anchored. Go to Rowan and press E.";
			}
		}
		return "No room for the raft: stand by the water and look towards open water.";
	}

	internal static string AnchorAt(Vector3 spot, Quaternion turn)
	{
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (!(ship == null) && Is(ship))
			{
				Vector3 vector = ship.transform.position - spot;
				vector.y = 0f;
				if (vector.magnitude < 20f)
				{
					return null;
				}
			}
		}
		ZNetScene scene = ZNetScene.instance;
		GameObject prefab = scene.GetPrefab("Raft");
		if (prefab == null)
		{
			return "no Raft in the game";
		}
		if (FishIds.Any((string id) => scene.GetPrefab(id)?.GetComponent<ItemDrop>() == null))
		{
			return "a fish of his shop is missing";
		}
		if (Clothes.Any((string id) => ObjectDB.instance.GetItemPrefab(id) == null))
		{
			return "his clothes are missing";
		}
		float liquidLevel = Floating.GetLiquidLevel(new Vector3(spot.x, 30f, spot.z), 0f, LiquidType.Water);
		if (liquidLevel < -100f)
		{
			return "no water there";
		}
		spot.y = liquidLevel;
		if (!FitsWater(spot, turn))
		{
			return "not enough water under the raft";
		}
		ZDO zDO = UnityEngine.Object.Instantiate(prefab, spot + Vector3.up * 0.4f, turn).GetComponent<ZNetView>().GetZDO();
		zDO.Set("itsea_rowan", 1);
		zDO.Set("itsea_rowan_anchor", spot);
		zDO.Set("itsea_rowan_yaw", turn.eulerAngles.y);
		return null;
	}

	private static bool FitsWater(Vector3 spot, Quaternion turn)
	{
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				Vector3 p = spot + turn * new Vector3((float)j * 2.1f, 0f, (float)i * 3.1f);
				if (!ZoneSystem.instance.GetGroundHeight(p, out var height) || height > spot.y - 0.35f)
				{
					return false;
				}
			}
		}
		Vector3 p2 = spot + turn * (DeckPost + Facing * new Vector3(0f, 0f, 6f));
		if (ZoneSystem.instance.GetGroundHeight(p2, out var height2))
		{
			return height2 < spot.y - 0.15f;
		}
		return false;
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		body = GetComponent<Rigidbody>();
		SeaStraumr.Held = Is;
		SeaStraumr.Ensure();
	}

	private void Start()
	{
		if (view == null || !view.IsValid())
		{
			return;
		}
		view.Register<long, int>("itsea_Rowan_Request", OnRequest);
		view.Register<long, int, int>("itsea_Rowan_Result", OnResult);
		view.Register<long, bool>("itsea_Rowan_Finish", OnFinish);
		nextLine = Time.time + UnityEngine.Random.Range(5f, 10f);
		try
		{
			post = DeckPoint();
			BuildMan();
			BuildLine();
		}
		catch (Exception ex)
		{
			SeaLog.Error("Rowan could not be built: " + ex);
		}
	}

	private Vector3 DeckPoint()
	{
		Physics.SyncTransforms();
		Vector3 at = transform.TransformPoint(DeckPost);
		RaycastHit raycastHit = (from h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 4f, -1, QueryTriggerInteraction.Ignore)
			where h.collider.transform.IsChildOf(transform) && h.point.y < at.y + 0.26f
			orderby h.point.y descending
			select h).FirstOrDefault();
		if (raycastHit.collider == null)
		{
			return DeckPost;
		}
		Vector3 deckPost = DeckPost;
		deckPost.y = transform.InverseTransformPoint(raycastHit.point).y + 0.02f;
		return deckPost;
	}

	private void BuildMan()
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("Player");
		if (prefab == null)
		{
			throw new InvalidOperationException("the game has no Player prefab");
		}
		GameObject gameObject = new GameObject("TDG_RowanHolder");
		gameObject.SetActive(value: false);
		try
		{
			GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, gameObject.transform, worldPositionStays: false);
			gameObject2.name = "Rowan";
			VisEquipment component = gameObject2.GetComponent<VisEquipment>();
			Transform transform = gameObject2.transform.Find("Visual");
			if (component == null || transform == null)
			{
				throw new InvalidOperationException("the Player prefab has no body");
			}
			foreach (MonoBehaviour item in Enumerable.Reverse(gameObject2.GetComponents<MonoBehaviour>()))
			{
				if (item != null && item != component)
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			MonoBehaviour[] components = transform.GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour monoBehaviour in components)
			{
				if (monoBehaviour != null)
				{
					UnityEngine.Object.DestroyImmediate(monoBehaviour);
				}
			}
			Rigidbody[] components2 = gameObject2.GetComponents<Rigidbody>();
			for (int i = 0; i < components2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components2[i]);
			}
			Collider[] components3 = gameObject2.GetComponents<Collider>();
			for (int i = 0; i < components3.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components3[i]);
			}
			Transform transform2 = transform.Find("DevEffects");
			if (transform2 != null)
			{
				UnityEngine.Object.DestroyImmediate(transform2.gameObject);
			}
			component.m_nViewOverride = view;
			component.m_playerComponent = null;
			component.m_isPlayer = true;
			component.m_randomModelIndex = false;
			component.m_hairPrefabCount = 0;
			component.m_beardPrefabCount = 0;
			gameObject2.layer = LayerMask.NameToLayer("piece");
			gameObject2.AddComponent<Rigidbody>().isKinematic = true;
			CapsuleCollider capsuleCollider = gameObject2.AddComponent<CapsuleCollider>();
			capsuleCollider.center = new Vector3(0f, 1f, 0f);
			capsuleCollider.height = 2f;
			capsuleCollider.radius = 0.35f;
			trader = gameObject2.AddComponent<Trader>();
			trader.m_name = "Rowan";
			trader.m_hoverOffset = 1.05f;
			trader.enabled = false;
			trader.m_items = Offers();
			gameObject2.AddComponent<RowanMan>().Raft = this;
			speech = gameObject2.AddComponent<AudioSource>();
			speech.playOnAwake = false;
			speech.spatialBlend = 1f;
			speech.minDistance = 2f;
			speech.maxDistance = 16f;
			Place(gameObject2.transform);
			gameObject2.transform.SetParent(null, worldPositionStays: true);
			man = gameObject2;
			components3 = man.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in components3)
			{
				Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
				foreach (Collider collider2 in componentsInChildren)
				{
					if (!collider.isTrigger && !collider2.isTrigger)
					{
						Physics.IgnoreCollision(collider, collider2, ignore: true);
					}
				}
			}
			component.SetHairItem("Hair3".GetStableHashCode());
			component.SetHairColor(Brown);
			component.SetHelmetItem(Clothes[0].GetStableHashCode());
			component.SetChestItem(Clothes[1].GetStableHashCode());
			component.SetLegItem(Clothes[2].GetStableHashCode());
			component.SetRightItem("FishingRod".GetStableHashCode(), 1);
			animator = man.transform.Find("Visual").GetComponent<Animator>();
			animator.fireEvents = false;
			animator.applyRootMotion = false;
			Pose();
			voice = ((voice != null) ? voice : ReadVoice());
		}
		finally
		{
			UnityEngine.Object.Destroy(gameObject);
		}
	}

	private void Pose()
	{
		animator.SetBool("onGround", value: true);
		animator.SetBool("inWater", value: false);
		animator.SetBool("encumbered", value: false);
		animator.SetFloat("forward_speed", 0f);
		animator.SetFloat("sideway_speed", 0f);
		animator.SetFloat("turn_speed", 0f);
		animator.SetFloat("statef", 9f);
		animator.SetInteger("statei", 9);
	}

	private void BuildLine()
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("FishingRodFloat");
		Transform transform = ((prefab != null) ? prefab.transform.Find("default") : null);
		Transform transform2 = ((prefab != null) ? prefab.transform.Find("RodLine") : null);
		if (transform == null || transform2 == null)
		{
			throw new InvalidOperationException("the game's fishing float is not as expected");
		}
		bobber = UnityEngine.Object.Instantiate(transform.gameObject).transform;
		bobber.name = "Rowan float";
		bobber.localScale = transform.lossyScale;
		Collider[] componentsInChildren = bobber.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.Destroy(componentsInChildren[i]);
		}
		GameObject gameObject = new GameObject("TDG_RowanLineHolder");
		gameObject.SetActive(value: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform2.gameObject, gameObject.transform, worldPositionStays: false);
		MonoBehaviour[] components = gameObject2.GetComponents<MonoBehaviour>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		gameObject2.name = "Rowan fishing line";
		line = gameObject2.GetComponent<LineRenderer>();
		line.useWorldSpace = true;
		line.positionCount = Mathf.Max(9, line.positionCount);
		gameObject2.transform.SetParent(null, worldPositionStays: false);
		line.enabled = false;
		UnityEngine.Object.Destroy(gameObject);
	}

	private List<Trader.TradeItem> Offers()
	{
		List<Trader.TradeItem> list = new List<Trader.TradeItem>(FishIds.Length + 1 + Baits.Length);
		for (int i = 0; i < FishIds.Length; i++)
		{
			AddOffer(list, FishIds[i], 1, Prices[i]);
		}
		AddOffer(list, "FishingRod", 1, 550);
		KeyValuePair<string, string>[] baits = Baits;
		for (int j = 0; j < baits.Length; j++)
		{
			KeyValuePair<string, string> keyValuePair = baits[j];
			if (keyValuePair.Value.Length == 0 || SeaProgress.Has(keyValuePair.Value))
			{
				AddOffer(list, keyValuePair.Key, 20, 250);
			}
		}
		return list;
	}

	private static void AddOffer(List<Trader.TradeItem> list, string id, int stack, int price)
	{
		ItemDrop itemDrop = ZNetScene.instance.GetPrefab(id)?.GetComponent<ItemDrop>();
		if (itemDrop == null)
		{
			SeaLog.Warn("Rowan: the game has no " + id + ": it is not offered.");
			return;
		}
		list.Add(new Trader.TradeItem
		{
			m_prefab = itemDrop,
			m_stack = stack,
			m_price = price,
			m_name = "",
			m_tooltip = ""
		});
	}

	private void BuyGear(Trader.TradeItem offer, Player player)
	{
		string itemName = ZNetScene.instance.GetPrefab("Coins").GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
		Inventory inventory = player.GetInventory();
		ItemDrop prefab = offer.m_prefab;
		if (!InRange(ZNet.GetUID()) || inventory.CountItems(itemName) < offer.m_price || !inventory.CanAddItem(prefab.gameObject, offer.m_stack) || inventory.AddItem(prefab.name, offer.m_stack, prefab.m_itemData.m_quality, prefab.m_itemData.m_variant, 0L, "", inventory.ItemCheated(itemName)) == null)
		{
			player.Message(MessageHud.MessageType.Center, Host.T("Not enough coins or room in your inventory."));
			return;
		}
		inventory.RemoveItem(itemName, offer.m_price);
		player.ShowPickupMessage(prefab.m_itemData, offer.m_stack);
	}

	private void Place(Transform who)
	{
		who.position = transform.TransformPoint(post);
		who.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Facing;
	}

	private void Hold()
	{
		if (!(view == null) && view.IsValid() && view.IsOwner() && !(body == null))
		{
			ZDO zDO = view.GetZDO();
			Vector3 vec = zDO.GetVec3("itsea_rowan_anchor", body.position);
			Vector3 position = body.position;
			position.x = vec.x;
			position.z = vec.z;
			body.position = position;
			Vector3 linearVelocity = body.linearVelocity;
			body.linearVelocity = new Vector3(0f, linearVelocity.y, 0f);
			float num = Mathf.DeltaAngle(body.rotation.eulerAngles.y, zDO.GetFloat("itsea_rowan_yaw", body.rotation.eulerAngles.y));
			if (Mathf.Abs(num) > 0.01f)
			{
				body.rotation = Quaternion.AngleAxis(num, Vector3.up) * body.rotation;
			}
			Vector3 angularVelocity = body.angularVelocity;
			body.angularVelocity = new Vector3(angularVelocity.x, 0f, angularVelocity.z);
		}
	}

	private void LateUpdate()
	{
		if (man == null || view == null || !view.IsValid())
		{
			return;
		}
		Place(man.transform);
		Pose();
		DrawLine();
		Player localPlayer = Player.m_localPlayer;
		if (Time.time >= nextLine)
		{
			nextLine = Time.time + UnityEngine.Random.Range(5f, 10f);
			if (localPlayer != null && (localPlayer.transform.position - man.transform.position).sqrMagnitude <= 196f && Chat.instance != null)
			{
				Chat.instance.SetNpcText(man, Vector3.up * 2.1f, 18f, 3.2f, "", Host.T(Lines[phrase]), large: false);
				phrase = 1 - phrase;
			}
		}
		if (pending != 0L && Time.time >= deadline)
		{
			pending = 0L;
			localPlayer?.Message(MessageHud.MessageType.Center, Host.T("Rowan: the purchase was not confirmed."));
		}
		if (!view.IsOwner() || reservations.Count == 0)
		{
			return;
		}
		expired.Clear();
		foreach (KeyValuePair<long, Reservation> reservation in reservations)
		{
			if (Time.time >= reservation.Value.Expires)
			{
				expired.Add(reservation.Key);
			}
		}
		foreach (long item in expired)
		{
			Release(item, bought: false);
		}
	}

	private void DrawLine()
	{
		if (line == null || bobber == null)
		{
			return;
		}
		Vector3 vector = man.transform.position + man.transform.forward * 6f;
		float liquidLevel = Floating.GetLiquidLevel(new Vector3(vector.x, 30f, vector.z), 1f, LiquidType.Water);
		if (liquidLevel > -100f)
		{
			vector.y = liquidLevel;
		}
		bobber.position = vector;
		if (rodTop == null)
		{
			rodTop = Utils.FindChild(man.transform, "_RodTop");
		}
		line.enabled = rodTop != null;
		if (!(rodTop == null))
		{
			Vector3 position = rodTop.position;
			for (int i = 0; i < line.positionCount; i++)
			{
				float num = (float)i / ((float)line.positionCount - 1f);
				line.SetPosition(i, Vector3.Lerp(position, vector, num) - Vector3.up * (0.2f * Mathf.Sin(MathF.PI * num)));
			}
		}
	}

	private void OnDestroy()
	{
		if (man != null)
		{
			UnityEngine.Object.Destroy(man);
		}
		if (bobber != null)
		{
			UnityEngine.Object.Destroy(bobber.gameObject);
		}
		if (line != null)
		{
			UnityEngine.Object.Destroy(line.gameObject);
		}
	}

	private void Open()
	{
		if (voice != null && speech != null)
		{
			speech.Stop();
			speech.PlayOneShot(voice);
		}
		if (pending == 0L)
		{
			trader.m_items = Offers();
		}
		StoreGui.instance?.Show(trader);
	}

	private int Stock(int index)
	{
		return view.GetZDO().GetInt(StockKey(index), 3);
	}

	private static string StockKey(int index)
	{
		return "tdg_rowan_stock_" + FishIds[index];
	}

	private static bool Room(Inventory inventory, ItemDrop.ItemData fish)
	{
		if (!inventory.HaveEmptySlot())
		{
			return inventory.GetAllItems().Any((ItemDrop.ItemData item) => item.m_shared.m_name == fish.m_shared.m_name && item.m_quality == 4 && item.m_worldLevel == Game.m_worldLevel && item.m_stack < item.m_shared.m_maxStackSize);
		}
		return true;
	}

	private void Ask(Trader.TradeItem offer)
	{
		int num = trader.m_items.IndexOf(offer);
		Player localPlayer = Player.m_localPlayer;
		if (num < 0 || pending != 0L || localPlayer == null || !view.IsValid())
		{
			return;
		}
		if (num >= FishIds.Length)
		{
			BuyGear(offer, localPlayer);
			return;
		}
		if (Stock(num) <= 0)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Host.T("Rowan: this fish is sold out."));
			return;
		}
		ItemDrop component = ZNetScene.instance.GetPrefab("Coins").GetComponent<ItemDrop>();
		Inventory inventory = localPlayer.GetInventory();
		if (inventory.CountItems(component.m_itemData.m_shared.m_name) < Prices[num] || !Room(inventory, offer.m_prefab.m_itemData))
		{
			localPlayer.Message(MessageHud.MessageType.Center, Host.T("Not enough coins or room in your inventory."));
			return;
		}
		pendingFish = num;
		deadline = Time.time + 12f;
		pending = ++nextTicket;
		view.InvokeRPC("itsea_Rowan_Request", pending, num);
	}

	private bool InRange(long sender)
	{
		if (man == null)
		{
			return false;
		}
		Vector3 position;
		if (sender == ZNet.GetUID() && Player.m_localPlayer != null)
		{
			position = Player.m_localPlayer.transform.position;
		}
		else
		{
			ZNetPeer peer = ZNet.instance.GetPeer(sender);
			ZDO zDO = ((peer == null) ? null : ZDOMan.instance.GetZDO(peer.m_characterID));
			if (zDO != null)
			{
				position = zDO.GetPosition();
			}
			else
			{
				Player player = Player.GetAllPlayers().Find((Player p) =>
				{
					ZNetView component = p.GetComponent<ZNetView>();
					return component != null && component.IsValid() && component.GetZDO().GetOwner() == sender;
				});
				if (player == null)
				{
					return false;
				}
				position = player.transform.position;
			}
		}
		return (position - man.transform.position).sqrMagnitude <= 36f;
	}

	private void OnRequest(long sender, long ticket, int index)
	{
		if (view.IsOwner() && index >= 0 && index < FishIds.Length)
		{
			if (reservations.ContainsKey(sender) || !InRange(sender) || Stock(index) <= 0)
			{
				view.InvokeRPC(sender, "itsea_Rowan_Result", ticket, index, -1);
				return;
			}
			int num = Stock(index) - 1;
			view.GetZDO().Set(StockKey(index), num);
			reservations.Add(sender, new Reservation
			{
				Fish = index,
				Ticket = ticket,
				Expires = Time.time + 25f
			});
			view.InvokeRPC(sender, "itsea_Rowan_Result", ticket, index, num);
		}
	}

	private void OnResult(long sender, long ticket, int index, int remaining)
	{
		if (sender != view.GetZDO().GetOwner() || ticket != pending || pendingFish != index)
		{
			return;
		}
		pending = 0L;
		Player localPlayer = Player.m_localPlayer;
		if (remaining < 0)
		{
			localPlayer?.Message(MessageHud.MessageType.Center, Host.T("Rowan: that cannot be bought now."));
			return;
		}
		bool flag = false;
		if (localPlayer != null && InRange(ZNet.GetUID()))
		{
			Trader.TradeItem tradeItem = trader.m_items[index];
			ItemDrop.ItemData itemData = tradeItem.m_prefab.m_itemData;
			string itemName = ZNetScene.instance.GetPrefab("Coins").GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
			Inventory inventory = localPlayer.GetInventory();
			if (inventory.CountItems(itemName) >= Prices[index] && Room(inventory, itemData) && inventory.AddItem(tradeItem.m_prefab.name, 1, 4, itemData.m_variant, 0L, "", inventory.ItemCheated(itemName)) != null)
			{
				inventory.RemoveItem(itemName, Prices[index]);
				flag = true;
				if (remaining == 0)
				{
					showSoldOutUntil[index] = Time.time + 2f;
				}
				localPlayer.ShowPickupMessage(itemData, 1);
				localPlayer.Message(MessageHud.MessageType.TopLeft, Host.F("Rowan: {0} left.", remaining));
			}
		}
		view.InvokeRPC("itsea_Rowan_Finish", ticket, flag);
		if (!flag)
		{
			localPlayer?.Message(MessageHud.MessageType.Center, Host.T("Purchase cancelled: check your coins and room."));
		}
	}

	private void OnFinish(long sender, long ticket, bool bought)
	{
		if (view.IsOwner() && reservations.TryGetValue(sender, out var value) && value.Ticket == ticket)
		{
			Release(sender, bought);
		}
	}

	private void Release(long sender, bool bought)
	{
		Reservation reservation = reservations[sender];
		reservations.Remove(sender);
		if (!bought)
		{
			view.GetZDO().Set(StockKey(reservation.Fish), Mathf.Min(3, Stock(reservation.Fish) + 1));
		}
	}

	private static AudioClip ReadVoice()
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return null;
		}
		using BinaryReader binaryReader = new BinaryReader(typeof(RowanFisher).Assembly.GetManifestResourceStream("ImmersiveTrader.Dungeons.assets.rowan_morning.pcm") ?? throw new FileNotFoundException("Rowan's voice is missing", "rowan_morning.pcm"));
		if (new string(binaryReader.ReadChars(4)) != "RWA1")
		{
			throw new InvalidDataException("Rowan audio.");
		}
		int frequency = binaryReader.ReadInt32();
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		float[] array = new float[num2 * num];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (float)binaryReader.ReadInt16() / 32768f;
		}
		AudioClip audioClip = AudioClip.Create("Rowan morning", num2, num, frequency, stream: false);
		if (!audioClip.SetData(array, 0))
		{
			throw new InvalidDataException("Rowan's voice could not be prepared.");
		}
		return audioClip;
	}

	private static RowanFisher For(Trader trader)
	{
		RowanMan rowanMan = ((trader == null) ? null : trader.GetComponent<RowanMan>());
		if (!(rowanMan == null))
		{
			return rowanMan.Raft;
		}
		return null;
	}
}
