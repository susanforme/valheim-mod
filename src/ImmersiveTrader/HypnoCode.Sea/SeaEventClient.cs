using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaEventClient : MonoBehaviour
{
	internal static SeaEventClient Instance;

	private static readonly Dictionary<int, SeaEvent> known = new Dictionary<int, SeaEvent>();

	private static bool told;

	private readonly Dictionary<int, SeaStormView> views = new Dictionary<int, SeaStormView>();

	private readonly Dictionary<int, SeaFog> fogs = new Dictionary<int, SeaFog>();

	private readonly Dictionary<int, SeaShoal> shoals = new Dictionary<int, SeaShoal>();

	private readonly Dictionary<Ship, float> nextHit = new Dictionary<Ship, float>();

	private float nextEval;

	private float nextStrike;

	private float nextReport;

	private int insideStorm = -1;

	private float weather;

	internal Vector3? LastDischarge;

	internal int Inside => insideStorm;

	internal static float Weather
	{
		get
		{
			if (!(Instance != null))
			{
				return 0f;
			}
			return Instance.weather;
		}
	}

	internal static bool Told_ => told;

	internal static bool ShoalRuns
	{
		get
		{
			foreach (SeaEvent value in known.Values)
			{
				if (value.Kind == SeaKind.Shoal && !value.Ended)
				{
					return true;
				}
			}
			return false;
		}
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
		ClearAll();
	}

	internal static SeaEvent Get(int index)
	{
		if (!known.TryGetValue(index, out var value))
		{
			return null;
		}
		return value;
	}

	internal static bool Over(int index)
	{
		if (!told)
		{
			return false;
		}
		return Get(index)?.Ended ?? true;
	}

	internal static void Told(ZPackage p)
	{
		List<SeaEvent> list = new List<SeaEvent>();
		int num = p.ReadInt();
		for (int i = 0; i < num; i++)
		{
			list.Add(SeaEvent.Read(p));
		}
		known.Clear();
		foreach (SeaEvent item in list)
		{
			known[item.Index] = item;
		}
		told = true;
	}

	internal static void HadToday(int day)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.m_customData[DayName()] = day.ToString();
			SeaLog.Info("events: you have had your event of day " + day + ".");
		}
	}

	private static string DayName()
	{
		return SeaKeys.Day + "_" + ((ZNet.instance != null) ? ZNet.instance.GetWorldUID() : 0);
	}

	internal static bool InShoal(Vector3 at, float reach)
	{
		foreach (SeaEvent value in known.Values)
		{
			if (value.Kind == SeaKind.Shoal && !value.Ended && Flat(at, value.Pos) <= reach)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsDischarge(int index)
	{
		SeaEvent seaEvent = Get(index);
		if (seaEvent != null && seaEvent.Storm && seaEvent.Discharges)
		{
			return seaEvent.Strength > 0.5f;
		}
		return false;
	}

	private void Update()
	{
		SeaEventNet.Ensure();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZNetScene.instance == null || !SeaWater.Ready)
		{
			known.Clear();
			told = false;
			ClearAll();
			return;
		}
		if (Time.time >= nextReport)
		{
			nextReport = Time.time + 1f;
			try
			{
				Report(localPlayer);
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.events.report", "events: the report to the server failed: " + ex.Message);
			}
		}
		if (localPlayer.transform.position.y > SeaWater.Level + 400f)
		{
			ClearAll();
			return;
		}
		try
		{
			if (Time.time >= nextEval)
			{
				nextEval = Time.time + 0.5f;
				Evaluate(localPlayer);
			}
			Weigh(localPlayer);
			foreach (KeyValuePair<int, SeaStormView> view in views)
			{
				if (Get(view.Key) != null)
				{
					view.Value.Update(localPlayer);
				}
			}
			foreach (KeyValuePair<int, SeaFog> fog in fogs)
			{
				SeaEvent seaEvent = Get(fog.Key);
				fog.Value.Fade(seaEvent?.Strength ?? 0f);
			}
			foreach (KeyValuePair<int, SeaShoal> shoal in shoals)
			{
				shoal.Value.Tick(localPlayer, Get(shoal.Key));
			}
			ShoalSplash.Tick();
			Strikes(localPlayer);
			Hulls();
		}
		catch (Exception ex2)
		{
			SeaLog.Limited("sea.events.client", "events: drawing failed: " + ex2);
		}
	}

	private static void Report(Player player)
	{
		ZNetView component = player.GetComponent<ZNetView>();
		ZDO zDO = ((component != null && component.IsValid()) ? component.GetZDO() : null);
		if (zDO != null && zDO.IsOwner())
		{
			int num = (Carries(player) ? 1 : 0);
			Ship localShip = Ship.GetLocalShip();
			ZNetView zNetView = ((localShip != null) ? localShip.GetComponent<ZNetView>() : null);
			ZDOID zDOID = ((zNetView != null && zNetView.IsValid() && !PirateShip.Is(localShip)) ? zNetView.GetZDO().m_uid : ZDOID.None);
			if (!player.m_customData.TryGetValue(DayName(), out var value) || !int.TryParse(value, out var result))
			{
				result = -1;
			}
			if (zDO.GetInt(SeaKeys.Cargo, -1) != num)
			{
				zDO.Set(SeaKeys.Cargo, num);
			}
			if (!zDO.GetZDOID(SeaKeys.Ship).Equals(zDOID))
			{
				zDO.Set(SeaKeys.Ship, zDOID);
			}
			if (zDO.GetInt(SeaKeys.Day, -1) != result)
			{
				zDO.Set(SeaKeys.Day, result);
			}
		}
	}

	internal static bool Carries(Player player)
	{
		if (SeaHost.PretendCargo)
		{
			return true;
		}
		Func<ItemDrop.ItemData, bool> isCargo = SeaHost.IsCargo;
		if (isCargo == null)
		{
			return false;
		}
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (isCargo(allItem))
			{
				return true;
			}
		}
		return false;
	}

	private void Evaluate(Player player)
	{
		Vector3 position = player.transform.position;
		foreach (SeaEvent value3 in known.Values)
		{
			float num = SeaBand.Of(value3).Outside(position);
			float num2 = Flat(position, value3.Pos);
			bool flag = (value3.Storm && (!value3.Ended || Time.time - value3.Over < 20f) && num <= 3500f) || (value3.Drowned && num <= 230f);
			if (views.TryGetValue(value3.Index, out var value) && !flag)
			{
				value.Destroy();
				views.Remove(value3.Index);
			}
			if (flag && !views.ContainsKey(value3.Index))
			{
				views[value3.Index] = new SeaStormView(value3.Index, value3);
			}
			if (views.TryGetValue(value3.Index, out value) && !value3.Drowned)
			{
				value.DropDrowned();
			}
			SeaFog value2;
			if (value3.Fog && (!value3.Ended || Time.time - value3.Over < 20f) && num2 < 600f)
			{
				if (!fogs.ContainsKey(value3.Index))
				{
					fogs[value3.Index] = SeaFog.Create(value3.Pos);
				}
			}
			else if (fogs.TryGetValue(value3.Index, out value2))
			{
				value2.Destroy();
				fogs.Remove(value3.Index);
			}
			bool flag2 = value3.Ended && Time.time - value3.Over > 20f;
			if (value3.Kind == SeaKind.Shoal && !shoals.ContainsKey(value3.Index) && num2 < 320f && !flag2)
			{
				shoals[value3.Index] = new SeaShoal(value3);
			}
		}
		foreach (int item in Keys(views))
		{
			if (!known.ContainsKey(item))
			{
				views[item].Destroy();
				views.Remove(item);
			}
		}
		foreach (int item2 in Keys(fogs))
		{
			if (!known.ContainsKey(item2))
			{
				fogs[item2].Destroy();
				fogs.Remove(item2);
			}
		}
		foreach (int item3 in Keys(shoals))
		{
			SeaEvent seaEvent = Get(item3);
			if (shoals[item3].Done || (seaEvent != null && !(Flat(position, seaEvent.Pos) < 400f)))
			{
				shoals[item3].Destroy();
				shoals.Remove(item3);
			}
		}
	}

	private static List<int> Keys<T>(Dictionary<int, T> map)
	{
		return new List<int>(map.Keys);
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	private void Weigh(Player player)
	{
		Vector3 position = player.transform.position;
		float num = 0f;
		int num2 = -1;
		foreach (SeaEvent value in known.Values)
		{
			if (value.Storm)
			{
				float num3 = SeaBand.Of(value).Outside(position);
				float strength = value.Strength;
				if (num3 <= 0f && strength > 0.5f && position.y < SeaWater.Level + 80f)
				{
					num2 = value.Index;
				}
				num = Mathf.Max(num, Mathf.Clamp01(1f - num3 / 100f) * strength);
			}
		}
		weather = Mathf.MoveTowards(weather, num, Time.deltaTime * 0.5f);
		if (num2 != insideStorm)
		{
			SeaLog.Info((num2 >= 0) ? ("events: you are in the storm of event #" + num2 + ".") : "events: you are out of the storm.");
		}
		insideStorm = num2;
	}

	private void Hulls()
	{
		if (SeaSettings.StormDamagePercent <= 0f)
		{
			return;
		}
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (ship == null || !ship.IsOwner())
			{
				continue;
			}
			bool flag = false;
			foreach (SeaEvent value2 in known.Values)
			{
				if (value2.Storm && !value2.Ended && value2.Strength > 0.5f && SeaBand.Of(value2).Inside(ship.transform.position))
				{
					flag = true;
					break;
				}
			}
			float value;
			if (!flag)
			{
				nextHit.Remove(ship);
			}
			else if (!nextHit.TryGetValue(ship, out value))
			{
				nextHit[ship] = Time.time + SeaSettings.StormHitSeconds;
			}
			else if (!(Time.time < value))
			{
				nextHit[ship] = Time.time + SeaSettings.StormHitSeconds;
				WearNTear component = ship.GetComponent<WearNTear>();
				if (!(component == null))
				{
					component.ApplyDamage(component.m_health * SeaSettings.StormDamagePercent * SeaTiers.Of(SeaProgress.Tier()).Storm * 0.01f * SeaSettings.StormHitSeconds);
				}
			}
		}
		List<Ship> list = null;
		foreach (Ship key in nextHit.Keys)
		{
			if (key == null)
			{
				if (list == null)
				{
					list = new List<Ship>();
				}
				list.Add(key);
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (Ship item in list)
		{
			nextHit.Remove(item);
		}
	}

	private void Strikes(Player player)
	{
		if (insideStorm >= 0 && IsDischarge(insideStorm) && !(Time.time < nextStrike))
		{
			nextStrike = Time.time + UnityEngine.Random.Range(2.5f, 5f);
			Ship localShip = Ship.GetLocalShip();
			Vector3 vector = ((localShip != null) ? localShip.transform.position : player.transform.position);
			float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
			float num = UnityEngine.Random.Range(14f, 40f);
			Vector3 vector2 = vector + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
			vector2.y = SeaWater.Surface(vector2);
			StartCoroutine(Hit(vector2, Vector3.Distance(player.transform.position, vector2)));
		}
	}

	internal IEnumerator Hit(Vector3 at, float distance, bool thunder = false)
	{
		LastDischarge = at;
		if (!SeaStormLightning.Strike(at, distance, thunder))
		{
			SeaLog.Limited("sea.events.bolt", "events: the game's thunderstorm has no thunder object yet: this discharge has no lightning.");
		}
		yield return new WaitForSeconds(0.2f);
		StormSpot.Spawn(at, 0.35f, 0.5f);
	}

	internal void ClearAll()
	{
		foreach (SeaStormView value in views.Values)
		{
			value.Destroy();
		}
		views.Clear();
		foreach (SeaFog value2 in fogs.Values)
		{
			value2.Destroy();
		}
		fogs.Clear();
		foreach (SeaShoal value3 in shoals.Values)
		{
			value3.Destroy();
		}
		shoals.Clear();
		ShoalSplash.Clear();
		insideStorm = -1;
		weather = 0f;
	}

	internal string Report_(Vector3 from)
	{
		Player localPlayer = Player.m_localPlayer;
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder.Append("events: ").Append(SeaProgress.Open ? "open" : "only shoals (Eikthyr is not beaten)").Append("; cargo: ");
		string value;
		if (!(localPlayer != null) || !Carries(localPlayer))
		{
			value = "you carry none";
		}
		else
		{
			value = (SeaHost.PretendCargo ? "TEST ON" : "you carry some");
		}
		stringBuilder2.Append(value);
		if (known.Count == 0)
		{
			stringBuilder.Append("\nno event runs.");
		}
		foreach (SeaEvent value2 in known.Values)
		{
			stringBuilder.Append('\n').Append(value2).Append(", ")
				.Append(Flat(from, value2.Pos).ToString("0"))
				.Append(" m from you, ")
				.Append(value2.Ended ? "over for " : "since ")
				.Append((Time.time - (value2.Ended ? value2.Over : value2.Born)).ToString("0"))
				.Append(" s");
		}
		return stringBuilder.ToString();
	}
}
