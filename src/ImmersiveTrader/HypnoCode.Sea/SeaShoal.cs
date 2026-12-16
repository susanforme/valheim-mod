using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaShoal
{
	private static readonly int[] GroupFish = new int[3] { 27, 27, 26 };

	private const float AnchorNear = 90f;

	private const float AnchorWait = 3f;

	private readonly int index;

	private readonly Vector3 pos;

	private readonly List<string> species;

	private readonly List<ShoalView> views = new List<ShoalView>();

	private readonly List<Vector3> centres = new List<Vector3>();

	private readonly List<GameObject> fish = new List<GameObject>();

	private WreckView wreck;

	private bool keeper;

	private bool anchored;

	private bool gone;

	private float nextTopUp;

	private float nearSince = -1f;

	private float nextLook;

	private int tries;

	internal bool Done
	{
		get
		{
			if (gone)
			{
				return wreck == null;
			}
			return false;
		}
	}

	internal SeaShoal(SeaEvent e)
	{
		index = e.Index;
		pos = e.Pos;
		species = SeaTiers.OpenFish(SeaProgress.Has);
		keeper = e.Keeper && SeaHost.PlaceKeeper != null;
		if (!keeper)
		{
			wreck = WreckView.Create(new SeaSite
			{
				Index = e.Index,
				Kind = "shoal",
				Pos = e.Pos,
				Found = true
			});
		}
		int num = 0;
		for (int i = 0; i < GroupFish.Length; i++)
		{
			float f = (float)i * 2.094f + (float)e.Index * 0.7f;
			float num2 = 13f + 5f * (float)i;
			Vector3 vector = pos + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
			centres.Add(vector);
			List<string> list = new List<string>(species);
			for (int j = 0; j < num % Mathf.Max(1, list.Count); j++)
			{
				list.Add(list[0]);
				list.RemoveAt(0);
			}
			views.Add(ShoalView.Create(vector, list, GroupFish[i], 1.5f));
			num += GroupFish[i];
		}
		SeaLog.Info("shoal of event #" + index + " at " + pos.x.ToString("0") + ", " + pos.z.ToString("0") + " (" + (keeper ? "the fisherman" : "a wreck") + " in the middle), " + num + " fish: " + string.Join(", ", species) + ".");
	}

	internal void Tick(Player player, SeaEvent e)
	{
		if (e != null && !e.Ended)
		{
			if (!(Time.time < nextLook))
			{
				nextLook = Time.time + 1f;
				float num = SeaWorld.Distance2D(player.transform.position, pos);
				if (keeper && !anchored)
				{
					Anchor(player, num);
				}
				if (num < 90f && Time.time >= nextTopUp)
				{
					nextTopUp = Time.time + 20f;
					TopUp();
				}
			}
			return;
		}
		if (!gone)
		{
			float num2 = ((e == null) ? 1f : ((Time.time - e.Over) / 20f));
			foreach (ShoalView view in views)
			{
				if (view != null)
				{
					view.Leave(Mathf.Clamp01(num2), pos);
				}
			}
			if (num2 >= 1f)
			{
				RemoveFish();
				gone = true;
			}
		}
		if (wreck != null && !ZNetScene.InActiveArea(pos, ZoneSystem.GetZone(player.transform.position)))
		{
			UnityEngine.Object.Destroy(wreck.gameObject);
			wreck = null;
		}
	}

	private bool FirstAt(Player me)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer != null && allPlayer != me && SeaWorld.Distance2D(allPlayer.transform.position, pos) < 90f && allPlayer.GetPlayerID() < me.GetPlayerID())
			{
				return false;
			}
		}
		return true;
	}

	private void Anchor(Player player, float distance)
	{
		if (distance >= 90f || !ZNetScene.instance.IsAreaReady(pos))
		{
			nearSince = -1f;
			return;
		}
		if (nearSince < 0f)
		{
			nearSince = Time.time;
		}
		if (Time.time - nearSince < 3f || !FirstAt(player))
		{
			return;
		}
		float y = (float)index * 137f + 90f * (float)tries;
		Vector3 vector = new Vector3(pos.x, SeaWater.Level, pos.z);
		string text = SeaHost.PlaceKeeper(vector, Quaternion.Euler(0f, y, 0f));
		if (text == null)
		{
			anchored = true;
			foreach (IMonoUpdater instance in Ship.Instances)
			{
				Ship ship = instance as Ship;
				if (!(ship == null) && !(Utils.GetPrefabName(ship.gameObject) != "Raft") && !(SeaWorld.Distance2D(ship.transform.position, vector) > 6f))
				{
					ZNetView component = ship.GetComponent<ZNetView>();
					if (!(component == null) && component.IsValid() && component.IsOwner())
					{
						component.GetZDO().Set(SeaKeys.Event, index);
						SeaEventNet.Made(index, component.GetZDO().m_uid);
					}
				}
			}
			SeaLog.Info("shoal of event #" + index + ": the fisherman's raft lies in the middle.");
		}
		else if (++tries >= 5)
		{
			SeaLog.Warn("shoal of event #" + index + ": the fisherman's raft could not be put in (" + text + "): a wreck instead.");
			keeper = false;
			wreck = WreckView.Create(new SeaSite
			{
				Index = index,
				Kind = "shoal",
				Pos = pos,
				Found = true
			});
		}
	}

	private void TopUp()
	{
		ZNetScene instance = ZNetScene.instance;
		if (species.Count == 0)
		{
			return;
		}
		fish.RemoveAll((GameObject g) => g == null);
		for (int num = fish.Count; num < 9; num++)
		{
			GameObject prefab = instance.GetPrefab(species[UnityEngine.Random.Range(0, species.Count)]);
			if (!(prefab == null) && !(prefab.GetComponent<Fish>() == null))
			{
				float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num2 = UnityEngine.Random.Range(2f, 9f);
				Vector3 vector = centres[num % centres.Count] + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
				vector.y = SeaWater.Surface(vector) - UnityEngine.Random.Range(1.2f, 3f);
				GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
				ZNetView component = gameObject.GetComponent<ZNetView>();
				if (component != null && component.GetZDO() != null)
				{
					component.GetZDO().Persistent = false;
				}
				fish.Add(gameObject);
			}
		}
	}

	private void RemoveFish()
	{
		foreach (ShoalView view in views)
		{
			if (view != null)
			{
				UnityEngine.Object.Destroy(view.gameObject);
			}
		}
		views.Clear();
		foreach (GameObject item in fish)
		{
			if (!(item == null))
			{
				ZNetView component = item.GetComponent<ZNetView>();
				if (component != null && component.IsValid() && component.IsOwner() && ZNetScene.instance != null)
				{
					ZNetScene.instance.Destroy(item);
				}
			}
		}
		fish.Clear();
	}

	internal void Destroy()
	{
		RemoveFish();
		gone = true;
		if (wreck != null)
		{
			UnityEngine.Object.Destroy(wreck.gameObject);
		}
		wreck = null;
	}
}
