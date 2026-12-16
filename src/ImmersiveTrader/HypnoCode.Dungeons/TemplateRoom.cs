using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class TemplateRoom : MonoBehaviour
{
	private sealed class SpawnRequest
	{
		internal string Prefab;

		internal Vector3 Position;

		internal Quaternion Rotation;

		internal float Health;

		internal float Scale = 1f;

		internal string Loot = "";

		internal string GateId = "";

		internal string Key = "";

		internal bool Locked;

		internal bool Lazy;

		internal bool Trap;
	}

	internal const string PrefabName = "itdung_room";

	internal static readonly List<TemplateRoom> All = new List<TemplateRoom>();

	private ZNetView view;

	private string built = "";

	private string builtName;

	private int builtRevision;

	private int builtEpoch;

	private GameObject made;

	internal RoomState State;

	private readonly List<SpawnRequest> spawns = new List<SpawnRequest>();

	private bool spawnPending;

	internal Action OnBuilt;

	internal float BuiltAt = -1f;

	internal static string LastReport = "";

	internal static int LastMissing;

	internal string TemplateName
	{
		get
		{
			if (!(view != null) || !view.IsValid())
			{
				return "";
			}
			return view.GetZDO().GetString("tdr_name");
		}
	}

	internal ZDO RootZdo
	{
		get
		{
			if (!(view != null) || !view.IsValid())
			{
				return null;
			}
			return view.GetZDO();
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		State = new RoomState(view);
		All.Add(this);
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private float DecideAtEntry(string id, float chance)
	{
		if (chance >= 1f)
		{
			return 1f;
		}
		string key = State.K(id, "roll");
		int num = State.GetInt(key);
		if (num == 0)
		{
			num = ((UnityEngine.Random.value <= chance) ? 1 : 2);
			State.Set(key, num);
		}
		if (num != 1)
		{
			return 0f;
		}
		return 1f;
	}

	private void Update()
	{
		if (view == null || !view.IsValid())
		{
			return;
		}
		string text = view.GetZDO().GetString("tdr_name");
		int revision = Blueprints.Revision;
		int epoch = State.Epoch;
		if (built.Length == 0 || text != builtName || revision != builtRevision || epoch != builtEpoch)
		{
			builtName = text;
			builtRevision = revision;
			builtEpoch = epoch;
			built = text + "#" + revision + "#" + epoch;
			try
			{
				Build(text);
			}
			catch (Exception ex)
			{
				Host.Log.LogError("IT dung room " + text + ": " + ex);
			}
			BuiltAt = Time.time;
			if (OnBuilt != null)
			{
				StartCoroutine(Arrive());
			}
		}
		if (spawnPending && view.IsOwner())
		{
			spawnPending = false;
			SpawnContent();
		}
	}

	private IEnumerator Arrive()
	{
		yield return null;
		yield return new WaitForSeconds(0.6f);
		Physics.SyncTransforms();
		Action onBuilt = OnBuilt;
		OnBuilt = null;
		onBuilt?.Invoke();
	}

	private void SpawnContent()
	{
		string key = State.K("room", "spawned");
		if (State.GetInt(key) == 1 || spawns.Count == 0)
		{
			return;
		}
		State.Set(key, 1);
		ZNetScene instance = ZNetScene.instance;
		List<string> list = new List<string>();
		foreach (SpawnRequest spawn in spawns)
		{
			GameObject gameObject = ((instance != null) ? instance.GetPrefab(spawn.Prefab) : null);
			if (gameObject == null)
			{
				Host.Log.LogWarning("IT dung room: no prefab " + spawn.Prefab + " to place.");
				continue;
			}
			Trap trap = (spawn.Trap ? gameObject.GetComponent<Trap>() : null);
			if (trap != null)
			{
				trap.m_startsArmed = true;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, transform.TransformPoint(spawn.Position), transform.rotation * spawn.Rotation);
			if (trap != null)
			{
				trap.m_startsArmed = false;
				Trap component = gameObject2.GetComponent<Trap>();
				if (component != null)
				{
					component.m_triggeredByPlayers = true;
				}
			}
			ZNetView component2 = gameObject2.GetComponent<ZNetView>();
			if (component2 == null || !component2.IsValid())
			{
				continue;
			}
			if (spawn.Health > 0f)
			{
				component2.GetZDO().Set(ZDOVars.s_health, spawn.Health);
				WearNTear component3 = gameObject2.GetComponent<WearNTear>();
				if (component3 != null)
				{
					component3.m_noSupportWear = false;
					component3.m_noRoofWear = false;
				}
			}
			if (!Mathf.Approximately(spawn.Scale, 1f))
			{
				gameObject2.transform.localScale = Vector3.one * spawn.Scale;
				component2.SetLocalScale(Vector3.one * spawn.Scale);
			}
			if (spawn.Loot.Length > 0 && spawn.Lazy)
			{
				component2.GetZDO().Set("td_loot", spawn.Loot);
			}
			else if (spawn.Loot.Length > 0)
			{
				FillChest(gameObject2.GetComponentInChildren<Container>(), spawn.Loot);
			}
			if (spawn.GateId.Length > 0)
			{
				ZDO zDO = component2.GetZDO();
				if (spawn.Locked || spawn.Key.Length > 0)
				{
					zDO.Set("itd_locked", spawn.Locked);
					zDO.Set("itd_key", spawn.Key);
				}
				Host.Log.LogInfo("IT dung gate " + spawn.GateId + " made at " + gameObject2.transform.position.ToString() + (spawn.Locked ? " (locked)" : "") + ((spawn.Key.Length > 0) ? (" (key " + spawn.Key + ")") : ""));
				State.Set(State.K(spawn.GateId, "gate"), zDO.m_uid.UserID + ":" + zDO.m_uid.ID);
			}
			ZDOID uid = component2.GetZDO().m_uid;
			list.Add(uid.UserID + ":" + uid.ID);
		}
		State.Set(State.K("room", "ids"), string.Join(",", list.ToArray()));
		Host.Log.LogInfo("IT dung room: " + list.Count + " real object(s) made.");
	}

	internal static void FillChest(Container chest, string loot)
	{
		if (chest == null || ObjectDB.instance == null)
		{
			Host.Log.LogWarning("IT dung room: no chest to fill.");
			return;
		}
		Inventory inventory = chest.GetInventory();
		inventory.RemoveAll();
		string[] array = loot.Split('|');
		foreach (string text in array)
		{
			string text2 = text.Trim();
			int num = text2.LastIndexOf('%');
			if (num >= 0)
			{
				if (!int.TryParse(text2.Substring(num + 1), out var result) || UnityEngine.Random.Range(0, 100) >= result)
				{
					continue;
				}
				text2 = text2.Substring(0, num);
			}
			string[] array2 = text2.Split(':');
			if (array2.Length < 2)
			{
				continue;
			}
			string[] array3 = array2[1].Split('-');
			int result4;
			if (array3.Length == 2 && int.TryParse(array3[0], out var result2) && int.TryParse(array3[1], out var result3) && result2 >= 0 && result3 >= result2)
			{
				result4 = UnityEngine.Random.Range(result2, result3 + 1);
			}
			else if (!int.TryParse(array2[1], out result4))
			{
				continue;
			}
			if (result4 < 1)
			{
				continue;
			}
			if (array2[0] == "@one" && array2.Length > 2)
			{
				List<string> list = new List<string>();
				List<int> list2 = new List<int>();
				int num2 = 0;
				string[] array4 = array2[2].Split('/');
				for (int j = 0; j < array4.Length; j++)
				{
					string[] array5 = array4[j].Split('*');
					if (array5.Length == 2 && int.TryParse(array5[1], out var result5) && result5 >= 1 && !(ObjectDB.instance.GetItemPrefab(array5[0]) == null))
					{
						list.Add(array5[0]);
						list2.Add(result5);
						num2 += result5;
					}
				}
				if (list.Count == 0)
				{
					Host.Log.LogWarning("IT dung room: none of the items in " + text + " is in the game.");
					continue;
				}
				int num3 = UnityEngine.Random.Range(0, num2);
				int index = 0;
				while (num3 >= list2[index])
				{
					num3 -= list2[index++];
				}
				inventory.AddItem(list[index], result4, 1, 0, 0L, "", cheated: false);
			}
			else if (array2[0] == "@mix" && array2.Length > 3)
			{
				List<string> list3 = new List<string>();
				List<string> list4 = new List<string>();
				string[] array4 = array2[2].Split('/');
				foreach (string text3 in array4)
				{
					if (text3.Length > 0 && ObjectDB.instance.GetItemPrefab(text3) != null)
					{
						list3.Add(text3);
					}
				}
				array4 = array2[3].Split('/');
				foreach (string text4 in array4)
				{
					if (text4.Length > 0 && ObjectDB.instance.GetItemPrefab(text4) != null)
					{
						list4.Add(text4);
					}
				}
				int num4 = ((result4 == 1) ? ((UnityEngine.Random.value < 0.5f) ? 1 : 0) : UnityEngine.Random.Range(1, result4));
				for (int k = 0; k < 2; k++)
				{
					List<string> list5 = ((k == 0) ? list3 : list4);
					int l = 0;
					for (int num5 = ((k == 0) ? num4 : (result4 - num4)); l < num5; l++)
					{
						if (list5.Count <= 0)
						{
							break;
						}
						int index2 = UnityEngine.Random.Range(0, list5.Count);
						inventory.AddItem(list5[index2], 1, 1, 0, 0L, "", cheated: false);
						list5.RemoveAt(index2);
					}
				}
			}
			else if (array2[0] == "@any")
			{
				List<string> list6 = new List<string>();
				if (array2.Length > 2)
				{
					string[] array4 = array2[2].Split('/');
					foreach (string text5 in array4)
					{
						if (text5.Length > 0 && ObjectDB.instance.GetItemPrefab(text5) != null)
						{
							list6.Add(text5);
						}
					}
				}
				if (list6.Count == 0)
				{
					Host.Log.LogWarning("IT dung room: none of the items in " + text + " is in the game.");
				}
				for (int m = 0; m < result4; m++)
				{
					if (list6.Count <= 0)
					{
						break;
					}
					int index3 = UnityEngine.Random.Range(0, list6.Count);
					inventory.AddItem(list6[index3], 1, 1, 0, 0L, "", cheated: false);
					list6.RemoveAt(index3);
				}
			}
			else if (array2[0] == "@scroll")
			{
				List<string> list7 = new List<string>();
				foreach (GameObject item in ObjectDB.instance.m_items)
				{
					if (item != null && item.name.StartsWith("ImmersiveTrader_ContractScroll_", StringComparison.Ordinal))
					{
						list7.Add(item.name);
					}
				}
				for (int n = 0; n < result4; n++)
				{
					if (list7.Count <= 0)
					{
						break;
					}
					int index4 = UnityEngine.Random.Range(0, list7.Count);
					inventory.AddItem(list7[index4], 1, 1, 0, 0L, "", cheated: false);
					list7.RemoveAt(index4);
				}
			}
			else if (ObjectDB.instance.GetItemPrefab(array2[0]) == null)
			{
				Host.Log.LogWarning("IT dung room: no item " + array2[0] + " for the chest.");
			}
			else
			{
				ItemDrop component = ObjectDB.instance.GetItemPrefab(array2[0]).GetComponent<ItemDrop>();
				int num6 = ((!(component != null)) ? 1 : Mathf.Max(1, component.m_itemData.m_shared.m_maxStackSize));
				for (int num7 = result4; num7 > 0; num7 -= num6)
				{
					inventory.AddItem(array2[0], Mathf.Min(num6, num7), 1, 0, 0L, "", cheated: false);
				}
			}
		}
	}

	internal void DestroyContent()
	{
		if (State == null || !State.Valid || ZDOMan.instance == null)
		{
			return;
		}
		string key = State.K("room", "ids");
		string text = State.GetString(key);
		int num = 0;
		string[] array = text.Split(',');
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
					num++;
				}
			}
		}
		State.Set(key, "");
		if (num > 0)
		{
			Host.Log.LogInfo("IT dung room: removed " + num + " real object(s).");
		}
	}

	internal void ResetRoom()
	{
		MobGroup[] componentsInChildren = GetComponentsInChildren<MobGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].DestroyMobs();
		}
		DestroyContent();
		State.Set(State.K("room", "spawned"), 0);
		State.Reset();
	}

	private void Build(string name)
	{
		if (made != null)
		{
			UnityEngine.Object.Destroy(made);
		}
		made = null;
		spawns.Clear();
		RoomTemplateFile roomTemplateFile = Blueprints.Find(name);
		if (roomTemplateFile == null)
		{
			Host.Log.LogWarning("IT dung room: no template \"" + name + "\" in " + Blueprints.Folder);
			return;
		}
		made = new GameObject("Template_" + name);
		made.transform.SetParent(base.transform, worldPositionStays: false);
		Transform root = made.transform;
		int num = 0;
		HashSet<string> hashSet = new HashSet<string>();
		List<TemplateObject> list = new List<TemplateObject>();
		Dictionary<string, Mover> movers = new Dictionary<string, Mover>();
		foreach (TemplateObject @object in roomTemplateFile.Objects)
		{
			if (@object.Prefab.StartsWith("testdung_mark_", StringComparison.OrdinalIgnoreCase) && string.Equals(@object.Prefab.Substring("testdung_mark_".Length), "mover", StringComparison.OrdinalIgnoreCase))
			{
				Dictionary<string, string> dictionary = Info.Parse(@object.Info);
				bool flag = dictionary.ContainsKey("rot");
				Mover mover = NewMover(root, movers, Info.Str(dictionary, "id", "m" + movers.Count), new Vector3(Info.Num(dictionary, "dx"), Info.Num(dictionary, "dy", flag ? 0f : 4.2f), Info.Num(dictionary, "dz")), Info.Num(dictionary, "t", 2.5f));
				mover.Turn = Info.Num(dictionary, "rot");
				mover.Pivot = new Vector3(Info.Num(dictionary, "px", @object.Position.x), 0f, Info.Num(dictionary, "pz", @object.Position.z));
				mover.SoundName = Info.Str(dictionary, "sfx", (mover.Turn != 0f) ? "sfx_door_open" : mover.SoundName);
				mover.Direction = ((!(Info.Num(dictionary, "dir", 1f) < 0f)) ? 1 : (-1));
				mover.BurstName = Info.Str(dictionary, "burst");
				mover.BurstAt = @object.Position;
				mover.BurstAtEnd = Info.Str(dictionary, "burst_end") == "1";
			}
		}
		Scenery.RemoveJoints = string.Equals(name, "d_swamp", StringComparison.OrdinalIgnoreCase);
		foreach (TemplateObject object2 in roomTemplateFile.Objects)
		{
			if (object2.Prefab.StartsWith("testdung_mark_", StringComparison.OrdinalIgnoreCase))
			{
				list.Add(object2);
				continue;
			}
			Transform parent = root;
			string text = Info.Str(Info.Parse(object2.Info), "grp");
			if (text.Length > 0)
			{
				if (!movers.TryGetValue(text, out var value))
				{
					value = NewMover(root, movers, text, Vector3.up * 4.2f, 2.5f);
				}
				parent = value.transform;
			}
			Dictionary<string, string> d = Info.Parse(object2.Info);
			GameObject gameObject = ((Info.Str(d, "nc") == "1") ? Scenery.Decor(object2.Prefab, parent, object2.Position, object2.Rotation, object2.Scale) : Scenery.Prop(object2.Prefab, parent, object2.Position, object2.Rotation, object2.Scale));
			if (gameObject != null)
			{
				num++;
				if (Info.Str(d, "nofx") == "1")
				{
					Scenery.NoFx(gameObject);
				}
				if (Info.Str(d, "sway") == "1")
				{
					gameObject.AddComponent<Sway>().Amplitude = Info.Num(d, "amp", 5f);
				}
				if (Info.Str(d, "tint") == "ice")
				{
					IceLook.Tint(gameObject);
				}
				string read = Info.Str(d, "read");
				if (read.Length > 0)
				{
					string title = Info.Str(d, "title", Host.T("Runestone"));
					Use.On(gameObject, Host.T(title), () => Host.T("Read"), (Humanoid user) =>
					{
						if (TextViewer.instance != null && user == Player.m_localPlayer)
						{
							TextViewer.instance.ShowText(TextViewer.Style.Rune, Host.T(title), Host.T(read), autoHide: true);
						}
						return true;
					});
				}
				if (Info.Str(d, "solid") == "1" && gameObject.GetComponentInChildren<Collider>() == null)
				{
					MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>();
					foreach (MeshFilter meshFilter in componentsInChildren)
					{
						if (meshFilter.sharedMesh != null)
						{
							meshFilter.gameObject.AddComponent<MeshCollider>().sharedMesh = meshFilter.sharedMesh;
						}
					}
				}
				string[] array = Info.Str(d, "drop").Split('|');
				foreach (string text2 in array)
				{
					Transform transform = ((text2.Length > 0) ? gameObject.transform.Find(text2) : null);
					if (transform != null)
					{
						UnityEngine.Object.DestroyImmediate(transform.gameObject);
					}
				}
			}
			else
			{
				hashSet.Add(object2.Prefab);
			}
		}
		List<FloodVolume> list2 = new List<FloodVolume>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		Dictionary<string, TorchPuzzle> dictionary3 = new Dictionary<string, TorchPuzzle>();
		List<TemplateObject> list3 = new List<TemplateObject>();
		List<TemplateObject> list4 = new List<TemplateObject>();
		Dictionary<string, TemplateObject[]> dictionary4 = new Dictionary<string, TemplateObject[]>();
		Dictionary<string, TemplateObject[]> dictionary5 = new Dictionary<string, TemplateObject[]>();
		Dictionary<string, RuneBoardSet> dictionary6 = new Dictionary<string, RuneBoardSet>();
		Dictionary<string, RuneBoardSpot> dictionary7 = new Dictionary<string, RuneBoardSpot>();
		foreach (TemplateObject item2 in list)
		{
			string text3 = item2.Prefab.Substring("testdung_mark_".Length).ToLowerInvariant();
			dictionary2.TryGetValue(text3, out var value2);
			dictionary2[text3] = value2 + 1;
			Dictionary<string, string> dictionary8 = Info.Parse(item2.Info);
			switch (text3)
			{
			case "light":
			{
				Light light = new GameObject("Light").AddComponent<Light>();
				light.transform.SetParent(root, worldPositionStays: false);
				light.transform.localPosition = item2.Position;
				light.type = LightType.Point;
				light.range = 12f * Mathf.Max(0.5f, item2.Scale.x);
				light.intensity = Info.Num(dictionary8, "int", 1.2f);
				light.color = new Color(1f, 0.78f, 0.55f);
				light.shadows = LightShadows.None;
				string[] array4 = Info.Str(dictionary8, "col").Split('|');
				if (array4.Length == 3 && float.TryParse(array4[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array4[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array4[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
				{
					light.color = new Color(result, result2, result3);
				}
				break;
			}
			case "water":
			{
				GameObject gameObject2 = new GameObject("Water" + list2.Count);
				gameObject2.transform.SetParent(root, worldPositionStays: false);
				gameObject2.transform.localPosition = item2.Position;
				gameObject2.transform.localRotation = item2.Rotation;
				FloodVolume floodVolume = gameObject2.AddComponent<FloodVolume>();
				floodVolume.Id = "w" + list2.Count;
				floodVolume.Width = Mathf.Max(0.5f, item2.Scale.x);
				floodVolume.Height = Mathf.Max(0.5f, item2.Scale.y);
				floodVolume.Length = Mathf.Max(0.5f, item2.Scale.z);
				floodVolume.Origin = Vector3.zero;
				list2.Add(floodVolume);
				if (dictionary8.ContainsKey("style"))
				{
					floodVolume.DefaultStyle = dictionary8["style"];
				}
				float num3 = Info.Num(dictionary8, "start", -1f);
				if (num3 >= 0f && view.IsOwner() && view.GetZDO().GetFloat("tdf_" + floodVolume.Id + "_to", -1f) < 0f)
				{
					ZDO zDO = view.GetZDO();
					zDO.Set("tdf_" + floodVolume.Id + "_from", Mathf.Clamp01(num3));
					zDO.Set("tdf_" + floodVolume.Id + "_to", Mathf.Clamp01(num3));
					zDO.Set("tdf_" + floodVolume.Id + "_t0", 0L);
				}
				break;
			}
			case "torch":
			{
				string text4 = Info.Str(dictionary8, "id", "torch");
				if (!dictionary3.TryGetValue(text4, out var value7))
				{
					value7 = new GameObject("Torches_" + text4).AddComponent<TorchPuzzle>();
					value7.transform.SetParent(root, worldPositionStays: false);
					value7.State = State;
					value7.Id = text4;
					value7.Movers = movers;
					value7.LeverInput = Info.Str(dictionary8, "lever") == "1";
					dictionary3[text4] = value7;
				}
				if (dictionary8.ContainsKey("model"))
				{
					value7.Model = dictionary8["model"];
				}
				if (dictionary8.ContainsKey("sunk"))
				{
					value7.Sunk = Info.Num(dictionary8, "sunk", 1.2f);
				}
				if (dictionary8.ContainsKey("seq"))
				{
					value7.Sequence = dictionary8["seq"];
				}
				if (dictionary8.ContainsKey("gate"))
				{
					value7.GateId = dictionary8["gate"];
				}
				value7.Add((int)Info.Num(dictionary8, "n", 1f), root, item2.Position, item2.Rotation);
				break;
			}
			case "boulder":
			case "trip":
			case "boulder_stop":
			{
				string key3 = Info.Str(dictionary8, "id", "boulder");
				if (!dictionary4.TryGetValue(key3, out var value6))
				{
					value6 = (dictionary4[key3] = new TemplateObject[3]);
				}
				value6[(!(text3 == "boulder")) ? ((text3 == "boulder_stop") ? 1 : 2) : 0] = item2;
				break;
			}
			case "spikes":
			{
				SpikeZone spikeZone = new GameObject("Spikes").AddComponent<SpikeZone>();
				spikeZone.transform.SetParent(root, worldPositionStays: false);
				spikeZone.transform.localPosition = item2.Position;
				spikeZone.transform.localRotation = item2.Rotation;
				spikeZone.Centre = new Vector3(0f, item2.Scale.y / 2f, 0f);
				spikeZone.Size = item2.Scale;
				spikeZone.Damage = Info.Num(dictionary8, "dmg", 30f);
				break;
			}
			case "catapult":
			{
				CatapultRig catapultRig = new GameObject("Catapult_" + Info.Str(dictionary8, "id", "c")).AddComponent<CatapultRig>();
				catapultRig.transform.SetParent(root, worldPositionStays: false);
				catapultRig.State = State;
				catapultRig.Id = Info.Str(dictionary8, "id", "c");
				catapultRig.Position = item2.Position;
				catapultRig.Rotation = item2.Rotation;
				catapultRig.Console = new Vector3(Info.Num(dictionary8, "cx", catapultRig.Console.x), 0f, Info.Num(dictionary8, "cz", catapultRig.Console.z));
				catapultRig.AutoTarget = Info.Str(dictionary8, "autotarget");
				catapultRig.ThreeLevers = Info.Str(dictionary8, "levers") == "3";
				break;
			}
			case "target":
			{
				GameObject gameObject4 = new GameObject("Target_" + Info.Str(dictionary8, "id", "t"));
				gameObject4.transform.SetParent(root, worldPositionStays: false);
				gameObject4.transform.localPosition = item2.Position;
				gameObject4.transform.localRotation = item2.Rotation;
				Scenery.Prop("piece_ArcheryTarget", gameObject4.transform, Vector3.zero, Quaternion.identity, Vector3.one);
				TargetZone targetZone = gameObject4.AddComponent<TargetZone>();
				targetZone.State = State;
				targetZone.Id = Info.Str(dictionary8, "id", "t");
				targetZone.MoverId = Info.Str(dictionary8, "mover");
				targetZone.Movers = movers;
				int num4 = LayerMask.NameToLayer("piece_nonsolid");
				if (num4 >= 0)
				{
					gameObject4.layer = num4;
				}
				BoxCollider boxCollider = gameObject4.AddComponent<BoxCollider>();
				boxCollider.isTrigger = true;
				boxCollider.center = new Vector3(0f, 1f, 0f);
				boxCollider.size = new Vector3(2.6f, 2.2f, 1.2f) * Info.Num(dictionary8, "scale", 1f);
				break;
			}
			case "pile":
			{
				string item = Info.Str(dictionary8, "item", "Catapult_ammo");
				GameObject gameObject3 = new GameObject("Pile");
				gameObject3.transform.SetParent(root, worldPositionStays: false);
				gameObject3.transform.localPosition = item2.Position;
				gameObject3.transform.localRotation = item2.Rotation;
				Scenery.Decor("grausten_pile", gameObject3.transform, Vector3.zero, Quaternion.identity, Vector3.one);
				string label = Info.Str(dictionary8, "name", Host.T("stone ball"));
				GameObject go = Scenery.Body("PileBody", gameObject3.transform, new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 1.2f, 2.4f), "piece");
				bool carry = Info.Str(dictionary8, "carry") == "1";
				Use.On(go, Host.T("Pile"), () => Host.F("Take a {0}", label), (Humanoid user) =>
				{
					if (carry)
					{
						return StoneCarry.Pick(user, item, label);
					}
					Inventory inventory = user.GetInventory();
					if (inventory.GetItem(item, -1, isPrefabName: true) != null)
					{
						user.Message(MessageHud.MessageType.Center, Host.T("You already carry one."));
						return true;
					}
					ItemDrop.ItemData itemData = inventory.AddItem(item, 1, 1, 0, 0L, "", cheated: false);
					user.Message(MessageHud.MessageType.Center, (itemData != null) ? Host.F("You take a {0}.", label) : Host.T("Your inventory is full."));
					return true;
				});
				break;
			}
			case "rope":
			case "ballista":
			{
				string key = Info.Str(dictionary8, "id", "b");
				if (!dictionary5.TryGetValue(key, out var value4))
				{
					value4 = (dictionary5[key] = new TemplateObject[2]);
				}
				value4[(!(text3 == "ballista")) ? 1u : 0u] = item2;
				break;
			}
			case "ram":
				spawns.Add(new SpawnRequest
				{
					Prefab = "BatteringRam",
					Position = item2.Position,
					Rotation = item2.Rotation
				});
				break;
			case "wall":
				spawns.Add(new SpawnRequest
				{
					Prefab = Info.Str(dictionary8, "prefab", "stone_wall_4x2"),
					Position = item2.Position,
					Rotation = item2.Rotation,
					Health = Info.Num(dictionary8, "hp", 60f),
					Scale = Info.Num(dictionary8, "sc", 1f),
					GateId = Info.Str(dictionary8, "id")
				});
				break;
			case "item":
				spawns.Add(new SpawnRequest
				{
					Prefab = Info.Str(dictionary8, "item", "Chain"),
					Position = item2.Position,
					Rotation = item2.Rotation
				});
				break;
			case "chest":
				spawns.Add(new SpawnRequest
				{
					Prefab = Info.Str(dictionary8, "prefab", Host.ChestPrefab.Value),
					Position = item2.Position,
					Rotation = item2.Rotation,
					Loot = Info.Str(dictionary8, "loot" + State.Level, Info.Str(dictionary8, "loot")),
					Lazy = (Info.Str(dictionary8, "lazy") == "1")
				});
				break;
			case "axe":
			{
				SwingingAxe swingingAxe = new GameObject("Axe").AddComponent<SwingingAxe>();
				swingingAxe.transform.SetParent(root, worldPositionStays: false);
				swingingAxe.transform.localPosition = item2.Position;
				swingingAxe.transform.localRotation = item2.Rotation;
				swingingAxe.Length = Info.Num(dictionary8, "len", swingingAxe.Length);
				swingingAxe.Amplitude = Info.Num(dictionary8, "amp", swingingAxe.Amplitude);
				swingingAxe.Period = Info.Num(dictionary8, "period", swingingAxe.Period);
				swingingAxe.Phase = Info.Num(dictionary8, "phase");
				swingingAxe.Damage = Info.Num(dictionary8, "dmg", swingingAxe.Damage) * Difficulty.TrapScale(State.Level);
				break;
			}
			case "mobs":
			{
				MobGroup mobGroup = new GameObject("Mobs").AddComponent<MobGroup>();
				mobGroup.transform.SetParent(root, worldPositionStays: false);
				mobGroup.transform.localPosition = item2.Position;
				mobGroup.State = State;
				mobGroup.Id = Info.Str(dictionary8, "id", "mobs" + value2);
				mobGroup.List = Info.Str(dictionary8, "list");
				mobGroup.Radius = Info.Num(dictionary8, "r", 9f);
				mobGroup.Spread = Info.Num(dictionary8, "spread", mobGroup.Spread);
				mobGroup.Rise = Info.Num(dictionary8, "up", mobGroup.Rise);
				if (dictionary8.ContainsKey("tx"))
				{
					mobGroup.HasTrigger = true;
					mobGroup.TriggerLocal = new Vector3(Info.Num(dictionary8, "tx"), Info.Num(dictionary8, "ty"), Info.Num(dictionary8, "tz"));
					mobGroup.TriggerRadius = Info.Num(dictionary8, "tr", 4f);
				}
				mobGroup.OnDead = Info.Str(dictionary8, "ondead");
				mobGroup.Movers = movers;
				mobGroup.Respawn = Info.Num(dictionary8, "respawn");
				mobGroup.Respawns = (int)Info.Num(dictionary8, "respawns");
				mobGroup.Calm = Info.Str(dictionary8, "calm") == "1";
				mobGroup.Hunt = Info.Str(dictionary8, "hunt") == "1";
				mobGroup.Delay = Info.Num(dictionary8, "delay");
				mobGroup.Emerging = Info.Str(dictionary8, "emerge") == "1";
				mobGroup.EmergeSeconds = Info.Num(dictionary8, "emerge_s", 3.5f);
				mobGroup.Chance = DecideAtEntry(mobGroup.Id, Info.Num(dictionary8, "chance", 1f));
				break;
			}
			case "trapplate":
			{
				SpikePlate spikePlate = new GameObject("SpikePlate").AddComponent<SpikePlate>();
				spikePlate.transform.SetParent(root, worldPositionStays: false);
				spikePlate.transform.localPosition = item2.Position;
				spikePlate.State = State;
				spikePlate.Id = Info.Str(dictionary8, "id", "tp" + value2);
				spikePlate.Damage = Info.Num(dictionary8, "dmg", 35f);
				spikePlate.SizeX = Info.Num(dictionary8, "w", 1.9f);
				spikePlate.SizeZ = Info.Num(dictionary8, "d", 1.9f);
				spikePlate.Wait = SpikePlate.WaitFor(Mathf.Min(spikePlate.SizeX, spikePlate.SizeZ));
				break;
			}
			case "trap":
			{
				spawns.Add(new SpawnRequest
				{
					Prefab = "piece_trap_troll",
					Position = item2.Position,
					Rotation = item2.Rotation,
					Health = 1000000f,
					Trap = true
				});
				TrapWatch trapWatch = new GameObject("TrapWatch").AddComponent<TrapWatch>();
				trapWatch.transform.SetParent(root, worldPositionStays: false);
				trapWatch.transform.localPosition = item2.Position;
				trapWatch.Dps = Info.Num(dictionary8, "dps") * Difficulty.TrapScale(State.Level);
				break;
			}
			case "stalactite":
			{
				StalactiteTrap stalactiteTrap = new GameObject("Stalactite").AddComponent<StalactiteTrap>();
				stalactiteTrap.transform.SetParent(root, worldPositionStays: false);
				stalactiteTrap.transform.localPosition = item2.Position;
				stalactiteTrap.transform.localRotation = item2.Rotation;
				stalactiteTrap.State = State;
				stalactiteTrap.Trigger = Info.Num(dictionary8, "r", stalactiteTrap.Trigger);
				stalactiteTrap.Size = Info.Num(dictionary8, "scale", stalactiteTrap.Size);
				stalactiteTrap.Damage = Info.Num(dictionary8, "dmg", stalactiteTrap.Damage);
				stalactiteTrap.Cool = Info.Num(dictionary8, "cool", stalactiteTrap.Cool);
				stalactiteTrap.Warn = Info.Num(dictionary8, "warn", stalactiteTrap.Warn);
				stalactiteTrap.Speed = Info.Num(dictionary8, "speed", stalactiteTrap.Speed);
				break;
			}
			case "slide":
			{
				SlideZone slideZone = new GameObject("Slide").AddComponent<SlideZone>();
				slideZone.transform.SetParent(root, worldPositionStays: false);
				slideZone.transform.localPosition = item2.Position;
				slideZone.transform.localRotation = item2.Rotation;
				slideZone.Size = item2.Scale;
				slideZone.Steer = Info.Num(dictionary8, "steer", slideZone.Steer);
				slideZone.Response = Info.Num(dictionary8, "response", slideZone.Response);
				break;
			}
			case "runeboard":
			{
				string key2 = Info.Str(dictionary8, "id", "rb");
				if (!dictionary6.TryGetValue(key2, out var value5))
				{
					value5 = (dictionary6[key2] = new RuneBoardSet());
				}
				value5.Spots[(int)Info.Num(dictionary8, "n")] = new RuneBoardSpot
				{
					Position = item2.Position,
					Rotation = item2.Rotation,
					Drop = Info.Num(dictionary8, "fh", 2.6f),
					Depth = Info.Num(dictionary8, "dp", 0.6f)
				};
				if (dictionary8.ContainsKey("key"))
				{
					value5.Key = dictionary8["key"];
				}
				if (dictionary8.ContainsKey("mx"))
				{
					value5.Meet = new Vector3(Info.Num(dictionary8, "mx"), Info.Num(dictionary8, "my"), Info.Num(dictionary8, "mz"));
				}
				break;
			}
			case "circuit":
				dictionary7[Info.Str(dictionary8, "id", "cb")] = new RuneBoardSpot
				{
					Position = item2.Position,
					Rotation = item2.Rotation,
					Drop = Info.Num(dictionary8, "fh", 2.6f),
					Depth = Info.Num(dictionary8, "dp", 0.6f),
					Colour = Info.Str(dictionary8, "col", "blue"),
					Open = Info.Str(dictionary8, "open"),
					Backing = (Info.Str(dictionary8, "back", "1") != "0"),
					With = Info.Str(dictionary8, "with")
				};
				break;
			case "exit":
				ExitDoor.Make(root, item2.Position, item2.Rotation, Info.Num(dictionary8, "sc", 1f));
				break;
			case "tpspot":
			case "tp":
				list3.Add(item2);
				break;
			case "abyss":
			case "grate":
			case "wisps":
			case "barrier":
			case "rain":
			case "lava":
			case "kill":
			case "halo":
			case "number":
			case "ironwall":
			{
				Corridor.Make(text3, (text3 == "barrier" && movers.TryGetValue(Info.Str(dictionary8, "grp"), out var value3)) ? value3.transform : root, item2.Position, item2.Rotation, item2.Scale, dictionary8);
				break;
			}
			case "fire":
			{
				FireJet fireJet = new GameObject("FireJet").AddComponent<FireJet>();
				fireJet.transform.SetParent(root, worldPositionStays: false);
				fireJet.transform.localPosition = item2.Position;
				fireJet.transform.localRotation = item2.Rotation;
				fireJet.Period = Info.Num(dictionary8, "period", fireJet.Period);
				fireJet.On = Fx.EmissionSeconds("fx_fenring_flames", Info.Num(dictionary8, "on", fireJet.On));
				fireJet.Reach = Info.Num(dictionary8, "reach", fireJet.Reach);
				fireJet.Ticks = (int)Info.Num(dictionary8, "ticks", fireJet.Ticks);
				fireJet.TickDamage = Info.Num(dictionary8, "tick", fireJet.TickDamage) * Difficulty.TrapScale(State.Level);
				break;
			}
			case "vent":
			{
				PoisonVent poisonVent = new GameObject("PoisonVent").AddComponent<PoisonVent>();
				poisonVent.transform.SetParent(root, worldPositionStays: false);
				poisonVent.transform.localPosition = item2.Position;
				poisonVent.Period = Info.Num(dictionary8, "period", poisonVent.Period);
				poisonVent.On = Fx.EmissionSeconds("fx_BonemawSerpent_poisonbreath", Info.Num(dictionary8, "on", poisonVent.On));
				poisonVent.Radius = Mathf.Max(1.2f, Info.Num(dictionary8, "r", poisonVent.Radius));
				poisonVent.Tall = Info.Num(dictionary8, "tall", poisonVent.Tall);
				poisonVent.TickDamage = Info.Num(dictionary8, "tick", poisonVent.TickDamage) * Difficulty.TrapScale(State.Level);
				poisonVent.Ticks = (int)Info.Num(dictionary8, "ticks", poisonVent.Ticks);
				break;
			}
			case "env":
				RoomEnvironment.Make(root, item2.Position, item2.Scale, Info.Str(dictionary8, "name", "Crypt"), Info.Str(dictionary8, "quiet") == "1", Info.Num(dictionary8, "fog", 1f));
				break;
			case "runes":
			case "lock":
			case "lift":
			case "switch":
			case "plever":
				list4.Add(item2);
				break;
			case "gate":
				spawns.Add(new SpawnRequest
				{
					Prefab = Info.Str(dictionary8, "prefab", "dungeon_sunkencrypt_irongate"),
					Position = item2.Position,
					Rotation = item2.Rotation,
					GateId = Info.Str(dictionary8, "id", "gate" + value2),
					Locked = (Info.Str(dictionary8, "locked") == "1"),
					Key = Info.Str(dictionary8, "key")
				});
				break;
			case "spawner":
				spawns.Add(new SpawnRequest
				{
					Prefab = Info.Str(dictionary8, "prefab", Host.SpawnerPrefab.Value),
					Position = item2.Position,
					Rotation = item2.Rotation
				});
				break;
			}
		}
		foreach (KeyValuePair<Vector3, Quaternion> item3 in Gates.LoadSidecar(name))
		{
			spawns.Add(new SpawnRequest
			{
				Prefab = "iron_grate",
				Position = item3.Key,
				Rotation = item3.Value
			});
		}
		Corridor.Link(root, list3);
		foreach (KeyValuePair<string, TemplateObject[]> item4 in dictionary4)
		{
			TemplateObject[] value8 = item4.Value;
			if (value8[0] != null)
			{
				Boulder boulder = new GameObject("Boulder_" + item4.Key).AddComponent<Boulder>();
				boulder.transform.SetParent(root, worldPositionStays: false);
				Dictionary<string, string> d2 = Info.Parse(value8[0].Info);
				boulder.State = State;
				boulder.Id = item4.Key;
				boulder.Hole = value8[0].Position;
				boulder.Stop = ((value8[1] != null) ? value8[1].Position : new Vector3(value8[0].Position.x, 0f, value8[0].Position.z));
				boulder.Radius = Info.Num(d2, "r", 1.4f);
				boulder.Damage = Info.Num(d2, "dmg", 60f);
				boulder.TripCentre = ((value8[2] != null) ? value8[2].Position : boulder.Stop);
				boulder.TripSize = ((value8[2] != null) ? value8[2].Scale : new Vector3(4f, 1f, 4f));
			}
		}
		foreach (KeyValuePair<string, RuneBoardSet> item5 in dictionary6)
		{
			RunePuzzle runePuzzle = new GameObject("RuneBoards_" + item5.Key).AddComponent<RunePuzzle>();
			runePuzzle.transform.SetParent(root, worldPositionStays: false);
			runePuzzle.State = State;
			runePuzzle.Id = item5.Key;
			runePuzzle.KeyItem = item5.Value.Key;
			runePuzzle.Meet = item5.Value.Meet;
			foreach (KeyValuePair<int, RuneBoardSpot> spot in item5.Value.Spots)
			{
				runePuzzle.Spots[spot.Key] = spot.Value;
			}
		}
		foreach (KeyValuePair<string, RuneBoardSpot> item6 in dictionary7)
		{
			CircuitPuzzle circuitPuzzle = new GameObject("Circuit_" + item6.Key).AddComponent<CircuitPuzzle>();
			circuitPuzzle.transform.SetParent(root, worldPositionStays: false);
			circuitPuzzle.State = State;
			circuitPuzzle.Id = item6.Key;
			circuitPuzzle.Spot = item6.Value;
			circuitPuzzle.Movers = movers;
		}
		foreach (KeyValuePair<string, TemplateObject[]> item7 in dictionary5)
		{
			TemplateObject[] value9 = item7.Value;
			if (value9[0] == null || value9[1] == null)
			{
				Host.Log.LogWarning("IT dung room " + name + ": ballista " + item7.Key + " needs a ballista and a rope marker.");
			}
			else
			{
				BallistaRig ballistaRig = new GameObject("Ballista_" + item7.Key).AddComponent<BallistaRig>();
				ballistaRig.transform.SetParent(root, worldPositionStays: false);
				ballistaRig.State = State;
				ballistaRig.Id = item7.Key;
				ballistaRig.Base = value9[0].Position;
				ballistaRig.Anchor = value9[1].Position;
				ballistaRig.RopeItem = Items.Rope;
			}
		}
		foreach (TemplateObject m in list4)
		{
			string text5 = m.Prefab.Substring("testdung_mark_".Length).ToLowerInvariant();
			Dictionary<string, string> dictionary9 = Info.Parse(m.Info);
			Vector3 outward = m.Rotation * Vector3.forward;
			switch (text5)
			{
			case "switch":
			{
				string open = Info.Str(dictionary9, "open");
				string text6 = Info.Str(dictionary9, "id", "sw");
				string flag2 = State.K(text6, "done");
				if (dictionary9.ContainsKey("sparks"))
				{
					LeverSparks leverSparks = new GameObject("LeverSparks_" + text6).AddComponent<LeverSparks>();
					leverSparks.transform.SetParent(root, worldPositionStays: false);
					leverSparks.transform.localPosition = m.Position;
					leverSparks.State = State;
					leverSparks.Flag = flag2;
					leverSparks.Every = Mathf.Max(0.5f, Info.Num(dictionary9, "sparks", 2f));
				}
				string after = Info.Str(dictionary9, "after");
				Func<bool> free = () =>
				{
					Vector3 point = root.TransformPoint(m.Position);
					string[] array5 = after.Split('|');
					foreach (string text9 in array5)
					{
						if (text9.Length > 0 && MobGroup.Guarding(State, text9, point, 30f))
						{
							return false;
						}
					}
					return true;
				};
				Lever.Make(root, Info.Str(dictionary9, "model", "wall"), m.Position, outward, State, text6, Host.T("Lever"), () => (State.GetInt(flag2) != 1) ? ((!free()) ? Host.T("The lever will not move while something still guards it") : Host.T("Pull the lever")) : "", (Humanoid user) =>
				{
					if (State.GetInt(flag2) == 1)
					{
						return false;
					}
					if (!free())
					{
						user.Message(MessageHud.MessageType.Center, Host.T("Something still guards the lever."));
						return true;
					}
					State.Set(flag2, 1);
					string[] array5 = open.Split('|');
					foreach (string text9 in array5)
					{
						if (text9.Length != 0)
						{
							string text10 = text9.Split(':')[0];
							if (movers.ContainsKey(text10))
							{
								Mover.OpenSpec(text9, movers);
							}
							else
							{
								Gates.Open(State, text10);
							}
						}
					}
					return true;
				});
				break;
			}
			case "lock":
				Locks.Make(root, State, movers, Info.Str(dictionary9, "mover"), Info.Str(dictionary9, "item"), Info.Str(dictionary9, "name", Host.T("the door")), Info.Str(dictionary9, "toggle") == "1");
				break;
			case "plever":
			{
				if (!dictionary3.TryGetValue(Info.Str(dictionary9, "id", "torch"), out var puzzle))
				{
					Host.Log.LogWarning("IT dung room " + name + ": a puzzle lever without its torches.");
					break;
				}
				int number = (int)Info.Num(dictionary9, "n", 1f);
				Lever.Make(root, Info.Str(dictionary9, "model", "floor"), m.Position, outward, State, puzzle.Id + "_l" + number, Host.F("Lever {0}", number), () => (!puzzle.Solved) ? Host.F("Pull lever {0}", number) : "", (Humanoid user) =>
				{
					puzzle.Press(number);
					return true;
				});
				break;
			}
			case "runes":
			{
				Transform parent2 = (movers.TryGetValue(Info.Str(dictionary9, "mover"), out var value10) ? value10.transform : root);
				dictionary3.TryGetValue(Info.Str(dictionary9, "puzzle", "torch"), out var value11);
				RuneWall runeWall = RuneWall.Make(parent2, m.Position, m.Rotation, value11, Info.Num(dictionary9, "w", 8f), Info.Num(dictionary9, "h", 2.2f), Info.Str(dictionary9, "text"));
				if (dictionary9.ContainsKey("dead"))
				{
					runeWall.State = State;
					runeWall.DeadKey = dictionary9["dead"];
					runeWall.Ring = Info.Str(dictionary9, "ring") == "1";
				}
				runeWall.Lamps = Info.Str(dictionary9, "nolamps") != "1";
				runeWall.AlwaysLit = Info.Str(dictionary9, "lit") == "1";
				if (Info.Str(dictionary9, "col") == "green")
				{
					runeWall.Glow = new Color(0.22f, 1f, 0.35f, 1f);
					runeWall.LampColor = new Color(0.3f, 1f, 0.4f);
				}
				break;
			}
			case "lift":
			{
				Lift lift = new GameObject("Lift").AddComponent<Lift>();
				lift.transform.SetParent(root, worldPositionStays: false);
				lift.State = State;
				lift.Id = Info.Str(dictionary9, "id", "lift");
				lift.Movers = movers;
				lift.Bottom = m.Position;
				lift.Rise = Info.Num(dictionary9, "dy", 3f);
				lift.Width = Info.Num(dictionary9, "w", 3.6f);
				lift.Depth = Info.Num(dictionary9, "d", 3.6f);
				lift.Travel = Info.Num(dictionary9, "travel", 4f);
				lift.Wait = Info.Num(dictionary9, "wait", 5f);
				lift.ChainLength = Info.Num(dictionary9, "chain", lift.ChainLength);
				lift.Part = Info.Str(dictionary9, "part", Items.CryptCog);
				lift.GateId = Info.Str(dictionary9, "gate");
				lift.Winch = new Vector3(Info.Num(dictionary9, "wx", lift.Width / 2f - 0.6f), 0f, Info.Num(dictionary9, "wz", lift.Depth / 2f - 0.6f));
				break;
			}
			}
		}
		foreach (TemplateObject item8 in list)
		{
			string text7 = item8.Prefab.Substring("testdung_mark_".Length).ToLowerInvariant();
			if (text7 != "plate" && text7 != "lever" && text7 != "fall" && text7 != "waterface")
			{
				continue;
			}
			FloodVolume flood = Nearest(list2, root.TransformPoint(item8.Position));
			if (flood == null)
			{
				Host.Log.LogWarning("IT dung room " + name + ": a " + text7 + " marker but no water marker.");
				continue;
			}
			Dictionary<string, string> dictionary10 = Info.Parse(item8.Info);
			string gate = Info.Str(dictionary10, "gate");
			string[] rise = Info.Str(dictionary10, "rise").Split('|');
			Action shut = () =>
			{
				string[] array5 = rise;
				foreach (string text9 in array5)
				{
					if (text9.Length > 0 && movers.TryGetValue(text9, out var value12))
					{
						value12.SetOpen(open: false);
					}
				}
				array5 = gate.Split('|');
				foreach (string text10 in array5)
				{
					if (text10.StartsWith("!", StringComparison.Ordinal) && movers.TryGetValue(text10.Substring(1), out var value13))
					{
						value13.SetOpen(open: false);
					}
				}
				array5 = gate.Split('|');
				foreach (string text11 in array5)
				{
					if (text11.Length > 0 && !text11.StartsWith("!", StringComparison.Ordinal) && movers.TryGetValue(text11, out var value14))
					{
						value14.SetOpen(open: true);
					}
				}
			};
			Action reopen = () =>
			{
				string[] array5 = rise;
				foreach (string text9 in array5)
				{
					if (text9.Length > 0 && movers.TryGetValue(text9, out var value12))
					{
						value12.SetOpen(open: true);
					}
				}
				array5 = gate.Split('|');
				foreach (string text10 in array5)
				{
					if (text10.Length > 0 && !text10.StartsWith("!", StringComparison.Ordinal) && movers.TryGetValue(text10, out var value13))
					{
						value13.SetOpen(open: false);
					}
				}
			};
			if (text7 == "plate")
			{
				FloodPlate floodPlate = FloodPlate.Make(root, item8.Position, flood, 1f, 0f, latch: true, Info.Num(dictionary10, "speed", 0.3f));
				floodPlate.PlayersOnly = true;
				floodPlate.OnFlood = shut;
				string text8 = Info.Str(dictionary10, "needs");
				if (text8.Length <= 0)
				{
					continue;
				}
				string[] ids = text8.Split('|');
				floodPlate.Armed = () =>
				{
					string[] array5 = ids;
					foreach (string text9 in array5)
					{
						if (text9.Length > 0 && State.GetInt(State.K(text9, "done")) != 1)
						{
							return false;
						}
					}
					return true;
				};
			}
			else if (text7 == "lever" && Info.Str(dictionary10, "mode") == "drain" && (Info.Str(dictionary10, "open").Length > 0 || gate.Length > 0))
			{
				string openIds = Info.Str(dictionary10, "open");
				string doneKey = State.K("drainlever", "done");
				if (dictionary10.ContainsKey("sparks"))
				{
					AddLeverSparks(root, item8.Position, "drainlever", Info.Num(dictionary10, "sparks", 2f), () => flood.Target > 0.02f || (openIds.Length > 0 && State.GetInt(doneKey) == 0));
				}
				Lever.Make(root, "pull", item8.Position, item8.Rotation * Vector3.forward, State, "drainlever", Host.T("Lever"), () => (!(flood.Target > 0.02f) && (openIds.Length <= 0 || State.GetInt(doneKey) != 0)) ? "" : Host.T("Pull the lever"), (Humanoid user) =>
				{
					if (flood.Target <= 0.02f && (openIds.Length == 0 || State.GetInt(doneKey) == 1))
					{
						return false;
					}
					if (flood.Target > 0.02f)
					{
						flood.Request(0f);
						reopen();
					}
					State.Set(doneKey, 1);
					string[] array5 = openIds.Split('|');
					foreach (string text9 in array5)
					{
						if (text9.Length != 0)
						{
							if (movers.TryGetValue(text9, out var value12))
							{
								value12.SetOpen(open: true);
							}
							else
							{
								Gates.Open(State, text9);
							}
						}
					}
					return true;
				});
			}
			else if (text7 == "lever" && Info.Str(dictionary10, "mode") == "drain")
			{
				if (dictionary10.ContainsKey("sparks"))
				{
					AddLeverSparks(root, item8.Position, "drain", Info.Num(dictionary10, "sparks", 2f), () => flood.Target > 0.02f);
				}
				Lever.Make(root, Info.Str(dictionary10, "model", "wall"), item8.Position, item8.Rotation * Vector3.forward, null, "drain", Host.T("Lever"), () => (!(flood.Target > 0.02f)) ? "" : Host.T("Drain the water"), (Humanoid user) =>
				{
					if (flood.Target <= 0.02f)
					{
						return false;
					}
					flood.Request(0f);
					reopen();
					return true;
				}).Drive = () => (!(flood.Target > 0.02f)) ? 0f : 1f;
			}
			else if (text7 == "lever" && gate.Length > 0)
			{
				Lever.Make(root, Info.Str(dictionary10, "model", "wall"), item8.Position, item8.Rotation * Vector3.forward, null, "flood", Host.T("Flood lever"), () => (!(flood.Target > 0.5f)) ? Host.T("Flood the room") : Host.T("Drain the water"), (Humanoid user) =>
				{
					bool flag3 = flood.Target <= 0.5f;
					flood.Request(flag3 ? 1f : 0f);
					if (flag3)
					{
						shut();
					}
					else
					{
						reopen();
					}
					return true;
				}).Drive = () => (!(flood.Target > 0.5f)) ? 0f : 1f;
			}
			else if (text7 == "lever")
			{
				FloodLever.Make(root, item8.Position, item8.Rotation, flood, Host.N("the water"));
			}
			else if (text7 == "waterface")
			{
				WaterFace.Make(root, item8.Position, item8.Rotation, flood, Info.Num(dictionary10, "w", 2f), Info.Num(dictionary10, "h", 3f));
			}
			else
			{
				WallFall.MakeAt(root, item8.Position, item8.Rotation, flood, Info.Str(dictionary10, "nodrain") != "1");
			}
		}
		spawnPending = spawns.Count > 0;
		StringBuilder stringBuilder = new StringBuilder("IT dung room " + name + ": " + num + " object(s)");
		foreach (KeyValuePair<string, int> item9 in dictionary2)
		{
			stringBuilder.Append(", ").Append(item9.Value).Append(' ')
				.Append(item9.Key);
		}
		if (hashSet.Count > 0)
		{
			stringBuilder.Append("; NOT IN THE GAME: ").Append(string.Join(", ", new List<string>(hashSet).ToArray()));
		}
		Host.Log.LogInfo(stringBuilder.ToString());
		LastReport = stringBuilder.ToString();
		LastMissing = hashSet.Count;
	}

	private void AddLeverSparks(Transform root, Vector3 position, string id, float every, Func<bool> waiting)
	{
		LeverSparks leverSparks = new GameObject("LeverSparks_" + id).AddComponent<LeverSparks>();
		leverSparks.transform.SetParent(root, worldPositionStays: false);
		leverSparks.transform.localPosition = position;
		leverSparks.State = State;
		leverSparks.Flag = State.K(id, "nosparks");
		leverSparks.Every = Mathf.Max(0.5f, every);
		leverSparks.Active = waiting;
	}

	private Mover NewMover(Transform root, Dictionary<string, Mover> movers, string id, Vector3 offset, float seconds)
	{
		GameObject gameObject = new GameObject("Group_" + id);
		gameObject.transform.SetParent(root, worldPositionStays: false);
		Mover mover = gameObject.AddComponent<Mover>();
		mover.Id = id;
		mover.Offset = offset;
		mover.Seconds = seconds;
		mover.State = State;
		movers[id] = mover;
		return mover;
	}

	private static FloodVolume Nearest(List<FloodVolume> waters, Vector3 from)
	{
		FloodVolume result = null;
		float num = float.MaxValue;
		foreach (FloodVolume item in waters)
		{
			float num2 = Vector3.Distance(item.transform.position, from);
			if (num2 < num)
			{
				num = num2;
				result = item;
			}
		}
		return result;
	}

	internal static TemplateRoom Nearest(Vector3 from, float within)
	{
		TemplateRoom result = null;
		float num = within;
		foreach (TemplateRoom item in All)
		{
			if (!(item == null))
			{
				float num2 = Vector3.Distance(item.transform.position, from);
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}
}
