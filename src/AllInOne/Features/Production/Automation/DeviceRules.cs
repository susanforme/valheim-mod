// Adapted for AllInOne from blacks7ar-LazyVikings. See Modules.md for provenance.
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using BepInEx.Configuration;



using UnityEngine;

namespace AllInOne.Stations
{

	internal static class DeviceRules
	{
		public static ConfigEntry<Toggle> _enableBeehive;

		public static ConfigEntry<float> _beehiveRadius;

		public static ConfigEntry<Toggle> _enableBlastFurnace;

		public static ConfigEntry<float> _blastfurnaceRadius;

		public static ConfigEntry<Automation> _blastfurnaceAutomation;

		public static ConfigEntry<Toggle> _blastfurnaceIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _blastfurnaceAllowAllOres;

		public static ConfigEntry<Toggle> _enableEitrRefinery;

		public static ConfigEntry<float> _eitrrefineryRadius;

		public static ConfigEntry<Automation> _eitrrefineryAutomation;

		public static ConfigEntry<Toggle> _eitrrefineryIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableKiln;

		public static ConfigEntry<float> _kilnRadius;

		public static ConfigEntry<Automation> _kilnAutomation;

		public static ConfigEntry<Toggle> _kilnIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _kilnProcessAllWoods;

		public static ConfigEntry<int> _kilnProductThreshold;

		public static ConfigEntry<Toggle> _enableSmelter;

		public static ConfigEntry<float> _smelterRadius;

		public static ConfigEntry<Automation> _smelterAutomation;

		public static ConfigEntry<Toggle> _smelterIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableSpinningWheel;

		public static ConfigEntry<float> _spinningwheelRadius;

		public static ConfigEntry<Automation> _spinningwheelAutomation;

		public static ConfigEntry<Toggle> _spinningwheelIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableWindmill;

		public static ConfigEntry<float> _windmillRadius;

		public static ConfigEntry<Automation> _windmillAutomation;

		public static ConfigEntry<Toggle> _windmillIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableSapCollector;

		public static ConfigEntry<float> _sapcollectorRadius;

		public static ConfigEntry<Toggle> _enableFermenter;

		public static ConfigEntry<float> _fermenterRadius;

		public static ConfigEntry<Automation> _fermenterAutomation;

		public static ConfigEntry<Toggle> _fermenterIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableSteelKiln;

		public static ConfigEntry<float> _steelKilnRadius;

		public static ConfigEntry<Automation> _steelKilnAutomation;

		public static ConfigEntry<Toggle> _steelKilnIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableSteelSlackTub;

		public static ConfigEntry<float> _steelSlackTubRadius;

		public static ConfigEntry<Automation> _steelSlackTubAutomation;

		public static ConfigEntry<Toggle> _steelSlackTubIgnorePrivateAreaCheck;

		internal static ConfigEntry<AllInOne.ReserveMode> _leaveOne;

		public static ConfigEntry<Toggle> _mustHave;

		public static ConfigEntry<Toggle> _enableHotTub;

		public static ConfigEntry<Toggle> _hotTubIgnorePrivateAreaCheck;

		public static ConfigEntry<float> _hotTubRadius;

		public static ConfigEntry<Toggle> _enableCookingStation;

		public static ConfigEntry<float> _cookingStationRadius;

		public static ConfigEntry<Automation> _cookingStationAutomation;

		public static ConfigEntry<Toggle> _cookingStationIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableIronCookingStation;

		public static ConfigEntry<float> _ironCookingStationIronRadius;

		public static ConfigEntry<Automation> _ironCookingStationIronAutomation;

		public static ConfigEntry<Toggle> _ironCookingStationIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableStoneOven;

		public static ConfigEntry<float> _stoneOvenRadius;

		public static ConfigEntry<Automation> _stoneOvenAutomation;

		public static ConfigEntry<Toggle> _stoneOvenIgnorePrivateAreaCheck;

		public static ConfigEntry<Toggle> _enableFireplace;

		public static ConfigEntry<Toggle> _fireplaceIgnorePrivateCheck;

		public static ConfigEntry<float> _fireplaceRadius;

		public static bool _hasOdinSteelWorks;

		internal static void Bind()
		{
			_leaveOne = AllInOne.Settings.Bind("Automation - 02- General", "Leave One", AllInOne.ReserveMode.On, Loc.T("StationAutomation.Leave_One"), Loc.T("config.StationAutomation.Leave_One.help"));
			_mustHave = AllInOne.Settings.Bind("Automation - 02- General", "Must Have", Toggle.Off, Loc.T("StationAutomation.Must_Have"), Loc.T("config.StationAutomation.Must_Have.help"));
			_enableBeehive = AllInOne.Settings.Bind("Automation - 03- Beehive", "Enable", Toggle.On, Loc.T("config.automation.Beehive.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_beehiveRadius = AllInOne.Settings.Bind("Automation - 03- Beehive", "Radius", 5f, Loc.T("config.automation.Beehive.Radius"), Loc.T("config.automation.Beehive.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_enableBlastFurnace = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Enable", Toggle.On, Loc.T("config.automation.BlastFurnace.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_blastfurnaceAutomation = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_blastfurnaceRadius = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Radius", 5f, Loc.T("config.automation.BlastFurnace.Radius"), Loc.T("config.automation.BlastFurnace.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_blastfurnaceIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_blastfurnaceAllowAllOres = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Allow All Ores", Toggle.Off, Loc.T("StationAutomation.Allow_All_Ores"), Loc.T("config.StationAutomation.Allow_All_Ores.help"));
			_enableCookingStation = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Enable", Toggle.On, Loc.T("config.automation.CookingStation.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_cookingStationAutomation = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_cookingStationRadius = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Radius", 5f, Loc.T("config.automation.CookingStation.Radius"), Loc.T("config.automation.CookingStation.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_cookingStationIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableEitrRefinery = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Enable", Toggle.On, Loc.T("config.automation.EitrRefinery.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_eitrrefineryAutomation = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_eitrrefineryRadius = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Radius", 5f, Loc.T("config.automation.EitrRefinery.Radius"), Loc.T("config.automation.EitrRefinery.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_eitrrefineryIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableFermenter = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Enable", Toggle.On, Loc.T("config.automation.Fermenter.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_fermenterAutomation = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_fermenterRadius = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Radius", 5f, Loc.T("config.automation.Fermenter.Radius"), Loc.T("config.automation.Fermenter.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_fermenterIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableHotTub = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Enable", Toggle.On, Loc.T("config.automation.HotTub.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_hotTubRadius = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Radius", 5f, Loc.T("config.automation.HotTub.Radius"), Loc.T("config.automation.HotTub.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_hotTubIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableIronCookingStation = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Enable", Toggle.On, Loc.T("config.automation.IronCookingStation.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_ironCookingStationIronAutomation = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_ironCookingStationIronRadius = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Radius", 5f, Loc.T("config.automation.IronCookingStation.Radius"), Loc.T("config.automation.IronCookingStation.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_ironCookingStationIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableKiln = AllInOne.Settings.Bind("Automation - 10- Kiln", "Enable", Toggle.On, Loc.T("config.automation.Kiln.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_kilnAutomation = AllInOne.Settings.Bind("Automation - 10- Kiln", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_kilnRadius = AllInOne.Settings.Bind("Automation - 10- Kiln", "Radius", 2f, Loc.T("config.automation.Kiln.Radius"), Loc.T("config.automation.Kiln.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_kilnIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 10- Kiln", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_kilnProcessAllWoods = AllInOne.Settings.Bind("Automation - 10- Kiln", "Process All Woods", Toggle.Off, Loc.T("StationAutomation.Process_All_Woods"), Loc.T("config.StationAutomation.Process_All_Woods.help"));
			_kilnProductThreshold = AllInOne.Settings.Bind("Automation - 10- Kiln", "Product Threshold", 0, Loc.T("StationAutomation.Product_Threshold"), Loc.T("config.StationAutomation.Product_Threshold.help"), new AcceptableValueRange<int>(0, 500));
			_enableSapCollector = AllInOne.Settings.Bind("Automation - 11- SapCollector", "Enable", Toggle.On, Loc.T("config.automation.SapCollector.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_sapcollectorRadius = AllInOne.Settings.Bind("Automation - 11- SapCollector", "Radius", 5f, Loc.T("config.automation.SapCollector.Radius"), Loc.T("config.automation.SapCollector.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_enableSmelter = AllInOne.Settings.Bind("Automation - 12- Smelter", "Enable", Toggle.On, Loc.T("config.automation.Smelter.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_smelterAutomation = AllInOne.Settings.Bind("Automation - 12- Smelter", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_smelterRadius = AllInOne.Settings.Bind("Automation - 12- Smelter", "Radius", 5f, Loc.T("config.automation.Smelter.Radius"), Loc.T("config.automation.Smelter.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_smelterIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 12- Smelter", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableSpinningWheel = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Enable", Toggle.On, Loc.T("config.automation.SpinningWheel.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_spinningwheelAutomation = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_spinningwheelRadius = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Radius", 5f, Loc.T("config.automation.SpinningWheel.Radius"), Loc.T("config.automation.SpinningWheel.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_spinningwheelIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableStoneOven = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Enable", Toggle.On, Loc.T("config.automation.StoneOven.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_stoneOvenAutomation = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_stoneOvenRadius = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Radius", 5f, Loc.T("config.automation.StoneOven.Radius"), Loc.T("config.automation.StoneOven.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_stoneOvenIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableWindmill = AllInOne.Settings.Bind("Automation - 15- Windmill", "Enable", Toggle.On, Loc.T("config.automation.Windmill.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_windmillAutomation = AllInOne.Settings.Bind("Automation - 15- Windmill", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_windmillRadius = AllInOne.Settings.Bind("Automation - 15- Windmill", "Radius", 5f, Loc.T("config.automation.Windmill.Radius"), Loc.T("config.automation.Windmill.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_windmillIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 15- Windmill", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableFireplace = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Enable", Toggle.On, Loc.T("config.automation.Fireplace.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_fireplaceRadius = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Radius", 5f, Loc.T("config.automation.Fireplace.Radius"), Loc.T("config.automation.Fireplace.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
			_fireplaceIgnorePrivateCheck = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_hasOdinSteelWorks = DeviceSupply.CheckOdinSteelWorksMod();
			if (_hasOdinSteelWorks)
			{
				_enableSteelKiln = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Enable", Toggle.On, Loc.T("config.automation.SteelKiln.Enable"), Loc.T("config.StationAutomation.Enable.help"));
				_steelKilnAutomation = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
				_steelKilnRadius = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Radius", 5f, Loc.T("config.automation.SteelKiln.Radius"), Loc.T("config.automation.SteelKiln.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
				_steelKilnIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
				_enableSteelSlackTub = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Enable", Toggle.On, Loc.T("config.automation.SteelSlackTub.Enable"), Loc.T("config.StationAutomation.Enable.help"));
				_steelSlackTubAutomation = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
				_steelSlackTubRadius = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Radius", 5f, Loc.T("config.automation.SteelSlackTub.Radius"), Loc.T("config.automation.SteelSlackTub.Radius.help"), new AcceptableValueRange<float>(0f, 50f));
				_steelSlackTubIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			}

		}

	}
}
namespace AllInOne.Stations
{
	public enum Automation
	{
		Deposit,
		Fuel,
		Both
	}
	internal static class DeviceSupply
	{
		private static readonly ConditionalWeakTable<GameObject, Stopwatch> Stopwatches = new();

		public static bool CheckOdinSteelWorksMod()
		{
			if (!Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.odinssteelworks"))
			{
				return false;
			}

			return true;
		}

		internal static AllInOne.ProductionContainers GetNearbyContainers(GameObject gameObject, float radius, bool checkWard = true)
			=> AllInOne.ProductionContainers.Nearby(gameObject, AllInOne.ResourceRules.ProductionRange(radius), checkWard, playerBuiltOnly: true);

		internal static int Reserve => AllInOne.ResourceRules.LeaveOne(DeviceRules._leaveOne.Value) ? 1 : 0;

		internal static bool TakeFuel(AllInOne.ProductionContainers sources, ItemDrop fuel)
		{
			foreach (var box in sources.Boxes)
				if (sources.TryTake(box, fuel.m_itemData.m_shared.m_name, Reserve, out _)) return true;
			return false;
		}

		public static Stopwatch GetGameObjectStopwatch(GameObject gameObject) =>
			Stopwatches.GetValue(gameObject, _ => new Stopwatch());
	}
	public enum Toggle
	{
		On = 1,
		Off = 0
	}
}
