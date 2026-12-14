// Adapted for AllInOne from blacks7ar-WieldEquipmentWhileSwimming. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.Equipment
{

	internal static class Swimming
	{
		private enum UseOptions
		{
			All,
			WeaponsOnly,
			ToolsOnly,
			Custom
		}

		// Scope the exception to equipment calls. Movement and stamina still see actual swimming.
		[HarmonyPatch]
		internal static class EquipmentScope
		{
			private static IEnumerable<MethodBase> TargetMethods()
			{
				yield return AccessTools.Method(typeof(Humanoid), "EquipItem");
				yield return AccessTools.Method(typeof(Humanoid), "UpdateEquipment");
			}

			[ThreadStatic] internal static Humanoid Current;

			private static void Prefix(Humanoid __instance, out Humanoid __state)
			{
				__state = Current;
				Current = __instance;
			}

			private static void Finalizer(Humanoid __state) => Current = __state;
		}

		[HarmonyPatch(typeof(Character), "IsSwimming")]
		internal static class SwimmingCheck
		{
			private static void Postfix(Character __instance, ref bool __result)
			{
				if (!__result || !enabled.Value || !ReferenceEquals(__instance, EquipmentScope.Current) ||
					!__instance.IsPlayer() || !AllInOne.Settings.Ready) return;
				var player = EquipmentScope.Current;
				if (!Allowed(player.GetRightItem()) || !Allowed(player.GetLeftItem()))
					player.HideHandItems();
				__result = false;
			}

			private static readonly EquipmentList Exclusions = new();
			private static readonly EquipmentList Custom = new();

			private static bool Allowed(ItemDrop.ItemData item)
			{
				if (item == null) return true;
				string name = item.m_dropPrefab ? item.m_dropPrefab.name : "";
				if (Exclusions.Contains(_blackList.Value, name)) return false;
				return _useOptions.Value switch
				{
					UseOptions.All => true,
					UseOptions.ToolsOnly => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Tool,
					UseOptions.WeaponsOnly => item.IsWeapon(),
					UseOptions.Custom => Custom.Contains(_useCustom.Value, name),
					_ => false
				};
			}
		}

		private static ConfigEntry<bool> enabled;
		private static ConfigEntry<UseOptions> _useOptions;

		private static ConfigEntry<string> _useCustom;

		private static ConfigEntry<string> _blackList;

		internal static void Bind()
		{
			enabled = AllInOne.Settings.Bind("Swimming - 2- General", "Enabled", true, Loc.T("Swimming.Enabled"), Loc.T("config.Swimming.Enabled.help"));
			_useOptions = AllInOne.Settings.Bind("Swimming - 2- General", "Allow", UseOptions.All, Loc.T("Swimming.Allow"), Loc.T("config.Swimming.Allow.help"));
			_useCustom = AllInOne.Settings.Bind("Swimming - 2- General", "Custom", "Hammer,AxeBronze,Hoe,PickaxeAntler", Loc.T("Swimming.Custom"), Loc.T("config.Swimming.Custom.help"));
			_blackList = AllInOne.Settings.Bind("Swimming - 2- General", "Black List", "Hoe", Loc.T("Swimming.Black_List"), Loc.T("config.Swimming.Black_List.help"));
		}
	}
}
