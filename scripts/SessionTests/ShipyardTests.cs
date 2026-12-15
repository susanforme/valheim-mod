using System;
using AllInOne.Sailing;

internal static class ShipyardTests
{
	internal static int GetStableHashCode(this string name) => StringComparer.Ordinal.GetHashCode(name);

	internal static void Run()
	{
		static ShipyardHull Hull(string name) => ShipyardHull.Find(name.GetStableHashCode());
		ShipyardHull.Initialize(false);
		if (ShipyardHull.Enabled || Hull("Knarr") != null) throw new Exception("Shipyard enabled without plugin.");
		ShipyardHull.Initialize(true);
		foreach (string other in new[] { "Raft", "Karve", "VikingShip", "VikingShip_Ashlands", "KnarrBal", "SnekkeShip_bal", "Custom" })
			if (Hull(other) != null) throw new Exception("Unexpected Shipyard override for " + other);

		var knarr = Hull("Knarr");
		var snekke = Hull("Snekke");
		var holk = Hull("Holk");
		foreach (string seat in new[] { "sit_box_back", "sit_box_fl", "sit_box_fl (1)", "sit_box_fl (2)", "sit_box_fr" })
		{
			if (!knarr.Allows(false, true, seat, "attach_chair") ||
				snekke.Allows(false, true, seat, "attach_chair") != (seat == "sit_box_back") ||
				holk.Allows(false, true, seat, "attach_chair"))
				throw new Exception("Wrong ordinary seat policy for " + seat);
		}
		if (knarr.Allows(false, true, "chair", "attach_chair") || knarr.Allows(false, true, "sit_box_fr", "attach_mast") ||
			holk.Allows(true, false, "sit_box (4)", "attach_chair") || !holk.Allows(true, true, "sit_box (7)", "attach_sitship") ||
			!snekke.Allows(true, true, "sit_box_back2", "attach_sitship"))
			throw new Exception("Wrong Shipyard chair or animation.");
		if (knarr.HighSides || snekke.HighSides || !holk.HighSides || snekke.Shape.Length != 15.75f || knarr.Shape.Width != 4.4f)
			throw new Exception("Wrong Shipyard oar pose or hull dimensions.");
		ShipyardHull.Initialize(false);
		if (ShipyardHull.Enabled || Hull("Holk") != null) throw new Exception("Shipyard state retained after shutdown.");
		Console.WriteLine("Optional Shipyard hull and rowing seat checks passed.");
	}
}
