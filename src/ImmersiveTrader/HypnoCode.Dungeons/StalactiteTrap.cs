using System.Collections;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class StalactiteTrap : MonoBehaviour
{
	internal RoomState State;

	internal float Trigger = 4.2f;

	internal float Damage = 30f;

	internal float Cool = 9999f;

	internal float Warn = 0.3f;

	internal float Speed = 13f;

	internal float Size = 1.8f;

	private float nextReady;

	private GameObject hanging;

	private Vector3 tipAt;

	private static int ceilingMask;

	private IEnumerator Start()
	{
		for (int tries = 0; tries < 4; tries++)
		{
			if (!(hanging == null))
			{
				break;
			}
			yield return new WaitForSeconds((tries == 0) ? 1f : 3f);
			Hang();
		}
		if (hanging == null)
		{
			Host.Log.LogWarning("IT dung stalactite trap: no ceiling over " + transform.position.ToString() + ".");
		}
	}

	private void Hang()
	{
		if (ceilingMask == 0)
		{
			ceilingMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		}
		if (Physics.Raycast(transform.position + Vector3.up * 1.2f, Vector3.up, out var hitInfo, 25f, ceilingMask, QueryTriggerInteraction.Ignore))
		{
			tipAt = new Vector3(transform.position.x, hitInfo.point.y - 3.05f * Size + 0.3f, transform.position.z);
			hanging = Scenery.Decor("caverock_ice_stalagtite_falling", transform, transform.InverseTransformPoint(tipAt), Quaternion.identity, Vector3.one * Size);
			if (!(hanging == null))
			{
				Light light = new GameObject("Glow").AddComponent<Light>();
				light.transform.SetParent(hanging.transform, worldPositionStays: false);
				light.transform.localPosition = new Vector3(0f, 1.2f, 0f);
				light.type = LightType.Point;
				light.range = 11f;
				light.intensity = 1.5f;
				light.color = new Color(0.55f, 0.82f, 1f);
				light.shadows = LightShadows.None;
			}
		}
	}

	private void Update()
	{
		if (hanging == null || !hanging.activeSelf || Time.time < nextReady)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead())
		{
			Vector3 position = localPlayer.transform.position;
			float num = position.y - transform.position.y;
			if (!(num < -2f) && !(num > 4f) && !(new Vector2(position.x - tipAt.x, position.z - tipAt.z).magnitude > Trigger))
			{
				nextReady = Time.time + Cool;
				StartCoroutine(Fall());
			}
		}
	}

	private IEnumerator Fall()
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("caverock_ice_stalagtite_falling") : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung stalactite trap: the game has no caverock_ice_stalagtite_falling.");
			yield break;
		}
		hanging.SetActive(value: false);
		GameObject go = Object.Instantiate(gameObject, tipAt, Quaternion.identity);
		go.transform.localScale = Vector3.one * Size;
		Rigidbody body = go.GetComponent<Rigidbody>();
		if (body != null)
		{
			body.isKinematic = true;
		}
		ImpactEffect component = go.GetComponent<ImpactEffect>();
		if (component != null)
		{
			component.m_damages = default;
		}
		Fx.Play("vfx_RockDestroyed", tipAt + Vector3.up * 3f * Size, Quaternion.identity, 3f, 0.6f);
		Fx.Play("sfx_rock_wall_crumble", tipAt + Vector3.up * 2f, Quaternion.identity, 4f);
		Fx.Shake(tipAt, 20f, 0.1f);
		float until = Time.time + Warn;
		while (Time.time < until && go != null)
		{
			go.transform.position = tipAt + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f));
			yield return null;
		}
		if (go != null)
		{
			go.transform.position = tipAt;
			if (body != null)
			{
				body.isKinematic = false;
				body.linearVelocity = Vector3.down * Speed;
			}
			StalactiteStrike stalactiteStrike = go.AddComponent<StalactiteStrike>();
			stalactiteStrike.Damage = Damage;
			stalactiteStrike.Radius = 0.55f * Size + 0.4f;
			StartCoroutine(Remove(go));
		}
		if (Cool < 9000f)
		{
			yield return new WaitForSeconds(Cool);
			if (hanging != null)
			{
				hanging.SetActive(value: true);
			}
		}
	}

	private static IEnumerator Remove(GameObject go)
	{
		yield return new WaitForSeconds(4f);
		if (go != null && ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(go);
		}
	}
}
