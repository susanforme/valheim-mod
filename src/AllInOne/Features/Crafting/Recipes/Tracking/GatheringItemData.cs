// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal class GatheringItemData
{
	public string ItemName;

	public Sprite Icon;

	public int TotalRequired;

	public int TotalHave;

	public bool IsComplete;

	public bool InInventory;

	public int Stamp;

	public List<PinnedResData> Alternatives;
}
