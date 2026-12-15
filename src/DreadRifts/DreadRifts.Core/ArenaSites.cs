using System;
using System.Linq;

namespace DreadRifts.Core;

public static class ArenaSites
{
	public static ArenaSite Current(RunState run)
	{
		return run.ArenaSites.FirstOrDefault((ArenaSite x) => x.Stage == run.Stage);
	}

	public static void Reserve(RunState run, ArenaSite site)
	{
		Expedition.Require(site != null && site.Stage == run.Stage && site.LayoutVersion == 1 && site.Id.Length > 0, "⟦dr_error_031⟧");
		Expedition.Require(site.Origin != null && Valid(site.Origin.X) && Valid(site.Origin.Y) && Valid(site.Origin.Z), "⟦dr_error_032⟧");
		Expedition.Require(Current(run) == null, "⟦dr_error_033⟧");
		run.ArenaSites.Add(site);
	}

	public static void SetReady(RunState run, ArenaSite site)
	{
		Expedition.Require(site != null && Current(run) == site, "⟦dr_error_034⟧");
		Expedition.Require(site.Floors.Count >= 20 && site.Services.Count == 4, "⟦dr_error_035⟧");
		Expedition.Require(site.Floors.Concat(site.Services).Concat(new Position[2] { site.Checkpoint, site.Altar }).All((Position p) => p != null && Valid(p.X) && Valid(p.Y) && Valid(p.Z) && (p.X - site.Origin.X) * (p.X - site.Origin.X) + (p.Z - site.Origin.Z) * (p.Z - site.Origin.Z) <= 900f && Math.Abs(p.Y - site.Origin.Y) < 15f), "⟦dr_error_036⟧");
		site.Ready = true;
		run.ArenaStatus = "";
	}

	public static void ApplyPreparedCheckpoint(RunState run)
	{
		ArenaSite arenaSite = Current(run);
		Expedition.Require(arenaSite?.Ready ?? false, "⟦dr_error_037⟧");
		if (!Expedition.IsCombat(run))
		{
			Expedition.SetCheckpoint(run, arenaSite.Id, arenaSite.Checkpoint);
			return;
		}
		Expedition.Require(!run.HasCheckpoint, "⟦dr_error_038⟧");
		run.ArenaId = arenaSite.Id;
		run.Checkpoint = arenaSite.Checkpoint.Copy();
		run.HasCheckpoint = true;
	}

	private static bool Valid(float value)
	{
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}
}
