using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn;
using Jotunn.Managers;

namespace PlanBuild.Plans;

internal class PlanBlacklist
{
	private static readonly List<string> Names = new List<string>();

	private static readonly List<int> Hashes = new List<int>();

	public static void Init()
	{
		Reload();
		Config.PlanBlacklistConfig.SettingChanged += (_, _) => Reload();
		SynchronizationManager.OnAdminStatusChanged += PlanManager.UpdateKnownRecipes;
	}

	public static void Reload()
	{
		Names.Clear();
		Hashes.Clear();
		foreach (string item in from x in Config.PlanBlacklistConfig.Value.Split(new char[1] { ',' })
			select x.Trim() into x
			where !string.IsNullOrEmpty(x)
			select x)
		{
			int stableHashCode = item.GetStableHashCode();
			if (!Hashes.Contains(stableHashCode))
			{
				Logger.LogDebug("Adding " + item + " to plan blacklist");
				Names.Add(item);
				Hashes.Add(stableHashCode);
			}
		}
		PlanManager.UpdateKnownRecipes();
	}

	public static List<string> GetNames()
	{
		return Names.OrderBy((string x) => x).ToList();
	}

	public static void Add(string name) => PlanAuthority.Run(PlanAction.AddExclusion, default, null, prefab: name);

	public static void Remove(string name) => PlanAuthority.Run(PlanAction.RemoveExclusion, default, null, prefab: name);

	internal static bool Excluded(string name) => Hashes.Contains(name.GetStableHashCode());

	internal static void Change(string name, bool add)
	{
		var names = GetNames();
		if (add && !names.Contains(name)) names.Add(name);
		if (!add) names.Remove(name);
		Config.PlanBlacklistConfig.Value = string.Join(",", names.OrderBy(x => x));
	}

	public static bool Contains(PlanPiecePrefab planPiecePrefab)
	{
		if (PlanAuthority.Admin)
		{
			return false;
		}
		if (!planPiecePrefab.OriginalPiece)
		{
			return false;
		}
		return Hashes.Contains(planPiecePrefab.OriginalHash);
	}

	public static bool Contains(Piece piece)
	{
		if (PlanAuthority.Admin)
		{
			return false;
		}
		if (!piece)
		{
			return false;
		}
		int stableHashCode = piece.name.Split(new char[1] { '(' })[0].Trim().GetStableHashCode();
		return Hashes.Contains(stableHashCode);
	}

	public static bool Contains(string pieceName)
	{
		if (PlanAuthority.Admin)
		{
			return false;
		}
		if (string.IsNullOrEmpty(pieceName))
		{
			return false;
		}
		int stableHashCode = pieceName.GetStableHashCode();
		return Hashes.Contains(stableHashCode);
	}
}
