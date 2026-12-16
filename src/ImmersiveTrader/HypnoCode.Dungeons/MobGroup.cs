using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class MobGroup : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "mobs";

	internal string List = "";

	internal float Radius = 9f;

	internal float Rise = 3f;

	internal bool HasTrigger;

	internal Vector3 TriggerLocal;

	internal float TriggerRadius = 4f;

	internal float Spread = 1.6f;

	internal float Delay;

	internal bool Emerging;

	internal bool Hunt;

	internal bool Calm;

	internal float EmergeSeconds = 3.5f;

	internal float Chance = 1f;

	internal string OnDead = "";

	internal float Respawn;

	internal int Respawns;

	internal Dictionary<string, Mover> Movers;

	private float nextCheck;

	private float nextWatch;

	private float armedAt = -1f;

	private bool rumbled;

	private static int solidMask;

	private static readonly FieldInfo seedField = typeof(Humanoid).GetField("m_seed", BindingFlags.Instance | BindingFlags.NonPublic);

	private void Update()
	{
		if (State == null || !State.Valid)
		{
			return;
		}
		Watch();
		if (armedAt >= 0f)
		{
			Armed();
		}
		else
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + 0.5f;
			if (Respawn > 0f && State.GetInt(State.K(Id, "dead")) == 1 && (Respawns <= 0 || State.GetInt(State.K(Id, "again")) < Respawns) && RoomState.Since(State.GetLong(State.K(Id, "deadat"), 0L)) >= (double)Respawn)
			{
				State.Set(State.K(Id, "again"), State.GetInt(State.K(Id, "again")) + 1);
				State.Set(State.K(Id, "up"), 0);
				State.Set(State.K(Id, "dead"), 0);
				State.Set(State.K(Id, "ids"), "");
				State.Set(State.K(Id, "deadat"), 0L);
				Host.Log.LogInfo("IT dung mobs " + Id + ": asleep again (" + State.GetInt(State.K(Id, "again")) + ").");
			}
			else
			{
				if (State.GetInt(State.K(Id, "up")) == 1)
				{
					return;
				}
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer == null || localPlayer.IsDead())
				{
					return;
				}
				Vector3 vector = ((HasTrigger && transform.parent != null) ? transform.parent.TransformPoint(TriggerLocal) : transform.position);
				Vector3 vector2 = localPlayer.transform.position - vector;
				if (Mathf.Abs(vector2.y) > Rise)
				{
					return;
				}
				vector2.y = 0f;
				if (!(vector2.magnitude > (HasTrigger ? TriggerRadius : Radius)))
				{
					if (Delay > 0f)
					{
						armedAt = Time.time + Delay;
						rumbled = false;
					}
					else
					{
						State.Set(State.K(Id, "up"), 1);
						Spawn();
					}
				}
			}
		}
	}

	private void Watch()
	{
		if (Time.time < nextWatch || ZDOMan.instance == null)
		{
			return;
		}
		nextWatch = Time.time + 0.5f;
		if (State.GetInt(State.K(Id, "up")) != 1 || State.GetInt(State.K(Id, "dead")) == 1)
		{
			return;
		}
		string text = State.GetString(State.K(Id, "ids"));
		Player localPlayer = Player.m_localPlayer;
		if (text.Length == 0 || localPlayer == null || Vector3.Distance(localPlayer.transform.position, transform.position) > 100f)
		{
			return;
		}
		string[] array = text.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(':');
			if (array2.Length == 2 && long.TryParse(array2[0], out var result) && uint.TryParse(array2[1], out var result2) && ZDOMan.instance.GetZDO(new ZDOID(result, result2)) != null)
			{
				return;
			}
		}
		State.Set(State.K(Id, "dead"), 1);
		State.Set(State.K(Id, "deadat"), RoomState.Now());
		Mover.OpenSpec(OnDead, Movers);
	}

	internal static bool Guarding(RoomState state, string group, Vector3 point, float r)
	{
		if (state == null || !state.Valid || ZDOMan.instance == null)
		{
			return false;
		}
		if (state.GetInt(state.K(group, "up")) != 1 || state.GetInt(state.K(group, "dead")) == 1)
		{
			return false;
		}
		string[] array = state.GetString(state.K(group, "ids")).Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(':');
			if (array2.Length == 2 && long.TryParse(array2[0], out var result) && uint.TryParse(array2[1], out var result2))
			{
				ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
				if (zDO != null && Vector3.Distance(zDO.GetPosition(), point) <= r)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Armed()
	{
		if (!rumbled && Time.time >= armedAt - 3f)
		{
			rumbled = true;
			Fx.Play("fx_Abomination_arise", transform.position, Quaternion.identity, 8f);
		}
		if (!(Time.time < armedAt))
		{
			armedAt = -1f;
			if (State.GetInt(State.K(Id, "up")) != 1)
			{
				State.Set(State.K(Id, "up"), 1);
				Spawn();
			}
		}
	}

	private void Spawn()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		if (Chance <= 0f)
		{
			Host.Log.LogInfo("IT dung mobs " + Id + ": nothing stands up in this run (decided at the entry).");
			return;
		}
		List<string> list = new List<string>();
		List<string[]> list2 = new List<string[]>();
		string[] array = List.Split('|');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Trim().Split(':');
			if (array2.Length != 0 && array2[0].Length != 0)
			{
				int result = 1;
				string text = array2[0];
				int num = text.IndexOf('*');
				if (num > 0)
				{
					int.TryParse(text.Substring(num + 1), out result);
					text = text.Substring(0, num);
				}
				string[] array3 = text.Split('/');
				for (int j = 0; j < Mathf.Clamp(result, 1, 12); j++)
				{
					string[] array4 = (string[])array2.Clone();
					array4[0] = array3[(array3.Length > 1) ? UnityEngine.Random.Range(0, array3.Length) : 0].Trim();
					list2.Add(array4);
				}
			}
		}
		for (int k = 0; k < list2.Count; k++)
		{
			string[] array5 = list2[k];
			GameObject prefab = instance.GetPrefab(array5[0]);
			if (prefab == null)
			{
				Host.Log.LogWarning("IT dung mobs: no creature " + array5[0]);
				continue;
			}
			int stars = ((array5.Length > 1) ? ((int)Info.Num(new Dictionary<string, string> {
			{
				"s",
				array5[1]
			} }, "s")) : 0);
			bool num2 = array5.Length > 2 && array5[2] == "bow";
			bool flag = Creatures.Registered.ContainsKey(array5[0]);
			bool flag2 = flag && array5.Length > 2 && array5[2] == "elite";
			bool flag3 = flag && array5.Length > 2 && array5[2] == "boss";
			bool flag4 = !flag && array5.Length > 2 && array5[2] == "boss";
			bool flag5 = array5[0].StartsWith(Host.Id("TD_CryptWarden_Bro"), StringComparison.Ordinal);
			bool flag6 = (array5[0] == Items.Wraith || array5[0] == Items.Warrior) | flag5;
			bool flag7 = (array5[0] == Difficulty.Boss) | flag4 | flag6 | flag3;
			stars = (flag7 ? Difficulty.BossStars(State.Level) : (Difficulty.Stars(State.Level, stars) + (flag2 ? 2 : 0)));
			Vector3 vector = FreeSpot(k, list2.Count);
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
			if (num2)
			{
				ForceBow(gameObject);
			}
			Character component = gameObject.GetComponent<Character>();
			if (Hunt)
			{
				BaseAI component2 = gameObject.GetComponent<BaseAI>();
				if (component2 != null)
				{
					component2.SetHuntPlayer(hunt: true);
				}
			}
			if (Calm && !Hunt)
			{
				gameObject.AddComponent<CalmUntilNear>();
			}
			if (flag4 && component != null)
			{
				MakeBoss(gameObject, component);
			}
			if (flag2)
			{
				gameObject.transform.localScale = Vector3.one * 1.2f;
			}
			if (component != null && stars > 0)
			{
				component.SetLevel(stars + 1);
			}
			if ((component != null) & flag7)
			{
				Difficulty.Empower(component, Difficulty.BossPower(State.Level));
			}
			if ((component != null) & flag7)
			{
				Host.Log.LogInfo("IT dung boss " + gameObject.name + ": level " + State.Level + ", power x" + Difficulty.BossPower(State.Level).ToString("0.00") + ", health " + component.GetMaxHealth().ToString("0") + " (the creature's own " + component.GetMaxHealthBase().ToString("0") + "), stars " + stars + ".");
			}
			if (flag5)
			{
				Brother component3 = gameObject.GetComponent<Brother>();
				if (component3 != null)
				{
					component3.SetGroup(Id.GetStableHashCode(), transform.position);
				}
			}
			if (Emerging && !flag6 && !flag3)
			{
				Emerge emerge = gameObject.AddComponent<Emerge>();
				emerge.Bones = array5[0].StartsWith("Skeleton", StringComparison.Ordinal);
				emerge.Begin(vector, flag4 ? 4.2f : 3.2f, EmergeSeconds);
			}
			ZNetView component4 = gameObject.GetComponent<ZNetView>();
			if (component4 != null && component4.IsValid())
			{
				ZDOID uid = component4.GetZDO().m_uid;
				list.Add(uid.UserID + ":" + uid.ID);
			}
		}
		if (Emerging)
		{
			HideHeap(1.6f);
		}
		Fx.Play("sfx_spawn", transform.position, Quaternion.identity, 4f);
		State.Set(State.K(Id, "ids"), string.Join(",", list.ToArray()));
		Host.Log.LogInfo("IT dung mobs " + Id + ": " + list.Count + " creature(s).");
	}

	private void HideHeap(float within)
	{
		Transform[] componentsInChildren = ((base.transform.parent != null) ? base.transform.parent : base.transform).GetComponentsInChildren<Transform>(includeInactive: false);
		foreach (Transform transform in componentsInChildren)
		{
			if (!(transform == null) && transform.name.StartsWith("Pickable_ForestCryptRemains", StringComparison.Ordinal) && Vector3.Distance(transform.position, base.transform.position) <= within)
			{
				transform.gameObject.SetActive(value: false);
			}
		}
	}

	private Vector3 FreeSpot(int i, int n)
	{
		if (solidMask == 0)
		{
			solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		}
		float num = (float)i * MathF.PI * 2f / (float)Mathf.Max(1, n);
		float[] array = new float[4]
		{
			Spread,
			Spread * 0.6f,
			Spread * 1.4f,
			Spread * 0.3f
		};
		foreach (float num2 in array)
		{
			for (int k = 0; k < 12; k++)
			{
				float f = num + (float)k * MathF.PI / 6f;
				Vector3 vector = transform.position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num2 + Vector3.up * 0.2f;
				if (!Physics.CheckCapsule(vector + Vector3.up * 0.55f, vector + Vector3.up * 1.6f, 0.5f, solidMask, QueryTriggerInteraction.Ignore))
				{
					return vector;
				}
			}
		}
		return transform.position + Vector3.up * 0.2f;
	}

	private static void MakeBoss(GameObject go, Character character)
	{
		go.transform.localScale = Vector3.one * 1.25f;
		Color b = new Color(0.55f, 0.85f, 0.45f, 1f);
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer is ParticleSystemRenderer)
			{
				continue;
			}
			Material[] materials = renderer.materials;
			foreach (Material material in materials)
			{
				if (material.HasProperty("_Color"))
				{
					material.SetColor("_Color", Color.Lerp(material.GetColor("_Color"), b, 0.65f));
				}
			}
		}
	}

	private static void ForceBow(GameObject go)
	{
		Humanoid component = go.GetComponent<Humanoid>();
		ZNetView component2 = go.GetComponent<ZNetView>();
		if (component == null || component2 == null || !component2.IsValid() || seedField == null)
		{
			return;
		}
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			for (int i = 1; i < 20000; i++)
			{
				UnityEngine.Random.InitState(i);
				if (component.m_randomShield.Length != 0)
				{
					UnityEngine.Random.Range(0, component.m_randomShield.Length);
				}
				GameObject gameObject = ((component.m_randomWeapon.Length != 0) ? component.m_randomWeapon[UnityEngine.Random.Range(0, component.m_randomWeapon.Length)] : null);
				if (component.m_randomArmor.Length != 0)
				{
					UnityEngine.Random.Range(0, component.m_randomArmor.Length);
				}
				GameObject[] array = ((component.m_randomSets.Length != 0) ? component.m_randomSets[UnityEngine.Random.Range(0, component.m_randomSets.Length)].m_items : null);
				bool flag = gameObject != null && gameObject.name.IndexOf("bow", StringComparison.OrdinalIgnoreCase) >= 0;
				if (!flag && array != null)
				{
					GameObject[] array2 = array;
					foreach (GameObject gameObject2 in array2)
					{
						if (gameObject2 != null && gameObject2.name.IndexOf("bow", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							flag = true;
						}
					}
				}
				if (flag)
				{
					component2.GetZDO().Set(ZDOVars.s_seed, i);
					seedField.SetValue(component, i);
					return;
				}
			}
			Host.Log.LogWarning("IT dung mobs: no seed gives " + go.name + " a bow.");
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	internal void DestroyMobs()
	{
		if (State == null || !State.Valid || ZDOMan.instance == null)
		{
			return;
		}
		string[] array = State.GetString(State.K(Id, "ids")).Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(':');
			if (array2.Length == 2 && long.TryParse(array2[0], out var result) && uint.TryParse(array2[1], out var result2))
			{
				ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
				if (zDO != null)
				{
					zDO.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(zDO);
				}
			}
		}
	}
}
