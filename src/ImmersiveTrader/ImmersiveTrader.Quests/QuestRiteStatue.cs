using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestRiteStatue : MonoBehaviour, Hoverable, Interactable
{
	internal static readonly List<QuestRiteStatue> All = new List<QuestRiteStatue>();

	private const string MusicKey = "it_rite_music";

	private const float Heard = 45f;

	private ZNetView view;

	private AudioSource source;

	private float nextCheck;

	private QuestRiteGlow glow;

	private long burst;

	private static QuestRiteStatue QuestRiteAt;

	private long StartTicks
	{
		get
		{
			if (!view || !view.IsValid())
			{
				return 0L;
			}
			return view.GetZDO().GetLong("it_rite_music", 0L);
		}
	}

	private double Elapsed
	{
		get
		{
			long startTicks = StartTicks;
			if (startTicks != 0L)
			{
				return QuestRite.Since(startTicks);
			}
			return double.MaxValue;
		}
	}

	private double Length => QuestRite.Melody ? QuestRite.Melody.length : 83f;

	private bool Playing
	{
		get
		{
			double elapsed = Elapsed;
			if (elapsed >= 0.0)
			{
				return elapsed < Length;
			}
			return false;
		}
	}

	private bool Offered
	{
		get
		{
			double elapsed = Elapsed;
			if (elapsed > -3.5)
			{
				return elapsed < Length;
			}
			return false;
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		if ((bool)view && view.GetZDO() != null)
		{
			All.Add(this);
		}
	}

	private void Start()
	{
		if (!view || view.GetZDO() == null || ((bool)ZNet.instance && ZNet.instance.IsDedicated()))
		{
			return;
		}
		try
		{
			QuestRite.Dress(transform);
			glow = gameObject.AddComponent<QuestRiteGlow>();
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.Check("The statue could not be built here: " + ex);
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
		if ((bool)source)
		{
			source.Stop();
		}
		QuestRite.LoadStopped();
		if (QuestRiteAt == this)
		{
			QuestRiteAt = null;
			QuestRite.Stop("broken off (the statue is gone)");
		}
	}

	public string GetHoverName()
	{
		return Tr.T("Statue of True Love");
	}

	public float GetHoverOffset()
	{
		return 1f;
	}

	public string GetHoverText()
	{
		if (!QuestRite.CanOffer())
		{
			return Tr.T("Statue of True Love");
		}
		return Tr.T("Statue of True Love") + "\n[<color=yellow><b>1-8</b></color>] " + Tr.T("Offer the Spirit of the Mountain");
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		return false;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		if (user != Player.m_localPlayer || item == null || !item.m_dropPrefab || item.m_dropPrefab.name != "IT_MountainSpirit")
		{
			return false;
		}
		if (!QuestRite.CanOffer())
		{
			return false;
		}
		QuestRiteAt = this;
		QuestRite.Begin(this);
		return true;
	}

	internal void PlayMusic()
	{
		if ((bool)view && view.IsValid() && !Offered)
		{
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			view.GetZDO().Set("it_rite_music", QuestRite.Now + TimeSpan.FromSeconds(1.5).Ticks);
		}
	}

	private void Update()
	{
		if (!view || !view.IsValid())
		{
			return;
		}
		if (view.IsOwner() && QuestRite.Old(view.GetZDO()))
		{
			ZNetScene.instance.Destroy(gameObject);
			return;
		}
		if (QuestRiteAt == this)
		{
			QuestRite.Tick();
			if (!QuestRite.Held(Player.m_localPlayer))
			{
				QuestRiteAt = null;
			}
		}
		bool offered = Offered;
		double elapsed = Elapsed;
		if ((bool)glow)
		{
			glow.Idle = !offered;
			if (offered && elapsed < 1.0 && burst != StartTicks)
			{
				burst = StartTicks;
				glow.Burst();
				QuestRite.LoadMelody(this);
			}
		}
		if (Time.time < nextCheck)
		{
			return;
		}
		nextCheck = Time.time + ((offered && elapsed < 0.5) ? 0.05f : 0.5f);
		Player localPlayer = Player.m_localPlayer;
		if (!Playing || !localPlayer || !(Vector3.Distance(localPlayer.transform.position, transform.position) <= 60f))
		{
			if ((bool)source && source.isPlaying)
			{
				source.Stop();
			}
			return;
		}
		AudioClip melody = QuestRite.Melody;
		if (!melody)
		{
			QuestRite.LoadMelody(this);
			return;
		}
		if (!source)
		{
			source = gameObject.AddComponent<AudioSource>();
			source.clip = melody;
			source.loop = false;
			source.playOnAwake = false;
			source.spatialBlend = 1f;
			source.rolloffMode = AudioRolloffMode.Linear;
			source.minDistance = 6f;
			source.maxDistance = 45f;
			source.dopplerLevel = 0f;
			source.volume = 0.9f;
			if ((bool)MusicMan.instance && (bool)MusicMan.instance.m_musicMixer)
			{
				source.outputAudioMixerGroup = MusicMan.instance.m_musicMixer;
			}
		}
		float num = Mathf.Clamp((float)Elapsed, 0f, melody.length - 0.05f);
		if (!source.isPlaying)
		{
			source.time = num;
			source.Play();
		}
		else if (Mathf.Abs(source.time - num) > 1.5f)
		{
			source.time = num;
		}
	}
}
