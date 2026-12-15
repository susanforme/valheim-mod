// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch]
internal static class DungeonPins
{
	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static readonly HashSet<LocationProxy> Locations = new();
	private static readonly List<LocationProxy> Snapshot = new();

	[HarmonyPostfix, HarmonyPatch(typeof(LocationProxy), "Awake")]
	private static void Add(LocationProxy __instance)
	{
		if (_scene && _scene == ZNetScene.instance) Locations.Add(__instance);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(LocationProxy), "OnDestroy")]
	private static void Remove(LocationProxy __instance) => Locations.Remove(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
	private static void Reset()
	{
		Locations.Clear();
		Snapshot.Clear();
		_scene = null;
		_next = 0;
	}

	private static float _next;

	private static ZNetScene _scene;

	internal static void Poll()
	{
		if (AllInOnePlugin.AutoPinDungeons == null || !AllInOnePlugin.AutoPinDungeons.Value || !ZNetScene.instance || ZoneSystem.instance == null || Minimap.instance == null)
		{
			return;
		}
		if (_scene != ZNetScene.instance)
		{
			Reset();
			_scene = ZNetScene.instance;
			// Adopt existing proxies once when enabled mid-world.
			foreach (var view in Instances(_scene).Values)
				if (view && view.TryGetComponent<LocationProxy>(out var location)) Locations.Add(location);
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || Character.InInterior(localPlayer.transform.position) || Time.time < _next || !_scene.IsAreaReady(localPlayer.transform.position))
		{
			return;
		}
		_next = Time.time + 2f;
		float num = Mathf.Clamp(AllInOnePlugin.AutoPinRadius.Value, 10f, 40f);
		Vector3 position = localPlayer.transform.position;
		var instances = Instances(_scene);
		Snapshot.Clear();
		Snapshot.AddRange(Locations);
		foreach (var component in Snapshot)
		{
			if (!component || !component.TryGetComponent<ZNetView>(out var view) || !view.IsValid()) continue;
			var record = view.GetZDO();
			if (!instances.TryGetValue(record, out var active) || active != view) continue;
			Vector3 position2 = view.transform.position;
			if (Character.InInterior(position2) || (position2 - position).sqrMagnitude > num * num)
			{
				continue;
			}
			int num2 = record.GetInt(ZDOVars.s_location);
			ZoneSystem.ZoneLocation zoneLocation = null;
			foreach (ZoneSystem.ZoneLocation location in ZoneSystem.instance.m_locations)
			{
				if (location != null && !string.IsNullOrEmpty(location.m_prefabName) && location.m_prefabName.GetStableHashCode() == num2)
				{
					zoneLocation = location;
					break;
				}
			}
			if (zoneLocation == null || BossLocator.IsBossAltar(zoneLocation.m_prefabName))
			{
				continue;
			}
			Location componentInChildren = component.GetComponentInChildren<Location>();
			if (zoneLocation.m_interiorRadius > 0f || (componentInChildren != null && componentInChildren.m_hasInterior))
			{
				string name = BossLocator.LabelFor(zoneLocation);
				if (!MapPins.HasPin(name, position2))
				{
					Minimap.instance.AddPin(position2, Minimap.PinType.Icon2, name, save: true, isChecked: false, 0L);
				}
			}
		}
		Snapshot.Clear();
	}
}
