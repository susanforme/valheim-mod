using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackNet
{
	private sealed class Order
	{
		internal long Id;

		internal long Player;

		internal long Asker;

		internal string What;

		internal string Name;

		internal Vector3 At;

		internal ZPackage Pack()
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(Id);
			zPackage.Write(What);
			zPackage.Write(Player);
			zPackage.Write(Name ?? "");
			zPackage.Write(At);
			zPackage.Write(Asker);
			return zPackage;
		}

		internal static Order Read(ZPackage p)
		{
			return new Order
			{
				Id = p.ReadLong(),
				What = p.ReadString(),
				Player = p.ReadLong(),
				Name = p.ReadString(),
				At = p.ReadVector3(),
				Asker = p.ReadLong()
			};
		}
	}

	internal const string Return = "return";

	internal const string Call = "call";

	internal const string Stop = "stop";

	internal const string Grave = "grave";

	internal const string Leash = "leash";

	internal const string Near = "near";

	internal const string Logout = "logout";

	internal const string Check = "check";

	private const string ServerRpc = "TD_JukiServer";

	private const string RunRpc = "TD_JukiRun";

	private const string ReplyRpc = "TD_JukiReply";

	private const string FxRpc = "TD_JukiFx";

	private static ZRoutedRpc registered;

	private static HashSet<int> hashes;

	private static readonly Dictionary<long, long> connection = new Dictionary<long, long>();

	private static readonly Dictionary<ZDOID, ZDO> none = new Dictionary<ZDOID, ZDO>();

	private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Objects = AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

	private static float tick;

	private static bool Server
	{
		get
		{
			if (ZNet.instance != null && ZNet.instance.IsServer())
			{
				return ZDOMan.instance != null;
			}
			return false;
		}
	}

	internal static void Register()
	{
		if (ZRoutedRpc.instance != null && registered != ZRoutedRpc.instance)
		{
			registered = ZRoutedRpc.instance;
			registered.Register<ZPackage>("TD_JukiServer", OnServer);
			registered.Register<ZPackage>("TD_JukiRun", OnRun);
			registered.Register<ZPackage>("TD_JukiReply", OnReply);
			registered.Register<ZPackage>("TD_JukiFx", OnFx);
		}
	}

	internal static void Show(long token, string kind, Vector3 at, float seconds, bool placing = false)
	{
		if (ZRoutedRpc.instance != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(token);
			zPackage.Write(kind);
			zPackage.Write(at);
			zPackage.Write(seconds);
			zPackage.Write(placing);
			ZRoutedRpc.instance.InvokeRoutedRPC(0L, "TD_JukiFx", zPackage);
		}
	}

	private static void OnFx(long sender, ZPackage p)
	{
		long token = p.ReadLong();
		PackKind packKind = PackKind.Find(p.ReadString());
		Vector3 at = p.ReadVector3();
		float num = p.ReadSingle();
		bool placing = p.ReadBool();
		if (num <= 0f)
		{
			PackSummonFx.Stop(token);
		}
		else if (packKind != null)
		{
			PackSummonFx.Show(token, packKind, at, num, placing);
		}
	}

	internal static void Ask(long id, string what)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && ZRoutedRpc.instance != null)
		{
			Order order = new Order
			{
				Id = id,
				What = what,
				Player = localPlayer.GetPlayerID(),
				Name = localPlayer.GetPlayerName(),
				At = localPlayer.transform.position
			};
			ZRoutedRpc.instance.InvokeRoutedRPC("TD_JukiServer", order.Pack());
		}
	}

	private static List<ZDO> Find(long id, bool carts)
	{
		if (hashes == null)
		{
			hashes = new HashSet<int>();
			PackKind[] all = PackKind.All;
			foreach (PackKind packKind in all)
			{
				hashes.Add(packKind.Prefab.GetStableHashCode());
			}
		}
		int stableHashCode = "TD_Juki_Cart".GetStableHashCode();
		List<ZDO> list = new List<ZDO>();
		foreach (ZDO value in Objects(ZDOMan.instance).Values)
		{
			int prefab = value.GetPrefab();
			if (!(carts ? (prefab != stableHashCode) : (!hashes.Contains(prefab))) && (id == 0L || value.GetLong("td_juki_id", 0L) == id))
			{
				list.Add(value);
			}
		}
		return list;
	}

	private static long Runner(ZDO zdo)
	{
		long owner = zdo.GetOwner();
		if (owner == 0L)
		{
			return 0L;
		}
		if (owner == ZDOMan.GetSessionID())
		{
			if (!(ZNetScene.instance != null) || !(ZNetScene.instance.FindInstance(zdo) != null))
			{
				return 0L;
			}
			return owner;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(owner);
		if (peer == null || !(Utils.DistanceXZ(peer.m_refPos, zdo.GetPosition()) < 96f))
		{
			return 0L;
		}
		return owner;
	}

	private static void OnServer(long sender, ZPackage package)
	{
		if (!Server)
		{
			return;
		}
		Order order = Order.Read(package);
		order.Asker = sender;
		List<ZDO> list = Find(order.Id, carts: false);
		if (list.Count == 0)
		{
			if ((order.What == "return" || order.What == "check") && !ZoneSystem.instance.GetGlobalKey(PackBeast.DeadKey(order.Id)))
			{
				Reply(sender, "gone", order.Id, 0f, 0.0, "");
			}
		}
		else if (!(order.What == "check"))
		{
			Dispatch(list[0], order);
		}
	}

	private static void Dispatch(ZDO zdo, Order order)
	{
		long num = Runner(zdo);
		if (num != 0L)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(num, "TD_JukiRun", order.Pack());
		}
		else
		{
			OnData(zdo, order);
		}
	}

	private static void OnRun(long sender, ZPackage package)
	{
		Order order = Order.Read(package);
		foreach (PackBeast item in PackBeast.All)
		{
			if (item != null && item.Id == order.Id && item.View.IsOwner())
			{
				item.Obey(order.What, order.Player, order.At, order.Asker);
				return;
			}
		}
		if (!Server)
		{
			return;
		}
		using List<ZDO>.Enumerator enumerator2 = Find(order.Id, carts: false).GetEnumerator();
		if (enumerator2.MoveNext())
		{
			OnData(enumerator2.Current, order);
		}
	}

	private static void OnData(ZDO zdo, Order order)
	{
		if (order.What == "logout")
		{
			if (zdo.GetLong("td_juki_hurt", 0L) > ZNet.instance.GetTime().Ticks || zdo.GetInt("td_juki_cargo") > 0 || zdo.GetLong("td_juki_panic", 0L) > ZNet.instance.GetTime().Ticks || zdo.GetLong(ZDOVars.s_user, 0L) != 0L)
			{
				return;
			}
			Destroy(zdo);
			foreach (ZDO item in Find(order.Id, carts: true))
			{
				Destroy(item);
			}
			Host.Log.LogInfo("[juki] " + (order.Id & 0xFFFF).ToString("x4") + " taken away: its owner left the world");
			return;
		}
		if (order.What == "return")
		{
			PackKind packKind = Kind(zdo);
			if (zdo.GetLong("td_juki_hurt", 0L) > ZNet.instance.GetTime().Ticks)
			{
				return;
			}
			if (zdo.GetInt("td_juki_cargo") > 0)
			{
				Reply(order.Asker, "no", order.Id, 0f, 0.0, "$td_juki_emptyfirst");
				return;
			}
			if (zdo.GetLong("td_juki_panic", 0L) > ZNet.instance.GetTime().Ticks)
			{
				Reply(order.Asker, "no", order.Id, 0f, 0.0, "$td_juki_panic");
				return;
			}
			float health = zdo.GetFloat(ZDOVars.s_health, packKind?.Health ?? 1f);
			double totalSeconds = (new DateTime(zdo.GetLong("td_juki_expire", 0L)) - ZNet.instance.GetTime()).TotalSeconds;
			Destroy(zdo);
			foreach (ZDO item2 in Find(order.Id, carts: true))
			{
				Destroy(item2);
			}
			Reply(order.Asker, "back", order.Id, health, totalSeconds, "");
			return;
		}
		zdo.SetOwner(ZDOMan.GetSessionID());
		if (order.What == "call")
		{
			zdo.Set(ZDOVars.s_follow, order.Name);
			zdo.Set(ZDOVars.s_patrol, value: false);
			zdo.Set("td_juki_grave", value: false);
		}
		else if (order.What == "stop" || order.What == "grave")
		{
			zdo.Set(ZDOVars.s_follow, "");
			zdo.Set(ZDOVars.s_patrol, value: true);
			zdo.Set(ZDOVars.s_patrolPoint, zdo.GetPosition());
			if (order.What == "grave")
			{
				zdo.Set("td_juki_grave", value: true);
			}
		}
		else if (order.What == "near")
		{
			zdo.Set("td_juki_grave", value: false);
		}
		else if (order.What == "leash")
		{
			zdo.SetPosition(order.At);
			foreach (ZDO item3 in Find(order.Id, carts: true))
			{
				item3.SetOwner(ZDOMan.GetSessionID());
				item3.SetPosition(order.At - Vector3.forward * 2.5f);
			}
		}
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
	}

	private static PackKind Kind(ZDO zdo)
	{
		int prefab = zdo.GetPrefab();
		PackKind[] all = PackKind.All;
		foreach (PackKind packKind in all)
		{
			if (packKind.Prefab.GetStableHashCode() == prefab)
			{
				return packKind;
			}
		}
		return null;
	}

	private static void Destroy(ZDO zdo)
	{
		zdo.SetOwner(ZDOMan.GetSessionID());
		ZDOMan.instance.DestroyZDO(zdo);
	}

	internal static void Reply(long to, string what, long id, float health, double life, string text)
	{
		if (to != 0L)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(what);
			zPackage.Write(id);
			zPackage.Write(health);
			zPackage.Write(life);
			zPackage.Write(text);
			ZRoutedRpc.instance.InvokeRoutedRPC(to, "TD_JukiReply", zPackage);
		}
	}

	private static void OnReply(long sender, ZPackage p)
	{
		string text = p.ReadString();
		long num = p.ReadLong();
		float health = p.ReadSingle();
		double val = p.ReadDouble();
		string msg = p.ReadString();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		if (text == "no")
		{
			localPlayer.Message(MessageHud.MessageType.Center, msg);
			return;
		}
		foreach (ItemDrop.ItemData allItem in localPlayer.GetInventory().GetAllItems())
		{
			if (PackKind.Of(allItem) != null && PackItem.Out(allItem) == num)
			{
				PackKind packKind = PackKind.Of(allItem);
				double timeSeconds = ZNet.instance.GetTimeSeconds();
				if (text == "back")
				{
					PackItem.SetBack(allItem, health, Math.Max(1.0, val), timeSeconds + 20.0);
				}
				else
				{
					PackItem.SetBack(allItem, PackItem.Health(allItem, packKind), PackItem.Life(allItem, PackBeast.Day() * 7.0), timeSeconds + 20.0);
				}
				Host.Log.LogInfo("[juki] " + packKind.Prefab + " " + (num & 0xFFFF).ToString("x4") + " back in its item (" + text + ")");
				break;
			}
		}
	}

	internal static void ServerTick(float dt)
	{
		if (!Server || ZRoutedRpc.instance == null)
		{
			return;
		}
		tick += dt;
		if (tick < 2f)
		{
			return;
		}
		tick = 0f;
		List<ZDO> list = Find(0L, carts: false);
		if (list.Count == 0)
		{
			return;
		}
		Dictionary<long, ZDO> dictionary = new Dictionary<long, ZDO>();
		foreach (ZDO allCharacterZDO in ZNet.instance.GetAllCharacterZDOS())
		{
			if (allCharacterZDO != null)
			{
				long num = allCharacterZDO.GetLong(ZDOVars.s_playerID, 0L);
				dictionary[num] = allCharacterZDO;
				if (num != 0L && allCharacterZDO.GetOwner() != 0L)
				{
					connection[num] = allCharacterZDO.GetOwner();
				}
			}
		}
		long ticks = ZNet.instance.GetTime().Ticks;
		foreach (ZDO item in list)
		{
			long num2 = item.GetLong("td_juki_owner", 0L);
			long num3 = item.GetLong("td_juki_id", 0L);
			if (num2 != 0L && num3 != 0L && connection.TryGetValue(num2, out var value) && value != ZDOMan.GetSessionID() && ZNet.instance.GetPeer(value) == null)
			{
				Dispatch(item, new Order
				{
					Id = num3,
					What = "logout",
					Player = num2,
					At = item.GetPosition()
				});
			}
			else
			{
				if (num2 == 0L || num3 == 0L || !dictionary.TryGetValue(num2, out var value2) || value2.GetBool(ZDOVars.s_dead))
				{
					continue;
				}
				Vector3 position = value2.GetPosition();
				float num4 = Utils.DistanceXZ(position, item.GetPosition());
				if (item.GetBool("td_juki_grave"))
				{
					if (num4 < 50f && Mathf.Abs(position.y - item.GetPosition().y) < 50f)
					{
						Dispatch(item, new Order
						{
							Id = num3,
							What = "near",
							Player = num2,
							At = position
						});
					}
				}
				else if (!(num4 <= 50f) && item.GetInt("td_juki_cargo") <= 0 && item.GetLong("td_juki_panic", 0L) <= ticks && item.GetLong(ZDOVars.s_user, 0L) == 0L && !(position.y > 3000f) && (WorldGenerator.instance == null || !(WorldGenerator.instance.GetHeight(position.x, position.z) < 29.5f)))
				{
					Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 3f;
					Vector3 at = position + vector + Vector3.up * 0.5f;
					Host.Log.LogInfo("[juki] " + (num3 & 0xFFFF).ToString("x4") + " is " + num4.ToString("0") + " m from its owner with empty bags: brought over");
					Dispatch(item, new Order
					{
						Id = num3,
						What = "leash",
						Player = num2,
						At = at
					});
				}
			}
		}
	}
}
