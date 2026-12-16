using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Prefabs
{
	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass9_0
	{
		public string k;

		internal void _003CRegister_003Eb__8(GameObject go)
		{
			go.AddComponent<Marker>().Kind = k;
		}
	}

	internal const string ChamberName = "itdung_chamber";

	internal const string FloodName = "itdung_flood";

	internal const string FallsAName = "itdung_falls_a";

	internal const string FallsBName = "itdung_falls_b";

	internal const string DungeonName = "itdung_dungeon";

	private static GameObject storage;

	internal static GameObject Storage => storage;

	internal static void Release()
	{
		Items.ReleaseCog();
		RigKit.Release();
		Vfx.Release();
		if (storage != null)
		{
			UnityEngine.Object.Destroy(storage);
		}
		storage = null;
	}

	internal static void Register(ZNetScene scene)
	{
		Release();
		storage = new GameObject("IT dung storage");
		storage.SetActive(value: false);
		storage.transform.SetParent(scene.transform, worldPositionStays: false);
		Dictionary<int, GameObject> dict = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		Make(scene, dict, "itdung_chamber", (GameObject go) =>
		{
			go.AddComponent<Chamber>();
		});
		Make(scene, dict, "itdung_falls_a", (GameObject go) =>
		{
			Chamber chamber = go.AddComponent<Chamber>();
			chamber.Falls = true;
			chamber.Speed = 0.25f;
			chamber.DrainOnLeave = true;
		});
		Make(scene, dict, "itdung_falls_b", (GameObject go) =>
		{
			Chamber chamber = go.AddComponent<Chamber>();
			chamber.Falls = true;
			chamber.Speed = 0.5f;
			chamber.DrainOnLeave = false;
		});
		Make(scene, dict, "itdung_flood", (GameObject go) =>
		{
			go.AddComponent<FloodVolume>();
		});
		Make(scene, dict, "itdung_dungeon", (GameObject go) =>
		{
			go.AddComponent<Dungeon>();
		});
		Make(scene, dict, "itdung_room", (GameObject go) =>
		{
			go.AddComponent<TemplateRoom>();
		});
		string[] kinds = Marker.Kinds;
		int num = 0;
		if (num < kinds.Length)
		{
			string text = kinds[num];
			_003C_003Ec__DisplayClass9_0 obj = new _003C_003Ec__DisplayClass9_0();
		}
		Host.Log.LogInfo("IT dung registered its prefabs (" + (6 + Marker.Kinds.Length) + ").");
		try
		{
			Items.RegisterCog(scene, storage);
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung crypt cogwheel failed: " + ex);
		}
		try
		{
			Items.RegisterChest(scene, storage);
		}
		catch (Exception ex2)
		{
			Host.Log.LogError("IT dung crypt chest failed: " + ex2);
		}
		try
		{
			Items.RegisterWarden(scene, storage);
		}
		catch (Exception ex3)
		{
			Host.Log.LogError("IT dung crypt warden failed: " + ex3);
		}
		try
		{
			Items.RegisterMire(scene, storage);
		}
		catch (Exception ex4)
		{
			Host.Log.LogError("IT dung swamp Colossus failed: " + ex4);
		}
		Make(scene, dict, BogObelisk.PrefabName, (GameObject go) =>
		{
			go.AddComponent<BogObelisk>();
		}, syncScale: false, persistent: false);
		Make(scene, dict, BogZone.PrefabName, (GameObject go) =>
		{
			go.AddComponent<BogZone>();
		}, syncScale: false, persistent: false);
		try
		{
			Vfx.Register(scene, storage);
		}
		catch (Exception ex5)
		{
			Host.Log.LogError("IT dung effects failed: " + ex5);
		}
		try
		{
			Items.RegisterBrothers(scene, storage);
		}
		catch (Exception ex6)
		{
			Host.Log.LogError("IT dung brothers failed: " + ex6);
		}
		try
		{
			Items.RegisterWraith(scene, storage);
		}
		catch (Exception ex7)
		{
			Host.Log.LogError("IT dung Mire Wraith failed: " + ex7);
		}
		try
		{
			Trophies.Register(scene, storage);
		}
		catch (Exception ex8)
		{
			Host.Log.LogError("IT dung trophies failed: " + ex8);
		}
		try
		{
			Creatures.RegisterAll(scene, storage);
		}
		catch (Exception ex9)
		{
			Host.Log.LogError("IT dung creatures failed: " + ex9);
		}
		try
		{
			Trophies.AddDrops(scene);
		}
		catch (Exception ex10)
		{
			Host.Log.LogError("IT dung trophy drops failed: " + ex10);
		}
		try
		{
			Draugmar.Register(scene, storage);
		}
		catch (Exception ex11)
		{
			Host.Log.LogError("IT dung Draugmar (second version) failed: " + ex11);
		}
	}

	private static void Make(ZNetScene scene, Dictionary<int, GameObject> dict, string name, Action<GameObject> add, bool syncScale = false, bool persistent = true)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(storage.transform, worldPositionStays: false);
		ZNetView zNetView = gameObject.AddComponent<ZNetView>();
		zNetView.m_persistent = persistent;
		zNetView.m_distant = false;
		zNetView.m_syncInitialScale = syncScale;
		add(gameObject);
		dict[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}
}
