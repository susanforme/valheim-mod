using System.Collections.Generic;

namespace AllInOne.Sailing;

// Balrond Shipyard 1.8.5 renames KnarrBal and SnekkeShip_bal before registration.
// Use the registered ZDO prefab IDs on both peers, including unloaded ships.
internal sealed class ShipyardHull
{
	internal const string PluginGuid = "balrond.astafaraios.BalrondShipyard";
	private static Dictionary<int, ShipyardHull> hulls;
	internal static bool Enabled => hulls != null;

	internal readonly (string Image, float Width, float Length, float Offset) Shape;
	private enum Model { Knarr, Snekke, Holk }
	private readonly Model model;
	internal bool HighSides => model == Model.Holk;

	private ShipyardHull(Model model, string image, float width, float length)
	{
		this.model = model;
		Shape = (image, width, length, 0);
	}

	internal static void Initialize(bool installed)
	{
		// Float collider dimensions in ship space, including the child transform scale.
		hulls = installed ? new Dictionary<int, ShipyardHull>
		{
			["Knarr".GetStableHashCode()] = new(Model.Knarr, "ship_karve", 4.4f, 9f),
			["Snekke".GetStableHashCode()] = new(Model.Snekke, "ship_longship", 4.4f, 15.75f),
			["Holk".GetStableHashCode()] = new(Model.Holk, "ship_drakkar", 10f, 24f)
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
