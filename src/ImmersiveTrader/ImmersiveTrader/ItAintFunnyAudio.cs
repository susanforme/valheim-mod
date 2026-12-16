using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace ImmersiveTrader;

internal sealed class ItAintFunnyAudio : MonoBehaviour
{
	private const string MaleResource = "ImmersiveTrader.Assets.ItAintFunny_Male.ogg";

	private const string FemaleResource = "ImmersiveTrader.Assets.ItAintFunny_Female.ogg";

	private const string LaughRpc = "ImmersiveTrader_NoKiddingLaugh";

	private const int Stop = 0;

	private const int Male = 1;

	private const int Female = 2;

	private static AudioClip? _male;

	private static AudioClip? _female;

	private static bool _loading;

	private AudioSource? _source;

	private Player? _player;

	private ZNetView? _nview;

	private float _nextLaugh;

	private bool _wasActive;

	private bool _ownsLoad;

	private static readonly FieldInfo? ModelIndexField = AccessTools.Field(typeof(Player), "m_modelIndex");

	private void Awake()
	{
		_player = GetComponent<Player>();
		_nview = GetComponent<ZNetView>();
		_source = gameObject.AddComponent<AudioSource>();
		_source.playOnAwake = false;
		_source.loop = false;
		_source.spatialBlend = 1f;
		_source.rolloffMode = AudioRolloffMode.Linear;
		_source.minDistance = 2f;
		_source.maxDistance = 25f;
		_source.dopplerLevel = 0f;
		if (_nview != null && _nview.GetZDO() != null)
		{
			_nview.Register<int>("ImmersiveTrader_NoKiddingLaugh", RPC_Laugh);
		}
		if (!_loading)
		{
			_loading = true;
			_ownsLoad = true;
			StartCoroutine(LoadClips());
		}
	}

	private void OnDestroy()
	{
		if (_ownsLoad && (_male == null || _female == null))
		{
			_loading = false;
		}
	}

	private static IEnumerator LoadClips()
	{
		yield return LoadEmbeddedOgg("ImmersiveTrader.Assets.ItAintFunny_Male.ogg", "ImmersiveTrader_ItAintFunny_Male.ogg", (AudioClip c) =>
		{
			_male = c;
		});
		yield return LoadEmbeddedOgg("ImmersiveTrader.Assets.ItAintFunny_Female.ogg", "ImmersiveTrader_ItAintFunny_Female.ogg", (AudioClip c) =>
		{
			_female = c;
		});
	}

	private static IEnumerator LoadEmbeddedOgg(string resource, string fileName, Action<AudioClip> assign)
	{
		Assembly assembly = typeof(ItAintFunnyAudio).Assembly;
		using Stream stream = assembly.GetManifestResourceStream(resource);
		if (stream == null)
		{
			Debug.LogError("Missing embedded audio resource: " + resource);
			yield break;
		}
		string text = Path.Combine(Paths.CachePath, "ImmersiveTrader");
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, fileName);
		using (FileStream destination = File.Create(text2))
		{
			stream.CopyTo(destination);
		}
		using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file:///" + text2.Replace('\\', '/'), AudioType.OGGVORBIS);
		yield return req.SendWebRequest();
		if (req.result != UnityWebRequest.Result.Success)
		{
			Debug.LogError("Failed loading " + resource + ": " + req.error);
			yield break;
		}
		AudioClip content = DownloadHandlerAudioClip.GetContent(req);
		content.name = Path.GetFileNameWithoutExtension(fileName);
		assign(content);
	}

	private void Update()
	{
		if (_player == null || _source == null || _player != Player.m_localPlayer)
		{
			return;
		}
		if (!EnhancementStatusRegistry.Has(_player, "nokidding"))
		{
			if (_wasActive)
			{
				Broadcast(0);
			}
			_wasActive = false;
			_nextLaugh = 0f;
		}
		else if (!_wasActive)
		{
			_wasActive = true;
			_nextLaugh = Time.time + UnityEngine.Random.Range(2f, 5f);
		}
		else if (!_source.isPlaying && !(Time.time < _nextLaugh))
		{
			int num = ((!IsFemale()) ? 1 : 2);
			AudioClip audioClip = ((num == 2) ? _female : _male);
			if (!(audioClip == null))
			{
				Broadcast(num);
				_nextLaugh = Time.time + audioClip.length + UnityEngine.Random.Range(2f, 5f);
			}
		}
	}

	private void Broadcast(int voice)
	{
		if (_nview != null && _nview.IsValid())
		{
			_nview.InvokeRPC(ZNetView.Everybody, "ImmersiveTrader_NoKiddingLaugh", voice);
		}
		else
		{
			Play(voice);
		}
	}

	private void RPC_Laugh(long sender, int voice)
	{
		if (!(_nview == null) && _nview.IsValid() && _nview.GetZDO().GetOwner() == sender)
		{
			Play(voice);
		}
	}

	private void Play(int voice)
	{
		if (!(_source == null))
		{
			AudioClip? audioClip;
			switch (voice)
			{
			case 0:
				_source.Stop();
				return;
			default:
				audioClip = _male;
				break;
			case 2:
				audioClip = _female;
				break;
			}
			AudioClip audioClip2 = audioClip;
			if (!(audioClip2 == null))
			{
				_source.clip = audioClip2;
				_source.Play();
			}
		}
	}

	private bool IsFemale()
	{
		if (_player == null || ModelIndexField == null)
		{
			return false;
		}
		try
		{
			return ModelIndexField.GetValue(_player) is int num && num == 1;
		}
		catch
		{
			return false;
		}
	}
}
