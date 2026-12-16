using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class StoneCommand
{
	internal static bool Run(string[] args, Terminal context)
	{
		if (args.Length < 2 || args[0] != "spawn" || (args[1] != "stag" && args[1] != "greyling"))
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ZNetScene.instance)
		{
			context.AddString("Enter a world first.");
			return true;
		}
		int result = 1;
		if (args.Length > 2 && (!int.TryParse(args[2], out result) || result < 1 || result > 10))
		{
			context.AddString("it spawn " + args[1] + " [1-10]");
			return true;
		}
		string text = ((args[1] == "stag") ? "IT_StoneStag" : "IT_StoneGreyling");
		GameObject prefab = ZNetScene.instance.GetPrefab(text);
		if (!prefab)
		{
			context.AddString(text + " is not registered; see the log.");
			return true;
		}
		for (int i = 0; i < result; i++)
		{
			Vector3 vector = localPlayer.transform.position + localPlayer.transform.forward * (6f + (float)(i / 3) * 3f) + localPlayer.transform.right * ((float)(i % 3 - 1) * 2.5f);
			vector.y = ZoneSystem.instance.GetGroundHeight(vector) + 0.2f;
			Object.Instantiate(prefab, vector, Quaternion.LookRotation(-localPlayer.transform.forward));
		}
		context.AddString("Spawned " + result + " x " + text + ".");
		return true;
	}
}
