// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class MassHarvest
{
	private const int MaxPerPress = 200;

	private static readonly Collider[] Hits = new Collider[2048];

	private static bool _busy;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.MassHarvest != null)
			{
				return AllInOnePlugin.MassHarvest.Value;
			}
			return false;
		}
	}

	internal static void After(Pickable source, Humanoid who, bool repeat, bool alt)
	{
		if (_busy || repeat || !alt || !Enabled || source == null)
		{
			return;
		}
		Player player = who as Player;
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		float radius = ((AllInOnePlugin.MassHarvestRadius != null) ? Mathf.Clamp(AllInOnePlugin.MassHarvestRadius.Value, 2f, 20f) : 8f);
		string prefabName = Utils.GetPrefabName(source.gameObject);
		HashSet<Pickable> hashSet = new HashSet<Pickable> { source };
		int num = Physics.OverlapSphereNonAlloc(source.transform.position, radius, Hits, -1, QueryTriggerInteraction.Collide);
		int num2 = 0;
		_busy = true;
		try
		{
			for (int i = 0; i < num; i++)
			{
				if (num2 >= 200)
				{
					break;
				}
				Pickable pickable = ((Hits[i] != null) ? Hits[i].GetComponentInParent<Pickable>() : null);
				if (!(pickable == null) && hashSet.Add(pickable) && !pickable.GetPicked() && !(Utils.GetPrefabName(pickable.gameObject) != prefabName))
				{
					pickable.Interact(player, repeat: false, alt: false);
					num2++;
				}
			}
		}
		finally
		{
			_busy = false;
		}
	}
}

[HarmonyPatch(typeof(Pickable), "Interact")]
internal static class Patch_Pickable_Interact_Mass
{
	private static void Postfix(Pickable __instance, Humanoid character, bool repeat, bool alt)
	{
		MassHarvest.After(__instance, character, repeat, alt);
	}
}

internal static class CropReplant
{
	private sealed class Pending
	{
		internal Pickable Source;

		internal Vector3 Pos;

		internal Quaternion Rot;

		internal Piece Piece;

		internal float Until;
	}

	private const float WaitForPick = 3f;

	private static readonly List<Pending> Queue = new List<Pending>();

	private static readonly Collider[] Hits = new Collider[16];

	private static Dictionary<string, Piece> _map;

	private static ObjectDB _mapDb;

	private static int _mask;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.ReplantCrops != null)
			{
				return AllInOnePlugin.ReplantCrops.Value;
			}
			return false;
		}
	}

	internal static Piece PieceFor(Pickable p)
	{
		if (p == null || ObjectDB.instance == null)
		{
			return null;
		}
		if (_map == null || _mapDb != ObjectDB.instance)
		{
			Build();
		}
		if (!_map.TryGetValue(Utils.GetPrefabName(p.gameObject), out var value))
		{
			return null;
		}
		return value;
	}

	private static void Build()
	{
		_map = new Dictionary<string, Piece>();
		_mapDb = ObjectDB.instance;
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			PieceTable pieceTable = ((component != null) ? component.m_itemData.m_shared.m_buildPieces : null);
			if (pieceTable == null || pieceTable.m_pieces == null)
			{
				continue;
			}
			foreach (GameObject piece in pieceTable.m_pieces)
			{
				if (piece == null)
				{
					continue;
				}
				Plant component2 = piece.GetComponent<Plant>();
				Piece component3 = piece.GetComponent<Piece>();
				if (component2 == null || component3 == null || component2.m_grownPrefabs == null)
				{
					continue;
				}
				GameObject[] grownPrefabs = component2.m_grownPrefabs;
				foreach (GameObject gameObject in grownPrefabs)
				{
					if (!(gameObject == null))
					{
						Pickable component4 = gameObject.GetComponent<Pickable>();
						if (!(component4 == null) && !(component4.m_respawnTimeMinutes > 0f) && !(component4.m_hideWhenPicked != null) && !_map.ContainsKey(gameObject.name))
						{
							_map[gameObject.name] = component3;
						}
					}
				}
			}
		}
	}

	internal static void Add(Pickable source, Piece piece)
	{
		for (int i = 0; i < Queue.Count; i++)
		{
			if (Queue[i].Source == source)
			{
				return;
			}
		}
		Transform transform = source.transform;
		Queue.Add(new Pending
		{
			Source = source,
			Pos = transform.position,
			Rot = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0f),
			Piece = piece,
			Until = Time.time + 3f
		});
	}

	internal static void Poll()
	{
		if (Queue.Count == 0)
		{
			return;
		}
		for (int num = Queue.Count - 1; num >= 0; num--)
		{
			Pending pending = Queue[num];
			if (pending.Source != null)
			{
				if (Time.time > pending.Until)
				{
					Queue.RemoveAt(num);
				}
			}
			else
			{
				Queue.RemoveAt(num);
				Replant(pending);
			}
		}
	}

	private static void Replant(Pending q)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead() && !(q.Piece == null) && !(ZoneSystem.instance == null) && !(Vector3.Distance(localPlayer.transform.position, q.Pos) > 20f) && HasTool(localPlayer, q.Piece) && !Occupied(q.Pos) && (!NeedsCultivated(q.Piece) || IsCultivated(q.Pos)) && (localPlayer.NoCostCheat() || localPlayer.HaveRequirements(q.Piece, Player.RequirementMode.CanBuild)))
		{
			bool cheated = (localPlayer.GetInventory().ItemCheated(q.Piece.m_resources) || localPlayer.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
			localPlayer.PlacePiece(q.Piece, q.Pos, q.Rot, doAttack: false, cheated);
			if (!ZoneSystem.instance.GetGlobalKey(q.Piece.FreeBuildKey()))
			{
				localPlayer.ConsumeResources(q.Piece.m_resources, 0);
			}
		}
	}

	private static bool HasTool(Player player, Piece piece)
	{
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return false;
		}
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			PieceTable buildPieces = allItem.m_shared.m_buildPieces;
			if (buildPieces != null && buildPieces.m_pieces != null && buildPieces.m_pieces.Contains(piece.gameObject))
			{
				return true;
			}
		}
		return false;
	}

	private static bool NeedsCultivated(Piece piece)
	{
		if (piece.m_cultivatedGroundOnly)
		{
			return true;
		}
		Plant component = piece.GetComponent<Plant>();
		if (component != null)
		{
			return component.m_needCultivatedGround;
		}
		return false;
	}

	private static bool IsCultivated(Vector3 pos)
	{
		Heightmap heightmap = Heightmap.FindHeightmap(pos);
		if (heightmap != null)
		{
			return heightmap.IsCultivated(pos);
		}
		return false;
	}

	private static bool Occupied(Vector3 pos)
	{
		if (_mask == 0)
		{
			_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");
		}
		int num = Physics.OverlapSphereNonAlloc(pos, 0.1f, Hits, _mask);
		for (int i = 0; i < num; i++)
		{
			if (Hits[i] != null && Hits[i].GetComponentInParent<Plant>() != null)
			{
				return true;
			}
		}
		return false;
	}
}

[HarmonyPatch(typeof(Pickable), "Interact")]
internal static class Patch_Pickable_Interact_Replant
{
	private static void Prefix(Pickable __instance, Humanoid character, out Piece __state)
	{
		__state = null;
		if (CropReplant.Enabled && !(__instance == null) && !(character == null) && !(character != Player.m_localPlayer) && !__instance.GetPicked())
		{
			__state = CropReplant.PieceFor(__instance);
		}
	}

	private static void Postfix(Pickable __instance, Piece __state)
	{
		if (__state != null)
		{
			CropReplant.Add(__instance, __state);
		}
	}
}
