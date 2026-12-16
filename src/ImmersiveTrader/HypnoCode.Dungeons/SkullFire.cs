using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SkullFire : MonoBehaviour
{
	public Color[] Colours;

	public Vector3[] Eyes;

	private static void OnSurface(ParticleSystem ps, Mesh mesh)
	{
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = Vector3.one;
		if (mesh.isReadable)
		{
			shape.shapeType = ParticleSystemShapeType.Mesh;
			shape.mesh = mesh;
			shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
			shape.normalOffset = 0.02f;
		}
		else
		{
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = mesh.bounds.extents.magnitude * 0.6f;
			shape.radiusThickness = 0.3f;
			shape.position = mesh.bounds.center;
		}
	}

	private static void Glow(Transform parent, Vector3 at, float size)
	{
		ParticleSystem particleSystem = HandFlames.Layer("fx_DvergerMage_Fire_start", "light_glow", parent);
		if (!(particleSystem == null))
		{
			particleSystem.transform.localPosition = at;
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = true;
			main.duration = 1f;
			main.playOnAwake = false;
			main.maxParticles = 1;
			main.startLifetime = 1000f;
			main.startSpeed = 0f;
			main.startSize3D = false;
			main.startSize = size;
			main.startColor = new Color(1f, 0.12f, 0.08f, 0.85f);
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.scalingMode = ParticleSystemScalingMode.Hierarchy;
			main.gravityModifier = 0f;
			main.startRotation = 0f;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = true;
			emission.rateOverTime = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 1)
			});
			HandFlames.Plain(particleSystem);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			particleSystem.Play(withChildren: false);
		}
	}

	private void Start()
	{
		MeshFilter componentInChildren = GetComponentInChildren<MeshFilter>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.sharedMesh == null || Colours == null || Colours.Length < 2)
		{
			enabled = false;
			return;
		}
		Mesh sharedMesh = componentInChildren.sharedMesh;
		Color c = Colours[0];
		Color color = Colours[Colours.Length / 2];
		Color c2 = Colours[Colours.Length - 1];
		Transform transform = new GameObject("TD skull fire").transform;
		transform.SetParent(componentInChildren.transform, worldPositionStays: false);
		ParticleSystem particleSystem = HandFlames.Layer("fx_fenring_frost_hand", "flameball_flipbook_gradient", transform);
		if (particleSystem != null)
		{
			HandFlames.Setup(particleSystem, 0.2f, 0.5f, 0.95f, 70f, 0.05f, 0.55f, local: false, HandFlames.Ramp(0f, c, 0.9f, 0.3f, color, 0.8f, 1f, c2, 0f), 0f, 0.15f, 0.45f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
			OnSurface(particleSystem, sharedMesh);
		}
		ParticleSystem particleSystem2 = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", transform);
		if (particleSystem2 != null)
		{
			HandFlames.Setup(particleSystem2, 0.03f, 0.8f, 1.5f, 24f, 0.05f, 0.6f, local: false, HandFlames.Ramp(0f, color, 1f, 0.4f, color, 0.9f, 1f, c2, 0f), 0.1f, 0.5f, 0.8f, null);
			OnSurface(particleSystem2, sharedMesh);
		}
		if (Eyes != null)
		{
			Vector3[] eyes = Eyes;
			foreach (Vector3 at in eyes)
			{
				Glow(transform, at, 0.1f);
			}
		}
		Light light = new GameObject("TD skull light").AddComponent<Light>();
		light.transform.SetParent(transform, worldPositionStays: false);
		light.transform.localPosition = sharedMesh.bounds.center;
		light.type = LightType.Point;
		light.color = color;
		light.range = 4f;
		light.intensity = 1.1f;
		light.shadows = LightShadows.None;
	}
}
