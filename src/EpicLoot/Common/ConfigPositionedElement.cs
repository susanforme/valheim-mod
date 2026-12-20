using BepInEx.Configuration;
using UnityEngine;

namespace Common;

public class ConfigPositionedElement : MonoBehaviour
{
	public ConfigEntry<TextAnchor> AnchorConfig;

	public ConfigEntry<Vector2> PositionConfig;

	protected RectTransform _rt;

	protected TextAnchor _currentAnchor;

	public virtual void Awake()
	{
		_rt = (RectTransform)transform;
		EnsureCorrectPosition();
	}

	public virtual void Update()
	{
		EnsureCorrectPosition();
	}

	public virtual void EnsureCorrectPosition()
	{
		if (AnchorConfig != null && PositionConfig != null && (_currentAnchor != AnchorConfig.Value || !(_rt.anchoredPosition == PositionConfig.Value)))
		{
			_currentAnchor = AnchorConfig.Value;
			switch (_currentAnchor)
			{
			case TextAnchor.UpperLeft:
			{
				RectTransform rt17 = _rt;
				RectTransform rt18 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0f, 1f));
				Vector2 pivot = (rt18.anchorMin = vector);
				rt17.pivot = pivot;
				break;
			}
			case TextAnchor.UpperCenter:
			{
				RectTransform rt15 = _rt;
				RectTransform rt16 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0.5f, 1f));
				Vector2 pivot = (rt16.anchorMin = vector);
				rt15.pivot = pivot;
				break;
			}
			case TextAnchor.UpperRight:
			{
				RectTransform rt13 = _rt;
				RectTransform rt14 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(1f, 1f));
				Vector2 pivot = (rt14.anchorMin = vector);
				rt13.pivot = pivot;
				break;
			}
			case TextAnchor.MiddleLeft:
			{
				RectTransform rt11 = _rt;
				RectTransform rt12 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0f, 0.5f));
				Vector2 pivot = (rt12.anchorMin = vector);
				rt11.pivot = pivot;
				break;
			}
			case TextAnchor.MiddleCenter:
			{
				RectTransform rt9 = _rt;
				RectTransform rt10 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0.5f, 0.5f));
				Vector2 pivot = (rt10.anchorMin = vector);
				rt9.pivot = pivot;
				break;
			}
			case TextAnchor.MiddleRight:
			{
				RectTransform rt7 = _rt;
				RectTransform rt8 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(1f, 0.5f));
				Vector2 pivot = (rt8.anchorMin = vector);
				rt7.pivot = pivot;
				break;
			}
			case TextAnchor.LowerLeft:
			{
				RectTransform rt5 = _rt;
				RectTransform rt6 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0f, 0f));
				Vector2 pivot = (rt6.anchorMin = vector);
				rt5.pivot = pivot;
				break;
			}
			case TextAnchor.LowerCenter:
			{
				RectTransform rt3 = _rt;
				RectTransform rt4 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(0.5f, 0f));
				Vector2 pivot = (rt4.anchorMin = vector);
				rt3.pivot = pivot;
				break;
			}
			case TextAnchor.LowerRight:
			{
				RectTransform rt = _rt;
				RectTransform rt2 = _rt;
				Vector2 vector = (_rt.anchorMax = new Vector2(1f, 0f));
				Vector2 pivot = (rt2.anchorMin = vector);
				rt.pivot = pivot;
				break;
			}
			}
			_rt.anchoredPosition = PositionConfig.Value;
		}
	}
}
