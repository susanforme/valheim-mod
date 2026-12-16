using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal static class IconSizing
{
	internal static bool NoGpu => SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
}
