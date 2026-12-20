namespace EpicLoot.Abilities;

public static class PlayerExtensions_Abilities
{
	public static Ability GetAbility(this Player player, string abilityID)
	{
		AbilityController component = player.GetComponent<AbilityController>();
		if (component != null)
		{
			return component.GetCurrentAbility(abilityID);
		}
		return null;
	}

	public static T GetAbility<T>(this Player player, string abilityID) where T : Ability
	{
		return player.GetAbility(abilityID) as T;
	}
}
