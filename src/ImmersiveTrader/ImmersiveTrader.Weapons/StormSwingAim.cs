using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal sealed class StormSwingAim : MonoBehaviour
{
	private const float Ease = 8f;

	private const float PitchSpeed = 12f;

	private Player player;

	private Transform spine;

	private float weight;

	private float smoothPitch;

	private Quaternion baseLocal;

	private Quaternion applied;

	private bool hasApplied;

	private void Awake()
	{
		player = GetComponent<Player>();
	}

	private static bool StormInHand(Player p)
	{
		ItemDrop.ItemData currentWeapon = p.GetCurrentWeapon();
		if (currentWeapon != null && currentWeapon.m_shared != null)
		{
			return currentWeapon.m_shared.m_name == BjornStaff.ItemName(BjornStaff.Variants[0]);
		}
		return false;
	}

	private static Transform Find(Transform root, string name)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == name)
			{
				return transform;
			}
		}
		return null;
	}

	private void LateUpdate()
	{
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		bool flag = player.InAttack() && StormInHand(player);
		weight = Mathf.MoveTowards(weight, flag ? 1f : 0f, Time.deltaTime * 8f);
		if (spine == null)
		{
			if (weight <= 0f)
			{
				return;
			}
			spine = Find(player.transform, "Spine1");
			if (spine == null)
			{
				return;
			}
		}
		if (weight <= 0f)
		{
			if (hasApplied)
			{
				if (Quaternion.Angle(spine.localRotation, applied) < 0.05f)
				{
					spine.localRotation = baseLocal;
				}
				hasApplied = false;
			}
		}
		else
		{
			Quaternion localRotation = spine.localRotation;
			Quaternion quaternion = (baseLocal = ((hasApplied && Quaternion.Angle(localRotation, applied) < 0.05f) ? baseLocal : localRotation));
			float num = Mathf.Asin(Mathf.Clamp(player.GetLookDir().y, -1f, 1f)) * 57.29578f;
			smoothPitch = (hasApplied ? Mathf.Lerp(smoothPitch, num, 1f - Mathf.Exp(-12f * Time.deltaTime)) : num);
			Quaternion quaternion2 = ((spine.parent != null) ? spine.parent.rotation : Quaternion.identity);
			Quaternion quaternion3 = Quaternion.AngleAxis((0f - smoothPitch) * weight, player.transform.right) * (quaternion2 * quaternion);
			applied = Quaternion.Inverse(quaternion2) * quaternion3;
			spine.localRotation = applied;
			hasApplied = true;
		}
	}
}
