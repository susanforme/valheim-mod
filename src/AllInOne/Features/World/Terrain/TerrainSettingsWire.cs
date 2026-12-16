using System.Reflection;

namespace AllInOne;

// The vanilla payload identifies a prefab. Clone it before applying transmitted
// flags so that a single dig never changes the shared tool for the next player.
internal static class TerrainSettingsWire
{
	private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
	internal static TerrainOp.Settings Copy(TerrainOp.Settings source) => (TerrainOp.Settings)Clone.Invoke(source, null);

	public static void WriteFlags(TerrainOp.Settings settings, ZPackage package)
	{
		package.Write(NetworkProtocol.CaveFlags);
		package.Write(settings.m_level);
		package.Write(settings.m_raise);
		package.Write(settings.m_smooth);
		package.Write(settings.m_paintCleared);
		package.Write(settings.m_paintHeightCheck);
	}

	public static void ReadFlags(ref TerrainOp.Settings settings, ZPackage package)
	{
		// The DirtyHoe extension may follow these flags. Leave its cursor
		// untouched if a packet contains only that extension.
		int start = package.GetPos();
		if (package.Size() - start < 9) return;
		if (package.ReadInt() != NetworkProtocol.CaveFlags)
		{
			package.SetPos(start);
			return;
		}
		settings = Copy(settings);
		settings.m_level = package.ReadBool();
		settings.m_raise = package.ReadBool();
		settings.m_smooth = package.ReadBool();
		settings.m_paintCleared = package.ReadBool();
		settings.m_paintHeightCheck = package.ReadBool();
	}
}
