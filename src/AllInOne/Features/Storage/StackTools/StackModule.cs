// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using UnityEngine;
using QuickStackStore;

namespace AllInOne;

internal static class StackModule
{
	internal static void Bind() => QSSConfig.LoadConfig();

	internal static void Initialize()
	{
		CompatibilitySupport.InitializeSlots();
		string text = "QuickStackStore.Resources";
		BorderRenderer.border = Helper.LoadSprite(text + ".border.png", new Rect(0f, 0f, 1024f, 1024f));
		TrashModule.trashSprite = Helper.LoadSprite(text + ".trash.png", new Rect(0f, 0f, 64f, 64f));
		TrashModule.bgSprite = Helper.LoadSprite(text + ".trashmask.png", new Rect(0f, 0f, 96f, 112f));
	}
}
