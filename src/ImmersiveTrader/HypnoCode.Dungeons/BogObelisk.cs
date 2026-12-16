using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class BogObelisk : MonoBehaviour, IDestructible, Hoverable
{
	private sealed class Glow
	{
		internal Material Mat;

		internal Color Base;
	}

	internal static readonly string PrefabName = Host.Id("TD_BogObelisk");

	private const string HpKey = "ob_hp";

	private const string GroupKey = "ob_g";

	private const string TimeKey = "ob_t";

	private const float MaxHealth = 200f;

	private const float Tall = 6f;

	private ZNetView nview;

	private static readonly List<BogObelisk> Standing = new List<BogObelisk>();

	private Light light;

	private readonly List<Renderer> glowing = new List<Renderer>();

	private float nextAura;

	private float nextHeal;

	private float lastPulse;

	private float flash;

	private bool built;

	private readonly List<Glow> glows = new List<Glow>();

	internal static bool Exists(int group)
	{
		foreach (BogObelisk item in Standing)
		{
			if (item != null && item.nview != null && item.nview.IsValid() && item.nview.GetZDO().GetInt("ob_g") == group)
			{
				return true;
			}
		}
		return false;
	}

	private void OnDestroy()
	{
		Standing.Remove(this);
	}

	private void Awake()
	{
		nview = GetComponent<ZNetView>();
		if (nview != null && nview.IsValid())
		{
			nview.Register<float>("ob_dmg", RpcDamage);
		}
		Standing.Add(this);
		Build();
	}

	internal void Init(int group)
	{
		if (!(nview == null) && nview.IsValid())
		{
			ZDO zDO = nview.GetZDO();
			zDO.Set("ob_g", group);
			zDO.Set("ob_hp", 200f);
			zDO.Set("ob_t", (ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 1);
			nextHeal = Time.time + 3f;
		}
	}

	private void Build()
	{
		if (built)
		{
			return;
		}
		built = true;
		GameObject gameObject = Vfx.ObeliskVisual(base.transform, 1.15f);
		if (gameObject != null)
		{
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer is ParticleSystemRenderer || renderer is LineRenderer)
				{
					continue;
				}
				Material[] sharedMaterials = renderer.sharedMaterials;
				foreach (Material material in sharedMaterials)
				{
					if (material != null && material.HasProperty("_EmissionColor"))
					{
						glows.Add(new Glow
						{
							Mat = material,
							Base = material.GetColor("_EmissionColor")
						});
					}
				}
			}
			GameObject gameObject2 = new GameObject("light");
			gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = new Vector3(0f, 2.6999998f, 0f);
			light = gameObject2.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = new Color(0.3f, 1f, 0.4f);
			light.range = 12f;
			light.intensity = 2.2f;
			light.shadows = LightShadows.None;
			int num = LayerMask.NameToLayer("static_solid");
			if (num >= 0)
			{
				base.gameObject.layer = num;
			}
			BoxCollider boxCollider = base.gameObject.AddComponent<BoxCollider>();
			boxCollider.center = new Vector3(0f, 3f, 0f);
			boxCollider.size = new Vector3(1.8f, 6f, 1.2f);
			return;
		}
		Material stone = Models.Template;
		Material mat = Stone();
		Part("plinth", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.6f, 2f), Quaternion.identity, mat);
		Part("shaft", PrimitiveType.Cube, new Vector3(0f, 3f, 0f), new Vector3(1f, 4.8f, 1f), Quaternion.identity, mat);
		Part("cap", PrimitiveType.Cube, new Vector3(0f, 5.75f, 0f), new Vector3(0.9f, 0.9f, 0.9f), Quaternion.Euler(45f, 0f, 45f), mat);
		Material mat2 = new Material(BrotherLook.LineMaterial())
		{
			color = new Color(0.35f, 1f, 0.45f, 0.95f)
		};
		Vector3[] array = new Vector3[4]
		{
			new Vector3(0.52f, 0f, 0f),
			new Vector3(-0.52f, 0f, 0f),
			new Vector3(0f, 0f, 0.52f),
			new Vector3(0f, 0f, -0.52f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			Transform transform = Part("vein", PrimitiveType.Cube, new Vector3(vector.x, 2.8000002f, vector.z), new Vector3((Mathf.Abs(vector.x) > 0f) ? 0.04f : 0.14f, 4.4f, (Mathf.Abs(vector.z) > 0f) ? 0.04f : 0.14f), Quaternion.identity, mat2);
			glowing.Add(transform.GetComponent<Renderer>());
		}
		Transform transform2 = Part("orb", PrimitiveType.Sphere, new Vector3(0f, 6.55f, 0f), new Vector3(0.7f, 0.7f, 0.7f), Quaternion.identity, mat2);
		glowing.Add(transform2.GetComponent<Renderer>());
		GameObject gameObject3 = new GameObject("light");
		gameObject3.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject3.transform.localPosition = new Vector3(0f, 3.6000001f, 0f);
		light = gameObject3.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = new Color(0.3f, 1f, 0.4f);
		light.range = 12f;
		light.intensity = 2.2f;
		light.shadows = LightShadows.None;
		int num2 = LayerMask.NameToLayer("static_solid");
		if (num2 >= 0)
		{
			base.gameObject.layer = num2;
		}
		BoxCollider boxCollider2 = base.gameObject.AddComponent<BoxCollider>();
		boxCollider2.center = new Vector3(0f, 3f, 0f);
		boxCollider2.size = new Vector3(1.4f, 6f, 1.4f);
		Transform Part(string n, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material sharedMaterial)
		{
			GameObject gameObject4 = GameObject.CreatePrimitive(type);
			gameObject4.name = n;
			Collider component = gameObject4.GetComponent<Collider>();
			if (component != null)
			{
				Object.Destroy(component);
			}
			gameObject4.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject4.transform.localPosition = pos;
			gameObject4.transform.localScale = scale;
			gameObject4.transform.localRotation = rot;
			Renderer component2 = gameObject4.GetComponent<Renderer>();
			component2.sharedMaterial = sharedMaterial;
			component2.shadowCastingMode = ShadowCastingMode.Off;
			return gameObject4.transform;
		}
		Material Stone()
		{
			Material material2 = ((stone != null) ? new Material(stone) : new Material(BrotherLook.LineMaterial()));
			material2.color = new Color(0.45f, 0.62f, 0.5f, 1f);
			return material2;
		}
	}

	public void Damage(HitData hit)
	{
		if (!(nview == null) && nview.IsValid() && hit != null)
		{
			float num = Mathf.Clamp(hit.GetTotalDamage() * 0.5f, 8f, 40f);
			nview.InvokeRPC("ob_dmg", num);
			flash = 1f;
			Fx.Play("sfx_wood_destroyed", transform.position + Vector3.up * 2f, Quaternion.identity, 2f, 0.8f);
		}
	}

	public DestructibleType GetDestructibleType()
	{
		return DestructibleType.Default;
	}

	private void RpcDamage(long sender, float amount)
	{
		if (nview.IsOwner())
		{
			ZDO zDO = nview.GetZDO();
			float num = zDO.GetFloat("ob_hp", 200f) - amount;
			zDO.Set("ob_hp", num);
			if (num <= 0f)
			{
				Break(stagger: true);
			}
		}
	}

	private void Break(bool stagger)
	{
		int num = nview.GetZDO().GetInt("ob_g");
		if (stagger)
		{
			foreach (Brother item in new List<Brother>(Brother.Active))
			{
				if (item != null && item.Alive && item.Group == num && item.nview != null && item.nview.IsValid())
				{
					item.nview.InvokeRPC("br_stun");
				}
			}
		}
		Fx.Play("vfx_troll_rock_destroyed", transform.position + Vector3.up * 2f, Quaternion.identity, 4f, 1.6f);
		Fx.Play("sfx_rock_destroyed", transform.position, Quaternion.identity, 4f);
		if (ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(gameObject);
		}
	}

	public string GetHoverName()
	{
		return Host.T("Mire obelisk");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public string GetHoverText()
	{
		float b = ((nview != null && nview.IsValid()) ? nview.GetZDO().GetFloat("ob_hp", 200f) : 200f);
		return Host.T("Mire obelisk") + "\n" + Mathf.CeilToInt(Mathf.Max(0f, b)) + " / " + 200;
	}

	private void Update()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		float num = nview.GetZDO().GetFloat("ob_hp", 200f);
		flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
		float num2 = 0.75f + 0.25f * Mathf.Sin(Time.time * 4.5f);
		float num3 = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(num / 200f)) * num2 + flash;
		if (light != null)
		{
			light.intensity = 2.4f * num3;
		}
		foreach (Renderer item in glowing)
		{
			if (item != null)
			{
				Color color = item.material.color;
				color.a = Mathf.Clamp01(0.5f + 0.5f * num3);
				item.material.color = color;
			}
		}
		foreach (Glow glow in glows)
		{
			if (glow.Mat != null)
			{
				glow.Mat.SetColor("_EmissionColor", glow.Base * Mathf.Clamp(0.35f + 0.65f * num3, 0.2f, 1.6f));
			}
		}
		if (Time.time > nextAura && Player.m_localPlayer != null && Vector3.Distance(Player.m_localPlayer.transform.position, transform.position) < 60f)
		{
			nextAura = Time.time + 1.8f;
			BrotherLook.Green(transform.position + Vector3.up * 0.2f, 1.8f);
		}
		long num4 = nview.GetZDO().GetLong("ob_t", 0L);
		if (num4 == 0L || !(ZNet.instance != null))
		{
			return;
		}
		float num5 = Mathf.Floor((float)((double)(ZNet.instance.GetTime().Ticks - num4) / 10000000.0) / 3f);
		if (!(num5 > lastPulse))
		{
			return;
		}
		lastPulse = num5;
		int num6 = nview.GetZDO().GetInt("ob_g");
		foreach (Brother item2 in Brother.Active)
		{
			if (item2 != null && item2.Alive && item2.Group == num6 && item2.Phase == 7)
			{
				BrotherLook.Green(item2.transform.position + Vector3.up * 0.8f, 1.3f);
			}
		}
	}

	private void FixedUpdate()
	{
		if (nview == null || !nview.IsValid() || !nview.IsOwner())
		{
			return;
		}
		int num = nview.GetZDO().GetInt("ob_g");
		if (Time.time < nextHeal)
		{
			return;
		}
		nextHeal = Time.time + 3f;
		int num2 = 0;
		foreach (Brother item in Brother.Active)
		{
			if (!(item == null) && item.Alive && item.Group == num)
			{
				num2++;
				if (item.nview.GetZDO().GetInt(PhaseKeyOf()) == 7)
				{
					item.HealBy(0.02f);
				}
			}
		}
		if (num2 == 0)
		{
			Break(stagger: false);
		}
	}

	private static string PhaseKeyOf()
	{
		return "br_ph";
	}
}
