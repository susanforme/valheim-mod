// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

internal class PinnedResData
{
	public string ItemName;

	public string CachedName;

	public Sprite Icon;

	public int RequiredAmount;

	public int SingleAmount;

	public int LastKnownAmount;

	public int LastKnownInvAmount;

	public string CachedAmountString;

	public List<PinnedResData> Alternatives;
}
