// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal class PinGroupData : GroupClaimData
{
	public List<PinnedRecipeData> MemberPins = new List<PinnedRecipeData>();

	public List<PinnedResData> MergedResources = new List<PinnedResData>();

	public List<Sprite> MemberIcons = new List<Sprite>();
}
