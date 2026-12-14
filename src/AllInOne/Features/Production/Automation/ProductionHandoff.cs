using UnityEngine;

namespace AllInOne;

internal static partial class Production
{
	// Validate the station type on the server's own prefab. Per-device rules
	// only spend from owned boxes, so they must never authorize a transfer.
	internal static bool SupportsHandoff(GameObject prefab)
	{
		if (!Settings.Ready || !prefab) return false;
		if (prefab.TryGetComponent(out Smelter smelter))
			return Output(smelter) || smelter.m_maxOre > 0 && Input(smelter) ||
				smelter.m_maxFuel > 0 && smelter.m_fuelItem && (AutoFuelSmelters || AutoLoad && smelter.m_maxOre == 0) &&
				AutomationRules.Allows(smelter, AutomationAction.Fuel);
		if (prefab.TryGetComponent(out CookingStation cooking))
		{
			if (AllInOnePlugin.AutoCooking?.Value == false) return false;
			return cooking.m_useFuel && cooking.m_fuelItem && Fuel(cooking) ||
				!cooking.m_recordCrafter && (Output(cooking) || !cooking.m_canOvercookItems && Input(cooking));
		}
		if (prefab.TryGetComponent(out Fermenter fermenter)) return Input(fermenter) || Output(fermenter);
		if (prefab.TryGetComponent(out Fireplace fire)) return fire.m_canRefill && !fire.m_infiniteFuel && fire.m_fuelItem && Fuel(fire);
		if (prefab.TryGetComponent(out Beehive hive)) return hive.m_honeyItem && Output(hive);
		if (prefab.TryGetComponent(out SapCollector sap)) return sap.m_spawnItem && Output(sap);
		return false;

		static bool Input(Component source) => AutoLoad && AutomationRules.Allows(source, AutomationAction.Input);
		static bool Fuel(Component source) => AutoFuel && AutomationRules.Allows(source, AutomationAction.Fuel);
		static bool Output(Component source) => AutoDeposit && AutomationRules.Allows(source, AutomationAction.Output);
	}
}
