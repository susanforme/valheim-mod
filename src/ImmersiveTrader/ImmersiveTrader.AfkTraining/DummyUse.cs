using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HypnoCode.Dummy;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

public sealed class DummyUse : TrainingDummyBase, Interactable, Hoverable
{
	public const string PieceName = "TD_TraderDummy";

	private const string KeyUser = "td_user";

	private const string KeyBeat = "td_beat";

	private ZNetView nview;

	private static readonly List<DummyUse> Active = new List<DummyUse>();

	private static readonly string[] HoverWords = new string[16]
	{
		Tr.N("Crossfit WOD"),
		Tr.N("Burpees, no excuses"),
		Tr.N("Leg day"),
		Tr.N("Warm up, then swing"),
		Tr.N("Pump some iron"),
		Tr.N("Cardio with a spear"),
		Tr.N("Hit the gym"),
		Tr.N("Reps, reps, reps"),
		Tr.N("Sweat it out"),
		Tr.N("Beast mode"),
		Tr.N("Murph, but with swords"),
		Tr.N("Drop and give me twenty"),
		Tr.N("Tabata, viking style"),
		Tr.N("No pain, no gain"),
		Tr.N("Deadlift your enemies"),
		Tr.N("Hell week, light edition")
	};

	private BaseAI[] brains;

	private float nextWord;

	private float nextCreak;

	private float nextSpark;

	private static readonly HashSet<string> described = new HashSet<string>();

	private static readonly string[] SmokyWords = new string[11]
	{
		"smoke", "steam", "dust", "fume", "haze", "cloud", "puff", "ash", "vapor", "mist",
		"fog"
	};

	private string hoverText;

	private float hoverUntil;

	internal static IEnumerable<DummyUse> All => Active.Where((DummyUse d) => d != null);

	internal ZDO Zdo
	{
		get
		{
			if (!(nview != null) || !nview.IsValid())
			{
				return null;
			}
			return nview.GetZDO();
		}
	}

	internal string TraderId
	{
		get
		{
			ZDO zdo = Zdo;
			if (zdo == null)
			{
				return "";
			}
			return zdo.GetString("it_dummy_trader");
		}
	}

	internal override float Stored => DummyStore.Get();

	internal override bool BusyWithOther
	{
		get
		{
			ZDO zdo = Zdo;
			if (zdo == null)
			{
				return false;
			}
			long num = zdo.GetLong("td_user", 0L);
			if (num == 0L || (Player.m_localPlayer != null && num == Player.m_localPlayer.GetPlayerID()))
			{
				return false;
			}
			if (ZNet.instance != null)
			{
				return ZNet.instance.GetTimeSeconds() - (double)zdo.GetFloat("td_beat") < 8.0;
			}
			return false;
		}
	}

	internal ZDOID Id => Zdo?.m_uid ?? ZDOID.None;

	internal override int Trainers => 0;

	private void Awake()
	{
		nview = GetComponentInParent<ZNetView>();
		brains = GetComponents<BaseAI>();
	}

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	private void Update()
	{
		bool flag = Training.Swinging(this);
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		float magnitude = (localPlayer.transform.position - transform.position).magnitude;
		if (magnitude > 28f)
		{
			return;
		}
		float num = (flag ? Training.Remaining : 0f);
		bool num2 = flag && num >= 0.1f && num < 3f;
		bool flag2 = num < 1f;
		if (num2 && Time.time >= nextSpark)
		{
			nextSpark = Time.time + (flag2 ? UnityEngine.Random.Range(0.8f, 1.6f) : UnityEngine.Random.Range(2.2f, 4f));
			Sparks((!flag2) ? 1 : 4);
		}
		if (flag && num > 0.02f && num < 3f && Time.time >= nextCreak)
		{
			nextCreak = Time.time + (flag2 ? UnityEngine.Random.Range(4f, 8f) : UnityEngine.Random.Range(22f, 36f));
			Effect("sfx_trainingdummy_idle", Center());
		}
		if (!flag || !(Chat.instance != null) || !(Time.time >= nextWord))
		{
			return;
		}
		if (magnitude > 16f)
		{
			nextWord = Time.time + 3f;
			return;
		}
		nextWord = Time.time + UnityEngine.Random.Range(8f, 13f);
		try
		{
			Chat.instance.SetNpcText(gameObject, new Vector3(0f, 2.4f, 0f), 24f, 6.5f, "", Banter.Next(training: true), large: false);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The dummy could not speak: " + ex.Message);
			nextWord = Time.time + 60f;
		}
	}

	internal override void Scold()
	{
		try
		{
			if (Chat.instance != null)
			{
				Chat.instance.SetNpcText(gameObject, new Vector3(0f, 2.4f, 0f), 30f, 6f, "", Banter.Scolding(), large: true);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The dummy could not shout: " + ex.Message);
		}
	}

	private static bool Smoky(string text)
	{
		string[] smokyWords = SmokyWords;
		foreach (string value in smokyWords)
		{
			if (text.Contains(value))
			{
				return true;
			}
		}
		return false;
	}

	private static void Effect(string prefabName, Vector3 at, bool noSmoke = false)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, at, Quaternion.identity);
		if (!noSmoke)
		{
			return;
		}
		bool flag = described.Add(prefabName);
		StringBuilder stringBuilder = (flag ? new StringBuilder() : null);
		ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			Material material = ((component != null) ? component.sharedMaterial : null);
			string text = particleSystem.gameObject.name.ToLowerInvariant();
			string text2 = ((material != null) ? material.name.ToLowerInvariant() : "");
			string text3 = ((material != null && material.mainTexture != null) ? material.mainTexture.name.ToLowerInvariant() : "");
			ParticleSystem.MainModule main = particleSystem.main;
			float constantMax = main.startSize.constantMax;
			float constantMax2 = main.startLifetime.constantMax;
			bool flag2 = Smoky(text) || Smoky(text2) || Smoky(text3) || (constantMax >= 0.5f && constantMax2 >= 1.5f);
			if (flag)
			{
				stringBuilder.Append(particleSystem.gameObject.name).Append(" [").Append(text2)
					.Append(" / ")
					.Append(text3)
					.Append(Tr.T(" / size "))
					.Append(constantMax.ToString("0.##"))
					.Append(Tr.T(" / life "))
					.Append(constantMax2.ToString("0.##"))
					.Append(flag2 ? Tr.T(" / OUT") : Tr.T(" / kept"))
					.Append("]  ");
			}
			if (flag2)
			{
				UnityEngine.Object.Destroy(particleSystem.gameObject);
			}
		}
		if (flag)
		{
			Plugin.Log.LogDebug("Trader dummy: the parts of " + prefabName + ": " + stringBuilder.ToString().Trim());
		}
	}

	internal void Sparks(int bursts)
	{
		Vector3 vector = Center();
		for (int i = 0; i < bursts; i++)
		{
			Vector3 at = vector + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-0.3f, 0.6f), UnityEngine.Random.Range(-0.4f, 0.4f));
			Effect("vfx_ForgeAddFuel", at, noSmoke: true);
			Effect("vfx_HitSparks", at, noSmoke: true);
		}
	}

	internal override void SetStored(float minutes)
	{
		DummyStore.Set(minutes);
	}

	internal override void Stamp(bool on)
	{
		ZDO zdo = Zdo;
		if (zdo != null && !(Player.m_localPlayer == null))
		{
			nview.ClaimOwnership();
			zdo.Set("td_user", on ? Player.m_localPlayer.GetPlayerID() : 0);
			zdo.Set("td_beat", (ZNet.instance != null) ? ((float)ZNet.instance.GetTimeSeconds()) : 0f);
		}
	}

	internal override Vector3 Center()
	{
		bool flag = false;
		Bounds bounds = new Bounds(transform.position + Vector3.up, Vector3.zero);
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (!(collider == null) && !collider.isTrigger)
			{
				if (!flag)
				{
					bounds = collider.bounds;
					flag = true;
				}
				else
				{
					bounds.Encapsulate(collider.bounds);
				}
			}
		}
		return bounds.center;
	}

	internal override string ColliderKinds()
	{
		StringBuilder stringBuilder = new StringBuilder();
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider != null)
			{
				stringBuilder.Append(collider.GetType().Name).Append(collider.isTrigger ? "(trigger) " : " ");
			}
		}
		return stringBuilder.ToString().Trim();
	}

	internal override Vector3 Closest(Vector3 from)
	{
		Vector3 result = transform.position;
		float num = float.MaxValue;
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (!(collider == null) && !collider.isTrigger)
			{
				MeshCollider meshCollider = collider as MeshCollider;
				Vector3 vector = ((meshCollider != null && !meshCollider.convex) ? collider.bounds.ClosestPoint(from) : collider.ClosestPoint(from));
				float sqrMagnitude = (vector - from).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = vector;
				}
			}
		}
		return result;
	}

	public string GetHoverName()
	{
		return Tr.T("Training Dummy");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public override string GetHoverText()
	{
		if (hoverText != null && Time.unscaledTime < hoverUntil)
		{
			return hoverText;
		}
		hoverUntil = Time.unscaledTime + 0.5f;
		return hoverText = MakeHoverText();
	}

	private string MakeHoverText()
	{
		string text = Tr.F("Training Dummy{0}", (Training.Active && (object)Training.Dummy == this && Training.Paused) ? " (paused)" : "");
		if (!DummyGate.Allowed(Player.m_localPlayer, this, out var why))
		{
			return text + "\n<color=#ff9f3c>" + why + "</color>";
		}
		float stored = Stored;
		text = ((!(stored > 0.05f)) ? (text + Tr.T("\nbring your own materials")) : (text + Tr.F("\n{0} min of yours stored", Mathf.CeilToInt(stored))));
		int num = Mathf.Abs((int)(Time.time / 12f) + GetInstanceID()) % HoverWords.Length;
		string text2 = ((Localization.instance != null) ? Localization.instance.Localize("$KEY_Use") : "E");
		return text + "\n[<color=yellow><b>" + text2 + "</b></color>] " + Tr.T(HoverWords[num]);
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || user != Player.m_localPlayer)
		{
			return false;
		}
		if (!DummyGate.Allowed(Player.m_localPlayer, this, out var why))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, why);
			return true;
		}
		TrainingWindow.Open(this);
		return true;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
