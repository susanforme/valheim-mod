using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Player), "LateUpdate")]
public static class Player_LateUpdate_Patch
{
	public static float spineTimer = 0.5f;

	private static void Postfix(Player __instance)
	{
		if (Player.m_localPlayer != __instance)
		{
			return;
		}
		NockedArrow.LateUpdate(__instance);
		if (PlayerBody.spine == null)
		{
			VisEquipment visEquipment = __instance.m_visEquipment;
			if (visEquipment == null || visEquipment.m_bodyModel == null || visEquipment.m_bodyModel.bones == null)
			{
				return;
			}
			PlayerBody.spine = visEquipment.m_bodyModel.bones.SingleOrDefault((Transform x) => x != null && x.name == "Spine");
			if (PlayerBody.spine == null)
			{
				return;
			}
		}
		ItemDrop.ItemData leftItem = __instance.m_leftItem;
		Rigidbody body = __instance.m_body;
		if (leftItem != null && leftItem.m_shared != null && leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow && (bool)body && PlayerBody.onBowDrawing)
		{
			spineTimer = 0.5f;
			float y = __instance.m_eye.transform.rotation.eulerAngles.y + 90f;
			PlayerBody.spine.rotation = Quaternion.Euler(PlayerBody.spine.rotation.eulerAngles.x, y, __instance.m_eye.transform.rotation.eulerAngles.x);
		}
		else if (spineTimer > 0f)
		{
			spineTimer -= Time.deltaTime;
			float y2 = __instance.m_eye.transform.rotation.eulerAngles.y + 90f;
			PlayerBody.spine.rotation = Quaternion.Euler(PlayerBody.spine.rotation.eulerAngles.x, y2, __instance.m_eye.transform.rotation.eulerAngles.x);
		}
	}
}
