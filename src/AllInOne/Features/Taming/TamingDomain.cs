using System;
using AllInOne.Domestication;
using AllInOne.Pantry;

namespace AllInOne;

internal static class TamingDomain
{
	internal static bool IsServerPatch(Type type) =>
		type.Namespace == typeof(TameModule).Namespace || type.Namespace == typeof(PantryModule).Namespace ||
		type == typeof(Patch_Tameable_DecreaseRemainingTime) || type == typeof(TamedBuildDamage);

	internal static void Initialize()
	{
		TameModule.Initialize();
		PantryModule.Initialize();
	}

	internal static void Tick()
	{
		TameModule.Tick();
		PantryModule.Tick();
		TransportModule.Tick();
		if (!Settings.Dedicated) PassThroughTamed.Poll();
	}

	internal static void LateTick() => PantryModule.LateTick();

	internal static void Shutdown()
	{
		TransportModule.Shutdown();
		PantryModule.Shutdown();
		TameModule.Shutdown();
	}
}
