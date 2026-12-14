// Adapted for AllInOne from blacks7ar-LazyVikings. See Modules.md for provenance.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using LazyVikings.Utils;
using UnityEngine;

namespace LazyVikings
{

	public class Plugin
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

		public static ConfigEntry<Toggle> _leaveOne;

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

		internal void Initialize()
		{
			_leaveOne = AllInOne.Settings.Bind("Automation - 02- General", "Leave One", Toggle.On, Loc.T("StationAutomation.Leave_One"), Loc.T("config.StationAutomation.Leave_One.help"));
			_mustHave = AllInOne.Settings.Bind("Automation - 02- General", "Must Have", Toggle.Off, Loc.T("StationAutomation.Must_Have"), Loc.T("config.StationAutomation.Must_Have.help"));
			_enableBeehive = AllInOne.Settings.Bind("Automation - 03- Beehive", "Enable", Toggle.On, Loc.T("config.automation.Beehive.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_beehiveRadius = AllInOne.Settings.Bind("Automation - 03- Beehive", "Radius", 5f, Loc.T("config.automation.Beehive.Radius"), Loc.T("config.automation.Beehive.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_enableBlastFurnace = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Enable", Toggle.On, Loc.T("config.automation.BlastFurnace.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_blastfurnaceAutomation = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_blastfurnaceRadius = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Radius", 5f, Loc.T("config.automation.BlastFurnace.Radius"), Loc.T("config.automation.BlastFurnace.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_blastfurnaceIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_blastfurnaceAllowAllOres = AllInOne.Settings.Bind("Automation - 04- Blast Furnace", "Allow All Ores", Toggle.Off, Loc.T("StationAutomation.Allow_All_Ores"), Loc.T("config.StationAutomation.Allow_All_Ores.help"));
			_enableCookingStation = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Enable", Toggle.On, Loc.T("config.automation.CookingStation.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_cookingStationAutomation = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_cookingStationRadius = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Radius", 5f, Loc.T("config.automation.CookingStation.Radius"), Loc.T("config.automation.CookingStation.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_cookingStationIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 05- Cooking Station", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableEitrRefinery = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Enable", Toggle.On, Loc.T("config.automation.EitrRefinery.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_eitrrefineryAutomation = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_eitrrefineryRadius = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Radius", 5f, Loc.T("config.automation.EitrRefinery.Radius"), Loc.T("config.automation.EitrRefinery.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_eitrrefineryIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 06- Eitr Refinery", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableFermenter = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Enable", Toggle.On, Loc.T("config.automation.Fermenter.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_fermenterAutomation = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_fermenterRadius = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Radius", 5f, Loc.T("config.automation.Fermenter.Radius"), Loc.T("config.automation.Fermenter.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_fermenterIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 07- Fermenter", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableHotTub = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Enable", Toggle.On, Loc.T("config.automation.HotTub.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_hotTubRadius = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Radius", 5f, Loc.T("config.automation.HotTub.Radius"), Loc.T("config.automation.HotTub.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_hotTubIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 08- Hot Tub", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableIronCookingStation = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Enable", Toggle.On, Loc.T("config.automation.IronCookingStation.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_ironCookingStationIronAutomation = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_ironCookingStationIronRadius = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Radius", 5f, Loc.T("config.automation.IronCookingStation.Radius"), Loc.T("config.automation.IronCookingStation.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_ironCookingStationIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 09- Iron Cooking Station", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableKiln = AllInOne.Settings.Bind("Automation - 10- Kiln", "Enable", Toggle.On, Loc.T("config.automation.Kiln.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_kilnAutomation = AllInOne.Settings.Bind("Automation - 10- Kiln", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_kilnRadius = AllInOne.Settings.Bind("Automation - 10- Kiln", "Radius", 2f, Loc.T("config.automation.Kiln.Radius"), Loc.T("config.automation.Kiln.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_kilnIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 10- Kiln", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_kilnProcessAllWoods = AllInOne.Settings.Bind("Automation - 10- Kiln", "Process All Woods", Toggle.Off, Loc.T("StationAutomation.Process_All_Woods"), Loc.T("config.StationAutomation.Process_All_Woods.help"));
			_kilnProductThreshold = AllInOne.Settings.Bind("Automation - 10- Kiln", "Product Threshold", 0, Loc.T("StationAutomation.Product_Threshold"), Loc.T("config.StationAutomation.Product_Threshold.help"), new AcceptableValueRange<int>(0, 500));
			_enableSapCollector = AllInOne.Settings.Bind("Automation - 11- SapCollector", "Enable", Toggle.On, Loc.T("config.automation.SapCollector.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_sapcollectorRadius = AllInOne.Settings.Bind("Automation - 11- SapCollector", "Radius", 5f, Loc.T("config.automation.SapCollector.Radius"), Loc.T("config.automation.SapCollector.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_enableSmelter = AllInOne.Settings.Bind("Automation - 12- Smelter", "Enable", Toggle.On, Loc.T("config.automation.Smelter.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_smelterAutomation = AllInOne.Settings.Bind("Automation - 12- Smelter", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_smelterRadius = AllInOne.Settings.Bind("Automation - 12- Smelter", "Radius", 5f, Loc.T("config.automation.Smelter.Radius"), Loc.T("config.automation.Smelter.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_smelterIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 12- Smelter", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableSpinningWheel = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Enable", Toggle.On, Loc.T("config.automation.SpinningWheel.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_spinningwheelAutomation = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_spinningwheelRadius = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Radius", 5f, Loc.T("config.automation.SpinningWheel.Radius"), Loc.T("config.automation.SpinningWheel.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_spinningwheelIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 13- Spinning Wheel", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableStoneOven = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Enable", Toggle.On, Loc.T("config.automation.StoneOven.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_stoneOvenAutomation = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_stoneOvenRadius = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Radius", 5f, Loc.T("config.automation.StoneOven.Radius"), Loc.T("config.automation.StoneOven.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_stoneOvenIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 14- Stone Oven", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableWindmill = AllInOne.Settings.Bind("Automation - 15- Windmill", "Enable", Toggle.On, Loc.T("config.automation.Windmill.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_windmillAutomation = AllInOne.Settings.Bind("Automation - 15- Windmill", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
			_windmillRadius = AllInOne.Settings.Bind("Automation - 15- Windmill", "Radius", 5f, Loc.T("config.automation.Windmill.Radius"), Loc.T("config.automation.Windmill.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_windmillIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 15- Windmill", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_enableFireplace = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Enable", Toggle.On, Loc.T("config.automation.Fireplace.Enable"), Loc.T("config.StationAutomation.Enable.help"));
			_fireplaceRadius = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Radius", 5f, Loc.T("config.automation.Fireplace.Radius"), Loc.T("config.automation.Fireplace.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
			_fireplaceIgnorePrivateCheck = AllInOne.Settings.Bind("Automation - 16- Fireplace", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			_hasOdinSteelWorks = Helper.CheckOdinSteelWorksMod();
			if (_hasOdinSteelWorks)
			{
				_enableSteelKiln = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Enable", Toggle.On, Loc.T("config.automation.SteelKiln.Enable"), Loc.T("config.StationAutomation.Enable.help"));
				_steelKilnAutomation = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
				_steelKilnRadius = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Radius", 5f, Loc.T("config.automation.SteelKiln.Radius"), Loc.T("config.automation.SteelKiln.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
				_steelKilnIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 17- Steel Kiln", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
				_enableSteelSlackTub = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Enable", Toggle.On, Loc.T("config.automation.SteelSlackTub.Enable"), Loc.T("config.StationAutomation.Enable.help"));
				_steelSlackTubAutomation = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
				_steelSlackTubRadius = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Radius", 5f, Loc.T("config.automation.SteelSlackTub.Radius"), Loc.T("config.automation.SteelSlackTub.Radius.help"), new AcceptableValueRange<float>(1f, 50f));
				_steelSlackTubIgnorePrivateAreaCheck = AllInOne.Settings.Bind("Automation - 18- Steel Slack Tub", "Ignore Private Area Check", Toggle.On, Loc.T("StationAutomation.Ignore_Private_Area_Check"), Loc.T("config.StationAutomation.Ignore_Private_Area_Check.help"));
			}

		}

	}
}
namespace LazyVikings.Utils
{
	public enum Automation
	{
		Deposit,
		Fuel,
		Both
	}
	public static class Helper
	{
		private static readonly ConcurrentDictionary<float, Stopwatch> _stopwatches = new ConcurrentDictionary<float, Stopwatch>();

		public static bool CheckOdinSteelWorksMod()
		{
			if (!Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.odinssteelworks"))
			{
				return false;
			}
			Logging.LogInfo("OdinSteelWorks detected.. applying patch!");
			return true;
		}

		public static List<Container> GetNearbyContainers(GameObject gameObject, float radius, bool checkWard = true)
		{
			string[] layerNames = new string[3] { "piece", "item", "vehicle" };
			IOrderedEnumerable<Collider> orderedEnumerable = from x in Physics.OverlapSphere(gameObject.transform.position, radius, LayerMask.GetMask(layerNames))
				orderby Vector3.Distance(x.gameObject.transform.position, gameObject.transform.position)
				select x;
			List<Container> list = new List<Container>();
			foreach (Collider item in orderedEnumerable)
			{
				Container componentInParent = item.GetComponentInParent<Container>();
				if (componentInParent && Player.m_localPlayer && !list.Contains(componentInParent) &&
					componentInParent.m_nview && componentInParent.m_nview.IsValid() &&
					componentInParent.m_nview.IsOwner() && !componentInParent.IsInUse())
				{
					bool flag = componentInParent.CheckAccess(Player.m_localPlayer.GetPlayerID());
					if (checkWard)
					{
						flag = flag && PrivateArea.CheckAccess(item.gameObject.transform.position, 0f, flash: false, wardCheck: true);
					}
					Piece componentInParent2 = componentInParent.GetComponentInParent<Piece>();
					bool flag2 = componentInParent.GetComponentInParent<Vagon>() != null;
					bool flag3 = componentInParent.GetComponentInParent<Ship>() != null;
					if (componentInParent2 != null && flag && componentInParent.GetInventory() != null && !flag2 && !flag3 && componentInParent2.IsPlacedByPlayer())
					{
						list.Add(componentInParent);
					}
				}
			}
			return list;
		}

		private static float GetGameObjectPositionHash(GameObject gameObject)
		{
			Vector3 position = gameObject.transform.position;
			return 1000f * position.x + position.y + 0.001f * position.z;
		}

		public static Stopwatch GetGameObjectStopwatch(GameObject gameObject)
		{
			float gameObjectPositionHash = GetGameObjectPositionHash(gameObject);
			if (_stopwatches.TryGetValue(gameObjectPositionHash, out var value))
			{
				return value;
			}
			value = new Stopwatch();
			_stopwatches.TryAdd(gameObjectPositionHash, value);
			return value;
		}

		public static List<ItemDrop.ItemData> GetNearbyItemsFromContainers(IEnumerable<Container> nearbyContainers)
		{
			return nearbyContainers.SelectMany((Container nearbyContainer) => nearbyContainer.GetInventory().GetAllItems()).ToList();
		}

		public static int GetItemAmounts(IEnumerable<ItemDrop.ItemData> itemList, ItemDrop.ItemData itemData)
		{
			return itemList.Where((ItemDrop.ItemData item) => item.m_shared.m_name == itemData.m_shared.m_name).Sum((ItemDrop.ItemData item) => item.m_stack);
		}

		private static bool ContainerContainsItem(Container container, ItemDrop.ItemData itemData)
		{
			if (container == null || !container.m_nview.IsValid() || !container.m_nview.IsOwner() || container.m_inventory == null)
			{
				return false;
			}
			return container.GetInventory().GetAllItems().Any((ItemDrop.ItemData item) => item.m_shared.m_name == itemData.m_shared.m_name);
		}

		public static int DeductItemFromContainerLeaveOne(Container container, ItemDrop.ItemData itemData, int amount = 1)
		{
			if (!ContainerContainsItem(container, itemData))
			{
				return 0;
			}
			int num = 0;
			List<ItemDrop.ItemData> allItems = container.GetInventory().GetAllItems();
			if (Plugin._leaveOne.Value == Toggle.On)
				amount = Math.Min(amount, GetItemAmounts(allItems, itemData) - 1);
			foreach (ItemDrop.ItemData item in allItems.Where((ItemDrop.ItemData item) => item.m_shared.m_name == itemData.m_shared.m_name))
			{
				if (amount > 0)
				{
					int num2 = Mathf.Min(item.m_stack, amount);
					item.m_stack -= num2;
					amount -= num2;
					num += num2;
					if (amount <= 0)
					{
						break;
					}
				}
			}
			if (num == 0)
			{
				return 0;
			}
			allItems.RemoveAll((ItemDrop.ItemData x) => x.m_stack <= 0);
			container.m_inventory.m_inventory = allItems;
			container.Save();
			container.GetInventory().Changed();
			return num;
		}

		public static int DeductItemFromContainer(Container container, ItemDrop.ItemData itemData, int amount = 1)
		{
			if (!ContainerContainsItem(container, itemData))
			{
				return 0;
			}
			int num = 0;
			List<ItemDrop.ItemData> allItems = container.GetInventory().GetAllItems();
			foreach (ItemDrop.ItemData item in allItems.Where((ItemDrop.ItemData item) => item.m_shared.m_name == itemData.m_shared.m_name))
			{
				int num2 = Mathf.Min(item.m_stack, amount);
				item.m_stack -= num2;
				amount -= num2;
				num += num2;
				if (amount <= 0)
				{
					break;
				}
			}
			if (num == 0)
			{
				return 0;
			}
			allItems.RemoveAll((ItemDrop.ItemData x) => x.m_stack <= 0);
			container.m_inventory.m_inventory = allItems;
			container.Save();
			container.GetInventory().Changed();
			return num;
		}

		public static int DeductItemFromAllNearbyContainers(GameObject gameObject, float radius, ItemDrop.ItemData itemData, int amount, bool checkWard = true)
		{
			List<Container> nearbyContainers = GetNearbyContainers(gameObject, radius, checkWard);
			if (amount == 0)
			{
				return 0;
			}
			int num = 0;
			foreach (int item in from item in nearbyContainers
				where item != null && item.m_nview.IsValid() && item.m_nview.IsOwner() && item.m_inventory != null && amount > 0
				select DeductItemFromContainerLeaveOne(item, itemData, amount))
			{
				num += item;
				amount -= item;
			}
			return num;
		}
	}
	public static class Logging
	{
		private static readonly ManualLogSource LVLogger = BepInEx.Logging.Logger.CreateLogSource("LazyVikings");

		public static void LogDebug(string debug)
		{
			LVLogger.LogDebug(debug);
		}

		public static void LogInfo(string info)
		{
			LVLogger.LogInfo(info);
		}

		public static void LogWarning(string warning)
		{
			LVLogger.LogWarning(warning);
		}

		public static void LogError(string error)
		{
			LVLogger.LogError(error);
		}
	}
	public enum Toggle
	{
		On = 1,
		Off = 0
	}
}
namespace LazyVikings.Patches
{
	[HarmonyPatch]
	public class BeehivePatch
	{
		[HarmonyPostfix]
		[HarmonyPatch(typeof(Beehive), "UpdateBees")]
		private static void DepositToContainers(Beehive __instance)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableBeehive.Value == Toggle.Off ||
				!Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			Beehive beehive = __instance;
			float radius = Math.Min(50f, Math.Max(1f, Plugin._beehiveRadius.Value));
			List<Container> nearbyContainers = Helper.GetNearbyContainers(beehive.gameObject, radius);
			if (beehive.GetHoneyLevel() > 0)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(beehive.m_honeyItem.gameObject.name);
				ZNetView.m_forceDisableInit = true;
				GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab);
				ZNetView.m_forceDisableInit = false;
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				bool mustHaveItem = Plugin._mustHave.Value == Toggle.On;
				bool num = SpawnInsideContainers(component, mustHaveItem);
				UnityEngine.Object.Destroy(gameObject);
				if (!num)
				{
					beehive.m_nview.InvokeRPC("RPC_Extract");
				}
			}
			bool SpawnInsideContainers(ItemDrop output, bool flag)
			{
				foreach (Container item in nearbyContainers)
				{
					Inventory inventory = item.GetInventory();
					ItemDrop.ItemData itemData = output.m_itemData.Clone();
					itemData.m_stack = Math.Max(1, itemData.m_stack);
					if (!flag || inventory.HaveItem(itemData.m_shared.m_name))
					{
						if (!inventory.CanAddItem(itemData, itemData.m_stack))
						{
							return false;
						}
						if (!inventory.AddItem(itemData))
						{
							return false;
						}
						beehive.m_nview.GetZDO().Set("level", beehive.GetHoneyLevel() - 1);
						beehive.m_spawnEffect.Create(beehive.m_spawnPoint.position, Quaternion.identity);
						item.Save();
						inventory.Changed();
						return true;
					}
				}
				if (flag)
				{
					return SpawnInsideContainers(output, false);
				}
				return false;
			}
		}
	}
	[HarmonyPatch]
	public class CookingStationPatch
	{
		[HarmonyPrefix]
		[HarmonyPatch(typeof(CookingStation), "UpdateCooking")]
		private static void UpdateCooking_Prefix(CookingStation __instance)
		{
			if (!AllInOne.Settings.StationRules) return;
			if (__instance == null || !Player.m_localPlayer || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Stopwatch gameObjectStopwatch = Helper.GetGameObjectStopwatch(__instance.gameObject);
			if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds < 1000)
			{
				return;
			}
			gameObjectStopwatch.Restart();
			float value = 0f;
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			switch (__instance.m_name)
			{
			case "$piece_cookingstation":
				if (Plugin._enableCookingStation.Value == Toggle.Off)
				{
					return;
				}
				value = Plugin._cookingStationRadius.Value;
				flag = Plugin._cookingStationIgnorePrivateAreaCheck.Value == Toggle.On;
				flag2 = Plugin._cookingStationAutomation.Value == Automation.Both || Plugin._cookingStationAutomation.Value == Automation.Fuel;
				flag3 = Plugin._cookingStationAutomation.Value == Automation.Both || Plugin._cookingStationAutomation.Value == Automation.Deposit;
				break;
			case "$piece_cookingstation_iron":
				if (Plugin._enableIronCookingStation.Value == Toggle.Off)
				{
					return;
				}
				value = Plugin._ironCookingStationIronRadius.Value;
				flag = Plugin._ironCookingStationIgnorePrivateAreaCheck.Value == Toggle.On;
				flag2 = Plugin._ironCookingStationIronAutomation.Value == Automation.Both || Plugin._ironCookingStationIronAutomation.Value == Automation.Fuel;
				flag3 = Plugin._ironCookingStationIronAutomation.Value == Automation.Both || Plugin._ironCookingStationIronAutomation.Value == Automation.Deposit;
				break;
			case "$piece_oven":
				if (Plugin._enableStoneOven.Value == Toggle.Off)
				{
					return;
				}
				value = Plugin._stoneOvenRadius.Value;
				flag = Plugin._stoneOvenIgnorePrivateAreaCheck.Value == Toggle.On;
				flag2 = Plugin._stoneOvenAutomation.Value == Automation.Both || Plugin._stoneOvenAutomation.Value == Automation.Fuel;
				flag3 = Plugin._stoneOvenAutomation.Value == Automation.Both || Plugin._stoneOvenAutomation.Value == Automation.Deposit;
				break;
			}
			value = Math.Min(50f, Math.Max(1f, value));
			int num = __instance.GetFreeSlot();
			int num2 = __instance.m_maxFuel - (int)Math.Ceiling(__instance.GetFuel());
			if (flag2)
			{
				if ((bool)__instance.m_fuelItem && num2 > 0)
				{
					ItemDrop.ItemData itemData = __instance.m_fuelItem.m_itemData;
					int num3 = Helper.DeductItemFromAllNearbyContainers(__instance.gameObject, value, itemData, 1, !flag);
					for (int i = 0; i < num3; i++)
					{
						__instance.m_nview.InvokeRPC("RPC_AddFuel");
					}
				}
				if (num != -1)
				{
					foreach (Container nearbyContainer in Helper.GetNearbyContainers(__instance.gameObject, value, !flag))
					{
						foreach (CookingStation.ItemConversion item in __instance.m_conversion)
						{
							ItemDrop.ItemData itemData2 = item.m_from.m_itemData;
							int num4 = Helper.DeductItemFromContainerLeaveOne(nearbyContainer, itemData2);
							if (num4 > 0)
							{
								GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.m_from.gameObject.name);
								for (int j = 0; j < num4; j++)
								{
									__instance.m_nview.InvokeRPC("RPC_AddItem", itemPrefab.name, itemData2.m_cheated);
								}
								return; // Wait for the slot RPC before consuming the next ingredient.
							}
						}
					}
				}
			}
			if (!flag3)
			{
				return;
			}
			for (int k = 0; k < __instance.m_slots.Length; k++)
			{
				__instance.GetSlot(k, out var itemName, out var _, out var _, out var cheated);
				if (itemName != "" && __instance.IsItemDone(itemName))
				{
					GameObject itemPrefab2 = ObjectDB.instance.GetItemPrefab(itemName);
					ZNetView.m_forceDisableInit = true;
					GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab2);
					ZNetView.m_forceDisableInit = false;
					ItemDrop component = gameObject.GetComponent<ItemDrop>();
					bool mustHaveItem = Plugin._mustHave.Value == Toggle.On;
					bool num5 = SpawnInsideContainers(component, mustHaveItem);
					UnityEngine.Object.Destroy(gameObject);
					if (!num5)
					{
						__instance.m_nview.InvokeRPC("RPC_RemoveDoneItem", __instance.m_slots[k].position, 1);
					}
					else
					{
						__instance.SetSlot(k, "", 0f, CookingStation.Status.NotDone, cheated, 0L);
						__instance.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetSlotVisual", k, "");
					}
					break;
				}
			}
			bool SpawnInsideContainers(ItemDrop output, bool flag4)
			{
				List<Container> nearbyContainers = Helper.GetNearbyContainers(__instance.gameObject, value, !flag);
				if (nearbyContainers.Count == 0)
				{
					return false;
				}
				float num6 = ((value > 50f) ? 50f : ((!(value < 1f)) ? value : 1f));
				value = num6;
				foreach (Container item2 in nearbyContainers)
				{
					Inventory inventory = item2.GetInventory();
					ItemDrop.ItemData itemData3 = output.m_itemData.Clone();
					itemData3.m_stack = Math.Max(1, itemData3.m_stack);
					if (!flag4 || inventory.HaveItem(itemData3.m_shared.m_name))
					{
						if (!inventory.CanAddItem(itemData3, itemData3.m_stack))
						{
							return false;
						}
						if (!inventory.AddItem(itemData3))
						{
							return false;
						}
						__instance.m_pickEffector.Create(__instance.transform.position, __instance.transform.rotation);
						item2.Save();
						inventory.Changed();
						return true;
					}
				}
				if (flag4)
				{
					return SpawnInsideContainers(output, false);
				}
				return false;
			}
		}
	}
	[HarmonyPatch]
	public class FermenterPatch
	{
		private static readonly MethodInfo _methodDepositToContainers = AccessTools.Method(typeof(FermenterPatch), "DepositToContainers");

		private static readonly MethodInfo _methodSetActive = AccessTools.Method(typeof(GameObject), "SetActive");

		private static readonly MethodInfo _methodTap = AccessTools.Method(typeof(FermenterPatch), "Tap");

		private static readonly MethodInfo _methodAddItemFromNearbyContainers = AccessTools.Method(typeof(FermenterPatch), "AddItemFromNearbyContainers");

		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Fermenter), "DelayedTap")]
		private static IEnumerable<CodeInstruction> DelayedTapTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].opcode == OpCodes.Brfalse)
				{
					int index = i;
					list.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
					list.Insert(++i, new CodeInstruction(OpCodes.Ldloca, 0));
					list.Insert(++i, new CodeInstruction(OpCodes.Call, _methodDepositToContainers));
					list.Insert(++i, new CodeInstruction(OpCodes.Brtrue, list[index].operand));
					return list.AsEnumerable();
				}
			}
			return instructions;
		}

		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Fermenter), "SlowUpdate")]
		private static IEnumerable<CodeInstruction> SlowUpdateTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			int num = 0;
			bool flag = false;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].Calls(_methodSetActive))
				{
					num++;
				}
				if (num == 3)
				{
					list.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
					list.Insert(++i, new CodeInstruction(OpCodes.Call, _methodAddItemFromNearbyContainers));
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return instructions;
			}
			flag = false;
			for (int num2 = list.Count - 1; num2 >= 0; num2--)
			{
				if (list[num2].Calls(_methodSetActive))
				{
					list.Insert(++num2, new CodeInstruction(OpCodes.Ldarg_0));
					list.Insert(++num2, new CodeInstruction(OpCodes.Call, _methodTap));
					return list.AsEnumerable();
				}
			}
			return instructions;
		}

		private static bool DepositToContainers(Fermenter __instance, ref Fermenter.ItemConversion itemConversion)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableFermenter.Value == Toggle.Off ||
				!Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner() ||
				Plugin._fermenterAutomation.Value == Automation.Fuel) return false;
			float radius = Math.Min(50f, Math.Max(1f, Plugin._fermenterRadius.Value));
			bool flag = Plugin._fermenterIgnorePrivateAreaCheck.Value == Toggle.On;
			List<Container> nearbyContainers = Helper.GetNearbyContainers(__instance.gameObject, radius, !flag);
			int num = 0;
			for (int i = 0; i < itemConversion.m_producedItems; i++)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemConversion.m_to.gameObject.name);
				ZNetView.m_forceDisableInit = true;
				GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab);
				ZNetView.m_forceDisableInit = false;
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				bool mustHaveItem = Plugin._mustHave.Value == Toggle.On;
				bool num2 = SpawnInsideContainers(component, mustHaveItem);
				UnityEngine.Object.Destroy(gameObject);
				if (!num2)
				{
					// Keep the shared recipe unchanged when only part of a batch fits.
					itemConversion = new Fermenter.ItemConversion
					{
						m_from = itemConversion.m_from, m_to = itemConversion.m_to,
						m_producedItems = itemConversion.m_producedItems - num
					};
					return false;
				}
				num++;
			}
			return true;
			bool SpawnInsideContainers(ItemDrop output, bool flag2)
			{
				foreach (Container item in nearbyContainers)
				{
					Inventory inventory = item.GetInventory();
					ItemDrop.ItemData itemData = output.m_itemData.Clone();
					itemData.m_stack = Math.Max(1, itemData.m_stack);
					if (!flag2 || inventory.HaveItem(itemData.m_shared.m_name))
					{
						if (!inventory.CanAddItem(itemData, itemData.m_stack))
						{
							return false;
						}
						if (!inventory.AddItem(itemData))
						{
							return false;
						}
						item.Save();
						inventory.Changed();
						return true;
					}
				}
				if (flag2)
				{
					return SpawnInsideContainers(output, false);
				}
				return false;
			}
		}

		private static void Tap(Fermenter __instance)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableFermenter.Value == Toggle.Off ||
				!Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			if (Plugin._fermenterAutomation.Value == Automation.Deposit || Plugin._fermenterAutomation.Value == Automation.Both)
			{
				__instance.m_nview.InvokeRPC("RPC_Tap");
			}
		}

		private static void AddItemFromNearbyContainers(Fermenter __instance)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableFermenter.Value == Toggle.Off ||
				!Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			if (Plugin._fermenterAutomation.Value == Automation.Deposit || __instance.GetStatus() != Fermenter.Status.Empty || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Stopwatch gameObjectStopwatch = Helper.GetGameObjectStopwatch(__instance.gameObject);
			if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds <= 1000)
			{
				return;
			}
			float radius = Math.Min(50f, Math.Max(1f, Plugin._fermenterRadius.Value));
			bool flag = Plugin._fermenterIgnorePrivateAreaCheck.Value == Toggle.On;
			using (IEnumerator<ItemDrop.ItemData> enumerator = (from container in Helper.GetNearbyContainers(__instance.gameObject, radius, !flag)
				let item = __instance.FindCookableItem(container.GetInventory())
				where item != null && Helper.DeductItemFromContainer(container, item) != 0
				select item).GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					ItemDrop.ItemData current = enumerator.Current;
					int stableHashCode = current.m_dropPrefab.name.GetStableHashCode();
					__instance.m_nview.InvokeRPC("RPC_AddItem", stableHashCode, current.m_cheated);
				}
			}
			gameObjectStopwatch.Restart();
		}
	}
	[HarmonyPatch]
	public class FireplacePatch
	{
		[HarmonyPrefix]
		[HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
		private static void UpdateFireplace_Prefix(Fireplace __instance)
		{
			if (!AllInOne.Settings.StationRules) return;
			if (__instance == null || !Player.m_localPlayer || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner() || Plugin._enableFireplace.Value == Toggle.Off)
			{
				return;
			}
			Stopwatch gameObjectStopwatch = Helper.GetGameObjectStopwatch(__instance.gameObject);
			if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds < 1000)
			{
				return;
			}
			gameObjectStopwatch.Restart();
			float value = Plugin._fireplaceRadius.Value;
			bool flag = Plugin._fireplaceIgnorePrivateCheck.Value == Toggle.On;
			value = Math.Min(50f, Math.Max(1f, value));
			float num = __instance.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel);
			float num2 = __instance.m_maxFuel - (float)(int)Math.Ceiling(num);
			if ((bool)__instance.m_fuelItem && num2 > 0f && __instance.m_canRefill && !__instance.m_infiniteFuel)
			{
				ItemDrop.ItemData itemData = __instance.m_fuelItem.m_itemData;
				int num3 = Helper.DeductItemFromAllNearbyContainers(__instance.gameObject, value, itemData, 1, !flag);
				for (int i = 0; i < num3; i++)
				{
					__instance.m_nview.InvokeRPC("RPC_AddFuel");
				}
			}
		}
	}
	[HarmonyPatch]
	public class SapCollectorPatch
	{
		[HarmonyPostfix]
		[HarmonyPatch(typeof(SapCollector), "UpdateTick")]
		private static void DepositToContainers(SapCollector __instance)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableSapCollector.Value == Toggle.Off ||
				!Player.m_localPlayer || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			SapCollector sapCollector = __instance;
			float radius = Math.Min(50f, Math.Max(1f, Plugin._sapcollectorRadius.Value));
			List<Container> nearbyContainers = Helper.GetNearbyContainers(sapCollector.gameObject, radius);
			if (sapCollector.GetLevel() > 0)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(sapCollector.m_spawnItem.gameObject.name);
				ZNetView.m_forceDisableInit = true;
				GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab);
				ZNetView.m_forceDisableInit = false;
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				bool mustHaveItem = Plugin._mustHave.Value == Toggle.On;
				bool num = SpawnInsideContainers(component, mustHaveItem);
				UnityEngine.Object.Destroy(gameObject);
				if (!num)
				{
					sapCollector.m_nview.InvokeRPC("RPC_Extract");
				}
			}
			bool SpawnInsideContainers(ItemDrop output, bool flag)
			{
				foreach (Container item in nearbyContainers)
				{
					Inventory inventory = item.GetInventory();
					ItemDrop.ItemData itemData = output.m_itemData.Clone();
					itemData.m_stack = Math.Max(1, itemData.m_stack);
					if (!flag || inventory.HaveItem(itemData.m_shared.m_name))
					{
						if (!inventory.CanAddItem(itemData, itemData.m_stack))
						{
							return false;
						}
						if (!inventory.AddItem(itemData))
						{
							return false;
						}
						sapCollector.m_nview.GetZDO().Set("level", sapCollector.GetLevel() - 1);
						sapCollector.m_spawnEffect.Create(sapCollector.m_spawnPoint.position, Quaternion.identity);
						item.Save();
						inventory.Changed();
						return true;
					}
				}
				if (flag)
				{
					return SpawnInsideContainers(output, false);
				}
				return false;
			}
		}
	}
	[HarmonyPatch]
	public class SmelterPatch
	{
		private static readonly MethodInfo _methodInfo = AccessTools.Method(typeof(SmelterPatch), "DontProcessAllWoods");

		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Smelter), "FindCookableItem")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			int num = -1;
			List<CodeInstruction> list = instructions.ToList();
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].opcode == OpCodes.Stloc_1)
				{
					list.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
					list.Insert(++i, new CodeInstruction(OpCodes.Ldloc_1));
					list.Insert(++i, new CodeInstruction(OpCodes.Call, _methodInfo));
					num = i;
				}
				else if (num != -1 && list[i].opcode == OpCodes.Brfalse)
				{
					list.Insert(++num, new CodeInstruction(OpCodes.Brtrue, list[i].operand));
					return list.AsEnumerable();
				}
			}
			return instructions;
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Smelter), "Awake")]
		private static void Awake_Prefix(ref Smelter __instance)
		{
			if (!AllInOne.Settings.StationRules) return;
			if (!(__instance.m_name != "$piece_blastfurnace") && Plugin._enableBlastFurnace.Value == Toggle.On && Plugin._blastfurnaceAllowAllOres.Value == Toggle.On)
			{
				__instance.m_conversion.AddRange(new List<Smelter.ItemConversion>
				{
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("CopperOre").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>()
					},
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("IronScrap").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Iron").GetComponent<ItemDrop>()
					},
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("SilverOre").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Silver").GetComponent<ItemDrop>()
					},
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("TinOre").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Tin").GetComponent<ItemDrop>()
					},
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("CopperScrap").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>()
					},
					new Smelter.ItemConversion
					{
						m_from = ObjectDB.instance.GetItemPrefab("IronOre").GetComponent<ItemDrop>(),
						m_to = ObjectDB.instance.GetItemPrefab("Iron").GetComponent<ItemDrop>()
					}
				});
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Smelter), "Spawn")]
		private static bool Spawn_Prefix(string ore, int stack, ref Smelter __instance)
		{
			if (!AllInOne.Settings.StationRules) return true;
			if (__instance == null)
			{
				return false;
			}
			Smelter smelter = __instance;
			if (!smelter.m_nview.IsOwner())
			{
				return true;
			}
			switch (__instance.m_name)
			{
			case "$piece_charcoalkiln":
				if (Plugin._enableKiln.Value == Toggle.On && (Plugin._kilnAutomation.Value == Automation.Deposit || Plugin._kilnAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._kilnRadius.Value)), Plugin._kilnIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$piece_smelter":
				if (Plugin._enableSmelter.Value == Toggle.On && (Plugin._smelterAutomation.Value == Automation.Deposit || Plugin._smelterAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._smelterRadius.Value)), Plugin._smelterIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$piece_blastfurnace":
				if (Plugin._enableBlastFurnace.Value == Toggle.On && (Plugin._blastfurnaceAutomation.Value == Automation.Deposit || Plugin._blastfurnaceAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._blastfurnaceRadius.Value)), Plugin._blastfurnaceIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$piece_spinningwheel":
				if (Plugin._enableSpinningWheel.Value == Toggle.On && (Plugin._spinningwheelAutomation.Value == Automation.Deposit || Plugin._spinningwheelAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._spinningwheelRadius.Value)), Plugin._spinningwheelIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$piece_windmill":
				if (Plugin._enableWindmill.Value == Toggle.On && (Plugin._windmillAutomation.Value == Automation.Deposit || Plugin._windmillAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._windmillRadius.Value)), Plugin._windmillIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$piece_eitrrefinery":
				if (Plugin._enableEitrRefinery.Value == Toggle.On && (Plugin._eitrrefineryAutomation.Value == Automation.Deposit || Plugin._eitrrefineryAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._eitrrefineryRadius.Value)), Plugin._eitrrefineryIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$cws_stone_kiln":
				if (Plugin._enableSteelKiln.Value == Toggle.On && (Plugin._steelKilnAutomation.Value == Automation.Deposit || Plugin._steelKilnAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._steelKilnRadius.Value)), Plugin._steelKilnIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			case "$cws_slack_tub":
				if (Plugin._enableSteelSlackTub.Value == Toggle.On && (Plugin._steelSlackTubAutomation.Value == Automation.Deposit || Plugin._steelSlackTubAutomation.Value == Automation.Both))
				{
					return Spawn(Math.Min(50f, Math.Max(1f, Plugin._steelSlackTubRadius.Value)), Plugin._steelSlackTubIgnorePrivateAreaCheck.Value == Toggle.On);
				}
				break;
			}
			return true;
			bool Spawn(float depositRadius, bool ignorePrivateAreaCheck)
			{
				List<Container> nearbyContainers = Helper.GetNearbyContainers(smelter.gameObject, depositRadius, !ignorePrivateAreaCheck);
				ItemDrop itemDrop;
				if (nearbyContainers.Count != 0)
				{
					float num = ((depositRadius > 50f) ? 50f : ((!(depositRadius < 1f)) ? depositRadius : 1f));
					depositRadius = num;
					GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(smelter.GetItemConversion(ore).m_to.gameObject.name);
					ZNetView.m_forceDisableInit = true;
					GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab);
					ZNetView.m_forceDisableInit = false;
					itemDrop = gameObject.GetComponent<ItemDrop>();
					itemDrop.m_itemData.m_stack = stack;
					bool result = SpawnInsideContainer(Plugin._mustHave.Value == Toggle.On);
					UnityEngine.Object.Destroy(gameObject);
					return result;
				}
				return true;
				bool SpawnInsideContainer(bool mustHaveItem)
				{
					foreach (Container item in nearbyContainers)
					{
						Inventory inventory = item.GetInventory();
						ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
						itemData.m_stack = Math.Max(1, stack);
						if (!mustHaveItem || inventory.HaveItem(itemData.m_shared.m_name))
						{
							if (!inventory.CanAddItem(itemData, itemData.m_stack))
							{
								return true;
							}
							if (!inventory.AddItem(itemData))
							{
								return true;
							}
							Transform transform = smelter.transform;
							smelter.m_produceEffects.Create(transform.position, transform.rotation);
							item.Save();
							inventory.Changed();
							return false;
						}
					}
					if (mustHaveItem)
					{
						return SpawnInsideContainer(mustHaveItem: false);
					}
					return true;
				}
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
		private static void UpdateSmelter_Prefix(Smelter __instance)
		{
			if (!AllInOne.Settings.StationRules) return;
			if (__instance == null || !Player.m_localPlayer || __instance.m_nview == null || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Stopwatch gameObjectStopwatch = Helper.GetGameObjectStopwatch(__instance.gameObject);
			if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds < 1000)
			{
				return;
			}
			gameObjectStopwatch.Restart();
			float val = 0f;
			bool flag = false;
			bool flag2 = false;
			switch (__instance.m_name)
			{
			case "$piece_charcoalkiln":
				if (Plugin._enableKiln.Value == Toggle.Off || Plugin._kilnAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._kilnRadius.Value;
				flag = Plugin._kilnIgnorePrivateAreaCheck.Value == Toggle.On;
				flag2 = true;
				break;
			case "$piece_smelter":
				if (Plugin._enableSmelter.Value == Toggle.Off || Plugin._smelterAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._smelterRadius.Value;
				flag = Plugin._smelterIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$piece_blastfurnace":
				if (Plugin._enableBlastFurnace.Value == Toggle.Off || Plugin._blastfurnaceAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._blastfurnaceRadius.Value;
				flag = Plugin._blastfurnaceIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$piece_spinningwheel":
				if (Plugin._enableSpinningWheel.Value == Toggle.Off || Plugin._spinningwheelAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._spinningwheelRadius.Value;
				flag = Plugin._spinningwheelIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$piece_windmill":
				if (Plugin._enableWindmill.Value == Toggle.Off || Plugin._windmillAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._windmillRadius.Value;
				flag = Plugin._windmillIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$piece_eitrrefinery":
				if (Plugin._enableEitrRefinery.Value == Toggle.Off || Plugin._eitrrefineryAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._eitrrefineryRadius.Value;
				flag = Plugin._eitrrefineryIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$piece_bathtub":
				if (Plugin._enableHotTub.Value == Toggle.Off)
				{
					return;
				}
				val = Plugin._hotTubRadius.Value;
				flag = Plugin._hotTubIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$cws_stone_kiln":
				if (!Plugin._hasOdinSteelWorks || Plugin._enableSteelKiln.Value == Toggle.Off || Plugin._steelKilnAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._steelKilnRadius.Value;
				flag = Plugin._steelKilnIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			case "$cws_slack_tub":
				if (!Plugin._hasOdinSteelWorks || Plugin._enableSteelSlackTub.Value == Toggle.Off || Plugin._steelSlackTubAutomation.Value == Automation.Deposit)
				{
					return;
				}
				val = Plugin._steelSlackTubRadius.Value;
				flag = Plugin._steelSlackTubIgnorePrivateAreaCheck.Value == Toggle.On;
				break;
			default:
				return;
			}
			val = Math.Min(50f, Math.Max(1f, val));
			int num = __instance.m_maxOre - __instance.GetQueueSize();
			int num2 = __instance.m_maxFuel - (int)Math.Ceiling(__instance.GetFuel());
			if ((bool)__instance.m_fuelItem && num2 > 0)
			{
				ItemDrop.ItemData itemData = __instance.m_fuelItem.m_itemData;
				int num3 = Helper.DeductItemFromAllNearbyContainers(__instance.gameObject, val, itemData, 1, !flag);
				for (int i = 0; i < num3; i++)
				{
					__instance.m_nview.InvokeRPC("RPC_AddFuel");
				}
			}
			if (num <= 0)
			{
				return;
			}
			List<Container> nearbyContainers = Helper.GetNearbyContainers(__instance.gameObject, val, !flag);
			foreach (Container item in nearbyContainers)
			{
				foreach (Smelter.ItemConversion item2 in __instance.m_conversion)
				{
					if (flag2)
					{
						bool flag3 = Plugin._kilnProcessAllWoods.Value == Toggle.Off;
						if (flag3)
						{
							string name = item2.m_from.m_itemData.m_shared.m_name;
							bool flag4 = ((name == "$item_finewood" || name == "$item_roundlog") ? true : false);
							flag3 = flag4;
						}
						if (flag3)
						{
							continue;
						}
						int num4 = ((Plugin._kilnProductThreshold.Value >= 0) ? Plugin._kilnProductThreshold.Value : 0);
						if (num4 > 0 && Helper.GetItemAmounts(Helper.GetNearbyItemsFromContainers(nearbyContainers), item2.m_to.m_itemData) >= num4)
						{
							return;
						}
					}
					ItemDrop.ItemData itemData2 = item2.m_from.m_itemData;
					int num5 = Helper.DeductItemFromContainerLeaveOne(item, itemData2);
					if (num5 > 0)
					{
						GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item2.m_from.gameObject.name);
						for (int j = 0; j < num5; j++)
						{
							__instance.m_nview.InvokeRPC("RPC_AddOre", itemPrefab.name, itemData2.m_cheated);
						}
						num -= num5;
						if (num == 0)
						{
							return;
						}
					}
				}
			}
		}

		private static bool DontProcessAllWoods(Smelter smelter, Smelter.ItemConversion itemConversion)
		{
			if (!AllInOne.Settings.StationRules || Plugin._enableKiln.Value == Toggle.Off) return false;
			bool flag = smelter.m_name == "$piece_charcoalkiln" && Plugin._kilnProcessAllWoods.Value == Toggle.Off;
			if (flag)
			{
				string name = itemConversion.m_from.m_itemData.m_shared.m_name;
				bool flag2 = ((name == "$item_finewood" || name == "$item_roundlog") ? true : false);
				flag = flag2;
			}
			return flag;
		}
	}
}
