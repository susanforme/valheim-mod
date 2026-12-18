namespace AllInOne;

// Latch exhaustion even while stationary. Releasing movement cannot bypass recovery.
internal struct SprintRecovery
{
	private bool recovering;

	internal bool Ready(float stamina, float maximum)
	{
		if (stamina <= 1f || maximum <= 0f) recovering = true;
		else if (stamina >= maximum * .30) recovering = false;
		return !recovering;
	}
}
