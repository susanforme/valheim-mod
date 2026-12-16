using UnityEngine;

namespace AllInOne.Terrain.Water;

internal static partial class WaterSystem
{
	private static Terminal.ConsoleCommand command;

	internal static void RegisterCommand()
	{
		string description = Loc.T("drypits.command");
		if (command == null)
			command = new Terminal.ConsoleCommand("drypits", description, (Terminal.ConsoleEvent)Describe);
		else command.Description = description;
	}

	private static string Yes(bool value) => value ? Loc.T("drypits.yes") : Loc.T("drypits.no");

	private static void Describe(Terminal.ConsoleEventArgs args)
	{
		void Print(string text)
		{
			args.Context?.AddString(text);
			if (Logging) AllInOnePlugin.Log.LogInfo(text);
		}

		int custom = 0;
		foreach (var page in Grid.Pages) if (page.Custom) custom++;
		Print(Loc.T("drypits.summary", Yes(enabled.Value), Yes(WorldAllowed()), bindings.Count, custom, records.Count,
			fillSpeed.Value, Grid.SimulatedSamples, Yes(Active && fillSpeed.Value > 0 && !Grid.Sleeping)));
		Print(Loc.T("drypits.rooms", DungeonVolumes.Count, DungeonVolumes.WaterZones.Count));
		if (!Player.m_localPlayer || !ZoneSystem.instance)
		{
			Print(Loc.T("drypits.noPlayer"));
			return;
		}

		var position = Player.m_localPlayer.transform.position;
		bool interior = Active && DungeonVolumes.Contains(position, .3f);
		if (interior) Print(Loc.T("drypits.interior"));
		var zone = ZoneSystem.GetZone(position);
		var p = Grid.Page(zone.x, zone.y);
		if (p == null || !bindings.TryGetValue(FloodGrid.Key(zone.x, zone.y), out var binding))
		{
			Print(Loc.T("drypits.missing", zone.x, zone.y));
			return;
		}

		string owner = !binding.Record ? Loc.T("drypits.none") :
			binding.Record.Owned ? Loc.T("drypits.local") : Loc.T("drypits.remote");
		Print(Loc.T("drypits.zone", zone.x, zone.y, Yes(p.Custom), Yes(p.Authority), owner,
			Yes(binding.View?.Shown == true), binding.View?.TriangleCount ?? 0));

		int reclaimed = 0, sea = 0, wet = 0, dry = 0;
		float volume = 0;
		for (int i = 0; i < FloodPage.Count; i++)
		{
			if (p.Reclaimed[i]) reclaimed++;
			if (p.IsSource(i) && p.Ground[i] < 0) sea++;
			if (!p.IsNode(i)) continue;
			if (p.Depth[i] > .005f) wet++; else dry++;
			if (FloodPage.IsHome(i)) volume += p.Depth[i];
		}
		Print(Loc.T("drypits.samples", sea, dry, wet, reclaimed, volume));

		float ocean = ZoneSystem.instance.m_waterLevel;
		int x = Mathf.Clamp(Mathf.RoundToInt(position.x - p.OriginX), 0, 64);
		int z = Mathf.Clamp(Mathf.RoundToInt(position.z - p.OriginZ), 0, 64);
		int sample = z * FloodPage.Size + x;
		Print(Loc.T("drypits.sample", p.OriginX + x, p.OriginZ + z, Kind(p, sample), ocean + p.Ground[sample],
			ocean + p.Original[sample], p.IsNode(sample) ? p.Depth[sample] : 0f));
		string result = Loc.T("drypits.vanilla");
		if (interior) result = Loc.T("drypits.dry");
		else if (QueryActive && Grid.Query(position.x, position.z, out bool submerged, out float height))
			result = submerged ? Loc.T("drypits.level", ocean + height) : Loc.T("drypits.dry");
		Print(Loc.T("drypits.player", position.y, result, Floating.GetLiquidLevel(position)));
	}

	private static string Kind(FloodPage p, int i)
	{
		if (p.IsSource(i)) return p.Ground[i] < 0 ? Loc.T("drypits.ocean") : Loc.T("drypits.raised");
		if (p.IsNode(i)) return p.Depth[i] > .005f ? Loc.T("drypits.flooded") : Loc.T("drypits.pit");
		return p.Reclaimed[i] ? Loc.T("drypits.reclaimed") : Loc.T("drypits.land");
	}
}
