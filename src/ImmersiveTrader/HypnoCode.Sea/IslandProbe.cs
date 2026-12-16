using System;
using System.Text;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class IslandProbe : MonoBehaviour
{
	private SeaIsland island;

	private float next = 6f;

	private int reports;

	internal void Init(SeaIsland owner)
	{
		island = owner;
	}

	private void Update()
	{
		if (island == null || reports >= 4 || Time.time < next)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			Vector3 vector = localPlayer.transform.position - transform.position;
			vector.y = 0f;
			if (!(vector.magnitude > 70f) && localPlayer.IsOnGround())
			{
				next = Time.time + 20f;
				reports++;
				SeaLog.Info(Dump(island, localPlayer.transform.position));
			}
		}
	}

	private static string Path(Transform t)
	{
		string text = t.name;
		for (int i = 0; i < 2; i++)
		{
			if (!(t.parent != null))
			{
				break;
			}
			t = t.parent;
			text = t.name + "/" + text;
		}
		return text;
	}

	internal static string Dump(SeaIsland island, Vector3 p)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Transform transform = island.transform;
		Vector3 vector = transform.InverseTransformPoint(p);
		stringBuilder.Append("probe " + island.Kind + ": player at y " + p.y.ToString("0.00") + " (island root y " + transform.position.y.ToString("0.00") + ", " + vector.x.ToString("0") + ", " + vector.z.ToString("0") + " from its middle)\n");
		Land ground = island.Ground;
		if (ground != null)
		{
			stringBuilder.Append("  the island's own height there: y " + (transform.position.y + ground.Height(vector.x, vector.z)).ToString("0.00") + "\n");
		}
		stringBuilder.Append("  water surface y " + SeaWater.Surface(p).ToString("0.00") + ", the real terrain of the zone y " + ((ZoneSystem.instance != null) ? ZoneSystem.instance.GetGroundHeight(p).ToString("0.00") : "?") + "\n");
		RaycastHit[] array = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 7f, -1, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		for (int num = 0; num < array.Length && num < 6; num++)
		{
			stringBuilder.Append("  physics under him: " + Path(array[num].collider.transform) + " layer " + LayerMask.LayerToName(array[num].collider.gameObject.layer) + " y " + array[num].point.y.ToString("0.00") + " normal.y " + array[num].normal.y.ToString("0.00") + "\n");
		}
		Vector3 vector2 = new Vector3(p.x, p.y + 0.45f, p.z);
		int num2 = 0;
		Renderer[] componentsInChildren = transform.GetComponentsInChildren<Renderer>(includeInactive: false);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer == null || renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
			{
				continue;
			}
			Bounds bounds = renderer.bounds;
			if (!(vector2.x < bounds.min.x) && !(vector2.x > bounds.max.x) && !(vector2.z < bounds.min.z) && !(vector2.z > bounds.max.z) && !(bounds.max.y < p.y - 0.1f) && !(bounds.min.y > p.y + 1.4f) && (!(bounds.size.x < 3f) || !(bounds.size.z < 3f)))
			{
				num2++;
				if (num2 <= 12)
				{
					string text = ((renderer.sharedMaterial != null && renderer.sharedMaterial.shader != null) ? renderer.sharedMaterial.shader.name : "none");
					stringBuilder.Append("  renderer over him: " + Path(renderer.transform) + " shader " + text + " layer " + LayerMask.LayerToName(renderer.gameObject.layer) + " y " + bounds.min.y.ToString("0.00") + ".." + bounds.max.y.ToString("0.00") + " size " + bounds.size.x.ToString("0") + "x" + bounds.size.z.ToString("0") + " enabled " + renderer.enabled + " visible " + renderer.isVisible + "\n");
				}
			}
		}
		stringBuilder.Append("  " + num2 + " big renderer(s) of the island cover that place from his feet to his chest\n");
		stringBuilder.Append("  " + Land.Report("", p));
		return stringBuilder.ToString();
	}
}
