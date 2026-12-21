namespace AllInOne;

// Player-owned effects run once on the gameplay client, including a listen host.
// Server authority and peer RPC polling remain independent of a local player.
internal static class PlayerDomain
{
	internal static void Tick()
	{
		if (!Settings.Ready || Settings.Dedicated || !Player.m_localPlayer || TeamRevival.Held(Player.m_localPlayer)) return;
		Diving.DiveSettings.Tick();
		Movement.ApplySwim();
		Movement.ApplyLand();
		Movement.ApplyRegen();
		AlwaysRun.HandleInput();
		AutoEat.HandleInput();
		AutoEat.Poll();
		SkillGain.Enforce();
		GuardianPower.Enforce();
	}
}
