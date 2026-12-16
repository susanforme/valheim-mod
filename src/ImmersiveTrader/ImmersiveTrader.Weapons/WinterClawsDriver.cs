using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal sealed class WinterClawsDriver : MonoBehaviour
{
	private float next;

	private bool on;

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.25f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			if (on)
			{
				ScrollFx.PlateCount = null;
				ScrollFx.Sync(null);
				on = false;
			}
		}
		else if (WinterClaws.IsHeld(localPlayer))
		{
			ScrollFx.PlateCount = WinterClaws.Count;
			ScrollFx.Sync(new string[1] { "winterpaws" });
			on = true;
		}
		else if (on)
		{
			ScrollFx.Sync(new string[0]);
			ScrollFx.PlateCount = null;
			on = false;
		}
	}
}
