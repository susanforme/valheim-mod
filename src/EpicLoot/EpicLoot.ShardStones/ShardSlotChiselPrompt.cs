using UnityEngine;

namespace EpicLoot.ShardStones;

public sealed class ShardSlotChiselPrompt : ConfirmPrompt
{
	public static ShardSlotChiselPrompt Create(Transform parent, string title, string body)
	{
		return ConfirmPrompt.Create<ShardSlotChiselPrompt>(EpicAssets.SocketMessagePrefab, parent, title, body);
	}
}
