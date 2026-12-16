using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class GreenRain : MonoBehaviour
{
	private ParticleSystem ps;

	private float baseY;

	internal static void Make(Transform root, Vector3 position, Vector3 size)
	{
		GameObject gameObject = new GameObject("GreenRain");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.AddComponent<GreenRain>().Build(size);
	}

	private void Build(Vector3 size)
	{
		baseY = transform.position.y;
		ps = gameObject.AddComponent<ParticleSystem>();
		ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = ps.main;
		main.loop = true;
		main.startLifetime = 2.4f;
		main.startSpeed = 0f;
		main.startSize = 0.045f;
		main.startColor = new Color(0.45f, 1f, 0.4f, 0.6f);
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 7000;
		main.gravityModifier = 0f;
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.rateOverTime = 2400f;
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = new Vector3(size.x, 0.1f, size.z);
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = ps.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(-15f);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
		ParticleSystem.CollisionModule collision = ps.collision;
		collision.enabled = true;
		collision.type = ParticleSystemCollisionType.World;
		collision.mode = ParticleSystemCollisionMode.Collision3D;
		collision.dampen = 1f;
		collision.bounce = 0f;
		collision.lifetimeLoss = 1f;
		collision.quality = ParticleSystemCollisionQuality.Low;
		collision.collidesWith = LayerMask.GetMask("static_solid", "piece", "Default", "terrain");
		ParticleSystemRenderer component = GetComponent<ParticleSystemRenderer>();
		component.renderMode = ParticleSystemRenderMode.Stretch;
		component.velocityScale = 0.05f;
		component.lengthScale = 1.6f;
		Shader shader = Shader.Find("Sprites/Default");
		if (shader != null)
		{
			component.material = new Material(shader);
		}
		ps.Play();
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		ParticleSystem.EmissionModule emission = ps.emission;
		if (localPlayer == null || localPlayer.transform.position.y < 2500f || (localPlayer.transform.position - transform.position).sqrMagnitude > 25600f)
		{
			emission.enabled = false;
			return;
		}
		emission.enabled = true;
		transform.position = new Vector3(localPlayer.transform.position.x, baseY, localPlayer.transform.position.z);
	}
}
