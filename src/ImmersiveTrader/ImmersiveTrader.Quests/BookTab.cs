using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class BookTab : MonoBehaviour
{
	internal float Height;

	private RectTransform rt;

	private void Awake()
	{
		rt = (RectTransform)transform;
	}

	private void OnEnable()
	{
		if (!rt)
		{
			rt = (RectTransform)transform;
		}
		rt.sizeDelta = new Vector2(rt.sizeDelta.x, Height);
	}

	private void Update()
	{
		rt.sizeDelta = new Vector2(rt.sizeDelta.x, Mathf.Lerp(rt.sizeDelta.y, Height, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime)));
	}
}
