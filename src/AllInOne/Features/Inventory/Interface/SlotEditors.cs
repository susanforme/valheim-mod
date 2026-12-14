using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

internal static class SlotEditors
{
	internal static void Register()
	{
		foreach (var entry in new[] { SlotSettings.vanillaSlotsOrder, SlotSettings.preventUniqueUtilityItemsEquip,
			SlotSettings.miscSlotsItemList, SlotSettings.miscSlotsItemBlackList, SlotSettings.foodSlotsItemList,
			SlotSettings.foodSlotsItemBlackList, SlotSettings.ammoSlotsItemList, SlotSettings.ammoSlotsItemBlackList })
		{
			entry.Description.Tags.OfType<ServerSync.ConfigurationManagerAttributes>().Single().CustomDrawer = Draw;
		}
	}

	private static void Draw(ConfigEntryBase entry)
	{
		using var skin = AllInOne.GameSkin.Use();
		var config = (ConfigEntry<string>)entry;
		bool ordered = config == SlotSettings.vanillaSlotsOrder;
		string[] values = config.Value.Split(',');
		if (ordered)
		{
			values = values.Select(value => value.Trim()).Where(Slots.vanillaSlots.Contains)
				.Concat(Slots.VanillaOrder.Split(',')).Distinct().ToArray();
		}
		bool enabled = GUI.enabled;
		bool editable = enabled && API.IsReady() && !AllInOne.Settings.Remote;
		bool changed = false;
		int remove = -1;
		bool insert = false;
		GUILayout.BeginVertical();
		try
		{
			GUI.enabled = editable;
			for (int i = 0; i < values.Length; i++)
			{
				GUILayout.BeginHorizontal();
				if (ordered)
				{
					GUILayout.Label(SlotName(values[i]), GUILayout.ExpandWidth(true));
					if (GUILayout.Button(Loc.T("SlotEditors.Move_up"), GUILayout.Width(64)) && i > 0)
					{
						(values[i], values[i - 1]) = (values[i - 1], values[i]);
						changed = true;
					}
					if (GUILayout.Button(Loc.T("SlotEditors.Move_down"), GUILayout.Width(64)) && i < values.Length - 1)
					{
						(values[i], values[i + 1]) = (values[i + 1], values[i]);
						changed = true;
					}
				}
				else
				{
					string text = GUILayout.TextField(values[i], GUILayout.ExpandWidth(true));
					changed |= values[i] != text;
					values[i] = text;
					if (GUILayout.Button(Loc.T("SlotEditors.Delete"), GUILayout.Width(64))) remove = i;
				}
				GUILayout.EndHorizontal();
			}
			if (!ordered) insert = GUILayout.Button(Loc.T("SlotEditors.Add_item"));
		}
		finally
		{
			GUI.enabled = enabled;
			GUILayout.EndVertical();
		}
		if (!editable || !(changed || insert || remove >= 0)) return;
		var items = values.ToList();
		if (remove >= 0) items.RemoveAt(remove);
		if (insert) items.Add("");
		config.Value = string.Join(",", items);
	}

	private static string SlotName(string id) => id switch
	{
		Slots.helmetSlotID => Loc.T("SlotEditors.Head"),
		Slots.chestSlotID => Loc.T("SlotEditors.Chest"),
		Slots.legsSlotID => Loc.T("SlotEditors.Legs"),
		Slots.shoulderSlotID => Loc.T("SlotEditors.Back"),
		Slots.utilitySlotID => Loc.T("SlotEditors.Utility"),
		Slots.trinketSlotID => Loc.T("SlotEditors.Trinket"),
		_ => id
	};
}
