namespace AllInOne;

// These names are persisted in player or world saves. Keep them independent of the UI name.
internal static class SaveKeys
{
	internal const string GuardianPowers = "AllInOne.GuardianPowers";
	internal const string LockedSlots = "AllInOne.Inventory.LockedSlots";
	internal const string HomeCooldown = "AllInOne.Teleport.Cooldown.Home";
	internal const string PlayerCooldown = "AllInOne.Teleport.Cooldown.Player";
	internal const string MapCooldown = "AllInOne.Teleport.Cooldown.Map";

	internal const string SmelterPrefab = "AllInOne.Smelter.HeldPrefab";
	internal const string SmelterCount = "AllInOne.Smelter.HeldCount";
	internal const string BlueprintNoSupport = "AllInOne.Blueprint.NoSupport";
}
