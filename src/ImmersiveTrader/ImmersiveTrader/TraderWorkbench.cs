using System;
using ImmersiveTrader.Quests;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader;

internal static class TraderWorkbench
{
	internal const string Name = "IT_BlacksmithTailorTable";

	internal static Sprite? Icon;

	private static void RemoveFromHammer()
	{
		try
		{
			PieceTable pieceTable = PieceManager.Instance.GetPieceTable("Hammer");
			if (pieceTable != null)
			{
				pieceTable.m_pieces.RemoveAll((GameObject p) => p == null || p.name == "IT_BlacksmithTailorTable");
			}
			CustomPiece piece = PieceManager.Instance.GetPiece("IT_BlacksmithTailorTable");
			if (piece != null && piece.Piece != null)
			{
				piece.Piece.m_enabled = false;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The trader table could not be taken out of the hammer: " + ex.Message);
		}
	}

	internal static void Register()
	{
		PieceConfig pieceConfig = new PieceConfig
		{
			Name = "Traders bench",
			Description = "A blacksmith's and tailor's workshop table. It stands in the traders' houses.",
			PieceTable = "Hammer",
			Category = "Furniture",
			CraftingStation = "",
			Enabled = false
		};
		pieceConfig.AddRequirement("FineWood", 10);
		pieceConfig.AddRequirement("Bronze", 2);
		pieceConfig.AddRequirement("LeatherScraps", 5);
		CustomPiece customPiece = new CustomPiece("IT_BlacksmithTailorTable", "piece_table", pieceConfig);
		GameObject piecePrefab = customPiece.PiecePrefab;
		LODGroup[] componentsInChildren = piecePrefab.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Renderer[] componentsInChildren2 = piecePrefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
		Collider[] componentsInChildren3 = piecePrefab.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		GameObject gameObject = GardenVisual.PlaceModel(piecePrefab, "blacksmith_tailor_table", 1f, Vector3.zero, Vector3.zero);
		Mesh sharedMesh = gameObject.GetComponent<MeshFilter>().sharedMesh;
		gameObject.layer = LayerMask.NameToLayer("piece");
		gameObject.AddComponent<MeshCollider>().sharedMesh = sharedMesh;
		WearNTear component = piecePrefab.GetComponent<WearNTear>();
		component.m_new = null;
		component.m_worn = null;
		component.m_broken = null;
		customPiece.Piece.m_comfort = 1;
		customPiece.Piece.m_canBeRemoved = true;
		customPiece.Piece.m_craftingStation = null;
		customPiece.Piece.m_enabled = false;
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
		{
			customPiece.Piece.m_icon = RenderManager.Instance.Render(piecePrefab, RenderManager.IsometricRotation);
		}
		Icon = customPiece.Piece.m_icon;
		if (!PieceManager.Instance.AddPiece(customPiece))
		{
			throw new InvalidOperationException("Workbench registration failed.");
		}
		PieceManager.OnPiecesRegistered += RemoveFromHammer;
		Plugin.Log.LogDebug("Registered IT_BlacksmithTailorTable (not in the hammer, only in the traders' houses), 2.4 x 1.13 x 1.74 m.");
	}
}
