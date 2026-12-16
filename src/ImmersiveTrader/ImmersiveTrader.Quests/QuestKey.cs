using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestKey
{
	private static int openFrame = -10;

	internal static bool Clear => Time.frameCount - openFrame > 1;

	private static bool Open()
	{
		if (!QuestWindow.IsOpen && !QuestReader.IsOpen && !StoreGui.IsVisible() && !InventoryGui.IsVisible())
		{
			if (TextViewer.instance != null)
			{
				return TextViewer.instance.IsVisible();
			}
			return false;
		}
		return true;
	}

	internal static void Watch()
	{
		if (Open())
		{
			openFrame = Time.frameCount;
		}
	}
}
