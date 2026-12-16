using System.Linq;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestItemRest : MonoBehaviour
{
	private Rigidbody body;

	private float next;

	private Vector3 last;

	private bool has;

	private int letDown;

	private void Start()
	{
		body = GetComponent<Rigidbody>();
		next = Time.time + 1.2f;
	}

	private void Freeze()
	{
		if ((bool)body && !body.isKinematic && !GetComponent<Floating>() && gameObject.layer != LayerMask.NameToLayer("item"))
		{
			body.isKinematic = true;
		}
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.7f;
		if (!(body == null) && !body.IsSleeping() && !(body.linearVelocity.sqrMagnitude < 0.0004f))
		{
			return;
		}
		if (has && (transform.position - last).sqrMagnitude < 1E-06f)
		{
			Freeze();
			return;
		}
		last = transform.position;
		has = true;
		if (letDown >= 2)
		{
			return;
		}
		float num = float.MaxValue;
		Vector3 vector = transform.position;
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.enabled && !(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer) && !(renderer is LineRenderer))
			{
				Shader shader = (renderer.sharedMaterial ? renderer.sharedMaterial.shader : null);
				if ((!shader || (!(shader.name == "Sprites/Default") && !shader.name.StartsWith("UI/"))) && !renderer.GetComponentInParent<FxRig>() && renderer.bounds.min.y < num)
				{
					num = renderer.bounds.min.y;
					vector = renderer.bounds.center;
				}
			}
		}
		if (num == float.MaxValue)
		{
			return;
		}
		int mask = LayerMask.GetMask("terrain", "Default", "static_solid", "piece", "Default_small");
		float num2 = float.NaN;
		foreach (RaycastHit item in from h in Physics.RaycastAll(new Vector3(vector.x, num + 0.3f, vector.z), Vector3.down, 1.2f, mask, QueryTriggerInteraction.Ignore)
			orderby h.distance
			select h)
		{
			if (!item.collider.transform.IsChildOf(transform) && !(item.collider.GetComponentInParent<Character>() != null))
			{
				num2 = item.point.y;
				break;
			}
		}
		if (float.IsNaN(num2))
		{
			return;
		}
		float num3 = num - num2;
		if (num3 < 0.03f || num3 > 0.8f)
		{
			return;
		}
		foreach (Transform item2 in transform)
		{
			item2.position += Vector3.down * num3;
		}
		letDown++;
		Plugin.Instance.LoggerGarden("Quest item " + Utils.GetPrefabName(gameObject) + " hung " + num3.ToString("F2") + " m above the ground: let down.");
	}
}
