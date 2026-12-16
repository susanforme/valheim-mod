using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class SeaEncounterRunner : MonoBehaviour
{
	internal static SeaEncounterRunner Instance;

	private readonly Dictionary<string, EncounterSite> sites = new Dictionary<string, EncounterSite>();

	internal static int Deaths;

	internal const string Mark = "it_sea";

	private const float RemovedWait = 3f;

	private const int MaxReplaced = 3;

	private static readonly HashSet<string> died = new HashSet<string>();

	private const float VisibleDistance = 140f;

	private const float ShoalGone = 300f;

	private readonly List<QuestDef> watched = new List<QuestDef>();

	private readonly HashSet<string> wanted = new HashSet<string>();

	private float nextLook;

	private const string SavedKey = "sea";

	private const string SavedList = "seam";

	internal static void Died(string zdo)
	{
		died.Add(zdo);
	}

	private static string Text(ZDOID id)
	{
		return id.UserID + ";" + id.ID;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer && !GUIManager_IsHeadless())
		{
			Leave();
			return;
		}
		if (!localPlayer || localPlayer.IsDead() || GUIManager_IsHeadless())
		{
			Clear();
			return;
		}
		if (Time.time >= nextLook)
		{
			nextLook = Time.time + 0.25f;
			watched.Clear();
			foreach (QuestDef item in QuestCatalog.All)
			{
				if (item.Objectives.FindIndex((ObjectiveDef o) => QuestObjectives.IsEncounter(o.Kind)) >= 0 && QuestProgress.GetState(item) == QuestState.Active)
				{
					watched.Add(item);
				}
			}
		}
		wanted.Clear();
		foreach (QuestDef item2 in watched)
		{
			if (QuestProgress.GetState(item2) != QuestState.Active)
			{
				continue;
			}
			int num = item2.Objectives.FindIndex((ObjectiveDef o) => QuestObjectives.IsEncounter(o.Kind));
			if (num < 0)
			{
				continue;
			}
			int num2 = QuestProgress.Step(item2);
			if (num2 < 0 || num2 >= item2.Objectives.Count)
			{
				continue;
			}
			bool flag = QuestObjectives.IsEncounter(item2.Objectives[num2].Kind);
			if (!flag && num2 > num)
			{
				continue;
			}
			Vector2? vector = QuestProgress.Vec(item2, "t");
			if (!vector.HasValue)
			{
				continue;
			}
			Vector3 center = new Vector3(vector.Value.x, 0f, vector.Value.y);
			string id = item2.Id;
			wanted.Add(id);
			if (sites.TryGetValue(id, out EncounterSite value) && !flag && value.State != EncounterSite.Stage.Waiting)
			{
				Remove(value);
				sites.Remove(id);
				value = null;
			}
			if (value == null)
			{
				value = new EncounterSite
				{
					Center = center,
					Quest = item2
				};
				sites[id] = value;
				if (Restore(value))
				{
					if (!flag)
					{
						Plugin.Instance.LoggerGarden("Quest " + item2.Id + ": the monsters of its sea encounter from before were removed (the quest is not at the encounter any more).");
						DespawnMonsters(value);
						value.State = EncounterSite.Stage.Waiting;
						value.Restored = false;
					}
					else
					{
						Plugin.Instance.LoggerGarden("Quest " + item2.Id + ": the sea encounter goes on with the " + value.MonsterIds.Count + " monster(s) it made before; no new ones surface.");
						if (item2.Objectives[num2].Kind == ObjectiveKind.EncounterWait)
						{
							QuestProgress.Advance(item2);
						}
					}
				}
			}
			value.Preview = !flag;
			value.Step = num2;
			value.TriggerRadius = (flag ? item2.Objectives[num2].Radius : 35f);
			Tick(value, localPlayer);
		}
		if (sites.Count > 0)
		{
			Drop();
		}
		if (sites.TryGetValue("test", out EncounterSite value2))
		{
			Tick(value2, localPlayer);
		}
	}

	private void Drop()
	{
		foreach (string item in sites.Keys.Where((string k) => !wanted.Contains(k) && !k.StartsWith("test")).ToList())
		{
			Remove(sites[item]);
			sites.Remove(item);
		}
	}

	private static bool GUIManager_IsHeadless()
	{
		return GUIManager.IsHeadless();
	}

	internal static bool Revealed(QuestDef q)
	{
		if ((bool)Instance && Instance.sites.TryGetValue(q.Id, out EncounterSite value))
		{
			return value.State >= EncounterSite.Stage.Boiling;
		}
		return false;
	}

	private void Clear()
	{
		foreach (EncounterSite value in sites.Values)
		{
			Remove(value);
		}
		sites.Clear();
	}

	private void Leave()
	{
		foreach (EncounterSite value in sites.Values)
		{
			if (value.Quest == null)
			{
				Remove(value);
				continue;
			}
			if ((bool)value.Fish)
			{
				value.Fish.Release();
			}
			value.Fish = null;
			if ((bool)value.Bubbles)
			{
				Object.Destroy(value.Bubbles.gameObject);
			}
		}
		sites.Clear();
	}

	private static void Remove(EncounterSite site)
	{
		if ((bool)site.Fish)
		{
			site.Fish.Release();
		}
		site.Fish = null;
		if ((bool)site.Bubbles)
		{
			Object.Destroy(site.Bubbles.gameObject);
		}
		if (!site.KeepSurvivors)
		{
			DespawnMonsters(site);
		}
	}

	private static void DespawnMonsters(EncounterSite site)
	{
		for (int i = 0; i < site.Monsters.Count; i++)
		{
			Character character = site.Monsters[i];
			if ((bool)character)
			{
				if (!character.IsDead())
				{
					ZNetView component = character.GetComponent<ZNetView>();
					if ((bool)component && component.IsValid())
					{
						component.ClaimOwnership();
						component.Destroy();
					}
				}
			}
			else
			{
				if (i >= site.MonsterIds.Count || ZDOMan.instance == null)
				{
					continue;
				}
				ZDO zDO = ZDOMan.instance.GetZDO(site.MonsterIds[i]);
				if (zDO != null)
				{
					ZNetView zNetView = (ZNetScene.instance ? ZNetScene.instance.FindInstance(zDO) : null);
					ZNetView zNetView2 = (zNetView ? zNetView.GetComponent<ZNetView>() : null);
					if ((bool)zNetView2 && zNetView2.IsValid())
					{
						zNetView2.ClaimOwnership();
						zNetView2.Destroy();
					}
					else
					{
						ZDOMan.instance.DestroyZDO(zDO);
					}
				}
			}
		}
		site.Monsters.Clear();
		site.MonsterIds.Clear();
		site.LastDistance.Clear();
		site.Judged.Clear();
		site.GoneAt.Clear();
		site.Prefabs.Clear();
		site.Offsets.Clear();
		site.Missed = false;
		Forget(site);
	}

	private static void Forget(EncounterSite site)
	{
		if (site.Quest != null)
		{
			QuestProgress.SetVar(site.Quest, "sea", null);
			QuestProgress.SetVar(site.Quest, "seam", null);
		}
	}

	private static void Save(EncounterSite site)
	{
		if (site.Quest == null)
		{
			return;
		}
		if (site.MonsterIds.Count == 0)
		{
			Forget(site);
			return;
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		List<string> list = new List<string>();
		for (int i = 0; i < site.MonsterIds.Count; i++)
		{
			GameObject gameObject = ((i < site.Prefabs.Count) ? site.Prefabs[i] : null);
			Vector3 vector = ((i < site.Offsets.Count) ? site.Offsets[i] : Vector3.zero);
			list.Add(site.MonsterIds[i].UserID.ToString(invariantCulture) + "," + site.MonsterIds[i].ID.ToString(invariantCulture) + "," + (gameObject ? gameObject.name : "") + "," + vector.x.ToString("R", invariantCulture) + "," + vector.z.ToString("R", invariantCulture) + "," + ((i < site.Judged.Count && site.Judged[i]) ? "1" : "0"));
		}
		QuestProgress.SetVar(site.Quest, "sea", site.Key.ToString(invariantCulture) + ";" + site.Expected.ToString(invariantCulture) + ";" + site.Replaced.ToString(invariantCulture) + ";" + (site.Missed ? "1" : "0"));
		QuestProgress.SetVar(site.Quest, "seam", string.Join("|", list));
	}

	private static bool Restore(EncounterSite site)
	{
		string text = QuestProgress.Var(site.Quest, "sea");
		string text2 = QuestProgress.Var(site.Quest, "seam");
		if (text == null && text2 == null)
		{
			return false;
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		NumberStyles style = NumberStyles.Integer;
		NumberStyles style2 = NumberStyles.Float;
		string[] array = ((text != null) ? text.Split(';') : new string[0]);
		if (array.Length != 4 || string.IsNullOrEmpty(text2) || !int.TryParse(array[0], style, invariantCulture, out var result) || !int.TryParse(array[1], style, invariantCulture, out var result2) || !int.TryParse(array[2], style, invariantCulture, out var result3))
		{
			Forget(site);
			return false;
		}
		List<ZDOID> list = new List<ZDOID>();
		List<GameObject> list2 = new List<GameObject>();
		List<Vector3> list3 = new List<Vector3>();
		List<bool> list4 = new List<bool>();
		string[] array2 = text2.Split('|');
		for (int i = 0; i < array2.Length; i++)
		{
			string[] array3 = array2[i].Split(',');
			if (array3.Length != 6 || !long.TryParse(array3[0], style, invariantCulture, out var result4) || !uint.TryParse(array3[1], style, invariantCulture, out var result5) || !float.TryParse(array3[3], style2, invariantCulture, out var result6) || !float.TryParse(array3[4], style2, invariantCulture, out var result7))
			{
				Forget(site);
				return false;
			}
			list.Add(new ZDOID(result4, result5));
			list2.Add((array3[2].Length > 0 && (bool)ZNetScene.instance) ? ZNetScene.instance.GetPrefab(array3[2]) : null);
			list3.Add(new Vector3(result6, 0f, result7));
			list4.Add(array3[5] == "1");
		}
		site.Monsters.Clear();
		site.MonsterIds.Clear();
		site.LastDistance.Clear();
		site.Judged.Clear();
		site.GoneAt.Clear();
		site.Prefabs.Clear();
		site.Offsets.Clear();
		for (int j = 0; j < list.Count; j++)
		{
			site.Monsters.Add(null);
			site.MonsterIds.Add(list[j]);
			site.LastDistance.Add(0f);
			site.Judged.Add(list4[j]);
			site.GoneAt.Add(-1f);
			site.Prefabs.Add(list2[j]);
			site.Offsets.Add(list3[j]);
		}
		site.Key = result;
		site.Expected = result2;
		site.Replaced = result3;
		site.Missed = array[3] == "1";
		site.State = EncounterSite.Stage.Fight;
		site.Timer = 0f;
		site.Restored = true;
		return true;
	}

	private static bool AllDead(EncounterSite site)
	{
		if (site.Monsters.Count < site.Expected)
		{
			return false;
		}
		int num = ((site.Key > 0) ? Mathf.Min(site.Key, site.Monsters.Count) : site.Monsters.Count);
		for (int i = 0; i < num; i++)
		{
			if (i >= site.Judged.Count || !site.Judged[i])
			{
				return false;
			}
		}
		return true;
	}

	private static float? Nearest(EncounterSite site, Player player)
	{
		float? result = null;
		int num = ((site.Key > 0) ? Mathf.Min(site.Key, site.Monsters.Count) : site.Monsters.Count);
		for (int i = 0; i < num; i++)
		{
			Character character = site.Monsters[i];
			ZDO zDO = ((!character && i < site.MonsterIds.Count && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(site.MonsterIds[i]) : null);
			if (!(character ? character.IsDead() : (zDO == null)))
			{
				float num2 = QuestObjectives.Flat(character ? character.transform.position : zDO.GetPosition(), player.transform.position);
				if (!result.HasValue || num2 < result.Value)
				{
					result = num2;
				}
			}
		}
		return result;
	}

	internal void StartTest(Vector3 center)
	{
		if (sites.TryGetValue("test", out EncounterSite value))
		{
			Remove(value);
			sites.Remove("test");
		}
		center.y = Floating.GetLiquidLevel(center);
		sites["test"] = new EncounterSite
		{
			Center = center
		};
	}

	private void Tick(EncounterSite site, Player player)
	{
		Vector3 vector = player.transform.position - site.Center;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (magnitude <= 140f && !site.Fish)
		{
			site.Fish = Shoal.Create(site.Center);
		}
		if (magnitude > 300f && (bool)site.Fish)
		{
			Object.Destroy(site.Fish.gameObject);
			site.Fish = null;
		}
		if (site.Preview)
		{
			site.Timer = 0f;
			return;
		}
		site.Timer += Time.deltaTime;
		ObjectiveDef objectiveDef = ((site.Quest != null) ? site.Quest.Objectives[site.Step] : null);
		float num = ((site.State == EncounterSite.Stage.Fight) ? Nearest(site, player).GetValueOrDefault() : magnitude);
		if (objectiveDef != null && objectiveDef.FleeResetsTo >= 0 && objectiveDef.FleeDistance > 0f && num > objectiveDef.FleeDistance)
		{
			DespawnMonsters(site);
			QuestProgress.SetStep(site.Quest, objectiveDef.FleeResetsTo);
			return;
		}
		switch (site.State)
		{
		case EncounterSite.Stage.Waiting:
			if (magnitude <= site.TriggerRadius)
			{
				site.State = EncounterSite.Stage.Gathering;
				site.Timer = 0f;
			}
			break;
		case EncounterSite.Stage.Gathering:
			if (magnitude > site.TriggerRadius + 4f)
			{
				site.State = EncounterSite.Stage.Waiting;
			}
			else if (site.Timer >= 5f)
			{
				site.State = EncounterSite.Stage.Boiling;
				site.Timer = 0f;
				site.Bubbles = Boil.Create(site.Center, site.WaterLevel());
			}
			break;
		case EncounterSite.Stage.Boiling:
			if (site.Timer >= 5f)
			{
				Spawn(site);
				Save(site);
				site.State = EncounterSite.Stage.Fight;
				site.Timer = 0f;
				if ((bool)site.Bubbles)
				{
					site.Bubbles.Stop();
				}
				if (site.Quest != null && site.Quest.Objectives[site.Step].Kind == ObjectiveKind.EncounterWait)
				{
					QuestProgress.Advance(site.Quest);
				}
			}
			break;
		case EncounterSite.Stage.Fight:
		{
			if (site.Timer < 2f)
			{
				break;
			}
			float num2 = ((site.Quest != null) ? site.Quest.Objectives[site.Step].FleeDistance : 0f);
			if (num2 > 0f && num > num2 && site.Quest.Objectives[site.Step].Kind == ObjectiveKind.Encounter)
			{
				site.State = EncounterSite.Stage.Done;
				QuestProgress.SetVar(site.Quest, "outcome", "fled");
				DespawnMonsters(site);
				QuestProgress.Advance(site.Quest);
			}
			else
			{
				if (site.Quest != null && site.Quest.Objectives[site.Step].Kind == ObjectiveKind.EncounterWait)
				{
					break;
				}
				Watch(site, player);
				if (AllDead(site) && site.Missed && site.Quest != null)
				{
					ObjectiveDef objectiveDef2 = site.Quest.Objectives[site.Step];
					player.Message(MessageHud.MessageType.Center, Tr.T("They died too far from you to count."));
					Plugin.Instance.LoggerGarden("Quest " + site.Quest.Id + ": a monster of the sea encounter died more than 100 m from the player.");
					DespawnMonsters(site);
					if (objectiveDef2.FleeResetsTo >= 0)
					{
						QuestProgress.SetStep(site.Quest, objectiveDef2.FleeResetsTo);
						break;
					}
					site.State = EncounterSite.Stage.Done;
					QuestProgress.SetVar(site.Quest, "outcome", "fled");
					QuestProgress.Advance(site.Quest);
				}
				else if (AllDead(site))
				{
					site.State = EncounterSite.Stage.Done;
					site.KeepSurvivors = true;
					Forget(site);
					if (site.Quest != null && site.Key == 0)
					{
						Vector3 center = site.Center;
						center.y = site.WaterLevel();
						QuestItems.DropTrophy(center, site.Quest.Id);
					}
					if (site.Quest != null)
					{
						QuestProgress.SetVar(site.Quest, "outcome", "killed");
						QuestProgress.Advance(site.Quest);
					}
				}
			}
			break;
		}
		}
	}

	private static void Watch(EncounterSite site, Player player)
	{
		for (int i = 0; i < site.Monsters.Count; i++)
		{
			while (site.LastDistance.Count <= i)
			{
				site.LastDistance.Add(0f);
				site.Judged.Add(item: false);
			}
			while (site.GoneAt.Count <= i)
			{
				site.GoneAt.Add(-1f);
			}
			Character character = site.Monsters[i];
			ZDO zDO = ((i < site.MonsterIds.Count && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(site.MonsterIds[i]) : null);
			if (site.Restored && !character && zDO != null && (bool)ZNetScene.instance)
			{
				ZNetView zNetView = ZNetScene.instance.FindInstance(zDO);
				Character character2 = (zNetView ? zNetView.GetComponent<Character>() : null);
				if ((bool)character2)
				{
					character = character2;
					site.Monsters[i] = character2;
					NoTrophy(site, i, character2);
				}
			}
			if (!(character ? character.IsDead() : (zDO == null)))
			{
				site.LastDistance[i] = QuestObjectives.Flat(character ? character.transform.position : zDO.GetPosition(), player.transform.position);
				site.GoneAt[i] = -1f;
			}
			else
			{
				if (site.Judged[i] || (site.Restored && !QuestObjectives.WorldKnown()))
				{
					continue;
				}
				if (site.Quest != null && (site.Key == 0 || i < site.Key) && site.LastDistance[i] <= 100f && i < site.MonsterIds.Count && !died.Contains(Text(site.MonsterIds[i])))
				{
					if (site.GoneAt[i] < 0f)
					{
						site.GoneAt[i] = Time.time;
						continue;
					}
					if (Time.time - site.GoneAt[i] < 3f)
					{
						continue;
					}
					if (site.Replaced < 3 && Make(site, i))
					{
						site.Replaced++;
						site.LastDistance[i] = 0f;
						site.GoneAt[i] = -1f;
						Save(site);
						Plugin.Instance.LoggerGarden("Quest " + site.Quest.Id + ": a monster of the sea encounter was gone without a death, made again (" + site.Replaced + "/" + 3 + ").");
						continue;
					}
				}
				site.Judged[i] = true;
				if (site.LastDistance[i] > 100f && (site.Key == 0 || i < site.Key))
				{
					site.Missed = true;
				}
				Save(site);
			}
		}
	}

	private static bool Make(EncounterSite site, int index)
	{
		GameObject gameObject = ((index < site.Prefabs.Count) ? site.Prefabs[index] : null);
		if (!gameObject)
		{
			return NotMade(site);
		}
		Vector3 position = site.Center + site.Offsets[index];
		position.y = site.WaterLevel() - 0.5f;
		GameObject gameObject2 = Object.Instantiate(gameObject, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
		Character component = gameObject2.GetComponent<Character>();
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		ZDO zDO = (component2 ? component2.GetZDO() : null);
		if (!component || zDO == null)
		{
			return NotMade(site);
		}
		zDO.Set("it_sea", value: true);
		NoTrophy(site, index, component);
		if (index < site.Monsters.Count)
		{
			site.Monsters[index] = component;
			site.MonsterIds[index] = zDO.m_uid;
		}
		else
		{
			site.Monsters.Add(component);
			site.MonsterIds.Add(zDO.m_uid);
		}
		return true;
	}

	private static void NoTrophy(EncounterSite site, int index, Character character)
	{
		GameObject gameObject = ((index < site.Prefabs.Count) ? site.Prefabs[index] : null);
		if (site.Key != 0 || !gameObject || gameObject.name != "Serpent")
		{
			return;
		}
		CharacterDrop component = character.GetComponent<CharacterDrop>();
		if ((bool)component)
		{
			component.m_drops.RemoveAll((CharacterDrop.Drop d) => (bool)d.m_prefab && d.m_prefab.name == "TrophySerpent");
		}
	}

	private static bool NotMade(EncounterSite site)
	{
		if (site.Quest != null)
		{
			QuestTrouble.NoItem(site.Quest, "a sea monster could not be created");
		}
		return false;
	}

	private static void Spawn(EncounterSite site)
	{
		site.Monsters.Clear();
		site.MonsterIds.Clear();
		site.LastDistance.Clear();
		site.Judged.Clear();
		site.GoneAt.Clear();
		site.Prefabs.Clear();
		site.Offsets.Clear();
		site.Missed = false;
		site.Expected = 0;
		site.Key = 0;
		site.Replaced = 0;
		GameObject prefab = ZNetScene.instance.GetPrefab("Serpent");
		if (site.Quest != null && site.Quest.Id == "grimvald_q4_brinewyrm")
		{
			Add(ZNetScene.instance.GetPrefab("IT_SeaDragon"), new Vector3(0f, 0f, 6f));
			site.Key = site.Monsters.Count;
			if (site.Key > 0)
			{
				Add(prefab, new Vector3(-8f, 0f, -5f));
				return;
			}
			site.Expected = 0;
		}
		Add(prefab, new Vector3(-7f, 0f, 0f));
		Add(prefab, new Vector3(0f, 0f, 7f));
		Add(prefab, new Vector3(7f, 0f, 0f));
		void Add(GameObject gameObject, Vector3 offset)
		{
			if (!gameObject)
			{
				NotMade(site);
			}
			else
			{
				site.Prefabs.Add(gameObject);
				site.Offsets.Add(offset);
				if (!Make(site, site.Prefabs.Count - 1))
				{
					site.Prefabs.RemoveAt(site.Prefabs.Count - 1);
					site.Offsets.RemoveAt(site.Offsets.Count - 1);
				}
				site.Expected++;
			}
		}
	}
}
