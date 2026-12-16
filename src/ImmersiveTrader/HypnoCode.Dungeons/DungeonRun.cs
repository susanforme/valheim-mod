using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class DungeonRun
{
	private sealed class Asking
	{
		internal Player Player;

		internal string Template;

		internal int Level;

		internal int Id;

		internal float Since;

		internal Vector3 Back;

		internal float BackYaw;
	}

	[HarmonyPatch(typeof(Minimap), "UpdateExplore")]
	internal static class MapPatch
	{
		private static bool Prefix(Player player)
		{
			if (player == null || !player.m_customData.ContainsKey("itdung_back"))
			{
				return true;
			}
			if (!Arriving && !player.IsTeleporting())
			{
				return PlotOf(player.transform.position, anyHeight: true) < 0;
			}
			return false;
		}
	}

	internal const string BackKey = "itdung_back";

	internal const string RunKey = "itdung_run";

	internal const string PlotKey = "itdung_plot";

	private const string StartedKey = "tdr_started";

	private const string RequestRpc = "itdung_RequestPlot";

	private const string GrantRpc = "itdung_GrantPlot";

	private const string ReleaseRpc = "itdung_ReleasePlot";

	internal const float PlotRadius = 8500f;

	internal const float PlotSpacing = 1000f;

	internal const float PlotArc = 40f;

	private const float PlotReach = 300f;

	private const float AbandonAfter = 2700f;

	internal const float PlotHeight = 3500f;

	private const float PlotBand = 600f;

	private const float LegacyHeight = 8000f;

	private static Asking asking;

	private static int nextRequest = 1;

	private static ZDOID arriving = ZDOID.None;

	private static string arrivingTemplate = "";

	private static Vector3 arrivePosition;

	private static Quaternion arriveFacing;

	private static float arriveSince;

	private const float ArriveTimeout = 60f;

	private static bool teleportSeen;

	private static float nextTeleportTry;

	private static readonly FieldInfo AirAltitude = AccessTools.Field(typeof(Character), "m_maxAirAltitude");

	private static float navCheckAt = -1f;

	private static int navRetries;

	private static readonly Dictionary<int, float> promised = new Dictionary<int, float>();

	private static readonly Dictionary<int, float> clearAt = new Dictionary<int, float>();

	private static readonly Dictionary<int, long> holders = new Dictionary<int, long>();

	private static float nextSweep;

	private static float nextHolders;

	private static ZRoutedRpc registeredWith;

	private static readonly List<KeyValuePair<ZDOID, float>> doomed = new List<KeyValuePair<ZDOID, float>>();

	internal static int PerArc => 11;

	internal static int PlotCount => 2 * PerArc;

	internal static bool Arriving => arriving != ZDOID.None;

	private static bool InBand(float y)
	{
		if (!(Mathf.Abs(y - 3500f) <= 600f))
		{
			return Mathf.Abs(y - 8000f) <= 600f;
		}
		return true;
	}

	internal static Vector3 PlotCentre(int plot)
	{
		int num = plot % 2;
		int num2 = plot / 2;
		float f = (((num == 0) ? 0f : 180f) - 40f + ((float)num2 + 0.5f) * 1000f / 8500f * 57.29578f) * (MathF.PI / 180f);
		return new Vector3(8500f * Mathf.Cos(f), 3500f, 8500f * Mathf.Sin(f));
	}

	internal static bool Start(Player player, Transform trader, string template, int level = 2)
	{
		if (player == null || ZNetScene.instance == null || ZRoutedRpc.instance == null)
		{
			return false;
		}
		if (player.transform.position.y > 2500f)
		{
			player.Message(MessageHud.MessageType.Center, Host.T("You are in a dungeon already."));
			return false;
		}
		if (asking != null)
		{
			return false;
		}
		if (Blueprints.Find(template) == null)
		{
			Host.Log.LogWarning("IT dung run: no template \"" + template + "\" in " + Blueprints.Folder);
			return false;
		}
		if (player.m_customData.ContainsKey("itdung_run"))
		{
			End(player);
		}
		Register();
		int num = nextRequest++;
		asking = new Asking
		{
			Player = player,
			Template = template,
			Level = Mathf.Clamp(level, 1, 4),
			Id = num,
			Since = Time.time,
			Back = player.transform.position,
			BackYaw = player.transform.rotation.eulerAngles.y
		};
		Host.Log.LogInfo("IT dung run: asked the server for a plot (" + template + ", request " + num + ").");
		player.Message(MessageHud.MessageType.Center, Host.T("The way opens..."));
		ZRoutedRpc.instance.InvokeRoutedRPC("itdung_RequestPlot", num);
		return true;
	}

	private static void OnGrant(long sender, int request, int plot)
	{
		Asking asking = DungeonRun.asking;
		if (asking == null || asking.Id != request)
		{
			return;
		}
		DungeonRun.asking = null;
		Player player = asking.Player;
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		if (plot < 0)
		{
			player.Message(MessageHud.MessageType.Center, Host.T("Every dungeon is taken. Try again in a while."));
			Host.RunFailed(player, asking.Template);
			return;
		}
		RoomTemplateFile roomTemplateFile = Blueprints.Find(asking.Template);
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("itdung_room") : null);
		if (roomTemplateFile == null || gameObject == null)
		{
			Host.Log.LogWarning("IT dung run: plot " + plot + " granted, but " + ((roomTemplateFile == null) ? ("the template " + asking.Template) : "the room prefab itdung_room") + " is missing here; no teleport.");
			player.Message(MessageHud.MessageType.Center, Host.T("The dungeon would not open."));
			Host.RunFailed(player, asking.Template);
			Release(plot);
			return;
		}
		Vector3 vector = PlotCentre(plot);
		int stableHashCode = "itdung_room".GetStableHashCode();
		ZDO zDO = ZDOMan.instance.CreateNewZDO(vector, stableHashCode);
		zDO.Persistent = true;
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component != null)
		{
			zDO.Type = component.m_type;
			zDO.Distant = component.m_distant;
		}
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(Quaternion.identity);
		zDO.Set("tdr_name", asking.Template);
		zDO.Set("tdr_level", asking.Level);
		zDO.Set("tdr_started", ZNet.instance.GetTime().Ticks);
		ZDOID uid = zDO.m_uid;
		player.m_customData["itdung_back"] = string.Join(";", new float[4]
		{
			asking.Back.x,
			asking.Back.y,
			asking.Back.z,
			asking.BackYaw
		}.ToStrings());
		player.m_customData["itdung_run"] = uid.UserID + ":" + uid.ID;
		player.m_customData["itdung_plot"] = plot.ToString(CultureInfo.InvariantCulture);
		Travel.Entry(roomTemplateFile, out var position, out var facing);
		arrivingTemplate = asking.Template;
		arriving = uid;
		arrivePosition = vector + position;
		arriveFacing = facing;
		arriveSince = Time.time;
		teleportSeen = false;
		nextTeleportTry = Time.time + 0.5f;
		if (!player.TeleportTo(arrivePosition, arriveFacing, distantTeleport: true))
		{
			Host.Log.LogWarning("IT dung run: the game refused the teleport at once (one is on, or one just ended); asking again.");
		}
		string text = ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetBiome(vector.x, vector.z).ToString() : "?");
		Host.Log.LogInfo("IT dung run: " + asking.Template + " (" + Difficulty.Names[asking.Level - 1] + ") on plot " + plot + " at " + vector.ToString("0") + " (" + text + " below) for " + player.GetPlayerName() + ".");
	}

	private static void WatchArrival()
	{
		if (arriving == ZDOID.None)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			arriving = ZDOID.None;
			return;
		}
		if (localPlayer.IsTeleporting())
		{
			teleportSeen = true;
			return;
		}
		if (!teleportSeen && Time.time - arriveSince < 10f)
		{
			if (Time.time >= nextTeleportTry)
			{
				nextTeleportTry = Time.time + 0.5f;
				localPlayer.TeleportTo(arrivePosition, arriveFacing, distantTeleport: true);
			}
			return;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(arriving) : null);
		TemplateRoom templateRoom = ((gameObject != null) ? gameObject.GetComponent<TemplateRoom>() : null);
		bool flag = templateRoom != null && templateRoom.BuiltAt >= 0f && Time.time - templateRoom.BuiltAt > 0.6f;
		if (!flag && Time.time - arriveSince > 60f)
		{
			arriving = ZDOID.None;
			localPlayer.Message(MessageHud.MessageType.Center, Host.T("The dungeon would not open."));
			Host.Log.LogWarning("IT dung run: the room did not stand within " + 60f.ToString("0") + " s; the player goes back.");
			Travel.GoBack(localPlayer, localPlayer.transform);
			End(localPlayer);
			Host.RunFailed(localPlayer, arrivingTemplate);
			return;
		}
		if (flag)
		{
			Physics.SyncTransforms();
		}
		Rigidbody component = localPlayer.GetComponent<Rigidbody>();
		localPlayer.transform.position = arrivePosition;
		localPlayer.transform.rotation = arriveFacing;
		if (component != null)
		{
			component.position = arrivePosition;
			component.rotation = arriveFacing;
			component.linearVelocity = Vector3.zero;
		}
		if (AirAltitude != null)
		{
			AirAltitude.SetValue(localPlayer, arrivePosition.y);
		}
		if (flag)
		{
			arriving = ZDOID.None;
			Host.Log.LogInfo("IT dung run: in, " + (Time.time - arriveSince).ToString("0.0") + " s after the start (room stood at " + templateRoom.BuiltAt.ToString("0.0") + ").");
			navCheckAt = Time.time + 12f;
		}
	}

	private static void NavCheck()
	{
		navCheckAt = -1f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || Pathfinding.instance == null || !OnRunPlot(localPlayer))
		{
			return;
		}
		bool flag = Pathfinding.instance.FindValidPoint(out var _, localPlayer.transform.position, 8f, Pathfinding.AgentType.Humanoid);
		if (!flag && navRetries++ < 3)
		{
			navCheckAt = Time.time + 6f;
			return;
		}
		navRetries = 0;
		if (flag)
		{
			Host.Log.LogInfo("IT dung run: the game's pathfinding has a navigation mesh in the room (height " + localPlayer.transform.position.y.ToString("0") + " m): creatures can find their way.");
		}
		else
		{
			Host.Log.LogWarning("IT dung run: the game's pathfinding has NO navigation mesh in the room (height " + localPlayer.transform.position.y.ToString("0") + " m; the game's tiles cover -500 to 5500 m): creatures of the game's AI will stand still.");
		}
	}

	internal static bool TryBack(Player player, out Vector3 position, out Quaternion rotation)
	{
		position = Vector3.zero;
		rotation = Quaternion.identity;
		if (player == null || !player.m_customData.TryGetValue("itdung_back", out var value))
		{
			return false;
		}
		string[] array = value.Split(';');
		float[] array2 = new float[4];
		if (array.Length != 4)
		{
			return false;
		}
		for (int i = 0; i < 4; i++)
		{
			if (!float.TryParse(array[i], NumberStyles.Float, CultureInfo.InvariantCulture, out array2[i]))
			{
				return false;
			}
		}
		position = new Vector3(array2[0], array2[1], array2[2]);
		rotation = Quaternion.Euler(0f, array2[3], 0f);
		return true;
	}

	internal static void End(Player player)
	{
		if (!(player == null))
		{
			CleanRunRoom(player);
			if (player.m_customData.TryGetValue("itdung_plot", out var value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				Release(result);
			}
			else if (player.m_customData.TryGetValue("itdung_run", out value))
			{
				TakeDownLater(value);
			}
			player.m_customData.Remove("itdung_run");
			player.m_customData.Remove("itdung_back");
			player.m_customData.Remove("itdung_plot");
			if (player == Player.m_localPlayer)
			{
				arriving = ZDOID.None;
			}
		}
	}

	private static void Release(int plot)
	{
		if (ZRoutedRpc.instance != null)
		{
			Register();
			ZRoutedRpc.instance.InvokeRoutedRPC("itdung_ReleasePlot", plot);
		}
	}

	private static void OnRequest(long sender, int request)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer())
		{
			int num = -1;
			try
			{
				num = FreePlot();
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung server: looking for a free plot failed: " + ex);
			}
			if (num >= 0)
			{
				promised[num] = Time.time;
				holders[num] = sender;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, "itdung_GrantPlot", request, num);
			Host.Log.LogInfo("IT dung server: plot " + num + " for peer " + sender + ".");
		}
	}

	private static void OnRelease(long sender, int plot)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer() && plot >= 0 && plot < PlotCount)
		{
			clearAt[plot] = Time.time + 5f;
			holders.Remove(plot);
		}
	}

	private static int FreePlot()
	{
		HashSet<int> hashSet = new HashSet<int>(clearAt.Keys);
		foreach (KeyValuePair<int, float> item in promised)
		{
			if (Time.time - item.Value < 60f)
			{
				hashSet.Add(item.Key);
			}
		}
		foreach (ZDO item2 in Rooms())
		{
			int num = PlotOf(item2.GetPosition());
			if (num >= 0)
			{
				hashSet.Add(num);
			}
		}
		for (int i = 0; i < PlotCount; i++)
		{
			if (!hashSet.Contains(i))
			{
				return i;
			}
		}
		Host.Log.LogWarning("IT dung server: no free plot: " + PlotCount + " plots, " + hashSet.Count + " taken or promised.");
		return -1;
	}

	internal static string PlotsReport(bool prepare)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null)
		{
			return "Dungeon plots: ask the server.";
		}
		try
		{
			Dictionary<int, ZDO> dictionary = new Dictionary<int, ZDO>();
			foreach (ZDO item in Rooms())
			{
				int num = PlotOf(item.GetPosition());
				if (num >= 0)
				{
					dictionary[num] = item;
				}
			}
			long ticks = ZNet.instance.GetTime().Ticks;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			for (int i = 0; i < PlotCount; i++)
			{
				ZDO value;
				float value2;
				if (clearAt.ContainsKey(i))
				{
					num5++;
				}
				else if (dictionary.TryGetValue(i, out value))
				{
					long num7 = value.GetLong("tdr_started", 0L);
					if (prepare && !Occupied(i) && (num7 == 0L || TimeSpan.FromTicks(ticks - num7).TotalSeconds > 2700.0))
					{
						clearAt[i] = Time.time;
						num6++;
					}
					else
					{
						num3++;
					}
				}
				else if (promised.TryGetValue(i, out value2) && Time.time - value2 < 60f)
				{
					num4++;
				}
				else
				{
					num2++;
				}
			}
			return "Dungeon plots: " + num2 + " of " + PlotCount + " free, " + num3 + " in use, " + num4 + " promised, " + (num5 + num6) + " being cleared" + ((num6 > 0) ? ("; " + num6 + " abandoned room(s) put out") : "") + ".";
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung server: the plots report failed: " + ex);
			return "Dungeon plots: the report failed (see the server log).";
		}
	}

	private static bool IsRoomPrefab(int hash)
	{
		string[] roomPrefabs = Host.RoomPrefabs;
		for (int i = 0; i < roomPrefabs.Length; i++)
		{
			if (roomPrefabs[i].GetStableHashCode() == hash)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool OnPlot(Vector3 at)
	{
		return PlotOf(at) >= 0;
	}

	internal static bool OnRunPlot(Player player)
	{
		if (player != null && OnPlot(player.transform.position))
		{
			return player.m_customData.ContainsKey("itdung_back");
		}
		return false;
	}

	private static int PlotOf(Vector3 at, bool anyHeight = false)
	{
		if (!anyHeight && at.y < 2500f)
		{
			return -1;
		}
		for (int i = 0; i < PlotCount; i++)
		{
			Vector3 vector = PlotCentre(i);
			if (new Vector2(at.x - vector.x, at.z - vector.z).magnitude < 300f)
			{
				return i;
			}
		}
		return -1;
	}

	private static List<ZDO> Rooms()
	{
		return WorldRecords.Of(Host.RoomPrefabs);
	}

	private static bool Occupied(int plot)
	{
		Vector3 vector = PlotCentre(plot);
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (InBand(peer.m_refPos.y) && new Vector2(peer.m_refPos.x - vector.x, peer.m_refPos.z - vector.z).magnitude < 300f)
			{
				return true;
			}
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && InBand(localPlayer.transform.position.y))
		{
			return PlotOf(localPlayer.transform.position) == plot;
		}
		return false;
	}

	private static void ClearPlot(int plot)
	{
		Vector3 point = PlotCentre(plot);
		int nearSimulationDistance = Mathf.CeilToInt(4.6875f);
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(point), new SimulationDistance(nearSimulationDistance, 0, classic: true), list);
		int num = 0;
		int stableHashCode = "Player".GetStableHashCode();
		foreach (ZDO item in list)
		{
			if (item != null && item.IsValid() && item.GetPrefab() != stableHashCode)
			{
				Vector3 position = item.GetPosition();
				if (!(position.y < 2500f) && !(new Vector2(position.x - point.x, position.z - point.z).magnitude > 300f) && (InBand(position.y) || IsRoomPrefab(item.GetPrefab())))
				{
					item.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(item);
					num++;
				}
			}
		}
		promised.Remove(plot);
		holders.Remove(plot);
		Host.Log.LogInfo("IT dung server: plot " + plot + " cleared (" + num + " object(s)).");
	}

	private static void ServerTick()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null)
		{
			return;
		}
		if (clearAt.Count > 0)
		{
			foreach (int item in new List<int>(clearAt.Keys))
			{
				if (Time.time < clearAt[item])
				{
					continue;
				}
				if (Occupied(item))
				{
					clearAt[item] = Time.time + 10f;
					continue;
				}
				clearAt.Remove(item);
				try
				{
					ClearPlot(item);
				}
				catch (Exception ex)
				{
					Host.Log.LogWarning("IT dung server: clearing plot " + item + " failed: " + ex.Message);
				}
			}
		}
		if (holders.Count > 0 && Time.time >= nextHolders)
		{
			nextHolders = Time.time + 2f;
			foreach (KeyValuePair<int, long> item2 in new List<KeyValuePair<int, long>>(holders))
			{
				if (item2.Value == ZDOMan.GetSessionID() || clearAt.ContainsKey(item2.Key))
				{
					continue;
				}
				bool flag = false;
				foreach (ZNetPeer peer in ZNet.instance.GetPeers())
				{
					if (peer.m_uid == item2.Value)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					holders.Remove(item2.Key);
					clearAt[item2.Key] = Time.time + 20f;
					Host.Log.LogInfo("IT dung server: the player of plot " + item2.Key + " has left the game; the plot is cleared in 20 s unless somebody is there.");
				}
			}
		}
		if (Time.time < nextSweep)
		{
			return;
		}
		nextSweep = Time.time + 60f;
		long ticks = ZNet.instance.GetTime().Ticks;
		foreach (ZDO item3 in Rooms())
		{
			if (item3 == null || !item3.IsValid() || !IsRoomPrefab(item3.GetPrefab()))
			{
				continue;
			}
			int num = PlotOf(item3.GetPosition());
			if (num >= 0 && !clearAt.ContainsKey(num))
			{
				long num2 = item3.GetLong("tdr_started", ticks);
				if (TimeSpan.FromTicks(ticks - num2).TotalSeconds > 2700.0 && !Occupied(num))
				{
					clearAt[num] = Time.time;
				}
			}
		}
	}

	private static void Register()
	{
		ZRoutedRpc instance = ZRoutedRpc.instance;
		if (instance != null && instance != registeredWith)
		{
			registeredWith = instance;
			instance.Register<int>("itdung_RequestPlot", OnRequest);
			instance.Register<int, int>("itdung_GrantPlot", OnGrant);
			instance.Register<int>("itdung_ReleasePlot", OnRelease);
		}
	}

	internal static void Tick()
	{
		SwampLeverGates.Tick("itdung_");
		Register();
		if (asking != null && Time.time - asking.Since > 15f)
		{
			Player player = asking.Player;
			string template = asking.Template;
			asking = null;
			Host.Log.LogWarning("IT dung run: the server did not answer the plot request in 15 s (the server needs the same ImmersiveTrader, with the dungeons, loaded).");
			if (player != null)
			{
				player.Message(MessageHud.MessageType.Center, Host.T("The dungeon did not answer."));
				Host.RunFailed(player, template);
			}
		}
		WatchArrival();
		if (navCheckAt > 0f && Time.time >= navCheckAt)
		{
			try
			{
				NavCheck();
			}
			catch (Exception ex)
			{
				navCheckAt = -1f;
				Host.Log.LogWarning("IT dung run: the navigation check failed: " + ex.Message);
			}
		}
		ServerTick();
		for (int num = doomed.Count - 1; num >= 0; num--)
		{
			if (!(Time.time < doomed[num].Value))
			{
				ZDOID key = doomed[num].Key;
				doomed.RemoveAt(num);
				try
				{
					TakeDown(key);
				}
				catch (Exception ex2)
				{
					Host.Log.LogWarning("IT dung run: taking the copy down failed: " + ex2.Message);
				}
			}
		}
	}

	private static void TakeDownLater(string stored)
	{
		string[] array = stored.Split(':');
		if (array.Length == 2 && long.TryParse(array[0], out var result) && uint.TryParse(array[1], out var result2))
		{
			doomed.Add(new KeyValuePair<ZDOID, float>(new ZDOID(result, result2), Time.time + 3f));
		}
	}

	private static void TakeDown(ZDOID id)
	{
		if (ZNetScene.instance == null || ZDOMan.instance == null)
		{
			return;
		}
		GameObject gameObject = ZNetScene.instance.FindInstance(id);
		TemplateRoom templateRoom = ((gameObject != null) ? gameObject.GetComponent<TemplateRoom>() : null);
		if (templateRoom == null)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(id);
			if (zDO != null)
			{
				zDO.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zDO);
			}
			return;
		}
		Vector3 position = templateRoom.transform.position;
		MobGroup[] componentsInChildren = templateRoom.GetComponentsInChildren<MobGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].DestroyMobs();
		}
		templateRoom.DestroyContent();
		ItemDrop[] array = UnityEngine.Object.FindObjectsOfType<ItemDrop>();
		foreach (ItemDrop itemDrop in array)
		{
			if (Near(itemDrop.transform.position, position))
			{
				Remove(itemDrop.GetComponent<ZNetView>());
			}
		}
		foreach (Character item in new List<Character>(Character.GetAllCharacters()))
		{
			if (item != null && !item.IsPlayer() && Near(item.transform.position, position))
			{
				Remove(item.GetComponent<ZNetView>());
			}
		}
		ZNetView component = templateRoom.GetComponent<ZNetView>();
		if (component != null && component.IsValid())
		{
			component.ClaimOwnership();
			ZNetScene.instance.Destroy(templateRoom.gameObject);
		}
	}

	private static bool Near(Vector3 at, Vector3 centre)
	{
		if (Mathf.Abs(at.y - centre.y) < 80f)
		{
			return new Vector2(at.x - centre.x, at.z - centre.z).magnitude < 260f;
		}
		return false;
	}

	internal static void Cleanup(Vector3 centre)
	{
		if (centre.y < 2500f || ZNetScene.instance == null || ZDOMan.instance == null)
		{
			return;
		}
		foreach (TemplateRoom item in new List<TemplateRoom>(TemplateRoom.All))
		{
			if (item != null && Near(item.transform.position, centre))
			{
				MobGroup[] componentsInChildren = item.GetComponentsInChildren<MobGroup>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].DestroyMobs();
				}
			}
		}
		ItemDrop[] array = UnityEngine.Object.FindObjectsOfType<ItemDrop>();
		foreach (ItemDrop itemDrop in array)
		{
			if (itemDrop != null && Near(itemDrop.transform.position, centre))
			{
				Remove(itemDrop.GetComponent<ZNetView>());
			}
		}
		foreach (Character item2 in new List<Character>(Character.GetAllCharacters()))
		{
			if (item2 != null && !item2.IsPlayer() && Near(item2.transform.position, centre))
			{
				Remove(item2.GetComponent<ZNetView>());
			}
		}
	}

	private static void CleanRunRoom(Player player)
	{
		if (ZNetScene.instance == null || !player.m_customData.TryGetValue("itdung_run", out var value))
		{
			return;
		}
		string[] array = value.Split(':');
		if (array.Length == 2 && long.TryParse(array[0], out var result) && uint.TryParse(array[1], out var result2))
		{
			GameObject gameObject = ZNetScene.instance.FindInstance(new ZDOID(result, result2));
			if (gameObject != null)
			{
				Cleanup(gameObject.transform.position);
			}
		}
	}

	private static void Remove(ZNetView view)
	{
		if (!(view == null) && view.IsValid())
		{
			view.ClaimOwnership();
			ZNetScene.instance.Destroy(view.gameObject);
		}
	}

	private static string[] ToStrings(this float[] values)
	{
		string[] array = new string[values.Length];
		for (int i = 0; i < values.Length; i++)
		{
			array[i] = values[i].ToString("R", CultureInfo.InvariantCulture);
		}
		return array;
	}
}
