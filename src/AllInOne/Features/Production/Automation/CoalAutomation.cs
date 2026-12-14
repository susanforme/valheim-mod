using AllInOne.Stations;
using UnityEngine;

namespace AllInOne;

internal static class CoalAutomation
{
	internal static bool IsKiln(Smelter station) => station &&
		(station.m_name == "$piece_charcoalkiln" || Utils.GetPrefabName(station.gameObject) == "charcoal_kiln");

	private static bool Enabled => Settings.Ready && Settings.StationRules && DeviceRules._enableKiln.Value == Toggle.On &&
		DeviceRules._kilnAutomation.Value is Automation.Deposit or Automation.Both;

	private static float Radius => ResourceRules.ProductionRange(DeviceRules._kilnRadius.Value);

	internal static bool HandleOutput(Smelter station, ItemDrop output, int count, bool cheated)
	{
		if (!TryStoreOutput(station, output, count, cheated, out bool waiting))
			return waiting && SmelterHold.Add(station, output.gameObject.name, count, kiln: true, cheated: cheated);
		station.m_produceEffects.Create(station.transform.position, station.transform.rotation);
		return true;
	}

	internal static bool TryStoreOutput(Smelter station, ItemDrop output, int count, bool cheated, out bool waiting)
	{
		waiting = false;
		if (!Enabled || !IsKiln(station) || !output || count <= 0) return false;
		var boxes = ProductionContainers.ForKiln(station, Radius, DeviceRules._kilnIgnorePrivateAreaCheck.Value != Toggle.On);
		if (boxes.TryStore(output, count, DeviceRules._mustHave.Value == Toggle.On, cheated)) return true;
		waiting = boxes.Waiting;
		return false;
	}

	// Both sides resolve the furnace settings locally from the synchronized rules.
	private static bool FurnaceInput(Smelter station, out float radius, out bool checkWard)
	{
		radius = 0;
		checkWard = true;
		if (!Settings.Ready || !Settings.StationRules) return false;
		switch (station.m_name)
		{
			case "$piece_smelter" when DeviceRules._enableSmelter.Value == Toggle.On &&
				DeviceRules._smelterAutomation.Value is Automation.Fuel or Automation.Both:
				radius = DeviceRules._smelterRadius.Value;
				checkWard = DeviceRules._smelterIgnorePrivateAreaCheck.Value != Toggle.On;
				return true;
			case "$piece_blastfurnace" when DeviceRules._enableBlastFurnace.Value == Toggle.On &&
				DeviceRules._blastfurnaceAutomation.Value is Automation.Fuel or Automation.Both:
				radius = DeviceRules._blastfurnaceRadius.Value;
				checkWard = DeviceRules._blastfurnaceIgnorePrivateAreaCheck.Value != Toggle.On;
				return true;
			case "$cws_stone_kiln" when DeviceRules._hasOdinSteelWorks && DeviceRules._enableSteelKiln.Value == Toggle.On &&
				DeviceRules._steelKilnAutomation.Value is Automation.Fuel or Automation.Both:
				radius = DeviceRules._steelKilnRadius.Value;
				checkWard = DeviceRules._steelKilnIgnorePrivateAreaCheck.Value != Toggle.On;
				return true;
			default:
				return false;
		}
	}

	private static bool BurnsCoal(Smelter station) => station.m_maxFuel > 0 && station.m_fuelItem &&
		Utils.GetPrefabName(station.m_fuelItem.gameObject) == "Coal";

	internal static ProductionContainers SupplyFurnace(Smelter station, bool needsFuel)
	{
		if (!FurnaceInput(station, out float range, out bool checkWard)) return null;
		var sources = ProductionContainers.ForFurnace(station, ResourceRules.ProductionRange(range), checkWard,
			needsFuel && BurnsCoal(station));
		if (needsFuel && sources.TryTakeFuel(station.m_fuelItem, DeviceSupply.Reserve))
			station.m_nview.InvokeRPC("RPC_AddFuel");
		return sources;
	}

	// The chest owner has already verified the sender, station ownership and
	// sender's chest permissions. Never accept an outlet position from the peer.
	internal static bool AllowsHandoff(GameObject prefab, ZDO actor, Container box, long player)
	{
		if (!Settings.Ready || !prefab.TryGetComponent(out Smelter station) ||
			!ProductionContainers.PlayerBuilt(box) || (box.m_defaultItems?.m_drops?.Count ?? 0) != 0) return false;
		long creator = actor.GetLong(ZDOVars.s_creator);
		var point = box.transform.position;
		if (creator == 0 || !ContainerAccess.AllowsLive(box, creator) || !WorldAccess.CanChange(point, creator)) return false;
		if (creator != player && (box.m_privacy != Container.PrivacySetting.Public ||
			!WorldAccess.CanChange(actor, player))) return false;
		var origin = actor.GetPosition();
		if (!IsKiln(station))
			return BurnsCoal(station) && FurnaceInput(station, out float range, out _) &&
				WorldAccess.Within(origin, point, ResourceRules.ProductionRange(range));
		if (!Enabled) return false;
		if (WorldAccess.Within(origin, point, Radius)) return true;
		if (!station.m_outputPoint) return false;
		var outlet = origin + actor.GetRotation() * prefab.transform.InverseTransformPoint(station.m_outputPoint.position);
		return WorldAccess.Within(outlet, point, Radius);
	}
}
