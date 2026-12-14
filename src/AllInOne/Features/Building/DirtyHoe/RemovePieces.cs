using Jotunn.Entities;
using UnityEngine;

namespace AllInOne.DirtyHoe;

public class RemovePieces : ConsoleCommand
{
	public override string Name => "remove_pieces";

	public override string Help => Loc.T("hoe.pieces", MainConfig.pieceRadius.Value);

	public override void Run(string[] args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		var centre = localPlayer.transform.position;
		HoeAuthority.Run(HoeAuthority.Operation.Pieces, centre, MainConfig.pieceRadius.Value, () => Clear(localPlayer, centre));
	}

	private static void Clear(Player localPlayer, Vector3 centre)
	{
		bool flag = false;
		Piece[] array = Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
		foreach (Piece piece in array)
		{
			if ((piece.IsCreator() || piece.m_category > Piece.PieceCategory.Misc) && Vector3.Distance(piece.transform.position, centre) < MainConfig.pieceRadius.Value)
			{
				flag |= !DestroyOwned(piece.GetComponent<ZNetView>());
			}
		}
		if (flag)
		{
			localPlayer.Message(MessageHud.MessageType.Center, "$msg_privatezone");
		}
	}

	internal static bool DestroyOwned(ZNetView nview)
	{
		if (nview == null || !nview.IsValid())
		{
			return true;
		}
		if (!PrivateArea.CheckAccess(nview.transform.position, 0f, flash: false))
		{
			return false;
		}
		if (!nview.IsOwner())
		{
			nview.ClaimOwnership();
		}
		if (!nview.IsValid() || !nview.IsOwner()) return false;
		nview.Destroy();
		return true;
	}
}
