using HarmonyLib;
using ValheimCommon.PieceManager;
using UnityEngine;

namespace Magic_Supremacy;

internal static class ServingTrayFood
{
	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	private static class ObjectDBPatch
	{
		private static void Postfix(ObjectDB __instance)
		{
			RegisterAll(__instance);
		}
	}

	private readonly struct Def
	{
		internal readonly string PrefabName;
		internal readonly string Category;
		internal Def(string prefabName, string category)
		{
			PrefabName = prefabName;
			Category = category;
		}
	}

	private static readonly Def[] Defs = new Def[16]
	{
		new Def("FoodEitrBlackForestDessert_DO", "Food"),
		new Def("FoodEitrBlackForestDrink_DO", "Food"),
		new Def("FoodEitrSwampDessert_DO", "Food"),
		new Def("FoodEitrSwampDrink_DO", "Food"),
		new Def("FoodEitrMountainDessert_DO", "Food"),
		new Def("FoodEitrMountainDrink_DO", "Food"),
		new Def("FoodEitrPlainsDessert_DO", "Food"),
		new Def("FoodEitrPlainsDrink_DO", "Food"),
		new Def("FoodEitrBlackforestCookieRiko_DO", "Food"),
		new Def("FoodEitrSwampCookieRiko_DO", "Food"),
		new Def("FoodEitrMountainCookieRiko_DO", "Food"),
		new Def("FoodEitrPlainsCookieRiko_DO", "Food"),
		new Def("FoodEitrMistlandsCookieRiko_DO", "Food"),
		new Def("FoodEitrAshlandsCookieRiko_DO", "Food"),
		new Def("FoodEitrMoonCookieRiko_DO", "Food"),
		new Def("FoodEitrSunCookieRiko_DO", "Food")
	};
	internal static void Init(Harmony harmony)
	{
		harmony.PatchAll(typeof(ObjectDBPatch));
	}

	private static void RegisterAll(ObjectDB objectDB)
	{
		if (objectDB == null)
		{
			return;
		}
		GameObject itemPrefab = objectDB.GetItemPrefab("Feaster");
		if (itemPrefab == null)
		{
			Debug.LogWarning("[Magic Supremacy:ServingTrayFood] Feaster prefab not found.");
			return;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			Debug.LogError("[Magic Supremacy:ServingTrayFood] Feaster has no ItemDrop.");
			return;
		}
		PieceTable buildPieces = component.m_itemData.m_shared.m_buildPieces;
		if (buildPieces == null)
		{
			Debug.LogError("[Magic Supremacy:ServingTrayFood] Feaster has no PieceTable.");
			return;
		}
		Def[] defs = Defs;
		foreach (Def def in defs)
		{
			RegisterFood(objectDB, buildPieces, def);
		}
	}

	private static void RegisterFood(ObjectDB objectDB, PieceTable pieceTable, Def def)
	{
		GameObject itemPrefab = objectDB.GetItemPrefab(def.PrefabName);
		if (itemPrefab == null)
		{
			Debug.LogWarning("[Magic Supremacy:ServingTrayFood] Prefab '" + def.PrefabName + "' not found in ObjectDB.");
			return;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			Debug.LogError("[Magic Supremacy:ServingTrayFood] Prefab '" + def.PrefabName + "' has no ItemDrop.");
			return;
		}
		Piece component2 = itemPrefab.GetComponent<Piece>();
		if (component2 == null)
		{
			Debug.LogError("[Magic Supremacy:ServingTrayFood] Prefab '" + def.PrefabName + "' has no Piece.");
			return;
		}
		component2.m_category = PiecePrefabManager.GetCategory(def.Category);
		component2.m_resources = new Piece.Requirement[1]
		{
			new Piece.Requirement
			{
				m_resItem = component,
				m_amount = 1,
				m_recover = true
			}
		};
		if (!pieceTable.m_pieces.Contains(itemPrefab))
		{
			pieceTable.m_pieces.Add(itemPrefab);
		}
	}
}
