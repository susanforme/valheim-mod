using UnityEngine;

namespace PlanBuild.Blueprints;

internal class WorldBlueprintRune : MonoBehaviour, Interactable, Hoverable
{
	private Piece m_piece;

	public void Awake()
	{
		m_piece = GetComponent<Piece>();
	}

	private Color GetEmissionColor()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (material.HasProperty("_EmissionColor"))
				{
					return material.GetColor("_EmissionColor");
				}
			}
		}
		return Color.red;
	}

	public string GetHoverName()
	{
		return m_piece.m_name;
	}

	public string GetHoverText()
	{
		return Localization.instance.Localize(GetHoverName() + "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_world_blueprint_rune_open");
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold)
		{
			return false;
		}
		BlueprintGUI.Instance.Toggle();
		return false;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}
}
