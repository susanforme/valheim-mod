using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

public sealed class PackBeast : MonoBehaviour
{
	public string Variant;

	public Container Eq;

	internal static readonly List<PackBeast> All = new List<PackBeast>();

	internal const string ExpireKey = "td_juki_expire";

	internal const string IdKey = "td_juki_id";

	internal const string OwnerKey = "td_juki_owner";

	internal const string CargoKey = "td_juki_cargo";

	internal const string PanicKey = "td_juki_panic";

	internal const string GraveKey = "td_juki_grave";

	internal const string HurtKey = "td_juki_hurt";

	internal const string LeaveKey = "td_juki_leave";

	private static readonly Func<BaseAI, float, Vector3, float, bool, bool> Walk = AccessTools.MethodDelegate<Func<BaseAI, float, Vector3, float, bool, bool>>(AccessTools.Method(typeof(BaseAI), "MoveTo"));

	private static readonly Func<MonsterAI, Humanoid, float, bool> Graze = AccessTools.MethodDelegate<Func<MonsterAI, Humanoid, float, bool>>(AccessTools.Method(typeof(MonsterAI), "UpdateConsumeItem"));

	private ZNetView nview;

	private Character character;

	private Tameable tame;

	private MonsterAI ai;

	private Collider[] colliders;

	private PackKind kind;

	private float lifeCheck;

	private float cartCheck;

	private bool dead;

	private bool fleeing;

	private bool returning;

	private float fleeUntil;

	private float returnUntil;

	private float retarget;

	private bool leaving;

	private float leaveAt;

	private long leaveAsker;

	private Vector3 start;

	private Vector3 threatAt;

	private Vector3 target;

	private Character threat;

	private float sampled;

	private float detourUntil;

	private float side = 1f;

	private Vector3 sample;

	internal PackCart Cart;

	private bool close;

	internal bool Running
	{
		get
		{
			if (!fleeing)
			{
				return returning;
			}
			return true;
		}
	}

	internal ZNetView View => nview;

	internal Character Body => character;

	internal PackKind Kind => kind;

	internal long Id
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return 0L;
			}
			return nview.GetZDO().GetLong("td_juki_id", 0L);
		}
	}

	internal Collider[] Colliders => colliders;

	internal bool Panicking
	{
		get
		{
			if (nview != null && nview.IsValid() && ZNet.instance != null)
			{
				return nview.GetZDO().GetLong("td_juki_panic", 0L) > ZNet.instance.GetTime().Ticks;
			}
			return false;
		}
	}

	internal bool Ridden
	{
		get
		{
			if (tame != null)
			{
				return tame.HaveRider();
			}
			return false;
		}
	}

	internal bool Storable
	{
		get
		{
			if (!Wounded && !Panicking && !Ridden && !Held)
			{
				return Cargo == 0;
			}
			return false;
		}
	}

	internal float HealthNow
	{
		get
		{
			if (!(character != null))
			{
				return 0f;
			}
			return character.GetHealth();
		}
	}

	internal double LifeLeft => Left();

	internal bool Wounded
	{
		get
		{
			if (nview != null && nview.IsValid() && ZNet.instance != null)
			{
				return nview.GetZDO().GetLong("td_juki_hurt", 0L) > ZNet.instance.GetTime().Ticks;
			}
			return false;
		}
	}

	internal int Cargo
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return 0;
			}
			return nview.GetZDO().GetInt("td_juki_cargo");
		}
	}

	internal bool Leaving
	{
		get
		{
			if (nview != null && nview.IsValid() && ZNet.instance != null)
			{
				return nview.GetZDO().GetLong("td_juki_leave", 0L) > ZNet.instance.GetTime().Ticks;
			}
			return false;
		}
	}

	internal bool Standing
	{
		get
		{
			if (nview == null || !nview.IsValid() || Ridden || Running)
			{
				return false;
			}
			ZDO zDO = nview.GetZDO();
			if (zDO.GetBool(ZDOVars.s_patrol) && string.IsNullOrEmpty(zDO.GetString(ZDOVars.s_follow)))
			{
				return ai.GetFollowTarget() == null;
			}
			return false;
		}
	}

	internal bool Held
	{
		get
		{
			if (Eq != null && nview != null && nview.IsValid())
			{
				if (!Eq.IsInUse())
				{
					if (nview.GetZDO().GetInt(ZDOVars.s_inUse) == 1)
					{
						return !nview.IsOwner();
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	private long LeaveToken => Id ^ 0x4A554B49;

	internal long Expires
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return 0L;
			}
			return nview.GetZDO().GetLong("td_juki_expire", 0L);
		}
	}

	internal string LifeLine
	{
		get
		{
			if (!(nview != null) || !nview.IsValid() || !(ZNet.instance != null))
			{
				return "";
			}
			return LifeText(Left());
		}
	}

	internal static string DeadKey(long id)
	{
		ulong num = (ulong)id;
		return "td_juki_dead_" + num.ToString("x");
	}

	internal void Refresh()
	{
		colliders = GetComponentsInChildren<Collider>();
	}

	internal bool CloseEnough()
	{
		GameObject followTarget = ai.GetFollowTarget();
		if (kind == null || kind.FollowStop <= 0f || followTarget == null || Ridden || Running)
		{
			close = false;
			return false;
		}
		float num = DistanceTo(followTarget.transform.position);
		if (num <= kind.FollowStop)
		{
			close = true;
		}
		else if (num > kind.FollowStop + 1f)
		{
			close = false;
		}
		return close;
	}

	internal void Stand(float dt)
	{
		Humanoid humanoid = character as Humanoid;
		if (!leaving && humanoid != null)
		{
			Graze(ai, humanoid, dt);
		}
		ai.StopMoving();
	}

	internal static PackBeast Find(long id)
	{
		foreach (PackBeast item in All)
		{
			if (item != null && item.Id == id && id != 0L)
			{
				return item;
			}
		}
		return null;
	}

	private void Awake()
	{
		nview = GetComponent<ZNetView>();
		character = GetComponent<Character>();
		tame = GetComponent<Tameable>();
		ai = GetComponent<MonsterAI>();
		kind = PackKind.Find(Variant);
	}

	internal void Born(long id, Player summoner, double life, float health)
	{
		long playerID = summoner.GetPlayerID();
		ZDO zDO = nview.GetZDO();
		zDO.Set("td_juki_id", id);
		zDO.Set("td_juki_owner", playerID);
		zDO.Set("td_juki_expire", ZNet.instance.GetTime().AddSeconds(life).Ticks);
		character.SetHealth(health);
		cartCheck = 10f;
		ai.SetFollowTarget(summoner.gameObject);
		zDO.Set(ZDOVars.s_follow, summoner.GetPlayerName());
		zDO.Set(ZDOVars.s_patrol, value: false);
	}

	private void Start()
	{
		if (kind == null || nview == null || !nview.IsValid())
		{
			enabled = false;
			return;
		}
		All.Add(this);
		colliders = GetComponentsInChildren<Collider>();
		if (Eq != null)
		{
			PackStore.Register(Eq.GetInventory(), kind.Capacity);
		}
		character.m_onDeath = (Action)Delegate.Combine(character.m_onDeath, new Action(OnDeath));
		character.m_onDamaged = (Action<float, Character>)Delegate.Combine(character.m_onDamaged, new Action<float, Character>(OnWound));
		if (ai != null)
		{
			ai.m_onConsumedItem = (Action<ItemDrop>)Delegate.Combine(ai.m_onConsumedItem, new Action<ItemDrop>(OnFood));
		}
		if (nview.IsOwner())
		{
			ZDO zDO = nview.GetZDO();
			if (zDO.GetLong("td_juki_id", 0L) == 0L)
			{
				zDO.Set("td_juki_id", ((long)Guid.NewGuid().GetHashCode() << 32) | (uint)Guid.NewGuid().GetHashCode());
			}
			if (zDO.GetLong("td_juki_expire", 0L) == 0L)
			{
				zDO.Set("td_juki_expire", ZNet.instance.GetTime().AddSeconds(Day() * 7.0).Ticks);
				cartCheck = 10f;
			}
			if (kind.Saddle && !zDO.GetBool(ZDOVars.s_haveSaddleHash))
			{
				zDO.Set(ZDOVars.s_haveSaddleHash, value: true);
				nview.InvokeRPC(ZNetView.Everybody, "SetSaddle", true);
			}
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private void OnWound(float damage, Character attacker)
	{
		if (!dead && !(damage <= 0f) && nview.IsValid() && nview.IsOwner())
		{
			nview.GetZDO().Set("td_juki_hurt", ZNet.instance.GetTime().AddSeconds(45.0).Ticks);
			if (leaving)
			{
				StayAfterAll(null);
			}
		}
	}

	private void LeaveStep()
	{
		if (Ridden)
		{
			StayAfterAll("$td_juki_dismount");
		}
		else if (!(Time.time < leaveAt))
		{
			if (Eq != null && Eq.GetInventory() != null)
			{
				NoteCargo();
			}
			if (Cargo > 0)
			{
				StayAfterAll("$td_juki_emptyfirst");
				return;
			}
			if (Held)
			{
				StayAfterAll("$td_juki_bagsopen");
				return;
			}
			long id = Id;
			float health = character.GetHealth();
			double life = Left();
			Log("taken back, " + health.ToString("0") + " hp, " + Remaining());
			RemoveCarts();
			dead = true;
			PackNet.Reply(leaveAsker, "back", id, health, life, "");
			ZNetScene.instance.Destroy(gameObject);
		}
	}

	private void StayAfterAll(string why)
	{
		leaving = false;
		nview.GetZDO().Set("td_juki_leave", 0L);
		PackNet.Show(LeaveToken, kind.Key, transform.position, 0f);
		if (why != null)
		{
			PackNet.Reply(leaveAsker, "no", Id, 0f, 0.0, why);
		}
		Log("not taken back after all" + ((why != null) ? (": " + why) : " (hurt)"));
	}

	internal static double Day()
	{
		if (!(EnvMan.instance != null))
		{
			return 1800.0;
		}
		return EnvMan.instance.m_dayLengthSec;
	}

	private double Left()
	{
		return (new DateTime(nview.GetZDO().GetLong("td_juki_expire", 0L)) - ZNet.instance.GetTime()).TotalSeconds;
	}

	internal string Remaining()
	{
		double num = Math.Max(0.0, Left()) / Day();
		int num2 = (int)num;
		return num2 + " d " + ((num - (double)num2) * 24.0).ToString("0.0") + " h of life left";
	}

	internal static string LifeText(double seconds)
	{
		double num = Math.Max(0.0, seconds) / Day();
		int num2 = (int)(num + 1E-06);
		return PackText.T("$td_juki_life", num2, (int)Math.Max(0.0, (num - (double)num2) * 24.0 + 0.0001));
	}

	private void Log(string text)
	{
		Host.Log.LogInfo("[juki] " + kind.Prefab + " " + (Id & 0xFFFF).ToString("x4") + ": " + text);
	}

	private void OnFood(ItemDrop item)
	{
		if (nview.IsValid() && nview.IsOwner())
		{
			DateTime time = ZNet.instance.GetTime();
			DateTime dateTime = new DateTime(nview.GetZDO().GetLong("td_juki_expire", 0L));
			if (dateTime < time)
			{
				dateTime = time;
			}
			nview.GetZDO().Set("td_juki_expire", dateTime.AddSeconds(Day() * 0.5).Ticks);
			Log("ate " + ((item != null) ? item.name.Replace("(Clone)", "") : "?") + ", " + Remaining());
		}
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid() || !nview.IsOwner() || ZNet.instance == null || dead)
		{
			return;
		}
		if (leaving)
		{
			LeaveStep();
			if (dead)
			{
				return;
			}
		}
		if (Eq != null && Eq.GetInventory() != null && Time.frameCount % 15 == 0)
		{
			NoteCargo();
		}
		lifeCheck += Time.deltaTime;
		if (lifeCheck >= 1f)
		{
			lifeCheck = 0f;
			if (Left() <= 0.0 && !character.IsDead())
			{
				Log("starved: dies");
				character.SetHealth(0f);
				return;
			}
			if (nview.GetZDO().GetBool("td_juki_grave") && ai.GetFollowTarget() != null)
			{
				nview.GetZDO().Set("td_juki_grave", value: false);
			}
		}
		if (kind.Cart)
		{
			KeepCart();
		}
	}

	private void NoteCargo()
	{
		int num = Eq.GetInventory().NrOfItems();
		if (nview.GetZDO().GetInt("td_juki_cargo") != num)
		{
			nview.GetZDO().Set("td_juki_cargo", num);
		}
	}

	private void KeepCart()
	{
		long id = Id;
		if (Cart == null || Cart.Id != id)
		{
			Cart = null;
			foreach (PackCart item in PackCart.All)
			{
				if (item != null && item.Id == id)
				{
					Cart = item;
					break;
				}
			}
		}
		if (Cart != null)
		{
			for (int num = PackCart.All.Count - 1; num >= 0; num--)
			{
				PackCart packCart = PackCart.All[num];
				if (packCart != null && packCart != Cart && packCart.Id == id)
				{
					packCart.Remove();
				}
			}
			Cart.Claim();
			cartCheck = 0f;
		}
		else
		{
			cartCheck += Time.deltaTime;
			if (!(cartCheck < 10f))
			{
				cartCheck = 0f;
				Cart = PackCart.Spawn(this);
			}
		}
	}

	private void RemoveCarts()
	{
		long id = Id;
		PackCart[] array = PackCart.All.ToArray();
		foreach (PackCart packCart in array)
		{
			if (packCart != null && packCart.Id == id)
			{
				packCart.Remove();
			}
		}
	}

	private void OnDeath()
	{
		if (nview == null || !nview.IsValid() || !nview.IsOwner() || dead)
		{
			return;
		}
		dead = true;
		fleeing = (returning = false);
		ZoneSystem.instance.SetGlobalKey(DeadKey(Id));
		if (Eq != null && Eq.GetInventory() != null)
		{
			Inventory inventory = Eq.GetInventory();
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				ItemDrop.DropItem(allItem, 0, transform.position + Vector3.up * 0.5f + UnityEngine.Random.insideUnitSphere * 0.3f, Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f));
			}
			inventory.RemoveAll();
		}
		RemoveCarts();
		Log("died, bags dropped");
	}

	internal float DistanceTo(Vector3 point)
	{
		float num = Distance(colliders, point);
		if (kind != null && kind.Cart)
		{
			foreach (PackCart item in PackCart.All)
			{
				if (item != null && item.Id == Id)
				{
					num = Mathf.Min(num, Distance(item.Colliders, point));
				}
			}
		}
		return num;
	}

	private static float Distance(Collider[] list, Vector3 point)
	{
		float num = float.MaxValue;
		if (list == null)
		{
			return num;
		}
		foreach (Collider collider in list)
		{
			if (collider != null && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy)
			{
				num = Mathf.Min(num, Vector3.Distance(collider.bounds.ClosestPoint(point), point));
			}
		}
		return num;
	}

	internal void Open(Humanoid user)
	{
		if (!(Eq == null) && !(user == null))
		{
			float num = ((kind != null) ? kind.Reach : 2f);
			if (DistanceTo(user.transform.position) > num)
			{
				user.Message(MessageHud.MessageType.Center, PackText.T("$td_juki_closer", num));
			}
			else
			{
				Eq.Interact(user, hold: false, alt: false);
			}
		}
	}

	private void LateUpdate()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(Eq == null) && !(localPlayer == null) && colliders != null)
		{
			Vector3 position = localPlayer.transform.position;
			if (DistanceTo(position) <= ((kind != null) ? kind.Reach : 2f) + 0.5f)
			{
				Eq.transform.position = position;
			}
			else
			{
				Eq.transform.position = position + (transform.position - position).normalized * 100f;
			}
		}
	}

	internal void Obey(string order, long player, Vector3 at, long asker)
	{
		if (dead || !nview.IsValid() || !nview.IsOwner())
		{
			return;
		}
		ZDO zDO = nview.GetZDO();
		if (order == "logout")
		{
			if (Eq != null && Eq.GetInventory() != null)
			{
				NoteCargo();
			}
			if (Storable)
			{
				if (leaving)
				{
					StayAfterAll(null);
				}
				Log("taken away: its owner left the world, " + Remaining());
				RemoveCarts();
				dead = true;
				ZNetScene.instance.Destroy(gameObject);
			}
			return;
		}
		if (order == "return")
		{
			if (!Wounded)
			{
				if (Eq != null && Eq.GetInventory() != null)
				{
					NoteCargo();
				}
				if (Cargo > 0)
				{
					PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_emptyfirst");
				}
				else if (Panicking)
				{
					PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_panic");
				}
				else if (Ridden)
				{
					PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_dismount");
				}
				else if (Held)
				{
					PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_bagsopen");
				}
				else if (!leaving)
				{
					leaving = true;
					leaveAsker = asker;
					leaveAt = Time.time + 2f;
					returning = false;
					ai.StopMoving();
					zDO.Set("td_juki_leave", ZNet.instance.GetTime().AddSeconds(3.0).Ticks);
					PackNet.Show(LeaveToken, kind.Key, transform.position, 2f);
				}
			}
			return;
		}
		if (leaving)
		{
			if (order != "grave")
			{
				return;
			}
			StayAfterAll(null);
		}
		switch (order)
		{
		case "call":
		{
			if (Panicking)
			{
				PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_panic");
				break;
			}
			returning = false;
			zDO.Set("td_juki_grave", value: false);
			Player player2 = null;
			foreach (Player allPlayer in Player.GetAllPlayers())
			{
				if (allPlayer.GetPlayerID() == player)
				{
					player2 = allPlayer;
				}
			}
			ai.ResetPatrolPoint();
			ai.SetFollowTarget((player2 != null) ? player2.gameObject : null);
			zDO.Set(ZDOVars.s_follow, (player2 != null) ? player2.GetPlayerName() : "");
			Log("called");
			break;
		}
		case "stop":
		case "grave":
			if (order == "stop" && Panicking)
			{
				PackNet.Reply(asker, "no", Id, 0f, 0.0, "$td_juki_panic");
				break;
			}
			returning = false;
			ai.SetFollowTarget(null);
			ai.SetPatrolPoint();
			ai.StopMoving();
			zDO.Set(ZDOVars.s_follow, "");
			if (order == "grave")
			{
				zDO.Set("td_juki_grave", value: true);
			}
			Log((order == "grave") ? "waits by its owner's grave" : "stopped");
			break;
		case "near":
			zDO.Set("td_juki_grave", value: false);
			break;
		case "leash":
			if (!Panicking && !Ridden && !Held && Cargo <= 0)
			{
				fleeing = (returning = false);
				Rigidbody component = GetComponent<Rigidbody>();
				transform.position = at;
				if (component != null)
				{
					component.position = at;
					component.linearVelocity = Vector3.zero;
				}
				zDO.SetPosition(at);
				if (zDO.GetBool(ZDOVars.s_patrol))
				{
					ai.SetPatrolPoint();
				}
				Log("brought to its owner");
			}
			break;
		}
	}

	internal void Hurt(Character attacker)
	{
		if (!dead && !(attacker == null) && !Ridden && !Running && !(character.GetHealthPercentage() >= 0.8f))
		{
			start = transform.position;
			fleeing = true;
			returning = false;
			fleeUntil = Time.time + 10f;
			nview.GetZDO().Set("td_juki_panic", ZNet.instance.GetTime().AddSeconds(10.0).Ticks);
			retarget = 0f;
			threat = attacker;
			threatAt = attacker.transform.position;
			Log("hit by " + attacker.name.Replace("(Clone)", "") + ", flees for " + 10f + " s from " + start.ToString("F0"));
		}
	}

	internal bool Step(float dt)
	{
		if (!Running)
		{
			return false;
		}
		if (Ridden)
		{
			fleeing = (returning = false);
			nview.GetZDO().Set("td_juki_panic", 0L);
			return false;
		}
		if (fleeing && Time.time >= fleeUntil)
		{
			fleeing = false;
			returning = true;
			returnUntil = Time.time + 30f;
			nview.GetZDO().Set("td_juki_panic", 0L);
		}
		if (fleeing)
		{
			if (threat != null)
			{
				threatAt = threat.transform.position;
			}
			retarget -= dt;
			if (retarget <= 0f)
			{
				retarget = 0.5f;
				target = Away();
			}
			Go(dt, target, 0f);
			return true;
		}
		Player player = Owner();
		bool flag = ((player != null) ? (DistanceTo(player.transform.position) <= 4f) : (Flat(transform.position - start).magnitude < 2f));
		if (flag || Time.time >= returnUntil)
		{
			returning = false;
			ai.StopMoving();
			if (ai.GetFollowTarget() == null && nview.GetZDO().GetBool(ZDOVars.s_patrol))
			{
				ai.SetPatrolPoint();
			}
			Log(flag ? "back after the flight" : "gave up the way back");
			return false;
		}
		Go(dt, (player != null) ? player.transform.position : start, (player != null) ? 0f : 1f);
		return true;
	}

	private Player Owner()
	{
		long num = nview.GetZDO().GetLong("td_juki_owner", 0L);
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (allPlayer.GetPlayerID() == num && !allPlayer.IsDead())
			{
				return allPlayer;
			}
		}
		return null;
	}

	private void Go(float dt, Vector3 point, float distance)
	{
		bool flag = Walk(ai, dt, point, distance, arg5: true);
		Vector3 vector = Flat(point - transform.position);
		if (flag && vector.magnitude > 2f)
		{
			ai.MoveTowards(vector.normalized, run: true);
		}
	}

	internal bool Detour()
	{
		GameObject followTarget = ai.GetFollowTarget();
		if (followTarget == null || Ridden)
		{
			sampled = Time.time;
			sample = transform.position;
			return false;
		}
		Vector3 vector = Flat(followTarget.transform.position - transform.position);
		if (Time.time < detourUntil)
		{
			Vector3 vector2 = Vector3.Cross(Vector3.up, vector.normalized) * side;
			ai.MoveTowards((vector2 + vector.normalized * 0.4f).normalized, run: true);
			return true;
		}
		if (Time.time - sampled < 2f)
		{
			return false;
		}
		bool num = vector.magnitude > 6f && Flat(transform.position - sample).magnitude < 0.8f;
		sampled = Time.time;
		sample = transform.position;
		if (!num)
		{
			return false;
		}
		side = 0f - side;
		detourUntil = Time.time + 1.5f;
		character.Jump();
		Log("caught on something while following: tries round it");
		return true;
	}

	private static Vector3 Flat(Vector3 v)
	{
		v.y = 0f;
		return v;
	}

	private Vector3 Away()
	{
		Vector3 position = transform.position;
		Vector3 vector = Flat(position - threatAt);
		vector = ((vector.sqrMagnitude < 0.01f) ? Flat(transform.forward).normalized : vector.normalized);
		Vector3 result = Vector3.zero;
		float num = -1f;
		float[] array = new float[2] { 10f, 5f };
		foreach (float num2 in array)
		{
			for (int j = 0; j <= 180; j += 30)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					Vector3 vector2 = position + Quaternion.Euler(0f, j * k, 0f) * vector * num2;
					if (Flat(vector2 - start).magnitude > 39f)
					{
						continue;
					}
					if (ZoneSystem.instance.GetSolidHeight(vector2, out var height))
					{
						vector2.y = height;
					}
					if (!(vector2.y < ZoneSystem.instance.m_waterLevel - 0.5f) || character.IsSwimming())
					{
						float num3 = Flat(vector2 - threatAt).magnitude - (float)j * 0.01f;
						if (num3 > num)
						{
							num = num3;
							result = vector2;
						}
					}
				}
			}
			if (num >= 0f)
			{
				return result;
			}
		}
		return start + Flat(position - start).normalized * 37f;
	}
}
