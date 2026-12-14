using System.Collections.Generic;

namespace ExtraSlots;

public static class LightenedSlots
{
	private static readonly List<int> m_affectedRows = new List<int>();

	public static bool IsEnabled => ExtraSlots.lightenedSlotsStartIndex.Value != 0;

	public static float WeightFactor => ExtraSlots.lightenedSlotsWeightFactor.Value;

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
		if (!IsEnabled || !SlotsProgression.IsPlayerKeyItemConditionMet(ExtraSlots.lightenedSlotsPlayerKey.Value, ExtraSlots.lightenedSlotsItemDiscovered.Value))
		{
			return;
		}
		for (int i = 0; i < Slots.InventoryHeightPlayer; i++)
		{
			if (!ExtraSlots.lightenedSlotsOnlyExtraRows.Value || i >= Slots.NativeInventoryHeight)
			{
				if (ExtraSlots.lightenedSlotsStartIndex.Value < 0 && i >= ExtraSlots.lightenedSlotsStartIndex.Value + Slots.InventoryHeightPlayer)
				{
					m_affectedRows.Add(i);
				}
				else if (ExtraSlots.lightenedSlotsStartIndex.Value > 0 && i >= ExtraSlots.lightenedSlotsStartIndex.Value - 1)
				{
					m_affectedRows.Add(i);
				}
			}
		}
	}
}
