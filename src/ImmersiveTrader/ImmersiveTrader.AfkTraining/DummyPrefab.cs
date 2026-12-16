using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyPrefab
{
	internal const string Name = "TD_TraderDummy";

	internal const string Vanilla = "piece_TrainingDummy";

	internal const string DisplayName = "Trader Dummy";

	private static GameObject storage;

	private static Piece piece;

	internal static GameObject Prefab
	{
		get
		{
			if (!(storage != null))
			{
				return null;
			}
			return storage.transform.Find("TD_TraderDummy")?.gameObject;
		}
	}

	internal static void Release()
	{
		if (storage != null)
		{
			Object.Destroy(storage);
		}
		storage = null;
		piece = null;
	}

	internal static void Register(ZNetScene scene)
	{
		Release();
		GameObject prefab = scene.GetPrefab("piece_TrainingDummy");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("The game's piece_TrainingDummy was not found in this game version, no trader dummies.");
			return;
		}
		storage = new GameObject("ImmersiveTrader dummy storage");
		storage.SetActive(value: false);
		storage.transform.SetParent(scene.transform, worldPositionStays: false);
		GameObject prefab2 = scene.GetPrefab("Hammer");
		PieceTable pieceTable = ((prefab2 != null) ? prefab2.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces : null);
		if (pieceTable != null)
		{
			pieceTable.m_pieces.RemoveAll((GameObject p) => p == null || p.name == "TD_TraderDummy");
		}
		GameObject gameObject = Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = "TD_TraderDummy";
		Character component = gameObject.GetComponent<Character>();
		if (component != null)
		{
			component.m_health = 1000000f;
			component.m_regenAllHPTime = 5f;
			component.m_name = "Trader Dummy";
			component.m_staggerWhenBlocked = false;
			component.m_staggerDamageFactor = 0f;
		}
		piece = gameObject.GetComponent<Piece>() ?? gameObject.AddComponent<Piece>();
		piece.m_name = "Trader Dummy";
		piece.m_description = Tr.T("A trader's training dummy. Bring your own materials, press E and your character trains on it by itself.");
		piece.m_category = Piece.PieceCategory.Misc;
		piece.m_craftingStation = null;
		piece.m_resources = new Piece.Requirement[0];
		piece.m_enabled = false;
		piece.m_canBeRemoved = true;
		gameObject.AddComponent<DummyUse>();
		Prefabs.Replace(scene, gameObject);
		Plugin.Log.LogDebug("Trader dummy registered (not buildable; 'it dummy place' for administrators).");
	}
}
