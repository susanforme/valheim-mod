// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal class MyPinDisplayItem
{
	public string Key;

	public string DisplayName;

	public Sprite Icon;

	public int Count;

	public bool IsGroup;

	public bool IsSubItem;

	public string ParentGroupName;

	public PinGroupData GroupData;

	public List<PinnedResData> Resources;

	public PinnedRecipeData BadgePin;
}
