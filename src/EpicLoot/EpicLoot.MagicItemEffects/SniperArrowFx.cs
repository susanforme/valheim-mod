using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class SniperArrowFx : MonoBehaviour
{
	private const float FadeSeconds = 0.6f;

	private Transform _target;

	private bool _fading;

	internal static void Attach(Projectile projectile, bool local)
	{
		if (SniperVisuals.Drawn && !(projectile == null) && !(projectile.GetComponent<SniperArrowMarker>() != null))
		{
			SniperVisuals.BuildTemplates();
			GameObject arrowTemplate = SniperVisuals.ArrowTemplate;
			SniperArrowMarker sniperArrowMarker = projectile.gameObject.AddComponent<SniperArrowMarker>();
			sniperArrowMarker.Local = local;
			if (!(arrowTemplate == null))
			{
				Transform transform = projectile.transform;
				GameObject gameObject = Object.Instantiate(arrowTemplate, transform.position, transform.rotation);
				gameObject.name = arrowTemplate.name;
				SniperArrowFx component = gameObject.GetComponent<SniperArrowFx>();
				component._target = transform;
				sniperArrowMarker.Fx = component;
			}
		}
	}

	private void LateUpdate()
	{
		if (!_fading)
		{
			if (_target == null)
			{
				Fade();
			}
			else
			{
				transform.SetPositionAndRotation(_target.position, _target.rotation);
			}
		}
	}

	internal void Fade()
	{
		if (!_fading)
		{
			_fading = true;
			gameObject.AddComponent<AuraFade>().Begin(0.6f);
		}
	}
}
