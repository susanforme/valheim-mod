using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode;

public sealed class UiButtonTint : MonoBehaviour
{
	public Button Target;

	public TMP_Text Label;

	public Color Colour;

	public GameObject Edge;

	private void Update()
	{
		if (!(Target == null))
		{
			bool interactable = Target.interactable;
			if (Label != null)
			{
				Label.color = (interactable ? Colour : new Color(0.5f, 0.48f, 0.45f, 1f));
			}
			if (Edge != null && Edge.activeSelf != interactable)
			{
				Edge.SetActive(interactable);
			}
		}
	}
}
