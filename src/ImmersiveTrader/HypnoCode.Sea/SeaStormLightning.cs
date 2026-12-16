using System.Collections;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaStormLightning
{
	private static Thunder current;

	internal static Thunder Find()
	{
		if (current == null)
		{
			current = Object.FindObjectOfType<Thunder>();
		}
		return current;
	}

	internal static void Remember(Thunder thunder)
	{
		current = thunder;
	}

	internal static bool Strike(Vector3 water, float distance, bool thunder)
	{
		Thunder thunder2 = Find();
		if (thunder2 == null || thunder2.m_flashEffect == null)
		{
			return false;
		}
		Vector3 vector = water + Vector3.up * thunder2.m_flashAltitude;
		GameObject[] array = thunder2.m_flashEffect.Create(vector, Quaternion.identity);
		Player localPlayer = Player.m_localPlayer;
		if (array != null && localPlayer != null)
		{
			Quaternion rotation = Quaternion.LookRotation((localPlayer.transform.position - vector).normalized);
			GameObject[] array2 = array;
			foreach (GameObject gameObject in array2)
			{
				if (!(gameObject == null))
				{
					Light[] componentsInChildren = gameObject.GetComponentsInChildren<Light>();
					for (int j = 0; j < componentsInChildren.Length; j++)
					{
						componentsInChildren[j].transform.rotation = rotation;
					}
				}
			}
		}
		if (thunder && distance < 400f && SeaEventClient.Instance != null && thunder2.m_thunderEffect != null)
		{
			SeaEventClient.Instance.StartCoroutine(ThunderLater(thunder2, vector));
		}
		return array != null;
	}

	private static IEnumerator ThunderLater(Thunder t, Vector3 at)
	{
		yield return new WaitForSeconds(Random.Range(t.m_thunderDelayMin, t.m_thunderDelayMax));
		if (t != null)
		{
			t.m_thunderEffect.Create(at, Quaternion.identity);
		}
	}
}
