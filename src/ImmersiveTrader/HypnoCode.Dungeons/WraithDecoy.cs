using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class WraithDecoy : MonoBehaviour, IDestructible
{
	internal MireWraith Owner;

	internal int Index;

	internal bool Gone;

	private Material material;

	private Renderer render;

	private float shown;

	private float fade = 1f;

	private Transform bodyRoot;

	private float bottom;

	private float scale;

	private bool skinned;

	internal static WraithDecoy Make(MireWraith owner, int index, Vector3 at, Vector3 centre, float radius, float height)
	{
		GameObject gameObject = new GameObject(Host.Id("TD_WraithPhantom") + index);
		gameObject.transform.position = at;
		Vector3 vector = centre - at;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.01f)
		{
			gameObject.transform.rotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
		}
		int num = LayerMask.NameToLayer("character_ghost");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
		capsuleCollider.direction = 1;
		capsuleCollider.height = height;
		capsuleCollider.radius = radius;
		capsuleCollider.center = new Vector3(0f, height / 2f, 0f);
		WraithDecoy wraithDecoy = gameObject.AddComponent<WraithDecoy>();
		wraithDecoy.Owner = owner;
		wraithDecoy.Index = index;
		wraithDecoy.bottom = 0f;
		wraithDecoy.scale = height / 2f;
		if (MireWraith.PhantomPrefab != null)
		{
			GameObject gameObject2 = Object.Instantiate(MireWraith.PhantomPrefab, gameObject.transform, worldPositionStays: false);
			gameObject2.name = "body";
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			DonorRig component = gameObject2.GetComponent<DonorRig>();
			if (component != null && component.Skin != null)
			{
				component.Skin.shadowCastingMode = ShadowCastingMode.Off;
				component.Skin.receiveShadows = false;
				wraithDecoy.material = component.Skin.material;
				wraithDecoy.render = component.Skin;
				wraithDecoy.skinned = true;
				Animator animator = component.Animator;
				if (animator != null)
				{
					animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
					animator.Update(Random.value * 2f);
				}
			}
		}
		if (!wraithDecoy.skinned)
		{
			Mesh mesh = Models.Mesh("ghost");
			GameObject gameObject3 = new GameObject("body");
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.transform.localScale = Vector3.one * wraithDecoy.scale;
			gameObject3.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
			wraithDecoy.bodyRoot = gameObject3.transform;
			if (mesh != null)
			{
				gameObject3.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = gameObject3.AddComponent<MeshRenderer>();
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
				wraithDecoy.material = WraithLook.NewMaterial();
				meshRenderer.sharedMaterial = wraithDecoy.material;
				wraithDecoy.render = meshRenderer;
			}
		}
		Fx.Play("vfx_ghost_spawn", at + Vector3.up * 1.2f, Quaternion.identity, 3f);
		return wraithDecoy;
	}

	private void Update()
	{
		if (!(render == null))
		{
			fade = (Gone ? Mathf.MoveTowards(fade, 0f, Time.deltaTime * 3f) : 1f);
			shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime * 2.5f);
			float num = 0.5f + 0.08f * Mathf.Sin(Time.time * 2.4f);
			Color blue = WraithLook.Blue;
			blue.a = num * shown * fade;
			material.color = blue;
			if (bodyRoot != null)
			{
				bodyRoot.localPosition = new Vector3(0f, bottom + 0.07f * Mathf.Sin(Time.time * 1.7f), 0f);
			}
			if (Gone && fade <= 0.01f)
			{
				Object.Destroy(gameObject);
			}
		}
	}

	internal void Vanish()
	{
		if (!Gone)
		{
			Gone = true;
			Collider component = GetComponent<Collider>();
			if (component != null)
			{
				component.enabled = false;
			}
			Fx.Play("vfx_ghost_death", transform.position + Vector3.up * 1.2f, Quaternion.identity, 3f, 0.9f);
		}
	}

	internal void Remove()
	{
		Gone = true;
		Object.Destroy(gameObject);
	}

	public void Damage(HitData hit)
	{
		if (!Gone && !(Owner == null))
		{
			Vanish();
			Fx.Play("sfx_ghost_hurt", transform.position + Vector3.up * 1.2f, Quaternion.identity, 3f);
			Owner.PhantomStruck(Index);
		}
	}

	public DestructibleType GetDestructibleType()
	{
		return DestructibleType.Character;
	}
}
