using System;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public class UniqueRunePulse : MonoBehaviour
{
	private const float AlphaFloor = 0.7f;

	private const float Speed = 0.5f;

	private Image _image;

	private Color _base;

	public static void Apply(Image marker, Color color, bool pulse)
	{
		UniqueRunePulse uniqueRunePulse = marker.GetComponent<UniqueRunePulse>();
		if (!pulse)
		{
			if (uniqueRunePulse != null)
			{
				uniqueRunePulse.enabled = false;
			}
			marker.color = color;
			return;
		}
		if (uniqueRunePulse == null)
		{
			uniqueRunePulse = marker.gameObject.AddComponent<UniqueRunePulse>();
		}
		uniqueRunePulse._image = marker;
		uniqueRunePulse._base = color;
		uniqueRunePulse.enabled = true;
	}

	private void LateUpdate()
	{
		if (!(_image == null))
		{
			float num = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.5f * 2f * UnityEngine.Mathf.PI);
			Color color = _base;
			color.a *= 0.7f + 0.3f * num;
			_image.color = color;
		}
	}

	private void OnDisable()
	{
		if (_image != null)
		{
			_image.color = _base;
		}
	}
}
