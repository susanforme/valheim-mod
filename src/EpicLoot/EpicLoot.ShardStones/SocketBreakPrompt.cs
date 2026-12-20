using UnityEngine;

namespace EpicLoot.ShardStones;

public sealed class SocketBreakPrompt : ConfirmPrompt
{
	public static SocketBreakPrompt Create(Transform parent, string title, string body)
	{
		return ConfirmPrompt.Create<SocketBreakPrompt>(EpicAssets.SocketMessagePrefab, parent, title, body);
	}
}
