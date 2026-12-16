using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class WallFall : MonoBehaviour
{
	internal const float Full = 0.85f;

	private const float Top = 3.7f;

	private const float CoreSpeed = 0.8f;

	private const float SpraySpeed = 1f;

	internal FloodVolume Flood;

	internal bool Drain;

	private ParticleSystem core;

	private ParticleSystem spray;

	private ParticleSystem splash;

	private bool active;

	private float outside;

	private string tintStyle = "";

	private static Material dropMaterial;

	private static bool dropSearched;

	internal static WallFall Make(Transform room, float x, FloodVolume flood, bool drain)
	{
		GameObject gameObject = new GameObject("WallFall");
		gameObject.transform.SetParent(room, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(x, 0f, 3.75f);
		WallFall wallFall = gameObject.AddComponent<WallFall>();
		wallFall.Flood = flood;
		wallFall.Drain = drain;
		wallFall.Build(lip: true);
		return wallFall;
	}

	internal static WallFall MakeAt(Transform parent, Vector3 lip, Quaternion rotation, FloodVolume flood, bool drain)
	{
		GameObject gameObject = new GameObject("WallFall");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localRotation = rotation * Quaternion.Euler(0f, 180f, 0f);
		gameObject.transform.localPosition = lip - gameObject.transform.localRotation * new Vector3(0f, 3.7f, -0.15f);
		WallFall wallFall = gameObject.AddComponent<WallFall>();
		wallFall.Flood = flood;
		wallFall.Drain = drain;
		wallFall.Build(lip: false);
		return wallFall;
	}

	private void Build(bool lip)
	{
		if (lip)
		{
			Scenery.Box("Lip", transform, new Vector3(0f, 3.8f, 0f), new Vector3(2f, 0.2f, 0.5f), "piece", keepCollider: true);
		}
		Material material = DropMaterial();
		core = Emitter("Core", new Vector3(0f, 3.7f, -0.15f), 90f, material);
		ParticleSystem.MainModule main = core.main;
		main.startSpeed = 0.8f;
		main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
		main.gravityModifier = 1f;
		main.maxParticles = 2500;
		main.startColor = new Color(0.75f, 0.88f, 1f, 0.75f);
		ParticleSystem.EmissionModule emission = core.emission;
		emission.rateOverTime = 500f;
		ParticleSystem.ShapeModule shape = core.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = new Vector3(1.4f, 0.08f, 0.02f);
		Stretch(core, 0.12f, 1.5f);
		spray = Emitter("Spray", new Vector3(0f, 3.7f, -0.2f), 90f, material);
		main = spray.main;
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
		main.gravityModifier = 1f;
		main.maxParticles = 1500;
		main.startColor = new Color(0.8f, 0.9f, 1f, 0.45f);
		emission = spray.emission;
		emission.rateOverTime = 300f;
		shape = spray.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = new Vector3(1.7f, 0.1f, 0.02f);
		shape.randomDirectionAmount = 0.08f;
		Stretch(spray, 0.08f, 1f);
		splash = Emitter("Splash", new Vector3(0f, 0.02f, -0.15f), -90f, material);
		main = splash.main;
		main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
		main.gravityModifier = 1f;
		main.maxParticles = 600;
		main.startColor = new Color(0.85f, 0.92f, 1f, 0.6f);
		emission = splash.emission;
		emission.rateOverTime = 160f;
		shape = splash.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = new Vector3(1.4f, 0.3f, 0.02f);
		shape.randomDirectionAmount = 0.5f;
	}

	private ParticleSystem Emitter(string name, Vector3 localPosition, float pitch, Material material)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.playOnAwake = false;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		if (material != null)
		{
			component.sharedMaterial = material;
		}
		return particleSystem;
	}

	private static void Stretch(ParticleSystem system, float velocityScale, float lengthScale)
	{
		ParticleSystemRenderer component = system.GetComponent<ParticleSystemRenderer>();
		component.renderMode = ParticleSystemRenderMode.Stretch;
		component.velocityScale = velocityScale;
		component.lengthScale = lengthScale;
	}

	private void Tint(Color c)
	{
		if (!(core == null))
		{
			ParticleSystem.MainModule main = core.main;
			main.startColor = new Color(c.r, c.g, c.b, 0.75f);
			main = spray.main;
			main.startColor = new Color(c.r, c.g, c.b, 0.45f);
			main = splash.main;
			main.startColor = new Color(c.r, c.g, c.b, 0.6f);
		}
	}

	private static float FallTime(float v, float d)
	{
		return Mathf.Max(0.05f, (0f - v + Mathf.Sqrt(v * v + 19.62f * Mathf.Max(0f, d))) / 9.81f);
	}

	private static void Run(ParticleSystem system, bool on)
	{
		if (!(system == null))
		{
			if (on && !system.isPlaying)
			{
				system.Play();
			}
			else if (!on && system.isPlaying)
			{
				system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	private void Update()
	{
		if (Flood == null || !Flood.Valid)
		{
			return;
		}
		string text = Flood.StyleName();
		if (text != tintStyle)
		{
			tintStyle = text;
			Tint(WaterStyle.Get(text).Tint);
		}
		float y = Flood.transform.TransformPoint(Flood.Origin).y;
		float num = y + Flood.LevelMetres();
		float num2 = core.transform.position.y - num;
		bool flag = Flood.Target > 0.5f && Flood.Fraction() < Flood.Target - 0.002f && num2 > 0.1f;
		if (flag)
		{
			ParticleSystem.MainModule main = core.main;
			main.startLifetime = FallTime(0.8f, num2);
			main = spray.main;
			main.startLifetime = FallTime(1f, num2);
			Vector3 position = transform.TransformPoint(new Vector3(0f, 0f, -0.15f));
			position.y = Mathf.Max(num, y + 0.02f);
			splash.transform.position = position;
		}
		Run(core, flag);
		Run(spray, flag);
		Run(splash, flag);
		if (Inside())
		{
			outside = 0f;
			active = true;
			return;
		}
		outside += Time.deltaTime;
		if (active && outside > 2f)
		{
			active = false;
			if (Drain && Flood.IsOwner && Flood.Target > 0f)
			{
				Flood.Request(0f);
			}
		}
	}

	private bool Inside()
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead())
			{
				Vector3 vector = Flood.transform.InverseTransformPoint(allPlayer.transform.position) - Flood.Origin;
				if (Mathf.Abs(vector.x) < Flood.Width / 2f - 0.1f && Mathf.Abs(vector.z) < Flood.Length / 2f - 0.1f && vector.y > -0.5f && vector.y < Flood.Height + 0.5f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static Material DropMaterial()
	{
		if (dropSearched)
		{
			return dropMaterial;
		}
		dropSearched = true;
		string text = null;
		string[] array = new string[3] { "/vfx_watersplash_bathtub.prefab", "/vfx_water_surface.prefab", "/vfx_watersplash_karve.prefab" };
		foreach (string text2 in array)
		{
			GameObject source = null;
			try
			{
				source = WaterSource.LoadByPath(text2);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung falls: " + text2 + ": " + ex.Message);
			}
			dropMaterial = FirstParticleMaterial(source, waterOnly: false);
			if (dropMaterial != null)
			{
				text = text2.Substring(1);
				break;
			}
		}
		ZNetScene instance = ZNetScene.instance;
		if (dropMaterial == null && instance != null)
		{
			foreach (GameObject prefab in instance.m_prefabs)
			{
				dropMaterial = FirstParticleMaterial(prefab, waterOnly: true);
				if (dropMaterial != null)
				{
					text = prefab.name;
					break;
				}
			}
		}
		if (dropMaterial != null)
		{
			Host.Log.LogInfo("IT dung falls: drops use " + dropMaterial.name + " from " + text + ".");
		}
		else
		{
			Host.Log.LogWarning("IT dung falls: no splash material found, the drops use the default one.");
		}
		return dropMaterial;
	}

	private static Material FirstParticleMaterial(GameObject source, bool waterOnly)
	{
		if (source == null)
		{
			return null;
		}
		ParticleSystemRenderer[] componentsInChildren = source.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material sharedMaterial = componentsInChildren[i].sharedMaterial;
			if (!(sharedMaterial == null))
			{
				string text = sharedMaterial.name.ToLowerInvariant();
				if (!waterOnly || text.Contains("water") || text.Contains("splash"))
				{
					return sharedMaterial;
				}
			}
		}
		return null;
	}
}
