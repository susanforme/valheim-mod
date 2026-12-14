using Valheim_Build_Camera;

namespace AllInOne;

internal static class Modules
{
	private static readonly Valheim_Build_CameraPlugin Camera = new Valheim_Build_CameraPlugin();

	internal static void InitializeBuilding()
	{
		new ExtraSnapsMadeEasy.ExtraSnapsPlugin().Initialize();
		Camera.Initialize();
	}

	internal static void Tick()
	{
		Camera.Tick();
		if (ExtraSnapsMadeEasy.ExtraSnapsPlugin.Instance.ShouldUpdateExtraSnaps)
			ExtraSnapsMadeEasy.ExtraSnapPoints.ExtraSnapsAdder.AddExtraSnapPoints("AllInOne settings changed");
	}
	internal static void Shutdown() => Camera.Shutdown();
}
