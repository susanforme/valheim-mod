using System;
using System.Reflection;
using HarmonyLib;

namespace HypnoCode.Sea;

internal static class SeaStraumr
{
	private static bool done;

	internal static Func<Ship, bool> Held;

	internal static void Ensure()
	{
		if (done)
		{
			return;
		}
		done = true;
		try
		{
			Harmony harmony = new Harmony("hypnocode.sea.straumr");
			HarmonyMethod prefix = new HarmonyMethod(AccessTools.Method(typeof(SeaStraumr), "NotForPirates"));
			int num = 0;
			string[][] array = new string[2][]
			{
				new string[2] { "Straumr.BoatAnchor", "Hold" },
				new string[2] { "Straumr.BoatYaw", "Swing" }
			};
			foreach (string[] array2 in array)
			{
				Type type = AccessTools.TypeByName(array2[0]);
				if (!(type == null))
				{
					MethodInfo methodInfo = AccessTools.Method(type, array2[1]);
					if (methodInfo == null)
					{
						SeaLog.Warn("pirates: this Straumr has no " + array2[0] + "." + array2[1] + ": it may hold the pirate ships.");
					}
					else
					{
						harmony.Patch(methodInfo, prefix);
						num++;
					}
				}
			}
			if (num > 0)
			{
				SeaLog.Info("pirates: Straumr is here: its anchor and its swing are skipped for the pirate hulls (" + num + " of 2).");
			}
		}
		catch (Exception ex)
		{
			SeaLog.Warn("pirates: Straumr's anchor could not be skipped for the pirate hulls: " + ex.Message);
		}
	}

	private static bool NotForPirates(Ship __0)
	{
		if (!(__0 == null))
		{
			if (!PirateShip.Is(__0))
			{
				if (Held != null)
				{
					return !Held(__0);
				}
				return true;
			}
			return false;
		}
		return true;
	}
}
