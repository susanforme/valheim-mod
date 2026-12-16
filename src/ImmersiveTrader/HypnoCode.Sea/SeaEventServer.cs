using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaEventServer : MonoBehaviour
{
	private sealed class Track
	{
		internal Vector3 Last;

		internal Vector3 Dir;

		internal Vector2s Zone;
	}

	internal sealed class Wish
	{
		internal int Pirates = -1;

		internal int Discharges = -1;

		internal int Fog = -1;

		internal int Drowned = -1;

		internal int Fader = -1;

		internal int Keeper = -1;

		internal int Tier = -1;
	}

	internal static SeaEventServer Instance;

	private readonly List<SeaEvent> events = new List<SeaEvent>();

	private readonly Dictionary<long, Track> tracks = new Dictionary<long, Track>();

	private readonly Dictionary<long, int> had = new Dictionary<long, int>();

	private float nextTick;

	private float nextBroadcast;

	private List<ZDO> leviathansKnown = new List<ZDO>();

	private float nextLeviathans;

	private ZDOMan seenFor;

	private int next;

	private readonly HashSet<ZDOID> captured = new HashSet<ZDOID>();

	private readonly HashSet<string> cleared = new HashSet<string>();

	private const float BarrelShare = 0.4f;

	private static double Now => ZNet.instance.GetTimeSeconds();

	internal void Taken(ZDOID id)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(id);
		foreach (SeaEvent @event in events)
		{
			@event.Parts.Remove(id);
			if (zDO == null)
			{
				continue;
			}
			foreach (ZDOID item in CrewOf(zDO))
			{
				@event.Parts.Remove(item);
			}
		}
		captured.Add(id);
	}

	private static List<ZDOID> CrewOf(ZDO hull)
	{
		List<ZDOID> list = new List<ZDOID>();
		for (int i = 0; i < 4; i++)
		{
			ZDOID zDOID = hull.GetZDOID(SeaNames.Key("crew" + i));
			if (!zDOID.IsNone())
			{
				list.Add(zDOID);
			}
		}
		return list;
	}

	private static void RemoveCrew(ZDO hull, List<ZDO> chars)
	{
		foreach (ZDOID item in CrewOf(hull))
		{
			ZDO zDO = ZDOMan.instance.GetZDO(item);
			if (zDO != null && !Loaded(zDO.GetPosition(), chars))
			{
				Remove(zDO);
			}
		}
	}

	private void CapturedShips(List<ZDO> chars)
	{
		if (captured.Count == 0 || chars.Count == 0)
		{
			return;
		}
		List<ZDOID> list = null;
		foreach (ZDOID item in captured)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(item);
			bool flag = false;
			if (zDO != null && zDO.IsValid())
			{
				foreach (ZDO @char in chars)
				{
					if (Flat(@char.GetPosition(), zDO.GetPosition()) <= 1000f)
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					continue;
				}
				SeaLog.Info("events: a captured pirate ship at " + zDO.GetPosition().ToString("0") + " is gone: no player within " + 1000f.ToString("0") + " m of it.");
				RemoveCrew(zDO, chars);
				Remove(zDO);
			}
			if (list == null)
			{
				list = new List<ZDOID>();
			}
			list.Add(item);
		}
		if (list == null)
		{
			return;
		}
		foreach (ZDOID item2 in list)
		{
			captured.Remove(item2);
		}
	}

	internal void ContractAsked(long sender, SeaContractWish wish)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || wish == null || wish.Key.Length == 0 || ZDOMan.instance == null || ZNetScene.instance == null)
		{
			return;
		}
		if (cleared.Contains(wish.Key))
		{
			SeaEventNet.ContractCleared(sender, wish.Key);
			return;
		}
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended && @event.Contract != null && @event.Contract.Key == wish.Key)
			{
				return;
			}
		}
		Vector3 vector = wish.Target - wish.From;
		vector.y = 0f;
		vector = SeaWater.Flat((vector.sqrMagnitude > 1f) ? vector : Vector3.forward);
		Vector3 vector2 = new Vector3(wish.Target.x, SeaWater.Level, wish.Target.z);
		Wish wish2 = new Wish
		{
			Discharges = (wish.Discharges ? 1 : 0),
			Fog = (wish.Fog ? 1 : 0),
			Drowned = (wish.Drowned ? 1 : 0),
			Fader = (wish.Fader ? 1 : 0),
			Tier = wish.Tier,
			Pirates = 0,
			Keeper = 0
		};
		if (wish.Kind != SeaKind.Den || SeaDens.Carried)
		{
			SeaDen den = ((wish.Kind == SeaKind.Den) ? new SeaDen
			{
				Island = wish.Island,
				Middle = vector2
			} : null);
			Make(vector2, vector, vector2 - vector * 200f, wish.Storm, wish.Kind, wish2, Now, wish, 0, den);
			Broadcast();
		}
	}

	internal void ContractEnded(string key)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		cleared.Remove(key);
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended && @event.Contract != null && @event.Contract.Key == key)
			{
				End(@event, Now);
			}
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");
		IDictionary dictionary = ((fieldInfo != null) ? (fieldInfo.GetValue(ZDOMan.instance) as IDictionary) : null);
		if (dictionary == null || SeaHost.ContractCargo == null)
		{
			return;
		}
		int stableHashCode = SeaHost.ContractCargo(arg: false).GetStableHashCode();
		int stableHashCode2 = SeaHost.ContractCargo(arg: true).GetStableHashCode();
		List<ZDO> list = new List<ZDO>();
		foreach (object value in dictionary.Values)
		{
			if (value is ZDO zDO && (zDO.GetPrefab() == stableHashCode || zDO.GetPrefab() == stableHashCode2) && zDO.GetString(SeaKeys.Contract) == key)
			{
				list.Add(zDO);
			}
		}
		foreach (ZDO item in list)
		{
			Remove(item);
		}
	}

	private void Contract(SeaEvent e, List<ZDO> chars, double now)
	{
		bool flag = false;
		foreach (ZDO @char in chars)
		{
			if (Flat(@char.GetPosition(), e.Pos) <= 1000f)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			End(e, now);
		}
		else if (e.Kind == SeaKind.Den)
		{
			Den(e, chars, now);
		}
		else
		{
			if (e.Kind != SeaKind.Monsters || !e.WaveDone)
			{
				return;
			}
			foreach (ZDOID part in e.Parts)
			{
				ZDO zDO = ZDOMan.instance.GetZDO(part);
				if (zDO != null && zDO.IsValid() && zDO.GetInt(SeaNames.Key("monster")) == 1)
				{
					return;
				}
			}
			cleared.Add(e.Contract.Key);
			foreach (ZDO char2 in chars)
			{
				if (char2.GetLong(ZDOVars.s_playerID, 0L) == e.Contract.Owner)
				{
					SeaEventNet.ContractCleared(char2.GetOwner(), e.Contract.Key);
				}
			}
			SeaLog.Info("contract: every monster of " + e.Contract.Key + " is dead.");
			End(e, now);
		}
	}

	private void Den(SeaEvent e, List<ZDO> chars, double now)
	{
		if (e.Den == null || !SeaDens.Carried)
		{
			return;
		}
		ZDO zDO = (e.IslandId.IsNone() ? null : ZDOMan.instance.GetZDO(e.IslandId));
		if (zDO == null || !zDO.IsValid())
		{
			foreach (ZDO @char in chars)
			{
				if (@char.GetLong(ZDOVars.s_playerID, 0L) == e.Contract.Owner && Flat(@char.GetPosition(), e.Den.Middle) <= 200f)
				{
					RaiseDen(e, reuse: true);
					break;
				}
			}
			return;
		}
		if (!SeaDens.KeeperDead(e.IslandId))
		{
			return;
		}
		cleared.Add(e.Contract.Key);
		foreach (ZDO char2 in chars)
		{
			if (char2.GetLong(ZDOVars.s_playerID, 0L) == e.Contract.Owner)
			{
				SeaEventNet.ContractCleared(char2.GetOwner(), e.Contract.Key);
			}
		}
		SeaLog.Info("contract: the keeper of the den of " + e.Contract.Key + " is dead.");
		End(e, now);
	}

	private static void RaiseDen(SeaEvent e, bool reuse)
	{
		e.IslandId = SeaDens.Raise(e.Den.Middle, e.Course, e.Den.Island, e.Tier, reuse);
		if (e.IslandId.IsNone())
		{
			SeaLog.Warn("events: the island of event #" + e.Index + " could not be made.");
		}
	}

	internal static List<ZDO> Leviathans()
	{
		return WorldRecords.Of("Leviathan");
	}

	internal static bool NearLeviathan(List<ZDO> leviathans, Vector3 at)
	{
		foreach (ZDO leviathan in leviathans)
		{
			if (Flat(leviathan.GetPosition(), at) <= 300f)
			{
				return true;
			}
		}
		return false;
	}

	private static bool LeviathanAt(Vector3 at, SeaDen den)
	{
		List<ZDO> leviathans = Leviathans();
		if (!NearLeviathan(leviathans, at))
		{
			if (den != null)
			{
				return NearLeviathan(leviathans, den.Middle);
			}
			return false;
		}
		return true;
	}

	private static void ClearLeviathans(SeaEvent e, List<ZDO> leviathans)
	{
		for (int num = leviathans.Count - 1; num >= 0; num--)
		{
			ZDO zDO = leviathans[num];
			Vector3 position = zDO.GetPosition();
			if (!(Flat(position, e.Pos) > 300f) || (e.Den != null && !(Flat(position, e.Den.Middle) > 300f)))
			{
				SeaLog.Info("events: a Leviathan at " + position.ToString("0") + " is taken out: event #" + e.Index + " runs near it.");
				Remove(zDO);
				leviathans.RemoveAt(num);
			}
		}
	}

	private static void WreckCargo(SeaEvent e)
	{
		SeaContractWish contract = e.Contract;
		string text = ((SeaHost.ContractCargo != null) ? SeaHost.ContractCargo(contract.Barrel) : null);
		GameObject gameObject = ((text != null) ? ZNetScene.instance.GetPrefab(text) : null);
		ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
		if (zNetView == null)
		{
			SeaLog.Warn("contract: no cargo item for " + contract.Key + ".");
			return;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");
		IDictionary dictionary = ((fieldInfo != null) ? (fieldInfo.GetValue(ZDOMan.instance) as IDictionary) : null);
		if (dictionary != null)
		{
			foreach (object value in dictionary.Values)
			{
				if (value is ZDO zDO && zDO.GetString(SeaKeys.Contract) == contract.Key && zDO.GetPrefab() == text.GetStableHashCode())
				{
					return;
				}
			}
		}
		if (!Spot(e, 10f, out var at))
		{
			at = e.Pos;
		}
		at.y = SeaWater.Level + 0.8f;
		int stableHashCode = text.GetStableHashCode();
		ZDO zDO2 = ZDOMan.instance.CreateNewZDO(at, stableHashCode);
		zDO2.Persistent = true;
		zDO2.Type = zNetView.m_type;
		zDO2.Distant = zNetView.m_distant;
		zDO2.SetPrefab(stableHashCode);
		zDO2.SetRotation(Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
		SeaContractCargo.Mark(zDO2, contract.Key, contract.Owner);
		SeaLog.Info("contract: the cargo of " + contract.Key + " floats among the wrecks at " + at.ToString("0") + ".");
	}

	private void Awake()
	{
		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void Update()
	{
		SeaEventNet.Ensure();
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer() || ZDOMan.instance == null || ZNetScene.instance == null || ZoneSystem.instance == null || !SeaWater.Ready)
		{
			return;
		}
		if (seenFor != ZDOMan.instance)
		{
			seenFor = ZDOMan.instance;
			events.Clear();
			tracks.Clear();
			had.Clear();
			captured.Clear();
			cleared.Clear();
			next = 0;
			leviathansKnown.Clear();
			try
			{
				Sweep();
			}
			catch (Exception ex)
			{
				SeaLog.Warn("events: sweeping the world failed: " + ex);
			}
		}
		try
		{
			LookForLeviathans();
		}
		catch (Exception ex2)
		{
			nextLeviathans = Time.time + 10f;
			SeaLog.Limited("sea.events.leviathans", "events: looking for Leviathans failed: " + ex2);
		}
		if (Time.time < nextTick)
		{
			return;
		}
		nextTick = Time.time + 1f;
		try
		{
			Tick();
		}
		catch (Exception ex3)
		{
			SeaLog.Limited("sea.events.server", "events: the server's tick failed: " + ex3);
		}
	}

	private void LookForLeviathans()
	{
		bool flag = false;
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			leviathansKnown.Clear();
			nextLeviathans = 0f;
		}
		else if (!(Time.time < nextLeviathans))
		{
			nextLeviathans = Time.time + 1f;
			leviathansKnown = Leviathans();
		}
	}

	private void Tick()
	{
		double now = Now;
		List<ZDO> allCharacterZDOS = ZNet.instance.GetAllCharacterZDOS();
		HashSet<long> hashSet = new HashSet<long>();
		foreach (ZDO item in allCharacterZDOS)
		{
			long num = item.GetLong(ZDOVars.s_playerID, 0L);
			ZDOID zDOID = item.GetZDOID(SeaKeys.Ship);
			if (num == 0L || zDOID.IsNone())
			{
				continue;
			}
			Vector3 vector = ZDOMan.instance.GetZDO(zDOID)?.GetPosition() ?? item.GetPosition();
			hashSet.Add(num);
			Vector2s zone = ZoneSystem.GetZone(vector);
			if (!tracks.TryGetValue(num, out var value))
			{
				tracks[num] = new Track
				{
					Last = vector,
					Zone = zone
				};
				continue;
			}
			Vector3 vector2 = vector - value.Last;
			vector2.y = 0f;
			float magnitude = vector2.magnitude;
			value.Last = vector;
			if (magnitude > 100f)
			{
				value.Zone = zone;
				continue;
			}
			if (magnitude > 0.5f)
			{
				Vector3 vector3 = vector2 / magnitude;
				value.Dir = ((value.Dir.sqrMagnitude < 0.01f) ? vector3 : Vector3.Lerp(value.Dir, vector3, 0.4f).normalized);
			}
			if (zone.x != value.Zone.x || zone.y != value.Zone.y)
			{
				value.Zone = zone;
				if (SeaWater.IsOcean(vector.x, vector.z))
				{
					Draw(item, num, zDOID, vector, value.Dir, allCharacterZDOS, now, item.GetInt(SeaKeys.Cargo) == 1);
				}
			}
		}
		List<long> list = new List<long>();
		foreach (long key in tracks.Keys)
		{
			if (!hashSet.Contains(key))
			{
				list.Add(key);
			}
		}
		foreach (long item2 in list)
		{
			tracks.Remove(item2);
		}
		CapturedShips(allCharacterZDOS);
		int leviathan = "Leviathan".GetStableHashCode();
		leviathansKnown.RemoveAll((ZDO z) => z == null || !z.IsValid() || z.GetPrefab() != leviathan);
		for (int num2 = events.Count - 1; num2 >= 0; num2--)
		{
			SeaEvent seaEvent = events[num2];
			if (!seaEvent.Ended)
			{
				ClearLeviathans(seaEvent, leviathansKnown);
			}
			if (!seaEvent.Ended && seaEvent.Contract == null && now - seaEvent.Start >= 900.0)
			{
				End(seaEvent, now);
			}
			if (!seaEvent.Ended && (seaEvent.Kind == SeaKind.Monsters || (seaEvent.Contract != null && seaEvent.Contract.Wave)) && !seaEvent.WaveDone)
			{
				Wave(seaEvent, allCharacterZDOS, now);
			}
			if (!seaEvent.Ended && seaEvent.Contract != null)
			{
				Contract(seaEvent, allCharacterZDOS, now);
			}
			if (seaEvent.Ended)
			{
				Clean(seaEvent, allCharacterZDOS);
				if (seaEvent.Drowned && !Loaded(seaEvent.Pos, allCharacterZDOS) && !Near(seaEvent, allCharacterZDOS))
				{
					seaEvent.Drowned = false;
					seaEvent.Fader = false;
					nextBroadcast = 0f;
				}
				if (now - seaEvent.EndedAt > 25.0 && seaEvent.Parts.Count == 0 && !seaEvent.Drowned && (seaEvent.Kind != SeaKind.Shoal || !Loaded(seaEvent.Pos, allCharacterZDOS)))
				{
					SeaLog.Info("events: " + seaEvent?.ToString() + " is gone.");
					events.RemoveAt(num2);
					nextBroadcast = 0f;
				}
			}
		}
		if (Time.time >= nextBroadcast)
		{
			nextBroadcast = Time.time + 2f;
			Broadcast();
		}
	}

	private bool Running(long player)
	{
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended && @event.Locked.Contains(player))
			{
				return true;
			}
		}
		return false;
	}

	private bool Crowded(Vector3 at)
	{
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended && Flat(@event.Pos, at) < 600f)
			{
				return true;
			}
		}
		return false;
	}

	private void Draw(ZDO zdo, long player, ZDOID ship, Vector3 pos, Vector3 dir, List<ZDO> chars, double now, bool cargo)
	{
		if (dir.sqrMagnitude < 0.01f || EnvMan.instance == null)
		{
			return;
		}
		int day = EnvMan.instance.GetDay(now);
		if (zdo.GetInt(SeaKeys.Day, -1) == day || (had.TryGetValue(player, out var value) && value == day) || Running(player))
		{
			return;
		}
		foreach (SeaEvent @event in events)
		{
			if (!@event.Ended && @event.Ship.Equals(ship))
			{
				return;
			}
		}
		float num = (cargo ? 0.075f : 0.009375f);
		float num2 = SeaSettings.PirateRate(cargo);
		bool flag = UnityEngine.Random.value < num;
		if (!flag && (num2 <= 1f || UnityEngine.Random.value >= num * (num2 - 1f) / (1f - num)))
		{
			return;
		}
		int tier = EventTier();
		if (!Pick(tier, out var storm, out var kind))
		{
			return;
		}
		if (kind != SeaKind.Pirates)
		{
			if (!flag)
			{
				return;
			}
		}
		else if (flag && num2 < 1f && UnityEngine.Random.value >= num2)
		{
			return;
		}
		Vector3 at = Ahead(pos, dir, storm);
		SeaDen den = null;
		if (!Room(pos, dir, storm, kind, tier, (kind == SeaKind.Den) ? SeaDens.Draw(tier) : 0, ref at, ref den))
		{
			SeaLog.Info("events: a " + kind.ToString() + " was drawn but there is no deep open water " + 200f.ToString("0") + " m ahead of the ship: none.");
			return;
		}
		if (LeviathanAt(at, den))
		{
			SeaLog.Info("events: a " + kind.ToString() + " was drawn but a Leviathan is within " + 300f.ToString("0") + " m: none.");
			return;
		}
		if (Crowded(at))
		{
			SeaLog.Info("events: a " + kind.ToString() + " was drawn but another event runs within " + 600f.ToString("0") + " m: none.");
			return;
		}
		SeaEvent seaEvent = Make(at, dir, pos, storm, kind, null, now, null, tier, den);
		if (!cargo)
		{
			SeaLog.Info("events: event #" + seaEvent.Index + " was drawn by a ship with no cargo.");
		}
		seaEvent.Ship = ship;
		seaEvent.Locked.Add(player);
		foreach (ZDO @char in chars)
		{
			if (@char.GetZDOID(SeaKeys.Ship).Equals(ship))
			{
				long num3 = @char.GetLong(ZDOVars.s_playerID, 0L);
				if (num3 != 0L)
				{
					seaEvent.Locked.Add(num3);
				}
			}
		}
		had[player] = day;
		SeaEventNet.Day(zdo.GetOwner(), day);
		Broadcast();
	}

	private static Vector3 Ahead(Vector3 from, Vector3 dir, bool storm)
	{
		Vector3 result = from + SeaWater.Flat(dir) * (200f + (storm ? 150f : 0f));
		result.y = SeaWater.Level;
		return result;
	}

	private static bool WaterFor(Vector3 at, bool storm, SeaKind kind)
	{
		if (storm)
		{
			return SeaWater.OpenWater(at, 150f, 14f);
		}
		return kind switch
		{
			SeaKind.Pirates => SeaWater.OpenWater(at, 50f, 10f),
			SeaKind.Shoal => SeaWater.OpenWater(at, 70f, 14f),
			_ => SeaWater.OpenWater(at, 40f, 10f),
		};
	}

	private static bool Room(Vector3 from, Vector3 dir, bool storm, SeaKind kind, int tier, int island, ref Vector3 at, ref SeaDen den)
	{
		if (kind != SeaKind.Den)
		{
			return WaterFor(at, storm, kind);
		}
		if (!SeaDens.Carried || !SeaDens.Find(from, dir, island, tier, out var middle))
		{
			return false;
		}
		den = new SeaDen
		{
			Island = island,
			Middle = middle
		};
		if (storm)
		{
			if (tier < 7 || (island >= 5 && island != 8))
			{
				return WaterFor(at, storm: true, kind);
			}
			return SeaAshWater.Open(at, 150f, 14f);
		}
		at = new Vector3(middle.x, SeaWater.Level, middle.z);
		return true;
	}

	internal static int EventTier()
	{
		int num = SeaProgress.Tier();
		if (num <= 1 || UnityEngine.Random.value < 0.5f)
		{
			return num;
		}
		return UnityEngine.Random.Range(Mathf.Max(1, num - 3), num);
	}

	private static bool Pick(int tier, out bool storm, out SeaKind kind)
	{
		storm = false;
		kind = SeaKind.Shoal;
		bool flag = EnvMan.IsDay();
		if (!SeaProgress.Open)
		{
			return SeaSettings.Shoals & flag;
		}
		storm = SeaSettings.Storms && UnityEngine.Random.value < 0.5f;
		float num = UnityEngine.Random.value * 100f;
		if (SeaDens.Carried && tier <= SeaDens.MaxTier)
		{
			if (storm)
			{
				kind = ((!(num < 25f)) ? ((num < 50f) ? SeaKind.Wrecks : ((num < 75f) ? SeaKind.Pirates : SeaKind.Den)) : SeaKind.Monsters);
			}
			else
			{
				int num2;
				if (num < 27.2f)
				{
					num2 = 2;
				}
				else
				{
					num2 = ((num < 53.6f) ? 3 : ((num < 72f) ? 1 : ((!(num < 80f)) ? 4 : 0)));
				}
				kind = (SeaKind)num2;
				if (kind == SeaKind.Shoal && (!flag || !SeaSettings.Shoals))
				{
					float num3 = UnityEngine.Random.value * 73.6f;
					kind = ((num3 < 27.2f) ? SeaKind.Pirates : ((num3 < 45.6f) ? SeaKind.Wrecks : ((!(num3 < 53.6f)) ? SeaKind.Den : SeaKind.Monsters)));
				}
			}
		}
		else if (storm)
		{
			kind = ((!(num < 33f)) ? ((num < 66f) ? SeaKind.Wrecks : SeaKind.Pirates) : SeaKind.Monsters);
		}
		else
		{
			int num4;
			if (num < 34f)
			{
				num4 = 2;
			}
			else
			{
				num4 = ((num < 67f) ? 3 : ((num < 90f) ? 1 : 0));
			}
			kind = (SeaKind)num4;
			if (kind == SeaKind.Shoal && (!flag || !SeaSettings.Shoals))
			{
				float num5 = UnityEngine.Random.value * 67f;
				kind = ((num5 < 34f) ? SeaKind.Pirates : ((num5 < 57f) ? SeaKind.Wrecks : SeaKind.Monsters));
			}
		}
		return true;
	}

	private static bool Toss(int wanted)
	{
		if (wanted >= 0)
		{
			return wanted == 1;
		}
		return UnityEngine.Random.value < 0.5f;
	}

	private SeaEvent Make(Vector3 at, Vector3 dir, Vector3 from, bool storm, SeaKind kind, Wish wish, double now, SeaContractWish contract = null, int tier = 0, SeaDen den = null)
	{
		bool flag = wish != null;
		if (wish == null)
		{
			wish = new Wish();
		}
		SeaEvent seaEvent = new SeaEvent
		{
			Index = ++next,
			Storm = storm,
			Kind = kind,
			Pos = at,
			Start = now,
			Forced = flag,
			Contract = contract
		};
		seaEvent.Yaw = Quaternion.LookRotation(SeaWater.Flat(dir)).eulerAngles.y;
		ref int tier2 = ref seaEvent.Tier;
		int num;
		if (wish.Tier > 0)
		{
			num = wish.Tier;
		}
		else
		{
			num = ((tier > 0) ? tier : EventTier());
		}
		tier2 = num;
		seaEvent.Den = den;
		seaEvent.Course = SeaWater.Flat(dir);
		seaEvent.Discharges = storm && Toss(wish.Discharges);
		seaEvent.Drowned = (storm ? (wish.Drowned != 0) : (kind != SeaKind.Shoal && Toss(wish.Drowned)));
		seaEvent.Fader = seaEvent.Drowned && Toss(wish.Fader);
		seaEvent.Fog = !storm && kind != SeaKind.Shoal && Toss(wish.Fog);
		seaEvent.Keeper = kind == SeaKind.Shoal && Toss(wish.Keeper);
		seaEvent.Pirates = ((wish.Pirates >= 0) ? wish.Pirates : UnityEngine.Random.Range(0, SeaRules.PirateSets.Length));
		events.Add(seaEvent);
		switch (kind)
		{
		case SeaKind.Monsters:
			if (contract == null)
			{
				Wrecks(seaEvent, 3);
				Crates(seaEvent, 2);
			}
			break;
		case SeaKind.Wrecks:
			Wrecks(seaEvent, UnityEngine.Random.Range(9, 12));
			if (contract == null)
			{
				Crates(seaEvent, 4);
			}
			else if (!contract.AsDrawn)
			{
				WreckCargo(seaEvent);
			}
			else if (contract.Crates > 0)
			{
				Crates(seaEvent, contract.Crates);
			}
			break;
		case SeaKind.Pirates:
			PirateShips(seaEvent, from, dir);
			break;
		case SeaKind.Den:
			if (den != null)
			{
				RaiseDen(seaEvent, contract != null);
			}
			break;
		}
		SeaLog.Info("events: " + seaEvent?.ToString() + ((contract != null) ? (", of the contract " + contract.Key) : (flag ? ", made by the console" : ", ahead of a ship with cargo")) + "; " + seaEvent.Parts.Count + " object(s).");
		return seaEvent;
	}

	private static ZDO NewZdo(SeaEvent e, string prefabName, Vector3 pos, Quaternion rot)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
		ZNetView zNetView = ((prefab != null) ? prefab.GetComponent<ZNetView>() : null);
		if (zNetView == null)
		{
			return null;
		}
		int stableHashCode = prefabName.GetStableHashCode();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(pos, stableHashCode);
		zDO.Persistent = true;
		zDO.Type = zNetView.m_type;
		zDO.Distant = zNetView.m_distant;
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(rot);
		zDO.Set(SeaKeys.Event, e.Index);
		zDO.Set(SeaKeys.Start, pos);
		e.Parts.Add(zDO.m_uid);
		return zDO;
	}

	private static bool Spot(SeaEvent e, float clear, out Vector3 at)
	{
		SeaBand seaBand = SeaBand.Of(e);
		for (int i = 0; i < 16; i++)
		{
			if (e.Storm && (e.Contract == null || e.Contract.AsDrawn))
			{
				at = seaBand.At(UnityEngine.Random.Range(0f - seaBand.HalfLength + 10f, seaBand.HalfLength - 10f), UnityEngine.Random.Range(0f - seaBand.HalfWidth + 10f, seaBand.HalfWidth - 10f));
			}
			else
			{
				float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num = UnityEngine.Random.Range(15f, 60f);
				at = e.Pos + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
			}
			at.y = SeaWater.Level;
			if (SeaWater.OpenWater(at, clear, 10f))
			{
				return true;
			}
		}
		at = e.Pos;
		return false;
	}

	private static void Wrecks(SeaEvent e, int count)
	{
		string[] array = SeaWrecks.Pool();
		for (int i = 0; i < count; i++)
		{
			if (array.Length != 0 && Spot(e, 20f, out var at))
			{
				NewZdo(e, array[UnityEngine.Random.Range(0, array.Length)], at, Quaternion.Euler(UnityEngine.Random.Range(-7f, 7f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-9f, 9f)));
			}
		}
	}

	private static void Crates(SeaEvent e, int count)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("CargoCrate");
		Container container = ((prefab != null) ? (prefab.GetComponent<Container>() ?? prefab.GetComponentInChildren<Container>(includeInactive: true)) : null);
		if (container == null)
		{
			SeaLog.Warn("events: the game has no CargoCrate: no crates.");
			return;
		}
		bool flag = ZNetScene.instance.GetPrefab(SeaNames.Barrel) != null;
		for (int i = 0; i < count; i++)
		{
			if (Spot(e, 15f, out var at))
			{
				at.y = SeaWater.Level + 0.6f;
				bool flag2 = flag && UnityEngine.Random.value < 0.4f;
				ZDO zDO = NewZdo(e, flag2 ? SeaNames.Barrel : "CargoCrate", at, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
				if (zDO != null)
				{
					Inventory inventory = new Inventory("sea crate", null, container.m_width, container.m_height);
					string text = SeaLoot.Fill(inventory, e.Tier);
					ZPackage zPackage = new ZPackage();
					inventory.Save(zPackage);
					zDO.Set(ZDOVars.s_items, zPackage.GetArray());
					zDO.Set(ZDOVars.s_addedDefaultItems, value: true);
					zDO.Set(SeaNames.Key("filled"), 1);
					SeaLog.Info("events: a " + (flag2 ? "barrel" : "crate") + " of tier " + e.Tier + ": " + text);
				}
			}
		}
	}

	private static long Nearest(List<ZDO> chars, Vector3 at)
	{
		long result = 0L;
		float num = float.MaxValue;
		foreach (ZDO @char in chars)
		{
			float num2 = Flat(@char.GetPosition(), at);
			if (num2 < num)
			{
				num = num2;
				result = @char.GetOwner();
			}
		}
		return result;
	}

	private static void PirateShips(SeaEvent e, Vector3 from, Vector3 dir)
	{
		int[] array = ((e.Contract != null && e.Contract.Ships.Length != 0) ? e.Contract.Ships : SeaRules.PirateSets[e.Pirates]);
		List<ZDO> list = new List<ZDO>();
		Vector3 vector = SeaWater.Flat(dir);
		string prey = "Karve";
		List<ZDO> allCharacterZDOS = ZNet.instance.GetAllCharacterZDOS();
		foreach (ZDO item in allCharacterZDOS)
		{
			ZDOID zDOID = item.GetZDOID(SeaKeys.Ship);
			ZDO zDO = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO != null && !(Flat(zDO.GetPosition(), from) > 30f))
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(zDO.GetPrefab());
				if (prefab != null)
				{
					prey = prefab.name;
				}
				break;
			}
		}
		for (int i = 0; i < array.Length; i++)
		{
			float num;
			if (array.Length == 1)
			{
				num = 0f;
			}
			else
			{
				num = ((i == 0) ? (-1f) : 1f);
			}
			bool flag = false;
			for (int j = 0; j < 16; j++)
			{
				if (flag)
				{
					break;
				}
				float y;
				if (num != 0f)
				{
					y = num * UnityEngine.Random.Range(9f, 45f);
				}
				else
				{
					y = ((j == 0) ? 0f : UnityEngine.Random.Range(-45f, 45f));
				}
				Vector3 vector2 = from + Quaternion.Euler(0f, y, 0f) * vector * 200f;
				vector2.y = SeaWater.Level;
				if (SeaWater.OpenWater(vector2, 50f, 10f))
				{
					HullProfile hullProfile = HullProfile.ForTier(e.Tier, prey);
					ZDO zDO2 = NewZdo(e, hullProfile.Prefab, new Vector3(vector2.x, SeaWater.Level + 0.4f, vector2.z), Quaternion.LookRotation(SeaWater.Flat(from - vector2), Vector3.up));
					if (zDO2 == null)
					{
						SeaLog.Warn("events: no hull " + hullProfile.Prefab + ".");
						break;
					}
					PirateSpawner.Mark(zDO2, e.Tier, array[i]);
					zDO2.Set(SeaNames.Key("pending"), 1);
					if (e.Contract != null)
					{
						zDO2.Set(SeaNames.Key("aware"), 1);
						zDO2.Set(SeaNames.Key("hunter"), 1);
					}
					zDO2.Set(SeaNames.Key("boarder"), Nearest(allCharacterZDOS, vector2));
					zDO2.SetOwner(0L);
					list.Add(zDO2);
					flag = true;
				}
			}
			if (!flag)
			{
				SeaLog.Info("events: no open water for a pirate ship of event #" + e.Index + ".");
			}
		}
		if (e.Contract != null && list.Count > 0)
		{
			ZDO zDO3 = list[UnityEngine.Random.Range(0, list.Count)];
			zDO3.Set(SeaKeys.Contract, e.Contract.Key);
			zDO3.Set(SeaKeys.ContractOwner, e.Contract.Owner);
			zDO3.Set(SeaKeys.ContractBarrel, e.Contract.Barrel ? 1 : 0);
		}
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	private void Wave(SeaEvent e, List<ZDO> chars, double now)
	{
		ZDO zDO = null;
		SeaBand seaBand = SeaBand.Of(e);
		foreach (ZDO @char in chars)
		{
			ZDOID zDOID = @char.GetZDOID(SeaKeys.Ship);
			ZDO zDO2 = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO2 != null)
			{
				Vector3 position = zDO2.GetPosition();
				if (e.Storm ? seaBand.Inside(position) : (Flat(position, e.Pos) <= 100f))
				{
					zDO = zDO2;
					break;
				}
			}
		}
		bool flag = e.Contract == null || e.Contract.AsDrawn;
		if (flag && e.WaveAt <= 0.0)
		{
			if (zDO != null)
			{
				e.WaveAt = now + 20.0;
				SeaLog.Info("events: a ship has come to event #" + e.Index + ": the monsters come in " + 20f.ToString("0") + " s.");
			}
		}
		else
		{
			if (now < e.WaveAt)
			{
				return;
			}
			Vector3 vector = ((flag && zDO != null) ? zDO.GetPosition() : e.Pos);
			int num = 0;
			StringBuilder stringBuilder = new StringBuilder();
			string[] wave = SeaTiers.Of(e.Tier).Wave;
			foreach (string text in wave)
			{
				if (ZNetScene.instance.GetPrefab(text) == null)
				{
					continue;
				}
				for (int j = 0; j < 16; j++)
				{
					float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
					float num2 = UnityEngine.Random.Range(45f, 80f);
					Vector3 vector2 = vector + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
					vector2.y = SeaWater.Level;
					if (!SeaWater.OpenWater(vector2, 25f, 14f))
					{
						continue;
					}
					ZDO zDO3 = NewZdo(e, text, new Vector3(vector2.x, SeaWater.Level - 1f, vector2.z), Quaternion.LookRotation(SeaWater.Flat(vector - vector2), Vector3.up));
					if (zDO3 != null)
					{
						zDO3.Set(SeaKeys.Start, e.Pos);
						zDO3.Set(SeaNames.Key("monster"), 1);
						if (!flag)
						{
							zDO3.Set(SeaNames.Key("hunter"), 1);
						}
						num++;
						stringBuilder.Append(text).Append(' ');
					}
					break;
				}
			}
			if (num == 0)
			{
				e.WaveAt = now + 10.0;
				SeaLog.Limited("sea.events.wave", "events: no monster of event #" + e.Index + " could be made (no deep open water 45-80 m round the ship, or none in the game); again in 10 s.");
				return;
			}
			e.WaveDone = true;
			SeaLog.Info("events: the wave of event #" + e.Index + ": " + stringBuilder.ToString().Trim() + ".");
			if (e.Contract == null || !e.Contract.Wave)
			{
				return;
			}
			foreach (ZDO char2 in chars)
			{
				if (char2.GetLong(ZDOVars.s_playerID, 0L) == e.Contract.Owner)
				{
					SeaEventNet.ContractCleared(char2.GetOwner(), e.Contract.Key + "#wave");
				}
			}
		}
	}

	private void End(SeaEvent e, double now)
	{
		e.Ended = true;
		e.EndedAt = now;
		e.Locked.Clear();
		SeaLog.Info("events: the time of " + e?.ToString() + " is up.");
		nextBroadcast = 0f;
	}

	private static bool Loaded(Vector3 p, List<ZDO> chars)
	{
		foreach (ZDO @char in chars)
		{
			if (ZNetScene.InActiveArea(p, ZoneSystem.GetZone(@char.GetPosition())))
			{
				return true;
			}
		}
		return false;
	}

	private static bool Near(SeaEvent e, List<ZDO> chars)
	{
		SeaBand seaBand = SeaBand.Of(e);
		foreach (ZDO @char in chars)
		{
			if (seaBand.Outside(@char.GetPosition()) <= 100f)
			{
				return true;
			}
		}
		return false;
	}

	private static void Clean(SeaEvent e, List<ZDO> chars)
	{
		for (int num = e.Parts.Count - 1; num >= 0; num--)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(e.Parts[num]);
			if (zDO == null || !zDO.IsValid())
			{
				e.Parts.RemoveAt(num);
			}
			else if (!Loaded(zDO.GetPosition(), chars))
			{
				RemoveCrew(zDO, chars);
				Remove(zDO);
				e.Parts.RemoveAt(num);
			}
		}
	}

	private static void Remove(ZDO zdo)
	{
		zdo.SetOwner(ZDOMan.GetSessionID());
		ZDOMan.instance.DestroyZDO(zdo);
	}

	private void Sweep()
	{
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");
		IDictionary dictionary = ((fieldInfo != null) ? (fieldInfo.GetValue(ZDOMan.instance) as IDictionary) : null);
		if (dictionary == null)
		{
			return;
		}
		List<ZDO> list = new List<ZDO>();
		foreach (object value in dictionary.Values)
		{
			if (value is ZDO zDO)
			{
				if (zDO.GetInt(SeaKeys.Captured) == 1)
				{
					captured.Add(zDO.m_uid);
				}
				else if (zDO.GetInt(SeaKeys.Event) != 0)
				{
					list.Add(zDO);
				}
			}
		}
		HashSet<ZDOID> kept = new HashSet<ZDOID>();
		foreach (ZDOID item in captured)
		{
			ZDO zDO2 = ZDOMan.instance.GetZDO(item);
			if (zDO2 == null)
			{
				continue;
			}
			foreach (ZDOID item2 in CrewOf(zDO2))
			{
				kept.Add(item2);
			}
		}
		list.RemoveAll((ZDO z) => kept.Contains(z.m_uid));
		foreach (ZDO item3 in list)
		{
			Remove(item3);
		}
		if (list.Count > 0)
		{
			SeaLog.Info("events: the world starts: " + list.Count + " object(s) of earlier events taken away.");
		}
	}

	private void Broadcast()
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(events.Count);
		double now = Now;
		foreach (SeaEvent @event in events)
		{
			@event.Write(zPackage, now);
		}
		SeaEventNet.List(zPackage);
	}

	internal void Made(ZPackage p)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		int num = p.ReadInt();
		ZDOID item = p.ReadZDOID();
		foreach (SeaEvent @event in events)
		{
			if (@event.Index == num)
			{
				if (!@event.Parts.Contains(item))
				{
					@event.Parts.Add(item);
				}
				break;
			}
		}
	}

	internal void Force(ZPackage p)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZNetScene.instance == null)
		{
			return;
		}
		Vector3 vector = p.ReadVector3();
		Vector3 vector2 = p.ReadVector3();
		bool storm = p.ReadBool();
		SeaKind seaKind = (SeaKind)p.ReadInt();
		Wish wish = new Wish
		{
			Pirates = p.ReadInt(),
			Discharges = p.ReadInt(),
			Fog = p.ReadInt(),
			Drowned = p.ReadInt(),
			Fader = p.ReadInt(),
			Keeper = p.ReadInt(),
			Tier = p.ReadInt()
		};
		Vector3 at = Ahead(vector, vector2, storm);
		int island = ((seaKind == SeaKind.Den) ? p.ReadInt() : 0);
		if (seaKind == SeaKind.Den && SeaDens.Clear != null)
		{
			SeaDens.Clear(vector + SeaWater.Flat(vector2) * 280f);
		}
		SeaDen den = null;
		if (!Room(vector, vector2, storm, seaKind, wish.Tier, island, ref at, ref den))
		{
			SeaLog.Warn("events: the console asked for a " + seaKind.ToString() + ", but there is no deep open water there (" + at.x.ToString("0") + ", " + at.z.ToString("0") + "): none.");
			return;
		}
		if (LeviathanAt(at, den))
		{
			SeaLog.Warn("events: the console asked for a " + seaKind.ToString() + ", but a Leviathan is within " + 300f.ToString("0") + " m (" + at.x.ToString("0") + ", " + at.z.ToString("0") + "): none.");
			return;
		}
		double now = Now;
		ZNet.instance.GetAllCharacterZDOS();
		for (int num = events.Count - 1; num >= 0; num--)
		{
			if (!(Flat(events[num].Pos, at) >= 600f))
			{
				foreach (ZDOID part in events[num].Parts)
				{
					ZDO zDO = ZDOMan.instance.GetZDO(part);
					if (zDO == null || !zDO.IsValid())
					{
						continue;
					}
					for (int i = 0; i < 4; i++)
					{
						ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
						ZDO zDO2 = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
						if (zDO2 != null)
						{
							Remove(zDO2);
						}
					}
					Remove(zDO);
				}
				SeaLog.Info("events: " + events[num]?.ToString() + " is taken away: the console makes another there.");
				events.RemoveAt(num);
			}
		}
		Make(at, vector2, vector, storm, seaKind, wish, now, null, 0, den);
		Broadcast();
	}
}
