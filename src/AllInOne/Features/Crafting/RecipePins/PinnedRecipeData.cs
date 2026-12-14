// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal class PinnedRecipeData
{
	public Recipe RecipeRef;

	public string PinKey;

	public string RawName;

	public string CachedHeader;

	public Sprite Icon;

	public List<PinnedResData> Resources = new List<PinnedResData>();

	public bool IsDirty = true;

	public bool IsGroup;

	public PinGroupData GroupRef;

	public PinnedResData AnyOneRow;

	public string StationName;

	public Sprite StationIcon;

	public int StationLevel;

	public int StationState;
}
