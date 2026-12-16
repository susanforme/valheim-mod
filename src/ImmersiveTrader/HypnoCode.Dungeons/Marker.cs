using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Marker : MonoBehaviour, Hoverable
{
	internal const string Prefix = "testdung_mark_";

	internal static readonly string[] Kinds = new string[53]
	{
		"water", "fall", "plate", "lever", "door", "chest", "spawner", "light", "entry", "mover",
		"torch", "boulder", "boulder_stop", "trip", "spikes", "catapult", "target", "pile", "ballista", "rope",
		"ram", "wall", "item", "switch", "lock", "axe", "mobs", "lift", "exit", "plever",
		"env", "fire", "waterface", "runes", "tp", "tpspot", "ironwall", "abyss", "lava", "trapplate",
		"trap", "kill", "barrier", "grate", "rain", "number", "halo", "vent", "gate", "stalactite",
		"slide", "runeboard", "circuit"
	};

	public string Kind = "";

	private void Start()
	{
		try
		{
			Draw();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung marker: " + ex);
		}
	}

	private void Part(string name, Vector3 at, Vector3 size, Color color)
	{
		MeshRenderer component = Scenery.Box(name, transform, at, size, "piece_nonsolid", keepCollider: true).GetComponent<MeshRenderer>();
		if (component != null && component.sharedMaterial != null)
		{
			Material material = new Material(component.sharedMaterial);
			if (material.HasProperty("_Color"))
			{
				material.color = color;
			}
			component.sharedMaterial = material;
		}
	}

	private void Arrow(Color color, float y)
	{
		Part("Arrow", new Vector3(0f, y, 0.5f), new Vector3(0.08f, 0.08f, 1f), color);
		Part("Head", new Vector3(0f, y, 1.05f), new Vector3(0.3f, 0.08f, 0.1f), color);
	}

	private void Draw()
	{
		switch (Kind)
		{
		case "water":
		{
			Color color2 = new Color(0.2f, 0.5f, 1f);
			float[] array = new float[2] { 0f, 1f };
			foreach (float y in array)
			{
				Part("Edge", new Vector3(0f, y, -0.5f), new Vector3(1f, 0.03f, 0.03f), color2);
				Part("Edge", new Vector3(0f, y, 0.5f), new Vector3(1f, 0.03f, 0.03f), color2);
				Part("Edge", new Vector3(-0.5f, y, 0f), new Vector3(0.03f, 0.03f, 1f), color2);
				Part("Edge", new Vector3(0.5f, y, 0f), new Vector3(0.03f, 0.03f, 1f), color2);
			}
			array = new float[2] { -0.5f, 0.5f };
			foreach (float x in array)
			{
				float[] array2 = new float[2] { -0.5f, 0.5f };
				foreach (float z in array2)
				{
					Part("Edge", new Vector3(x, 0.5f, z), new Vector3(0.03f, 1f, 0.03f), color2);
				}
			}
			break;
		}
		case "door":
		{
			Color color = new Color(0.2f, 0.9f, 0.3f);
			Part("Left", new Vector3(-2f, 1f, 0f), new Vector3(0.1f, 2f, 0.1f), color);
			Part("Right", new Vector3(2f, 1f, 0f), new Vector3(0.1f, 2f, 0.1f), color);
			Part("Top", new Vector3(0f, 2f, 0f), new Vector3(4f, 0.1f, 0.1f), color);
			Arrow(color, 0.1f);
			break;
		}
		case "fall":
			Part("Mark", Vector3.zero, new Vector3(0.4f, 0.15f, 0.3f), new Color(1f, 0.55f, 0.1f));
			Arrow(new Color(1f, 0.55f, 0.1f), 0f);
			break;
		case "plate":
			Part("Mark", new Vector3(0f, 0.05f, 0f), new Vector3(2f, 0.1f, 2f), new Color(1f, 0.9f, 0.2f));
			break;
		case "lever":
			Part("Mark", new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.6f, 0.15f), new Color(0.9f, 0.2f, 0.2f));
			Arrow(new Color(0.9f, 0.2f, 0.2f), 0f);
			break;
		case "chest":
			Part("Mark", new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.5f), new Color(0.9f, 0.7f, 0.2f));
			Arrow(new Color(0.9f, 0.7f, 0.2f), 0.1f);
			break;
		case "spawner":
			Part("Mark", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f), new Color(0.6f, 0.2f, 0.9f));
			break;
		case "light":
			Part("Mark", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.5f));
			break;
		case "entry":
			Part("Mark", new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 0.5f), new Color(0.9f, 0.9f, 0.9f));
			Arrow(new Color(0.9f, 0.9f, 0.9f), 0.1f);
			break;
		default:
			Part("Mark", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f), new Color(1f, 0.5f, 0.1f));
			Arrow(new Color(1f, 0.5f, 0.1f), 0.25f);
			break;
		}
	}

	public string GetHoverText()
	{
		string text = ((Kind == "water") ? (" (" + transform.localScale.x.ToString("0.#") + " x " + transform.localScale.z.ToString("0.#") + " m, " + transform.localScale.y.ToString("0.#") + " m deep)") : "");
		return "IT dung marker: " + Kind + text;
	}

	public string GetHoverName()
	{
		return "IT dung " + Kind;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}
}
