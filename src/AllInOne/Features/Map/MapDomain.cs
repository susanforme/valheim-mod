namespace AllInOne;

internal static class MapDomain
{
	internal static Player Viewer { get; private set; }
	internal static Minimap Map { get; private set; }
	private static ZDOMan manager;
	internal static void Initialize() => Compass.Initialize();

	internal static void Tick()
	{
		VehicleNames.Tick();
		MapShareChannel.Poll();
		if (Settings.Dedicated) return;
		var player = Player.m_localPlayer;
		var map = Minimap.instance;
		if (!Settings.Ready || !player || !map)
		{
			if (!ReferenceEquals(Map, null)) Clear();
			return;
		}
		if (!ReferenceEquals(Viewer, player) || !ReferenceEquals(Map, map) || manager != ZDOMan.instance)
		{
			Clear();
			Viewer = player;
			Map = map;
			manager = ZDOMan.instance;
		}
		MapShare.Poll();
		MapPins.Poll();
		AutoPins.Poll();
		DungeonPins.Poll();
		PortalPins.Poll();
		MistlandsPins.Poll();
		Compass.Tick();
	}

	internal static void Draw() => Compass.Draw();

	private static void Clear()
	{
		Viewer = null;
		Map = null;
		manager = null;
		Compass.Reset();
		MapShare.Reset();
		MapPins.Reset();
		PortalPins.Reset();
	}

	internal static void Shutdown()
	{
		if (!Settings.Dedicated) Clear();
		VehicleNames.Reset();
		MapShareChannel.Reset();
	}
}
