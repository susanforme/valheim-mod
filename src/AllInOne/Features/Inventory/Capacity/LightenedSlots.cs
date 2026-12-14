using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;

namespace AllInOne.InventoryFeatures;

public static class LightenedSlots
{
	private static readonly List<int> m_affectedRows = new List<int>();

	public static bool IsEnabled => SlotSettings.lightenedSlotsStartIndex.Value != 0;

	public static float WeightFactor => SlotSettings.lightenedSlotsWeightFactor.Value;

	public static bool IsRowAffected(int row)
	{
		return IsEnabled && m_affectedRows.Contains(row);
	}

	public static void UpdateState()
	{
		UpdateAffectedRows();
		InventoryInteraction.UpdateTotalWeight();
	}

	public static void UpdateAffectedRows()
	{
		m_affectedRows.Clear();
		if (!IsEnabled || !SlotsProgression.IsPlayerKeyItemConditionMet(SlotSettings.lightenedSlotsPlayerKey.Value, SlotSettings.lightenedSlotsItemDiscovered.Value))
		{
			return;
		}
		for (int i = 0; i < Slots.InventoryHeightPlayer; i++)
		{
			if (!SlotSettings.lightenedSlotsOnlyExtraRows.Value || i >= Slots.NativeInventoryHeight)
			{
				if (SlotSettings.lightenedSlotsStartIndex.Value < 0 && i >= SlotSettings.lightenedSlotsStartIndex.Value + Slots.InventoryHeightPlayer)
				{
					m_affectedRows.Add(i);
				}
				else if (SlotSettings.lightenedSlotsStartIndex.Value > 0 && i >= SlotSettings.lightenedSlotsStartIndex.Value - 1)
				{
					m_affectedRows.Add(i);
				}
			}
		}
	}
}
