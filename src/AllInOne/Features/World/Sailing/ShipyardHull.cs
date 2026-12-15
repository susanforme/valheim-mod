using System.Collections.Generic;

namespace AllInOne.Sailing;

// Balrond Shipyard 1.8.5 renames KnarrBal and SnekkeShip_bal before registration.
// Use the registered ZDO prefab IDs on both peers, including unloaded ships.
internal sealed class ShipyardHull
{
	internal const string PluginGuid = "balrond.astafaraios.BalrondShipyard";
	private static Dictionary<int, ShipyardHull> hulls;
	internal static bool Enabled => hulls != null;

	private enum Model { Knarr, Snekke, Holk }
	private readonly Model model;
	internal bool HighSides => model == Model.Holk;

	private ShipyardHull(Model model) => this.model = model;

	internal static void Initialize(bool installed)
	{
		hulls = installed ? new Dictionary<int, ShipyardHull>
		{
			["Knarr".GetStableHashCode()] = new(Model.Knarr),
			["Snekke".GetStableHashCode()] = new(Model.Snekke),
			["Holk".GetStableHashCode()] = new(Model.Holk)
		} : null;
	}

	internal static ShipyardHull Find(int prefab) =>
		hulls != null && hulls.TryGetValue(prefab, out var hull) ? hull : null;

	// Only the factory benches may opt into rowing with the ordinary chair animation.
	// Keep the original animation and chair index for the server's pose check.
	internal bool Allows(bool inShip, bool active, string seat, string animation)
	{
		if (!active) return false;
		if (inShip) return true;
		if (animation != "attach_chair") return false;
		return model switch
		{
			Model.Knarr => seat is "sit_box_back" or "sit_box_fl" or "sit_box_fl (1)" or "sit_box_fl (2)" or "sit_box_fr",
			Model.Snekke => seat == "sit_box_back",
			_ => false
		};
	}
}
