using System;
using BepInEx.Configuration;
using TeleportCreatures;
using UnityEngine;
using YamlDotNet.Serialization;

namespace AllInOne.Vehicles;

// Gameplay limits are synchronized. A player's choices can only further restrict them.
internal sealed class VehicleSettings<TServer, TPlayer, TPolicy>
	where TServer : class, new() where TPlayer : class, new()
{
	internal readonly TransportDocument<TServer> Server;
	internal readonly TransportDocument<TPlayer> Player;
	internal readonly ConfigEntry<KeyboardShortcut> Shortcut;
	internal readonly ConfigEntry<bool> Diagnostics;
	private readonly ConfigEntry<bool> enabled;
	private readonly TransportAdmin<TServer> admin;
	private readonly Func<TServer, TPlayer, TPolicy> combine;
	private readonly Action cancel;
	private bool active;
	internal TPolicy Policy { get; private set; }
	internal bool ServerEnabled => Settings.Ready && enabled.Value && Server.Valid;
	internal bool Enabled => ServerEnabled && Player.Valid;

	internal VehicleSettings(string kind, string label, KeyCode key, string channel, string hint,
		Action<TServer> validateServer, Action<TPlayer> validatePlayer,
		Func<TServer, TPlayer, TPolicy> combine, Action cancel)
	{
		this.combine = combine;
		this.cancel = cancel;
		string section = "Transport - " + kind, module = kind.ToLowerInvariant(), group = Loc.T("vehicle.group", label);
		enabled = Settings.Module(section, "Enable Mod", true, group, Loc.T("vehicle.enabled", group), Loc.T("config.VehicleSettings.Enable_Mod.help"));
		Shortcut = Settings.Module(section, "Hotkey", new KeyboardShortcut(key, KeyCode.LeftShift), group, Loc.T("vehicle.shortcut", label), hint, true);
		Diagnostics = Settings.Module(section, "Diagnostics", false, group, Loc.T("VehicleSettings.Diagnostics"), Loc.T("config.VehicleSettings.Diagnostics.help"), true);
		var serializer = new SerializerBuilder().DisableAliases().Build();
		var parser = new DeserializerBuilder().Build();
		Server = new TransportDocument<TServer>("server", serializer.Serialize(new TServer()), parser.Deserialize<TServer>, validateServer, false, module, "Teleport" + kind);
		Player = new TransportDocument<TPlayer>("player", serializer.Serialize(new TPlayer()), parser.Deserialize<TPlayer>, validatePlayer, true, module, "Teleport" + kind);
		admin = new TransportAdmin<TServer>(Server, enabled, channel, module, section, group);
		Policy = combine(Server.Current, Player.Current);
	}

	internal void Tick()
	{
		admin.Tick();
		bool changed = Server.Update();
		if (!Settings.Dedicated) changed |= Player.Update();
		if (changed) Policy = combine(Server.Current, Player.Current);
		if (active && (changed || !Enabled)) cancel();
		active = !Settings.Dedicated && Enabled;
	}

	internal void Reset()
	{
		if (active) cancel();
		active = false;
		admin.Reset();
		Server.Refresh();
	}
}
