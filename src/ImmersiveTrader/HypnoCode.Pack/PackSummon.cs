using System;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackSummon
{
	private const float Seconds = 3f;

	private const float Nearest = 2f;

	private const float Farthest = 8f;

	private const float Step = 0.5f;

	private const float Half = 0.71f;

	private const float Uneven = 0.5f;

	private static ItemDrop.ItemData item;

	private static Player summoner;

	private static string kind;

	private static Vector3 spot;

	private static float left;

	private static long token;

	private static int mask;

	internal static bool Pending(ItemDrop.ItemData asked)
	{
		if (asked != null)
		{
			return asked == item;
		}
		return false;
	}

	private static void Say(Player player, string text)
	{
		player.Message(MessageHud.MessageType.Center, text);
	}

	private static string Refusal(Player player, ItemDrop.ItemData asked)
	{
		if (PackItem.Out(asked) != 0L || Pending(asked))
		{
			return "$td_juki_alreadyout";
		}
		if (item != null || PackItem.Active(player) != null)
		{
			return "$td_juki_another";
		}
		double num = PackItem.Ready(asked) - ZNet.instance.GetTimeSeconds();
		if (num > 0.0 && num <= 20.0)
		{
			return PackText.T("$td_juki_wait", Mathf.CeilToInt((float)num));
		}
		return null;
	}

	internal static void Use(Player player, ItemDrop.ItemData asked)
	{
		if (player.IsDead() || player.IsTeleporting() || Pending(asked))
		{
			return;
		}
		if (PackItem.Out(asked) != 0L && PackItem.Active(player) == asked)
		{
			PackBar.Do(player, PackAction.Return);
			return;
		}
		string text = Refusal(player, asked);
		if (text != null)
		{
			Say(player, text);
			return;
		}
		if (!Spot(player, out var point, out var reason))
		{
			Host.Log.LogInfo("[juki] no summoning here: " + reason);
			Say(player, "$td_juki_nowhere");
			return;
		}
		item = asked;
		summoner = player;
		kind = PackKind.Of(asked).Key;
		spot = point;
		left = 3f;
		token = DateTime.UtcNow.Ticks ^ (player.GetPlayerID() << 20);
		PackNet.Show(token, kind, spot, 3f, placing: true);
		Host.Log.LogInfo("[juki] summoning " + kind + " at " + spot.ToString("F1"));
	}

	internal static void Tick(float dt)
	{
		if (item == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer != summoner || ZNet.instance == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || !localPlayer.GetInventory().ContainsItem(item))
		{
			Cancel();
			return;
		}
		left -= dt;
		if (!(left > 0f))
		{
			ItemDrop.ItemData itemData = item;
			item = null;
			summoner = null;
			Vector3 forward = localPlayer.transform.position - spot;
			forward.y = 0f;
			PackItem.Deploy(localPlayer, itemData, spot + Vector3.up * 0.1f, (forward.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(forward) : Quaternion.identity);
		}
	}

	internal static void Cancel()
	{
		if (item != null)
		{
			item = null;
			summoner = null;
			PackNet.Show(token, kind, spot, 0f);
			Host.Log.LogInfo("[juki] summoning given up");
		}
	}

	private static bool Ground(Vector3 from, float reach, out RaycastHit hit)
	{
		return Physics.Raycast(from, Vector3.down, out hit, reach, mask, QueryTriggerInteraction.Ignore);
	}

	private static bool Wet(Vector3 ground)
	{
		if (ground.y < 3000f && ground.y < ZoneSystem.instance.m_waterLevel - 0.05f)
		{
			return true;
		}
		return Floating.GetLiquidLevel(ground + Vector3.up * 0.05f, 0f) > ground.y + 0.05f;
	}

	internal static bool Spot(Player player, out Vector3 point, out string reason)
	{
		point = Vector3.zero;
		reason = null;
		if (mask == 0)
		{
			mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
		}
		if (Ship.GetLocalShip() != null || player.IsAttachedToShip())
		{
			reason = "the player is on a boat";
			return false;
		}
		Vector3 vector = player.GetLookDir();
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.01f)
		{
			vector = player.transform.forward;
			vector.y = 0f;
		}
		vector.Normalize();
		string reason2 = "no ground there";
		for (int i = 0; i <= 11; i++)
		{
			float y = ((i == 0) ? 0f : (((i % 2 == 1) ? 1f : (-1f)) * 30f * (float)((i + 1) / 2)));
			Vector3 vector2 = Quaternion.Euler(0f, y, 0f) * vector;
			for (float num = 2f; num <= 8.01f; num += 0.5f)
			{
				if (Free(player.transform.position + vector2 * num, out point, out reason2))
				{
					return true;
				}
			}
		}
		point = Vector3.zero;
		reason = reason2;
		return false;
	}

	private static bool Free(Vector3 from, out Vector3 point, out string reason)
	{
		point = Vector3.zero;
		reason = null;
		if (!Ground(from + Vector3.up * 2f, 7f, out var hit))
		{
			reason = "no ground there";
			return false;
		}
		point = hit.point;
		float num = point.y;
		float num2 = point.y;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (!Ground(new Vector3(point.x + (float)i * 0.71f, point.y + 0.6f, point.z + (float)j * 0.71f), 1.2f, out var hit2))
				{
					reason = "not flat";
					return false;
				}
				if (hit2.collider.GetComponentInParent<Ship>() != null)
				{
					reason = "a boat";
					return false;
				}
				if (Wet(hit2.point))
				{
					reason = "water";
					return false;
				}
				num = Mathf.Min(num, hit2.point.y);
				num2 = Mathf.Max(num2, hit2.point.y);
			}
		}
		if (num2 - num > 0.5f)
		{
			reason = "not flat (" + (num2 - num).ToString("0.00") + " m)";
			return false;
		}
		if (Physics.CheckBox(point + Vector3.up * 1.05f, new Vector3(0.71f, 0.5f, 0.71f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
		{
			reason = "no room";
			return false;
		}
		return true;
	}
}
