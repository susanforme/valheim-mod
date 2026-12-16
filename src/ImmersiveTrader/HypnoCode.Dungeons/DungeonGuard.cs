using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class DungeonGuard : MonoBehaviour
{
	[HarmonyPatch(typeof(Player), "OnDeath")]
	internal static class DeathPatch
	{
		private static bool Prefix(Player __instance)
		{
			try
			{
				if (__instance == null || __instance != Player.m_localPlayer || !InOurDungeon(__instance))
				{
					return true;
				}
				__instance.SetHealth(__instance.GetMaxHealth());
				rescue = true;
				Host.Log.LogWarning("IT dung guard: a death in a dungeon was stopped (full health, the player is put out).");
				return false;
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung guard (death): " + ex.Message);
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "ApplyDamage")]
	internal static class DamagePatch
	{
		private static void Prefix(Character __instance, HitData hit)
		{
			try
			{
				Player player = __instance as Player;
				if (player == null || player != Player.m_localPlayer || hit == null || player.IsDead() || player.IsTeleporting())
				{
					return;
				}
				Difficulty.Scale(hit);
				if (!InOurDungeon(player))
				{
					return;
				}
				float health = player.GetHealth();
				float num = hit.GetTotalDamage() * Game.m_localDamgeTakenRate;
				if (!(num < health - 1f))
				{
					if (num > 0f)
					{
						hit.ApplyModifier(Mathf.Max(0f, (health - 1f) / num) * 0.99f);
					}
					rescue = true;
				}
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung guard: " + ex.Message);
			}
		}
	}

	internal const float TimeLimit = 1200f;

	internal const float LongestLimit = 1800f;

	private const string EnteredKey = "itdung_entered";

	private static readonly int[] WarnMinutes = new int[3] { 10, 5, 1 };

	private static bool rescue;

	private int warned = int.MaxValue;

	private float nextCheck;

	private float orphanSince = -1f;

	private const float OrphanGrace = 25f;

	private const string AskRoomRpc = "itdung_AskRoom";

	private const string RoomGoneRpc = "itdung_RoomGone";

	private static ZRoutedRpc registeredWith;

	private static ZDOID goneRoom = ZDOID.None;

	private static readonly FieldInfo AirAltitude = AccessTools.Field(typeof(Character), "m_maxAirAltitude");

	private static readonly FieldInfo TeleportCooldown = AccessTools.Field(typeof(Player), "m_teleportCooldown");

	private Player seen;

	private bool returning;

	private Vector3 spot;

	private float nextAsk;

	internal static float LimitOf(string template)
	{
		if (!string.Equals(template, "d_swamp", StringComparison.OrdinalIgnoreCase) && !string.Equals(template, "d_chasm", StringComparison.OrdinalIgnoreCase) && !string.Equals(template, "d_ice", StringComparison.OrdinalIgnoreCase) && !string.Equals(template, "d_ice_boss", StringComparison.OrdinalIgnoreCase))
		{
			return 1200f;
		}
		return 1800f;
	}

	internal static double SecondsLeft(Player player)
	{
		if (player == null || player.transform.position.y < 2500f || !player.m_customData.TryGetValue("itdung_entered", out var value) || !long.TryParse(value, out var result))
		{
			return -1.0;
		}
		TemplateRoom templateRoom = DungeonOf(player);
		return Math.Max(0.0, (double)LimitOf((templateRoom != null) ? templateRoom.TemplateName : "") - TimeSpan.FromTicks(ZNet.instance.GetTime().Ticks - result).TotalSeconds);
	}

	internal static TemplateRoom DungeonOf(Player player)
	{
		if (player == null)
		{
			return null;
		}
		TemplateRoom templateRoom = TemplateRoom.Nearest(player.transform.position, 260f);
		if (!(templateRoom != null) || !templateRoom.TemplateName.StartsWith("d_", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return templateRoom;
	}

	internal static bool InOurDungeon(Player player)
	{
		if (player == null || player.transform.position.y < 2500f)
		{
			return false;
		}
		if (!(DungeonOf(player) != null))
		{
			return DungeonRun.OnRunPlot(player);
		}
		return true;
	}

	private static void PutOut(Player player, TemplateRoom room, string message)
	{
		SEMan sEMan = player.GetSEMan();
		int[] array = new int[3]
		{
			SEMan.s_statusEffectBurning,
			SEMan.s_statusEffectPoison,
			SEMan.s_statusEffectSpirit
		};
		foreach (int nameHash in array)
		{
			if (sEMan.HaveStatusEffect(nameHash))
			{
				sEMan.RemoveStatusEffect(nameHash, quiet: true);
			}
		}
		player.SetHealth(player.GetMaxHealth());
		Travel.GoBack(player, (room != null) ? room.transform : player.transform);
		DungeonRun.End(player);
		TakeCryptItems(player);
		player.m_customData.Remove("itdung_entered");
		player.Message(MessageHud.MessageType.Center, message);
	}

	private static ZDOID RunRoom(Player player)
	{
		if (player == null || !player.m_customData.TryGetValue("itdung_run", out var value))
		{
			return ZDOID.None;
		}
		string[] array = value.Split(':');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return ZDOID.None;
		}
		return new ZDOID(result, result2);
	}

	internal static ZDO RunRoomZdo()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZDOMan.instance == null || !DungeonRun.OnRunPlot(localPlayer))
		{
			return null;
		}
		ZDOID zDOID = RunRoom(localPlayer);
		if (!(zDOID == ZDOID.None))
		{
			return ZDOMan.instance.GetZDO(zDOID);
		}
		return null;
	}

	private static void RegisterReturn()
	{
		ZRoutedRpc instance = ZRoutedRpc.instance;
		if (instance != null && instance != registeredWith)
		{
			registeredWith = instance;
			instance.Register<ZDOID>("itdung_AskRoom", OnAskRoom);
			instance.Register<ZDOID>("itdung_RoomGone", OnRoomGone);
		}
	}

	private static void OnAskRoom(long sender, ZDOID id)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer() && ZDOMan.instance != null)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(id);
			if (zDO == null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, "itdung_RoomGone", id);
			}
			else if (zDO.GetPrefab() == "itdung_room".GetStableHashCode())
			{
				ZDOMan.instance.ForceSendZDO(sender, id);
			}
		}
	}

	private static void OnRoomGone(long sender, ZDOID id)
	{
		goneRoom = id;
	}

	private void HoldOnReturn(Player player)
	{
		if (player != seen)
		{
			seen = player;
			returning = !DungeonRun.Arriving && DungeonRun.OnRunPlot(player);
			if (returning)
			{
				spot = player.transform.position;
				nextAsk = 0f;
				goneRoom = ZDOID.None;
				Host.Log.LogInfo("IT dung guard: back in the game in a dungeon at " + spot.ToString("0") + "; held until its room stands.");
			}
		}
		if (!returning)
		{
			return;
		}
		if (player.IsDead() || player.IsTeleporting() || !player.m_customData.ContainsKey("itdung_back"))
		{
			returning = false;
			return;
		}
		ZDOID zDOID = RunRoom(player);
		GameObject gameObject = ((zDOID != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDOID) : null);
		TemplateRoom templateRoom = ((gameObject != null) ? gameObject.GetComponent<TemplateRoom>() : null);
		int num;
		if (templateRoom != null && templateRoom.BuiltAt >= 0f)
		{
			num = ((Time.time - templateRoom.BuiltAt > 0.6f) ? 1 : 0);
			if (num != 0)
			{
				Physics.SyncTransforms();
			}
		}
		else
		{
			num = 0;
		}
		player.transform.position = spot;
		Rigidbody component = player.GetComponent<Rigidbody>();
		if (component != null)
		{
			component.position = spot;
			component.linearVelocity = Vector3.zero;
		}
		if (AirAltitude != null)
		{
			AirAltitude.SetValue(player, spot.y);
		}
		if (num != 0)
		{
			returning = false;
			Host.Log.LogInfo("IT dung guard: the room stands, the player is let go.");
		}
		else if (zDOID == ZDOID.None || goneRoom == zDOID)
		{
			if (!(TeleportCooldown != null) || !((float)TeleportCooldown.GetValue(player) < 2f))
			{
				returning = false;
				Host.Log.LogWarning("IT dung guard: the room of the player's run is gone; he is taken back.");
				PutOut(player, null, Host.T("The dungeon is gone. You are back where you started."));
			}
		}
		else if (Time.time >= nextAsk && ZRoutedRpc.instance != null)
		{
			nextAsk = Time.time + 1f;
			ZRoutedRpc.instance.InvokeRoutedRPC("itdung_AskRoom", zDOID);
		}
	}

	private void Update()
	{
		DungeonRun.Tick();
		RegisterReturn();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZNet.instance == null)
		{
			return;
		}
		HoldOnReturn(localPlayer);
		if (rescue)
		{
			rescue = false;
			PutOut(localPlayer, DungeonOf(localPlayer), Host.T("The crypt casts you out. You lost nothing."));
		}
		else
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + 1f;
			if (localPlayer.IsDead() || localPlayer.IsTeleporting())
			{
				return;
			}
			if (localPlayer.transform.position.y < 2500f)
			{
				if (localPlayer.m_customData.ContainsKey("itdung_entered"))
				{
					TakeCryptItems(localPlayer);
					localPlayer.m_customData.Remove("itdung_entered");
					DungeonRun.End(localPlayer);
				}
				warned = int.MaxValue;
				return;
			}
			TemplateRoom templateRoom = DungeonOf(localPlayer);
			if (templateRoom == null)
			{
				if (!DungeonRun.OnRunPlot(localPlayer))
				{
					orphanSince = -1f;
				}
				else if (DungeonRun.Arriving || TemplateRoom.Nearest(localPlayer.transform.position, 260f) != null)
				{
					orphanSince = -1f;
				}
				else if (orphanSince < 0f)
				{
					orphanSince = Time.time;
				}
				else if (Time.time - orphanSince > 25f)
				{
					orphanSince = -1f;
					Host.Log.LogWarning("IT dung guard: no dungeon round the player at " + localPlayer.transform.position.ToString("0") + "; he is taken back.");
					PutOut(localPlayer, null, Host.T("The dungeon is gone. You are back where you started."));
				}
				return;
			}
			orphanSince = -1f;
			long ticks = ZNet.instance.GetTime().Ticks;
			if (!localPlayer.m_customData.TryGetValue("itdung_entered", out var value) || !long.TryParse(value, out var result))
			{
				localPlayer.m_customData["itdung_entered"] = ticks.ToString();
				warned = int.MaxValue;
				return;
			}
			double num = (double)LimitOf(templateRoom.TemplateName) - TimeSpan.FromTicks(ticks - result).TotalSeconds;
			if (num <= 0.0)
			{
				PutOut(localPlayer, templateRoom, Host.T("Your time in the crypt is over."));
				return;
			}
			int[] warnMinutes = WarnMinutes;
			foreach (int num2 in warnMinutes)
			{
				if (num <= (double)(num2 * 60) && num2 < warned)
				{
					warned = num2;
					localPlayer.Message(MessageHud.MessageType.Center, (num2 == 1) ? Host.T("One minute left in the crypt.") : Host.F("{0} minutes left in the crypt.", num2));
				}
			}
		}
	}

	private static void TakeCryptItems(Player player)
	{
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem != null && allItem.m_dropPrefab != null && Array.IndexOf(Items.CryptOnly, allItem.m_dropPrefab.name) >= 0)
			{
				list.Add(allItem);
			}
		}
		foreach (ItemDrop.ItemData item in list)
		{
			inventory.RemoveItem(item);
		}
		if (list.Count > 0)
		{
			Host.Log.LogInfo("IT dung: " + list.Count + " crypt item(s) stayed in the crypt.");
		}
	}
}
