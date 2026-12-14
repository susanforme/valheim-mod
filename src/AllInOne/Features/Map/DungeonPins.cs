// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class DungeonPins
{
	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static float _next;

	private static ZNetScene _scene;

	internal static void Poll()
	{
		if (_scene != ZNetScene.instance)
		{
			_scene = ZNetScene.instance;
			_next = 0f;
		}
		if (AllInOnePlugin.AutoPinDungeons == null || !AllInOnePlugin.AutoPinDungeons.Value || _scene == null || ZoneSystem.instance == null || Minimap.instance == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || Character.InInterior(localPlayer.transform.position) || Time.time < _next || !_scene.IsAreaReady(localPlayer.transform.position))
		{
			return;
		}
		_next = Time.time + 2f;
		float num = Mathf.Clamp(AllInOnePlugin.AutoPinRadius.Value, 10f, 40f);
		Vector3 position = localPlayer.transform.position;
		foreach (KeyValuePair<ZDO, ZNetView> item in Instances(_scene))
		{
			if (item.Key == null || item.Value == null)
			{
				continue;
			}
			Vector3 position2 = item.Value.transform.position;
			if (Character.InInterior(position2) || (position2 - position).sqrMagnitude > num * num)
			{
				continue;
			}
			LocationProxy component = item.Value.GetComponent<LocationProxy>();
			if (component == null)
			{
				continue;
			}
			int num2 = item.Key.GetInt(ZDOVars.s_location);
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
	}
}
