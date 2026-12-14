// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Flora;

internal sealed class PieceDB : PrefabDB
{
	internal int respawnTime;

	internal bool recover;

	private Piece piece;

	internal List<Vector3> snapPoints;

	private string name;

	internal string pieceName;

	internal string pieceDescription;

	internal bool? isGrounded;

	internal bool? canBeRemoved;

	internal bool extraResource;

	internal bool hideWhenPicked;

	internal Piece Piece => piece ?? (piece = PluginUtils.CreatePiece(this));

	internal string Name
	{
		get
		{
			return name ?? key;
		}
		set
		{
			name = value;
		}
	}

	internal int ResourceCost
	{
		get
		{
			return resourceCost;
		}
		set
		{
			resourceCost = value;
			enabled = value != 0;
		}
	}
}
