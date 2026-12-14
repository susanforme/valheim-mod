// TeleportCreatures 0.4.0 YAML compatibility and ConfigurationManager bridge.
using System;
using System.IO;

using System.Text;
using AllInOne;
using BepInEx.Configuration;
using UnityEngine;
using YamlDotNet.Serialization;

namespace TeleportCreatures;

// A document is validated as a whole before entering play. Server fields use
// AllInOne.Settings.Module's existing lock and session restore. Never persist remote rules.
internal sealed class TransportDocument<T> where T : class, new()
{
	private readonly string template, path, original;
	private readonly bool local;
	private readonly Func<string, T> parse;
	private readonly Action<T> validate;
	private readonly ISerializer serializer = new SerializerBuilder().DisableAliases().Build();
	private Action<T> read, write;
	private bool dirty = true, imported, reflecting;
	private DateTime stamp;
	private float nextCheck;
	private bool? lastRemote;
	internal bool Valid { get; private set; }
	internal T Current { get; private set; }

	internal TransportDocument(string suffix, string template, Func<string, T> parse, Action<T> validate, bool local,
		string module = "transport", string legacyName = "TeleportCreatures")
	{
		this.template = template;
		this.parse = parse;
		this.validate = validate;
		this.local = local;
		Current = parse(template);
		validate(Current);
		string dir = Path.GetDirectoryName(AllInOne.Settings.File.ConfigFilePath);
		path = Path.Combine(dir, "Anonymous.AllInOne." + module + "." + suffix + ".yml");
		original = Path.Combine(dir, "odinplus." + legacyName + (local ? "" : ".server") + ".yml");
	}

	internal ConfigEntry<U> Add<U>(string section, string key, string label, string help,
		Func<T, U> get, Action<T, U> set, AcceptableValueBase range = null)
	{
		string group = section == "Carts" ? Loc.T("TransportDocument.Carts") : section == "Boats" ? Loc.T("TransportDocument.Boats") : section == "Allies" ? Loc.T("TransportDocument.Allies") : section == "Enemies" ? Loc.T("TransportDocument.Enemies") : Loc.T("TransportDocument.Mounts");
		string area = local ? "Player" : "Server";
		group = (local ? Loc.T("TransportDocument.Travel_preferences") : Loc.T("TransportDocument.Travel_rules")) + group;
		if (key.StartsWith("Placement.", StringComparison.Ordinal)) group = Loc.T("transport.placement", group);
		var entry = AllInOne.Settings.Module("Transport - " + area + " " + section, key, get(Current), group,
			label, local ? Loc.T("config.TransportDocument.Transport.help") + help : help, local, range);
		entry.SettingChanged += (_, _) => { if (!reflecting) dirty = true; };
		read += doc => set(doc, entry.Value);
		write += doc => entry.Value = get(doc);
		return entry;
	}

	internal void Refresh()
	{
		dirty = true;
		Valid = false;
		nextCheck = 0;
	}

	private T FromConfig()
	{
		var candidate = new T();
		read(candidate);
		validate(candidate);
		return candidate;
	}

	private void Reflect(T candidate)
	{
		reflecting = true;
		var file = AllInOne.Settings.File;
		bool save = file.SaveOnConfigSet;
		file.SaveOnConfigSet = false;
		try { write(candidate); }
		finally
		{
			file.SaveOnConfigSet = save;
			reflecting = false;
		}
		if (save) file.Save();
	}

	private void Persist(string yaml)
	{
		string pending = path + ".new";
		File.WriteAllText(pending, yaml, new UTF8Encoding(false));
		if (File.Exists(path)) File.Replace(pending, path, null);
		else File.Move(pending, path);
		stamp = File.GetLastWriteTimeUtc(path);
	}

	internal bool CanCommit => !local && Valid && !dirty && !AllInOne.Settings.Remote &&
		File.Exists(path) && File.GetLastWriteTimeUtc(path) == stamp;

	internal T Parse(string yaml)
	{
		T candidate = parse(yaml);
		validate(candidate);
		return candidate;
	}

	internal void Commit(T candidate)
	{
		if (!CanCommit) throw new InvalidOperationException(Loc.T("TransportDocument.Rules_reloaded_Export_again"));
		validate(candidate);
		Persist(serializer.Serialize(candidate));
		Reflect(candidate);
		dirty = true;
	}

	internal bool Update()
	{
		bool remote = !local && AllInOne.Settings.Remote;
		if (remote != lastRemote)
		{
			Refresh();
			lastRemote = remote;
		}
		bool check = !remote && Time.unscaledTime >= nextCheck;
		if (!check && !dirty) return false;
		bool changed = dirty;
		dirty = false;
		try
		{
			if (check)
			{
				nextCheck = Time.unscaledTime + 2f;
				string source = !imported && !File.Exists(path) && File.Exists(original) ? original : path;
				if (File.Exists(source))
				{
					DateTime observed = File.GetLastWriteTimeUtc(source);
					if (!imported || stamp != observed)
					{
						// On first use YAML is authoritative. Later, .cfg and YAML both support live edits.
						stamp = observed;
						imported = true;
						string yaml = File.ReadAllText(source);
						T incoming = parse(yaml);
						validate(incoming);
						Reflect(incoming);
						if (source != path) Persist(yaml);
						Current = incoming;
						Valid = true;
						return true;
					}
				}
				else changed = true;
			}
			if (!changed) return false;
			T candidate = FromConfig();
			if (!remote)
			{
				string data = serializer.Serialize(candidate);
				if (!File.Exists(path) || data != serializer.Serialize(Current))
					Persist(data == serializer.Serialize(parse(template)) ? template : data);
				imported = true;
			}
			Current = candidate;
			Valid = true;
			return true;
		}
		catch (Exception ex)
		{
			// The previous validated policy remains active on a malformed hot reload.
			// An invalid first snapshot must never fall back to the single-player policy.
			TransportModule.Log.LogError(Loc.T("TransportDocument.Invalid_travel_settings", (Valid ? Loc.T("TransportDocument.Keeping_previous_settings") : Loc.T("TransportDocument.Inactive")), Path.GetFileName(path), ex.Message));
			return false;
		}
	}
}
