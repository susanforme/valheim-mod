using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot;

public class RarityRevealFlare : MonoBehaviour
{
	private const float PunchPeak = 0.45f;

	private static readonly float[] PunchStartScale = new float[4] { 0.94f, 0.9f, 0.87f, 0.84f };

	private static readonly float[] PunchDuration = new float[4] { 0.22f, 0.26f, 0.3f, 0.34f };

	private static readonly float[] PunchOvershoot = new float[4] { 1.02f, 1.05f, 1.08f, 1.12f };

	private RectTransform _frame;

	private int _tier;

	private float _elapsed;

	private bool _animate;

	public static void Play(RectTransform frame, int tier)
	{
		if (!(frame == null) && ELConfig.EffectRarityFlareMode != null && ELConfig.EffectRarityFlareMode.Value != EffectRarityFlare.Off)
		{
			RarityRevealFlare rarityRevealFlare = frame.GetComponent<RarityRevealFlare>();
			if (rarityRevealFlare == null)
			{
				rarityRevealFlare = frame.gameObject.AddComponent<RarityRevealFlare>();
			}
			rarityRevealFlare.Begin(frame, tier);
		}
	}

	private void Begin(RectTransform frame, int tier)
	{
		_frame = frame;
		_tier = Mathf.Clamp(tier, 0, 3);
		_elapsed = 0f;
		_animate = ELConfig.EffectRarityFlareMode.Value == EffectRarityFlare.Animated;
		_frame.localScale = (_animate ? (Vector3.one * PunchStartScale[_tier]) : Vector3.one);
	}

	private void LateUpdate()
	{
		if (_animate && !(_frame == null))
		{
			_elapsed += Time.unscaledDeltaTime;
			float num = PunchDuration[_tier];
			if (_elapsed < num)
			{
				float num2 = _elapsed / num;
				float num3 = PunchOvershoot[_tier];
				float num4 = ((num2 < 0.45f) ? Mathf.Lerp(PunchStartScale[_tier], num3, num2 / 0.45f) : Mathf.Lerp(num3, 1f, (num2 - 0.45f) / 0.55f));
				_frame.localScale = Vector3.one * num4;
			}
			else if (_frame.localScale != Vector3.one)
			{
				_frame.localScale = Vector3.one;
			}
		}
	}
}
