using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class ExitDoor
{
	private sealed class ExitRun : MonoBehaviour
	{
		internal void Begin(Player player, Transform root, bool dance)
		{
			StartCoroutine(Run(player, root, dance));
		}

		private IEnumerator Run(Player player, Transform root, bool dance)
		{
			leaving = true;
			player.Message(MessageHud.MessageType.Center, dance ? Host.T("The crypt lets you go.") : Host.T("You leave the crypt."));
			if (dance)
			{
				player.StartEmote("dance", oneshot: false);
			}
			Rigidbody body = player.GetComponent<Rigidbody>();
			float until = Time.time + 3f;
			while (Time.time < until && player != null && !player.IsDead())
			{
				if (dance && GameCamera.instance != null)
				{
					Vector3 vector = GameCamera.instance.transform.position - player.transform.position;
					vector.y = 0f;
					if (vector.sqrMagnitude > 0.01f)
					{
						Quaternion rotation = Quaternion.LookRotation(vector.normalized);
						player.transform.rotation = rotation;
						if (body != null)
						{
							body.rotation = rotation;
						}
					}
				}
				yield return null;
			}
			leaving = false;
			if (player == null || player.IsDead())
			{
				yield break;
			}
			if (dance && stopEmote != null)
			{
				try
				{
					stopEmote.Invoke(player, null);
				}
				catch
				{
				}
			}
			Travel.GoBack(player, root);
			DungeonRun.End(player);
			UnityEngine.Object.Destroy(this);
		}

		private void OnDestroy()
		{
			leaving = false;
		}
	}

	internal const float Delay = 3f;

	private static bool leaving;

	private static readonly MethodInfo stopEmote = AccessTools.Method(typeof(Player), "StopEmote");

	internal static void Make(Transform root, Vector3 position, Quaternion rotation, float scale = 1f)
	{
		GameObject gate = new GameObject("ExitPortal");
		gate.transform.SetParent(root, worldPositionStays: false);
		gate.transform.localPosition = position;
		gate.transform.localRotation = rotation;
		if (!ThornGate(gate.transform, 3.2f * scale))
		{
			Swirl(gate.transform, 1.25f * scale);
		}
		GameObject gameObject = Scenery.Body("ExitUse", root, position + rotation * new Vector3(0f, 1.5f * scale, 0.1f), new Vector3(2.2f * scale, 3f * scale, 0.3f), "piece_nonsolid");
		gameObject.transform.localRotation = rotation;
		Use.On(gameObject, Host.T("Portal"), () => (!leaving) ? Host.T("Leave the crypt") : "", (Humanoid user) =>
		{
			Player player = user as Player;
			if (player == null || leaving || player != Player.m_localPlayer)
			{
				return false;
			}
			bool dance = false;
			TorchPuzzle[] componentsInChildren = root.GetComponentsInChildren<TorchPuzzle>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if (componentsInChildren[i].Solved)
				{
					dance = true;
				}
			}
			gate.AddComponent<ExitRun>().Begin(player, root, dance);
			return true;
		});
	}

	internal static bool ThornGate(Transform parent, float opening)
	{
		try
		{
			Type type = null;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				type = assemblies[i].GetType("ChildrenOfTheAncientHeart.CoahThornGate", throwOnError: false);
				if (type != null)
				{
					break;
				}
			}
			MethodInfo methodInfo = ((type != null) ? type.GetMethod("Make", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null);
			if (methodInfo == null)
			{
				return false;
			}
			Component component = methodInfo.Invoke(null, new object[3]
			{
				parent,
				Vector3.zero,
				opening
			}) as Component;
			if (component == null)
			{
				return false;
			}
			FieldInfo field = component.GetType().GetField("Lit", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(component, true);
			}
			return true;
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung exit: COAH's thorn gate failed (" + ex.Message + "), the swirl instead.");
			return false;
		}
	}

	internal static void Swirl(Transform parent, float scale)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("portal_wood") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("_target_found_red") : null);
		if (transform == null)
		{
			Host.Log.LogWarning("IT dung exit: portal_wood/_target_found_red not found.");
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform.gameObject, parent, worldPositionStays: false);
		gameObject2.name = "swirl";
		gameObject2.transform.localScale = Vector3.one * scale;
		gameObject2.SetActive(value: true);
		EffectFade component = gameObject2.GetComponent<EffectFade>();
		if (component != null)
		{
			component.SetActive(active: false);
			component.SetActive(active: true);
		}
		ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			obj.gameObject.SetActive(value: true);
			ParticleSystem.EmissionModule emission = obj.emission;
			emission.enabled = true;
			obj.Play(withChildren: false);
		}
		AudioSource[] componentsInChildren2 = gameObject2.GetComponentsInChildren<AudioSource>(includeInactive: true);
		foreach (AudioSource audioSource in componentsInChildren2)
		{
			audioSource.loop = true;
			if (!audioSource.isPlaying)
			{
				audioSource.Play();
			}
		}
	}
}
