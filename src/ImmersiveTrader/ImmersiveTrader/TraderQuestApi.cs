using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderQuestApi
{
	public const int ApiVersion = 1;

	public static bool HasListeners => QuestPanelRequested != null;

	public static event Action<TraderQuestContext>? QuestPanelRequested;

	public static IReadOnlyList<TraderInfo> GetTraders()
	{
		return TraderRegistry.Traders.Select(ToInfo).ToList();
	}

	public static bool TryGetTraderPosition(string traderId, out Vector3 position)
	{
		return TraderLocationDirectory.TryGet(traderId, out position);
	}

	public static bool TryGetTrader(string traderId, out TraderInfo info)
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId);
		info = ((traderDefinition == null) ? null : ToInfo(traderDefinition));
		return traderDefinition != null;
	}

	internal static bool Raise(TraderQuestContext context)
	{
		Action<TraderQuestContext> questPanelRequested = QuestPanelRequested;
		if (questPanelRequested == null)
		{
			return false;
		}
		Delegate[] invocationList = questPanelRequested.GetInvocationList();
		for (int i = 0; i < invocationList.Length; i++)
		{
			Action<TraderQuestContext> action = (Action<TraderQuestContext>)invocationList[i];
			try
			{
				action(context);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError($"TraderQuestApi subscriber failed: {arg}");
			}
		}
		return true;
	}

	private static TraderInfo ToInfo(TraderDefinition d)
	{
		return new TraderInfo(d.Id, d.Name, d.Biome, d.BiomeTier, d.Theme);
	}
}
