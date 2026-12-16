using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderCampMusic : MonoBehaviour
{
	private const string Location = "Hildir_camp";

	private const string Child = "Music_Hildir";

	private const float Reach = 10f;

	private const float HildirRadius = 24f;

	private const int Tries = 5;

	private static GameObject? _source;

	private static bool _loaded;

	private GameObject? _music;

	private float _next;

	private int _looked;

	private void Update()
	{
		if (_music != null || Time.time < _next)
		{
			return;
		}
		_next = Time.time + 2f;
		if (Player.m_localPlayer == null || ZoneSystem.instance == null)
		{
			return;
		}
		GameObject gameObject = Source();
		if (gameObject == null)
		{
			_next = Time.time + 30f;
			return;
		}
		if (!TraderSafeZone.TryNearest(transform.position, 60f, out var centre, out var radius))
		{
			if (++_looked < 5)
			{
				return;
			}
			centre = transform.position;
			radius = 24f;
		}
		_music = Object.Instantiate(gameObject, centre, Quaternion.identity);
		_music.name = "ImmersiveTrader_CampMusic";
		MusicLocation component = _music.GetComponent<MusicLocation>();
		if (component != null)
		{
			component.m_addRadiusFromLocation = false;
			component.m_radius = 10f + radius;
		}
	}

	private void OnDisable()
	{
		Clear();
	}

	private void OnDestroy()
	{
		Clear();
	}

	private void Clear()
	{
		if (_music != null)
		{
			Object.Destroy(_music);
		}
		_music = null;
	}

	private static GameObject? Source()
	{
		if (_source != null || _loaded)
		{
			return _source;
		}
		_loaded = true;
		ZoneSystem.ZoneLocation zoneLocation = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation l) => l.m_name == "Hildir_camp");
		if (zoneLocation == null)
		{
			Plugin.Log.LogWarning("Camp music: the game has no Hildir_camp.");
			return null;
		}
		zoneLocation.m_prefab.Load();
		GameObject asset = zoneLocation.m_prefab.Asset;
		Transform transform = ((asset != null) ? asset.transform.Find("Music_Hildir") : null);
		if (transform == null || transform.GetComponent<MusicLocation>() == null || transform.GetComponent<AudioSource>() == null)
		{
			Plugin.Log.LogWarning("Camp music: Hildir_camp has no Music_Hildir with music.");
			return null;
		}
		_source = transform.gameObject;
		return _source;
	}
}
