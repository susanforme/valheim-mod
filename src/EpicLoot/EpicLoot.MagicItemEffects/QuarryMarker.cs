using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public class QuarryMarker : MonoBehaviour
{
	private const float HeightAboveTop = 0.6f;

	private const float WorldSize = 0.45f;

	private static readonly Color Tint = new Color(1f, 0.25f, 0.2f, 0.95f);

	private static Sprite _sprite;

	private static bool _spriteMissingLogged;

	public float Until;

	private Character _target;

	internal static QuarryMarker Create(Character target)
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return null;
		}
		Sprite sprite = GetSprite();
		if (sprite == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject("EL_QuarryMarker");
		SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
		spriteRenderer.sprite = sprite;
		spriteRenderer.color = Tint;
		float num = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
		if (num > 0f)
		{
			gameObject.transform.localScale = Vector3.one * (0.45f / num);
		}
		QuarryMarker quarryMarker = gameObject.AddComponent<QuarryMarker>();
		quarryMarker._target = target;
		quarryMarker.Follow();
		return quarryMarker;
	}

	private static Sprite GetSprite()
	{
		if (_sprite == null && Minimap.instance != null)
		{
			_sprite = Minimap.instance.GetSprite(Minimap.PinType.Ping);
		}
		if (_sprite == null && !_spriteMissingLogged)
		{
			_spriteMissingLogged = true;
			EpicLoot.LogWarning("[QuarryMark] could not find the minimap ping icon; marked creatures show no marker.");
		}
		return _sprite;
	}

	private void LateUpdate()
	{
		if (_target == null || _target.IsDead() || Time.time > Until)
		{
			Object.Destroy(gameObject);
		}
		else
		{
			Follow();
		}
	}

	private void Follow()
	{
		transform.position = _target.GetTopPoint() + Vector3.up * 0.6f;
		Camera mainCamera = Utils.GetMainCamera();
		if (mainCamera != null)
		{
			transform.rotation = Quaternion.LookRotation(transform.position - mainCamera.transform.position);
		}
	}
}
