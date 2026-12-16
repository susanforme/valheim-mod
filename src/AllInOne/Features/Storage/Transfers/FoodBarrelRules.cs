using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace AllInOne.MultiUser;

// Snapshot transactions do not call Inventory.AddItem. Consult the same
// live allowlist as OdinsFoodBarrels, including its configurable containers.
internal static class FoodBarrelRules
{
	private delegate bool Lookup(string name, out HashSet<string> allowed);
	private static Lookup lookup;
	private static Dictionary<string, (ConfigEntry<int> Width, ConfigEntry<int> Height)> sizes;
	private static Action unsubscribe;
	private static bool initialized;

	// Run after all plugins' Awake methods. OdinsFoodBarrels 1.4.2 builds these
	// sets only once, before ServerSync applies or restores its config entries.
	internal static void Initialize()
	{
		if (initialized) return;
		initialized = true;
		if (!Chainloader.PluginInfos.TryGetValue("gravebear.odinsfoodbarrels", out var plugin)) return;
		var type = plugin.Instance?.GetType().Assembly.GetType("OdinsFoodBarrels.RestrictContainers");
		var method = type?.GetMethod("IsRestrictedContainer", BindingFlags.Static | BindingFlags.Public,
			null, new[] { typeof(string), typeof(HashSet<string>).MakeByRefType() }, null);
		if (method == null) return;
		lookup = Delegate.CreateDelegate(typeof(Lookup), method, false) as Lookup;
		if (lookup == null) return;
		sizes = type.Assembly.GetType("OdinsFoodBarrels.ContainerSizeMan")?
			.GetField("_sizedContainers", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
			as Dictionary<string, (ConfigEntry<int>, ConfigEntry<int>)>;
		Bind("$OH_Seedbag", "OdinsSeedBag");
		Bind("$OH_Meat_Freezer", "OdinsMeatFreezer");
		Bind("$OH_Spice_Shelf", "OdinsSpiceShelf");

		void Bind(string name, string section)
		{
			if (!plugin.Instance.Config.TryGetEntry(section, "Allowed Items", out ConfigEntry<string> entry)) return;
			void Refresh(object sender, EventArgs args)
			{
				if (!lookup(name, out var allowed) || allowed == null) return;
				allowed.Clear();
				foreach (string value in (entry.Value ?? "").Split(','))
				{
					string prefab = value.Trim();
					if (prefab.Length > 0) allowed.Add(prefab);
				}
			}
			Refresh(null, EventArgs.Empty);
			entry.SettingChanged += Refresh;
			unsubscribe += () => entry.SettingChanged -= Refresh;
		}
	}

	// ContainerSizeMan changes instances at Awake, not the prefab read by
	// headless warehouse operations. Keep the synced entries, not their values.
	internal static void ApplySize(string prefab, ref int width, ref int height)
	{
		if (sizes == null || !sizes.TryGetValue(prefab, out var size)) return;
		width = Math.Max(1, size.Width.Value);
		height = Math.Max(1, size.Height.Value);
	}

	internal static void Shutdown()
	{
		unsubscribe?.Invoke();
		unsubscribe = null;
		lookup = null;
		sizes = null;
		initialized = false;
	}

	internal static bool Allows(string name, ItemDrop.ItemData item)
	{
		if (item == null || name == null || !name.StartsWith("$OH_", StringComparison.Ordinal)) return true;
		Initialize();
		if (lookup == null) return !Chainloader.PluginInfos.ContainsKey("gravebear.odinsfoodbarrels");
		return !lookup(name, out var allowed) ||
			(item.m_dropPrefab && allowed != null && allowed.Contains(item.m_dropPrefab.name));
	}
}
