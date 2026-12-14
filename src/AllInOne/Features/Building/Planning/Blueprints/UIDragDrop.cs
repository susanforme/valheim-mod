using UnityEngine;
using UnityEngine.EventSystems;

namespace PlanBuild.Blueprints;

public class UIDragDrop : MonoBehaviour, IDragHandler, IEventSystemHandler
{
	private Canvas canvas;

	private RectTransform rectTransform;

	private void Awake()
	{
		rectTransform = base.transform as RectTransform;
		Transform parent = base.transform.parent;
		do
		{
			canvas = parent.GetComponent<Canvas>();
			parent = parent.parent;
		}
		while (canvas == null);
	}

	public void OnDrag(PointerEventData eventData)
	{
		rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
	}
}
