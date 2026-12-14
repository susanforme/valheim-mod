using System;

namespace AdventureBackpacks.Configuration;

public class Waiting
{
	public event EventHandler StatusChanged;

	public void ConfigurationComplete(bool configDone)
	{
		if (configDone)
		{
			this.StatusChanged?.Invoke(this, EventArgs.Empty);
		}
	}
}
