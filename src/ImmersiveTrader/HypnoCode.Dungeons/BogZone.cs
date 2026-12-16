using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class BogZone : MonoBehaviour
{
	internal static readonly string PrefabName = Host.Id("TD_BogZone");

	internal const int Mist = 0;

	internal const int Snare = 1;

	internal const int Mark = 2;

	private const string KindKey = "z_k";

	private const string RadiusKey = "z_r";

	private const string LifeKey = "z_l";

	private const string WarnKey = "z_w";

	private const string TimeKey = "z_t";

	private const string OwnerKey = "z_o";

	private ZNetView nview;

	private int kind = -1;

	private float radius;

	private float life;

	private float warn;

	private ZDOID owner;

	private LineRenderer ring;

	private LineRenderer fill;

	private GameObject disk;

	private float nextBite;

	private float nextPuff;

	private static Material diskMaterial;

	internal static void Spawn(Vector3 at, int kind, float radius, float life, float warn, Character owner)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(PrefabName) : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung: no zone prefab.");
			return;
		}
		at.y = Ground(at);
		ZNetView component = UnityEngine.Object.Instantiate(gameObject, at, Quaternion.identity).GetComponent<ZNetView>();
		if (!(component == null) && component.IsValid())
		{
			ZDO zDO = component.GetZDO();
			zDO.Set("z_k", kind);
			zDO.Set("z_r", radius);
			zDO.Set("z_l", life);
			zDO.Set("z_w", warn);
			zDO.Set("z_t", (ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 1);
			if (owner != null)
			{
				zDO.Set("z_o", owner.GetZDOID());
			}
		}
	}

	private static float Ground(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 12f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			return p.y;
		}
		return hitInfo.point.y;
	}

	private void Awake()
	{
		nview = GetComponent<ZNetView>();
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		ZDO zDO = nview.GetZDO();
		if (kind < 0)
		{
			kind = zDO.GetInt("z_k", -1);
			if (kind < 0)
			{
				return;
			}
			radius = zDO.GetFloat("z_r", 4f);
			life = zDO.GetFloat("z_l", 6f);
			warn = zDO.GetFloat("z_w", 1.2f);
			owner = zDO.GetZDOID("z_o");
			Build();
		}
		long num = zDO.GetLong("z_t", 0L);
		float num2 = ((num == 0L || ZNet.instance == null) ? 0f : ((float)((double)(ZNet.instance.GetTime().Ticks - num) / 10000000.0)));
		if (num2 >= warn + life)
		{
			if (nview.IsOwner() && ZNetScene.instance != null)
			{
				ZNetScene.instance.Destroy(gameObject);
			}
			return;
		}
		bool flag = num2 >= warn && kind != 2;
		Look(num2, flag);
		if (flag)
		{
			Apply();
		}
	}

	private void Build()
	{
		ring = Loop(0.14f);
		fill = Loop(0.1f);
	}

	private LineRenderer Loop(float width)
	{
		GameObject gameObject = new GameObject(Host.Id("TD_ZoneRing"));
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.loop = true;
		lineRenderer.positionCount = 32;
		lineRenderer.startWidth = width;
		lineRenderer.endWidth = width;
		lineRenderer.material = BrotherLook.LineMaterial();
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		return lineRenderer;
	}

	private void Circle(LineRenderer lr, float r)
	{
		int positionCount = lr.positionCount;
		for (int i = 0; i < positionCount; i++)
		{
			float f = (float)i * 2f * MathF.PI / (float)positionCount;
			lr.SetPosition(i, transform.position + new Vector3(Mathf.Cos(f), 0.12f, Mathf.Sin(f)) * r);
		}
	}

	private void Look(float age, bool active)
	{
		Color color;
		if (kind == 1)
		{
			color = new Color(0.55f, 0.45f, 0.2f);
		}
		else
		{
			color = ((kind == 0) ? new Color(0.35f, 0.9f, 0.3f) : new Color(1f, 0.6f, 0.25f));
		}
		if (!active)
		{
			float num = Mathf.Clamp01(age / Mathf.Max(0.1f, warn));
			Color color2 = color;
			color2.a = 0.3f + 0.5f * num;
			ring.startColor = color2;
			ring.endColor = color2;
			Circle(ring, radius);
			fill.startColor = color2;
			fill.endColor = color2;
			Circle(fill, radius * num);
			return;
		}
		fill.enabled = false;
		Color color3 = color;
		color3.a = 0.35f;
		ring.startColor = color3;
		ring.endColor = color3;
		Circle(ring, radius);
		if (!(Time.time > nextPuff) || !(Player.m_localPlayer != null) || !(Vector3.Distance(Player.m_localPlayer.transform.position, transform.position) < 40f))
		{
			return;
		}
		nextPuff = Time.time + ((kind == 0) ? 0.4f : 0.65f);
		int num2 = ((kind != 0) ? 1 : Mathf.Max(2, Mathf.RoundToInt(radius * radius / 8f)));
		for (int i = 0; i < num2; i++)
		{
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			float num3 = radius * Mathf.Sqrt(UnityEngine.Random.value);
			Vector3 position = transform.position + new Vector3(Mathf.Cos(f) * num3, 0.05f, Mathf.Sin(f) * num3);
			if (kind == 0)
			{
				Fx.Play("fx_BonemawSerpent_poisonbreath", position, Quaternion.LookRotation(Vector3.up, Vector3.forward), 2.2f, 0.7f);
			}
			else
			{
				Fx.Play("fx_gdking_rootspawn", position, Quaternion.identity, 3f, 0.5f);
			}
		}
	}

	private void Apply()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return;
		}
		Vector3 vector = localPlayer.transform.position - transform.position;
		if (Mathf.Abs(vector.y) > 2.5f || new Vector2(vector.x, vector.z).magnitude > radius)
		{
			return;
		}
		if (kind == 1)
		{
			if (!(Time.time < nextBite))
			{
				nextBite = Time.time + 0.4f;
				localPlayer.GetSEMan().AddStatusEffect(BrotherLook.MiredHash, resetTime: true, 0, 0f, -1);
			}
		}
		else if (kind == 0 && !(Time.time < nextBite))
		{
			nextBite = Time.time + 1f;
			HitData hitData = new HitData();
			hitData.m_damage.m_poison = 10f;
			hitData.m_point = localPlayer.GetCenterPoint();
			hitData.m_dir = Vector3.up;
			hitData.m_staggerMultiplier = 0f;
			hitData.m_dodgeable = false;
			hitData.m_blockable = false;
			hitData.m_attacker = owner;
			localPlayer.Damage(hitData);
		}
	}
}
