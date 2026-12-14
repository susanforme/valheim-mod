// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PlantEverything
{
	private sealed class Entry
	{
		internal string Prefab;

		internal int Cost;

		internal int Hash;

		internal Entry(string prefab, int cost)
		{
			Prefab = prefab;
			Cost = cost;
			Hash = prefab.GetStableHashCode();
		}
	}

	private static readonly Entry[] Entries = new Entry[10]
	{
		new Entry("RaspberryBush", 5),
		new Entry("BlueberryBush", 5),
		new Entry("CloudberryBush", 5),
		new Entry("Pickable_Mushroom", 3),
		new Entry("Pickable_Mushroom_yellow", 3),
		new Entry("Pickable_Mushroom_blue", 3),
		new Entry("Pickable_SmokePuff", 3),
		new Entry("Pickable_Fiddlehead", 3),
		new Entry("Pickable_Thistle", 3),
		new Entry("Pickable_Dandelion", 3)
	};

	private static readonly List<GameObject> Added = new List<GameObject>();

	private static PieceTable _table;

	private static bool _applied;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.PlantEverything != null)
			{
				return AllInOnePlugin.PlantEverything.Value;
			}
			return false;
		}
	}

	internal static bool IsListed(GameObject go)
	{
		if (go == null)
		{
			return false;
		}
		string prefabName = Utils.GetPrefabName(go);
		for (int i = 0; i < Entries.Length; i++)
		{
			if (Entries[i].Prefab == prefabName)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsPlantedZdo(ZDO zdo)
	{
		if (zdo == null || !zdo.IsValid())
		{
			return false;
		}
		int prefab = zdo.GetPrefab();
		for (int i = 0; i < Entries.Length; i++)
		{
			if (prefab == Entries[i].Hash)
			{
				return zdo.GetLong(ZDOVars.s_creator, 0L) != 0;
			}
		}
		return false;
	}

	internal static Piece RemovalPiece(Pickable pickable)
	{
		if (pickable == null)
		{
			return null;
		}
		Piece component = pickable.GetComponent<Piece>();
		if (component != null)
		{
			return component;
		}
		string prefabName = Utils.GetPrefabName(pickable.gameObject);
		for (int i = 0; i < Entries.Length; i++)
		{
			if (Entries[i].Prefab == prefabName && Prepare(pickable.gameObject, Entries[i].Cost))
			{
				return pickable.GetComponent<Piece>();
			}
		}
		return null;
	}

	internal static void Poll()
	{
		if (ObjectDB.instance == null || ZNetScene.instance == null)
		{
			_applied = false;
			_table = null;
			Added.Clear();
		}
		else if (!(Player.m_localPlayer == null))
		{
			if (Enabled && !_applied)
			{
				Apply();
			}
			else if (!Enabled && _applied)
			{
				Remove();
			}
		}
	}

	private static PieceTable Table()
	{
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("Cultivator");
		if (itemPrefab == null)
		{
			return null;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			return null;
		}
		return component.m_itemData.m_shared.m_buildPieces;
	}

	private static void Apply()
	{
		_table = Table();
		if (_table == null)
		{
			return;
		}
		_applied = true;
		for (int i = 0; i < Entries.Length; i++)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(Entries[i].Prefab);
			if (!(prefab == null) && !_table.m_pieces.Contains(prefab) && Prepare(prefab, Entries[i].Cost))
			{
				_table.m_pieces.Add(prefab);
				Added.Add(prefab);
			}
		}
		AllInOnePlugin.Log.LogInfo("Plant everything: " + Added.Count + " plants added to the cultivator");
	}

	private static void Remove()
	{
		_applied = false;
		if (_table != null)
		{
			for (int i = 0; i < Added.Count; i++)
			{
				_table.m_pieces.Remove(Added[i]);
			}
		}
		Added.Clear();
	}

	private static bool Prepare(GameObject prefab, int cost)
	{
		Pickable component = prefab.GetComponent<Pickable>();
		if (component == null || component.m_itemPrefab == null)
		{
			return false;
		}
		ItemDrop component2 = component.m_itemPrefab.GetComponent<ItemDrop>();
		if (component2 == null)
		{
			return false;
		}
		Piece component3 = prefab.GetComponent<Piece>();
		if (component3 == null)
		{
			component3 = prefab.AddComponent<Piece>();
			string text = ((Localization.instance != null) ? Localization.instance.Localize(component2.m_itemData.m_shared.m_name) : component2.m_itemData.m_shared.m_name);
			component3.m_name = Loc.F("plant_piece_name", "{0} plant", text);
			component3.m_description = Loc.T("plant_piece_desc", "Grows back after you pick it.");
			component3.m_icon = component2.m_itemData.GetIcon();
			component3.m_category = Piece.PieceCategory.Misc;
			component3.m_groundOnly = true;
			component3.m_noInWater = true;
			component3.m_canBeRemoved = true;
			component3.m_resources = new Piece.Requirement[1]
			{
				new Piece.Requirement
				{
					m_resItem = component2,
					m_amount = cost,
					m_recover = false
				}
			};
		}
		return true;
	}
}

[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
internal static class Patch_Player_SetupPlacementGhost_Plants
{
	private static readonly AccessTools.FieldRef<Player, GameObject> _ghost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

	private static void Postfix(Player __instance)
	{
		GameObject gameObject = _ghost(__instance);
		if (gameObject == null || !PlantEverything.IsListed(gameObject) || gameObject.GetComponent<Pickable>() == null || gameObject.GetComponent<Piece>() == null)
		{
			return;
		}
		bool flag = false;
		Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!componentsInChildren[i].isTrigger && componentsInChildren[i].enabled)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			return;
		}
		for (int j = 0; j < componentsInChildren.Length; j++)
		{
			if (!componentsInChildren[j].isTrigger)
			{
				componentsInChildren[j].enabled = true;
			}
		}
	}
}
