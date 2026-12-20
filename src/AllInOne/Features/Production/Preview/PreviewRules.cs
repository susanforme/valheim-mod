using AllInOne.Stations;
using UnityEngine;
using D = AllInOne.Stations.DeviceRules;

namespace AllInOne;

// A distance preview never acquires a container, asks for ownership, or reads its inventory.
// Use the same station and outlet transforms as ProductionContainers, even on non-owners.
internal static class PreviewRules
{
	internal static Component Station(Piece piece)
	{
		if (piece.TryGetComponent(out Smelter smelter)) return smelter;
		if (piece.TryGetComponent(out CookingStation cooker)) return cooker;
		if (piece.TryGetComponent(out Fireplace fire)) return fire;
		if (piece.TryGetComponent(out Fermenter fermenter)) return fermenter;
		if (piece.TryGetComponent(out Beehive hive)) return hive;
		if (piece.TryGetComponent(out SapCollector sap)) return sap;
		return WorksAutomation.Station(piece);
	}

	internal static bool Supported(Component station) => station && Radius(station, out _) > 0;

	internal static float Radius(Component station, out Transform outlet)
	{
		outlet = null;
		if (!Settings.Ready) return 0;
		if (WorksAutomation.TryRange(station, out float radius)) return radius;
		// Decorative lights share Fireplace with real fire pits. Their independent
		// auto-refuel setting does not make them production line devices.
		if (station is Fireplace fire && (Utils.GetPrefabName(fire.gameObject) is not ("fire_pit" or "bonfire" or "hearth") ||
			fire.m_infiniteFuel || !fire.m_canRefill || !fire.m_fuelItem ||
			AllInOnePlugin.InfiniteFireFuel.Value)) return 0;
		if (!Settings.StationRules) return Shared(station) ? Production.Range : 0;

		switch (station)
		{
			case Smelter s:
				if (CoalAutomation.IsKiln(s))
				{
					if (D._enableKiln.Value == Toggle.Off) return 0;
					if (D._kilnAutomation.Value != Automation.Fuel && s.m_outputPoint)
						outlet = s.m_outputPoint.transform;
					return ResourceRules.ProductionRange(D._kilnRadius.Value);
				}
				return s.m_name switch
				{
					"$piece_smelter" => Range(D._enableSmelter.Value, D._smelterRadius.Value),
					"$piece_blastfurnace" => Range(D._enableBlastFurnace.Value, D._blastfurnaceRadius.Value),
					"$piece_windmill" => Range(D._enableWindmill.Value, D._windmillRadius.Value),
					"$piece_spinningwheel" => Range(D._enableSpinningWheel.Value, D._spinningwheelRadius.Value),
					"$piece_eitrrefinery" => Range(D._enableEitrRefinery.Value, D._eitrrefineryRadius.Value),
					"$piece_bathtub" => Range(D._enableHotTub.Value, D._hotTubRadius.Value),
					"$cws_stone_kiln" when D._hasOdinSteelWorks => Range(D._enableSteelKiln.Value, D._steelKilnRadius.Value),
					"$cws_slack_tub" when D._hasOdinSteelWorks => Range(D._enableSteelSlackTub.Value, D._steelSlackTubRadius.Value),
					_ => 0
				};
			case CookingStation c:
				return c.m_name switch
				{
					"$piece_cookingstation" => Cooking(c, D._enableCookingStation.Value, D._cookingStationAutomation.Value, D._cookingStationRadius.Value),
					"$piece_cookingstation_iron" => Cooking(c, D._enableIronCookingStation.Value, D._ironCookingStationIronAutomation.Value, D._ironCookingStationIronRadius.Value),
					"$piece_oven" => Cooking(c, D._enableStoneOven.Value, D._stoneOvenAutomation.Value, D._stoneOvenRadius.Value),
					_ => 0
				};
			case Fireplace: return Range(D._enableFireplace.Value, D._fireplaceRadius.Value);
			case Fermenter: return Range(D._enableFermenter.Value, D._fermenterRadius.Value);
			case Beehive: return Range(D._enableBeehive.Value, D._beehiveRadius.Value);
			case SapCollector: return Range(D._enableSapCollector.Value, D._sapcollectorRadius.Value);
			default: return 0;
		}
	}

	private static float Range(Toggle enabled, float radius) =>
		enabled == Toggle.On ? ResourceRules.ProductionRange(radius) : 0;

	private static float Cooking(CookingStation c, Toggle enabled, Automation mode, float radius) =>
		c.m_recordCrafter && (mode == Automation.Deposit || !c.m_useFuel || !c.m_fuelItem) ? 0 : Range(enabled, radius);

	private static bool Shared(Component station)
	{
		bool output = Production.AutoDeposit && AutomationRules.Allows(station, AutomationAction.Output);
		bool input = Production.AutoLoad && AutomationRules.Allows(station, AutomationAction.Input);
		switch (station)
		{
			case Smelter s:
				return output && s.m_conversion != null && s.m_conversion.Count > 0 ||
					input && s.m_maxOre > 0 && s.m_conversion != null && s.m_conversion.Count > 0 ||
					s.m_maxFuel > 0 && s.m_fuelItem && AutomationRules.Allows(s, AutomationAction.Fuel) &&
					(Production.AutoLoad && s.m_maxOre == 0 || Production.AutoFuelSmelters && s.m_maxOre > 0);
			case CookingStation c:
				return AllInOnePlugin.AutoCooking.Value && c.m_slots != null && c.m_slots.Length > 0 &&
					(!c.m_recordCrafter && (output || input && !c.m_canOvercookItems) ||
					c.m_useFuel && c.m_fuelItem && Production.AutoFuel && AutomationRules.Allows(c, AutomationAction.Fuel));
			case Fireplace: return Production.AutoFuel && AutomationRules.Allows(station, AutomationAction.Fuel);
			case Fermenter: return input || output;
			case Beehive or SapCollector: return output;
			default: return false;
		}
	}
}
