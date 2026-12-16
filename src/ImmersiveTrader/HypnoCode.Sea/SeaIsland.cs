using System;
using System.Collections;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaIsland : MonoBehaviour
{
	internal static readonly List<SeaIsland> All = new List<SeaIsland>();

	private ZNetView view;

	private IslandPlan plan;

	private string kind = "";

	private float builtAt;

	private float nextCheck;

	private float nextFinaleLook;

	private IslandFinale finale;

	private bool built;

	private bool stamped;

	private const int Slots = 40;

	private bool nameInside;

	private float nextName;

	private int siteIndex = -1;

	private bool realRunning;

	internal string Kind => kind;

	internal Land Ground
	{
		get
		{
			if (plan == null)
			{
				return null;
			}
			return plan.Ground;
		}
	}

	internal ZDO Record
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

	internal IslandPlan Plan => plan;

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		All.Add(this);
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private void Start()
	{
		if (view == null || !view.IsValid())
		{
			enabled = false;
			return;
		}
		ZDO zDO = view.GetZDO();
		kind = zDO.GetString(SeaNames.Key("kind"));
		if (kind.Length == 0)
		{
			SeaLog.Warn("an island without a kind at " + transform.position.ToString("0"));
			enabled = false;
			return;
		}
		siteIndex = zDO.GetInt(SeaNames.Key("site"), -1);
		if (zDO.GetInt(SeaNames.Key("sunk")) == 1)
		{
			enabled = false;
			return;
		}
		long num = zDO.GetLong(SeaNames.Key("doneAt"), 0L);
		if (num != 0L && IslandFinale.Elapsed(num) >= IslandFinale.TotalSeconds)
		{
			if (view.IsOwner())
			{
				SeaIslandDirector.Clean(zDO);
				zDO.Set(SeaNames.Key("sunk"), 1);
				SeaLog.Info("island " + kind + ": it had sunk; its leftovers are cleared.");
			}
			enabled = false;
			return;
		}
		int seed = zDO.GetInt(SeaNames.Key("site")) * 7919 + kind.GetStableHashCode();
		try
		{
			plan = IslandPlans.Build(kind, transform, seed, zDO.GetInt(SeaNames.Key("site"), -1));
			built = true;
			builtAt = Time.time;
			gameObject.AddComponent<IslandProbe>().Init(this);
		}
		catch (Exception ex)
		{
			SeaLog.Error("island " + kind + ": " + ex);
			enabled = false;
			return;
		}
		stamped = plan.Stamp == null || plan.Stamp.Count == 0;
		if (!stamped)
		{
			StartCoroutine(StampBlueprint());
		}
		SeaLog.Info("island " + kind + " built at " + transform.position.ToString("0") + " (" + transform.childCount + " parts" + (stamped ? "" : (", the blueprint of " + plan.Stamp.Count + " pieces follows")) + ").");
	}

	private IEnumerator StampBlueprint()
	{
		List<StampPiece> pieces = plan.Stamp;
		Transform holder = new GameObject("Stamp").transform;
		holder.SetParent(transform, worldPositionStays: false);
		int made = 0;
		int missing = 0;
		for (int i = 0; i < pieces.Count; i++)
		{
			StampPiece stampPiece = pieces[i];
			GameObject gameObject = Scenery.Prop(stampPiece.Prefab, holder, new Vector3(stampPiece.Position.x, plan.StampTop + stampPiece.Position.y, stampPiece.Position.z), stampPiece.Rotation, stampPiece.Scale);
			if (gameObject == null)
			{
				missing++;
			}
			else
			{
				made++;
				if (stampPiece.Prefab == "Karve" || stampPiece.Prefab == "VikingShip")
				{
					IslandBlueprint.StripShip(gameObject);
				}
			}
			if (i % 70 == 69)
			{
				yield return null;
			}
		}
		stamped = true;
		SeaLog.Info("island " + kind + ": the blueprint is up (" + made + " pieces" + ((missing > 0) ? (", " + missing + " of the game's missing") : "") + ").");
	}

	private void Update()
	{
		if (built && plan != null && plan.Ground != null)
		{
			plan.Ground.Tick();
		}
		if (built && finale == null && Time.time >= nextFinaleLook && view != null && view.IsValid())
		{
			nextFinaleLook = Time.time + 1f;
			long num = view.GetZDO().GetLong(SeaNames.Key("doneAt"), 0L);
			if (num != 0L)
			{
				finale = gameObject.AddComponent<IslandFinale>();
				finale.Init(this, num);
			}
		}
		if (!built || !stamped || finale != null || Time.time < builtAt + 2f || Time.time < nextCheck || (SeaMod.Alongside && (plan == null || plan.Ground == null)))
		{
			return;
		}
		nextCheck = Time.time + 4f;
		if (view == null || !view.IsValid() || !view.IsOwner())
		{
			return;
		}
		try
		{
			Keep(view.GetZDO());
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.island.keep", "island " + kind + ": " + ex);
		}
	}

	private void Keep(ZDO zdo)
	{
		if (zdo.GetLong(SeaNames.Key("doneAt"), 0L) != 0L)
		{
			return;
		}
		if (plan.Real.Count > 0 && zdo.GetInt(SeaNames.Key("real")) != 21)
		{
			if (!realRunning)
			{
				StartCoroutine(StampReal(zdo));
			}
			return;
		}
		if (zdo.GetInt(SeaNames.Key("fixed")) == 0)
		{
			MakeFixed(zdo);
			zdo.Set(SeaNames.Key("fixed"), 1);
		}
		Rite(zdo);
		if (zdo.GetInt(SeaNames.Key("stocked")) == 0)
		{
			Stock(zdo);
			return;
		}
		int num = Alive(zdo);
		zdo.Set(SeaNames.Key("alive"), num);
		if (num == 0 && plan.Boss && plan.Tier > 0 && zdo.GetInt(SeaNames.Key("boss")) == 0)
		{
			SpawnBoss(zdo);
			return;
		}
		if (num == 0 && Looted(zdo))
		{
			Begin(zdo);
			return;
		}
		if (num > 0)
		{
			zdo.Set(SeaNames.Key("clear"), 0L);
			return;
		}
		long num2 = zdo.GetLong(SeaNames.Key("clear"), 0L);
		long num3 = Today();
		if (num2 == 0L)
		{
			zdo.Set(SeaNames.Key("clear"), num3 + 1);
		}
		else if (num3 + 1 >= num2 + (long)Mathf.Ceil(SeaSettings.RestockDays))
		{
			SeaLog.Info("island " + kind + ": the camp is filled again.");
			Stock(zdo);
		}
	}

	private void Rite(ZDO zdo)
	{
		int num = zdo.GetInt(SeaNames.Key("rn"));
		if (num <= 0 || plan.Rite == null || zdo.GetInt(SeaNames.Key("rdone")) == 1)
		{
			return;
		}
		for (int i = 0; i < num; i++)
		{
			ZDOID zDOID = zdo.GetZDOID(SeaNames.Key("rb" + i));
			ZDO zDO = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO == null || zDO.GetFloat(ZDOVars.s_fuel) < 0.15f || zDO.GetInt(ZDOVars.s_state, 1) != 1)
			{
				return;
			}
		}
		zdo.Set(SeaNames.Key("rdone"), 1);
		GameObject gameObject = Make(ZNetScene.instance, plan.Rite);
		SeaLog.Info("island " + kind + ": the rite is done" + ((gameObject != null) ? ", the chest is open." : " (the chest could not be put down)."));
		ZNetView zNetView = ((gameObject != null) ? gameObject.GetComponent<ZNetView>() : null);
		if (zNetView != null && zNetView.GetZDO() != null)
		{
			zdo.Set(SeaNames.Key("rw"), zNetView.GetZDO().m_uid);
		}
		if (gameObject != null)
		{
			Fx.Play("fx_JotunWitch_LightningBolt_Explosion", gameObject.transform.position, Quaternion.identity);
		}
	}

	private static long Today()
	{
		if (!(EnvMan.instance != null))
		{
			return 0L;
		}
		return EnvMan.instance.GetDay();
	}

	private void NameTheBiome()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !(MessageHud.instance == null))
		{
			Vector3 vector = localPlayer.transform.position - transform.position;
			vector.y = 0f;
			bool flag = vector.sqrMagnitude < 7225f;
			if (flag && !nameInside && Time.time >= nextName)
			{
				nextName = Time.time + 300f;
				MessageHud.instance.ShowBiomeFoundMsg(ImmersiveTrader.Tr.T("Corsair Cove"), playStinger: true);
			}
			nameInside = flag;
		}
	}

	internal int Guards()
	{
		if (view == null || !view.IsValid())
		{
			return 1;
		}
		ZDO zDO = view.GetZDO();
		int a = zDO.GetInt(SeaNames.Key("alive"), 1);
		int b = ((zDO.GetInt(SeaNames.Key("stocked")) == 0) ? 1 : Alive(zDO));
		return Mathf.Max(a, b);
	}

	private bool Looted(ZDO zdo)
	{
		ZDOID zDOID = zdo.GetZDOID(SeaNames.Key("rw"));
		if (zDOID.IsNone())
		{
			return false;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(zDOID);
		if (zDO == null || !zDO.GetBool(ZDOVars.s_addedDefaultItems))
		{
			return false;
		}
		byte[] byteArray = zDO.GetByteArray(ZDOVars.s_items);
		if (byteArray == null)
		{
			return false;
		}
		ZPackage zPackage = new ZPackage(byteArray);
		zPackage.ReadInt();
		return zPackage.ReadUShort() == 0;
	}

	internal void Begin(ZDO zdo)
	{
		if (zdo.GetLong(SeaNames.Key("doneAt"), 0L) == 0L)
		{
			zdo.Set(SeaNames.Key("doneAt"), ZNet.instance.GetTime().Ticks);
			SeaLog.Info("island " + kind + ": the chest is emptied - the island shakes now and sinks in a minute.");
		}
	}

	internal void Sunk(Vector3 home, Quaternion homeRot)
	{
		for (int num = transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(transform.GetChild(num).gameObject);
		}
		transform.SetPositionAndRotation(home, homeRot);
		built = false;
		if (view != null && view.IsValid() && view.IsOwner())
		{
			SeaIslandDirector.Clean(view.GetZDO());
			view.GetZDO().Set(SeaNames.Key("sunk"), 1);
		}
		SeaLog.Info("island " + kind + ": it has sunk.");
	}

	internal string Describe()
	{
		if (view == null || !view.IsValid())
		{
			return kind + ": no record.";
		}
		ZDO zDO = view.GetZDO();
		long num = zDO.GetLong(SeaNames.Key("doneAt"), 0L);
		return kind + ": " + Guards() + " alive" + ((num != 0L) ? (", the end began " + IslandFinale.Elapsed(num).ToString("0") + " s ago") : "") + ", chest " + (zDO.GetZDOID(SeaNames.Key("rw")).IsNone() ? "not made" : (Looted(zDO) ? "emptied" : "full or shut"));
	}

	internal bool BeginNow()
	{
		if (view == null || !view.IsValid())
		{
			return false;
		}
		if (!view.IsOwner())
		{
			view.ClaimOwnership();
		}
		Begin(view.GetZDO());
		return true;
	}

	private void SpawnBoss(ZDO zdo)
	{
		zdo.Set(SeaNames.Key("boss"), 1);
		int num = Mathf.Clamp(SeaTiers.KitTier(plan.Tier), 1, 7);
		string text = ((num == 2 && kind == "stronghold_meadows") ? SeaCorsairs.IdWithVariant(2, CorsairRole.Boss, "Meadows") : SeaNames.Corsair(num, CorsairRole.Boss));
		if (string.IsNullOrEmpty(text))
		{
			text = SeaNames.Corsair(num, CorsairRole.Boss);
		}
		if (!SeaCorsairs.Defs.ContainsKey(text))
		{
			return;
		}
		float top = plan.Top;
		GameObject gameObject = Make(ZNetScene.instance, text, new Vector3(0f, 0f, 3f), 180f, top - 1.5f, top + 4f);
		ZDO zDO = ((gameObject != null && gameObject.GetComponent<ZNetView>() != null) ? gameObject.GetComponent<ZNetView>().GetZDO() : null);
		if (zDO != null)
		{
			int num2 = zdo.GetInt(SeaNames.Key("mn"));
			if (num2 >= 40)
			{
				num2 = 39;
			}
			zdo.Set(SeaNames.Key("m" + num2), zDO.m_uid);
			zdo.Set(SeaNames.Key("mn"), num2 + 1);
			zdo.Set(SeaNames.Key("alive"), 1);
			SeaLog.Info("island " + kind + ": the pirates are dead - the boss " + text + " has come.");
		}
	}

	private int Alive(ZDO zdo)
	{
		int num = zdo.GetInt(SeaNames.Key("mn"));
		int num2 = 0;
		for (int i = 0; i < num && i < 40; i++)
		{
			ZDOID zDOID = zdo.GetZDOID(SeaNames.Key("m" + i));
			if (!zDOID.IsNone())
			{
				ZDO zDO = ZDOMan.instance.GetZDO(zDOID);
				if (zDO != null && zDO.GetFloat(ZDOVars.s_health, 1f) > 0f)
				{
					num2++;
				}
			}
		}
		return num2;
	}

	private void Stock(ZDO zdo)
	{
		Clear(zdo, "m", SeaNames.Key("mn"));
		Clear(zdo, "c", SeaNames.Key("cn"));
		zdo.Set(SeaNames.Key("boss"), 0);
		ZNetScene instance = ZNetScene.instance;
		int num = 0;
		int tier = SeaTiers.KitTier((plan.Tier > 0) ? plan.Tier : SeaProgress.Roll());
		bool bossMade = true;
		foreach (IslandPlan.SpawnSpot creature in plan.Creatures)
		{
			GameObject gameObject = Make(instance, SeaCorsairs.ForTier(creature.Prefab, tier, ref bossMade), creature.Local, creature.Yaw, creature.Low, creature.High);
			if (gameObject == null)
			{
				continue;
			}
			ZDO zDO = ((gameObject.GetComponent<ZNetView>() != null) ? gameObject.GetComponent<ZNetView>().GetZDO() : null);
			if (zDO != null)
			{
				BaseAI component = gameObject.GetComponent<BaseAI>();
				if (component != null)
				{
					component.SetPatrolPoint();
				}
				zdo.Set(SeaNames.Key("m" + num), zDO.m_uid);
				num++;
				if (num >= 40)
				{
					break;
				}
			}
		}
		zdo.Set(SeaNames.Key("mn"), num);
		int num2 = 0;
		foreach (IslandPlan.ObjectSpot chest in plan.Chests)
		{
			GameObject gameObject2 = Make(instance, chest);
			if (gameObject2 == null)
			{
				continue;
			}
			ZDO zDO2 = ((gameObject2.GetComponent<ZNetView>() != null) ? gameObject2.GetComponent<ZNetView>().GetZDO() : null);
			if (zDO2 != null)
			{
				if (chest.Prefab == SeaNames.Reward)
				{
					gameObject2.AddComponent<SeaLootFill>().Tier = ((plan.Tier > 0) ? plan.Tier : SeaProgress.Roll());
				}
				zdo.Set(SeaNames.Key("c" + num2), zDO2.m_uid);
				if (chest.Prefab == SeaNames.Reward)
				{
					zdo.Set(SeaNames.Key("rw"), zDO2.m_uid);
				}
				num2++;
			}
		}
		zdo.Set(SeaNames.Key("cn"), num2);
		zdo.Set(SeaNames.Key("stocked"), 1);
		zdo.Set(SeaNames.Key("clear"), 0L);
		SeaLog.Info("island " + kind + ": " + num + " of " + plan.Creatures.Count + " creature(s) and " + num2 + " of " + plan.Chests.Count + " chest(s) put in place.");
	}

	private IEnumerator StampReal(ZDO zdo)
	{
		realRunning = true;
		int cleared = SeaPieces.Clear(zdo, kind, IslandPlans.Radius(kind));
		if (plan.Frozen)
		{
			cleared += SeaPieces.RemovePlants(zdo.GetPosition(), IslandPlans.Radius(kind));
		}
		List<StampPiece> list = new List<StampPiece>(plan.Real);
		list.Sort((StampPiece p, StampPiece q) => p.Position.y.CompareTo(q.Position.y));
		int made = 0;
		int missing = 0;
		int n = 0;
		foreach (StampPiece item in list)
		{
			Vector3 pos = transform.TransformPoint(item.Position);
			Quaternion rot = transform.rotation * item.Rotation;
			if (item.Location)
			{
				made += SeaPieces.SpawnLocation(item.Prefab, pos, rot, siteIndex, item.Damaged);
			}
			else
			{
				GameObject gameObject = SeaPieces.Spawn(item.Prefab, pos, rot, siteIndex, item.Damaged, item.Scale);
				if (gameObject == null)
				{
					missing++;
				}
				else
				{
					made++;
					if (item.Health > 0f && item.Health < 0.99f)
					{
						SeaPieces.SetHealth(gameObject, item.Health);
					}
				}
			}
			int num = n + 1;
			n = num;
			if (num % 50 == 0)
			{
				yield return null;
			}
		}
		zdo.Set(SeaNames.Key("real"), 21);
		realRunning = false;
		SeaLog.Info("island " + kind + ": " + made + " real thing(s) made" + ((missing > 0) ? (", " + missing + " of the game's missing") : "") + ((cleared > 0) ? (" (" + cleared + " of an older run taken away)") : "") + ".");
	}

	private void MakeFixed(ZDO zdo)
	{
		ZNetScene instance = ZNetScene.instance;
		int num = 0;
		int num2 = 0;
		foreach (IslandPlan.ObjectSpot item in plan.Fixed)
		{
			GameObject gameObject = (item.Exact ? MakeExact(instance, item) : Make(instance, item));
			if (!(gameObject == null))
			{
				SeaPieces.Tag(gameObject, siteIndex);
				num++;
				ZDO zDO = ((gameObject.GetComponent<ZNetView>() != null) ? gameObject.GetComponent<ZNetView>().GetZDO() : null);
				if (zDO != null && item.Prefab == SeaNames.RiteBrazier)
				{
					zdo.Set(SeaNames.Key("rb" + num2), zDO.m_uid);
					num2++;
				}
			}
		}
		zdo.Set(SeaNames.Key("rn"), num2);
		SeaLog.Info("island " + kind + ": " + num + " of " + plan.Fixed.Count + " fire(s) and thing(s) to pick made.");
	}

	private void Clear(ZDO zdo, string prefix, string countKey)
	{
		int num = zdo.GetInt(countKey);
		for (int i = 0; i < num && i < 40; i++)
		{
			ZDOID zDOID = zdo.GetZDOID(SeaNames.Key(prefix + i));
			if (zDOID.IsNone())
			{
				continue;
			}
			GameObject gameObject = ZNetScene.instance.FindInstance(zDOID);
			if (gameObject != null)
			{
				ZNetScene.instance.Destroy(gameObject);
				continue;
			}
			ZDO zDO = ZDOMan.instance.GetZDO(zDOID);
			if (zDO != null)
			{
				ZDOMan.instance.DestroyZDO(zDO);
			}
		}
	}

	private GameObject Make(ZNetScene scene, IslandPlan.ObjectSpot spot)
	{
		return Make(scene, spot.Prefab, spot.Local, spot.Yaw, spot.Low, spot.High);
	}

	private GameObject MakeExact(ZNetScene scene, IslandPlan.ObjectSpot spot)
	{
		GameObject prefab = scene.GetPrefab(spot.Prefab);
		if (prefab == null)
		{
			SeaLog.Warn("island " + kind + ": no prefab " + spot.Prefab);
			return null;
		}
		return UnityEngine.Object.Instantiate(prefab, transform.TransformPoint(spot.Local), transform.rotation * spot.Rot);
	}

	private GameObject Make(ZNetScene scene, string prefabName, Vector3 local, float yaw, float low, float high)
	{
		GameObject prefab = scene.GetPrefab(prefabName);
		if (prefab == null)
		{
			SeaLog.Warn("island " + kind + ": no prefab " + prefabName);
			return null;
		}
		float y = transform.position.y;
		if (float.IsNaN(low))
		{
			low = ((plan.Top > 0f) ? plan.Top : local.y) - 0.9f;
		}
		if (float.IsNaN(high))
		{
			high = ((plan.Top > 0f) ? plan.Top : local.y) + 1.6f;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
		for (int i = 0; i < 7; i++)
		{
			float num = ((i == 0) ? 0f : (UnityEngine.Random.Range(-1.8f, 1.8f) * (float)i * 0.5f));
			float num2 = ((i == 0) ? 0f : (UnityEngine.Random.Range(-1.8f, 1.8f) * (float)i * 0.5f));
			Vector3 position = transform.TransformPoint(new Vector3(local.x + num, 0f, local.z + num2));
			RaycastHit[] array = Physics.RaycastAll(new Vector3(position.x, y + 45f, position.z), Vector3.down, 80f, mask, QueryTriggerInteraction.Ignore);
			Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
			RaycastHit[] array2 = array;
			for (int num3 = 0; num3 < array2.Length; num3++)
			{
				RaycastHit raycastHit = array2[num3];
				float num4 = raycastHit.point.y - y;
				if (!(num4 < low) && !(num4 > high) && !(raycastHit.normal.y < 0.5f))
				{
					position.y = raycastHit.point.y + 0.15f;
					return UnityEngine.Object.Instantiate(prefab, position, transform.rotation * Quaternion.Euler(0f, yaw, 0f));
				}
			}
		}
		SeaLog.Info("island " + kind + ": no ground for " + prefabName + " near " + local.ToString("0.0") + " between " + low.ToString("0.0") + " and " + high.ToString("0.0") + " m; left out.");
		return null;
	}
}
