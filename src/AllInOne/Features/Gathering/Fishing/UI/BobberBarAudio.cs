using System;
using AllInOne.Angling;
using AllInOne.Angling.Framework;
using UnityEngine;

namespace AllInOne.Angling.UI;

public class BobberBarAudio(GameObject host)
{
	public static string[] ReelClips = new string[2] { "Ui_Click_01", "UI_Build_Default_01" };

	public static string[] GrabClips = new string[3] { "Fishing_PoleCastLine1", "UI_Equip_Start_M_01", "Ui_Click_01" };

	public static string[] BounceClips = new string[1] { "Ui_Click_01" };

	public static string[] TreasureUpClips = new string[3] { "Fishing_BaitSplash1", "UI_TreasurePile_Place_01", "Ui_Click_01" };

	public static string[] TreasureWonClips = new string[3] { "UI_TreasurePile_Place_01", "UI_Craft_Finish_01", "UI_LevelUp_S_01" };

	public static string[] CaughtClips = new string[2] { "UI_Craft_Finish_01", "UI_Pickup_M_01" };

	public static string[] PerfectClips = new string[2] { "UI_LevelUp_S_01", "UI_Craft_Finish_01" };

	public static string[] LostClips = new string[2] { "Fishing_LineSnap3", "UI_Drop_M_01" };

	private const float FastClickInterval = 0.07f;

	private const float SlowClickInterval = 0.3f;

	private const float WinningPitch = 1.25f;

	private const float LosingPitch = 0.8f;

	private const float ClickVolumeScale = 0.3f;

	private readonly AudioSource ratchet = Source(host);

	private readonly AudioSource oneShot = Source(host);

	private AudioClip? reelClip;

	private float clickTimer;

	private bool wasReeling;

	private bool wasAtEdge;

	private bool wasTreasureVisible;

	private bool wasTreasureCaught;

	private static bool Enabled
	{
		get
		{
			if (FishingModule.soundEnabled.Value == FishingModule.Toggle.On)
			{
				return FishingModule.soundVolume.Value > 0f;
			}
			return false;
		}
	}

	public void Begin()
	{
		wasReeling = false;
		wasTreasureVisible = false;
		wasTreasureCaught = false;
		wasAtEdge = true;
		clickTimer = 0f;
		if ((object)reelClip == null)
		{
			reelClip = ResolveReel();
		}
	}

	public void Track(BobberBar model)
	{
		if (Enabled)
		{
			Ratchet(model.FishInBar);
			if (model.Reeling && !wasReeling)
			{
				Play(GrabClips);
			}
			bool flag = model.BarPosition <= 0.01f || model.BarPosition >= 568f - model.BarHeight - 0.01f;
			if (flag && !wasAtEdge)
			{
				Play(BounceClips, 0.5f);
			}
			if (model.TreasureVisible && !wasTreasureVisible)
			{
				Play(TreasureUpClips);
			}
			if (model.TreasureCaught && !wasTreasureCaught)
			{
				Play(TreasureWonClips);
			}
			wasReeling = model.Reeling;
			wasAtEdge = flag;
			wasTreasureVisible = model.TreasureVisible;
			wasTreasureCaught = model.TreasureCaught;
		}
	}

	public void Finish(BarResult result, bool perfect)
	{
		Stop();
		switch (result)
		{
		case BarResult.Caught:
			Play(perfect ? PerfectClips : CaughtClips);
			break;
		case BarResult.Lost:
			Play(LostClips);
			break;
		default:
			throw new ArgumentOutOfRangeException("result", result, null);
		case BarResult.Running:
			break;
		}
	}

	public void Stop()
	{
		ratchet.Stop();
	}

	private void Ratchet(bool winning)
	{
		if (!(reelClip == null))
		{
			clickTimer -= Time.deltaTime;
			if (!(clickTimer > 0f))
			{
				clickTimer = (winning ? 0.07f : 0.3f);
				ratchet.pitch = (winning ? 1.25f : 0.8f) + UnityEngine.Random.Range(-0.05f, 0.05f);
				ratchet.PlayOneShot(reelClip, FishingModule.soundVolume.Value * 0.3f);
			}
		}
	}

	private static AudioClip? ResolveReel()
	{
		string value = FishingModule.reelClipNames.Value;
		string[] array = ((value.Trim().Length > 0) ? value.Split(new char[1] { ',' }) : ReelClips);
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			AudioClip audioClip = GameAssets.Clip(array2[i].Trim());
			if ((object)audioClip != null)
			{
				FishingModule.Log.LogDebug("Reel click using clip '" + audioClip.name + "'");
				return audioClip;
			}
		}
		FishingModule.Log.LogWarning("No reel clip resolved, the reel will be silent. Tried: " + string.Join(", ", array));
		return null;
	}

	private void Play(string[] candidates, float volumeScale = 1f)
	{
		AudioClip audioClip = GameAssets.FirstClip(candidates);
		if ((object)audioClip != null)
		{
			oneShot.PlayOneShot(audioClip, FishingModule.soundVolume.Value * volumeScale);
		}
	}

	private static AudioSource Source(GameObject host)
	{
		AudioSource audioSource = host.AddComponent<AudioSource>();
		audioSource.playOnAwake = false;
		audioSource.loop = false;
		audioSource.spatialBlend = 0f;
		audioSource.volume = 1f;
		if (AudioMan.instance != null)
		{
			audioSource.outputAudioMixerGroup = AudioMan.instance.m_guiMixer;
		}
		return audioSource;
	}
}
