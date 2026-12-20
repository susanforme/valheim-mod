using HarmonyLib;
using TMPro;
using UnityEngine;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(MessageHud), "Awake")]
public class MessageHud_Awake_Patch
{
	public static void Postfix(MessageHud __instance)
	{
		__instance.m_biomeFoundPrefab.transform.Find("UnlockMessage/Title").GetComponent<TMP_Text>().rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 800f);
	}
}
