namespace ImmersiveTrader.Roots;

internal static class OvenMachine
{
	internal static RnrFoodMachine Of(Smelter smelter)
	{
		if (!smelter)
		{
			return null;
		}
		return smelter.GetComponent<RnrFoodMachine>();
	}
}
