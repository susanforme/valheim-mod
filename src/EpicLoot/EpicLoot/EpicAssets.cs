using System.Collections.Generic;
using System.Reflection;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot;

public sealed class EpicAssets
{
	public static AssetBundle AssetBundle;

	public static Dictionary<string, Object> AssetCache = new Dictionary<string, Object>();

	public static Sprite EquippedSprite;

	public static Sprite AugaEquippedSprite;

	public static Sprite GenericSetItemSprite;

	public static Sprite AugaSetItemSprite;

	public static Sprite GenericItemBgSprite;

	public static Sprite AugaItemBgSprite;

	public static GameObject[] MagicItemLootBeamPrefabs = new GameObject[Rarities.Count];

	public static Sprite SmallButtonEnchantOverlay;

	public static Sprite DodgeBuffSprite;

	public static AudioClip[] MagicItemDropSFX = new AudioClip[Rarities.Count];

	public static AudioClip ItemLoopSFX;

	public static AudioClip AugmentItemSFX;

	public static GameObject MerchantPanel;

	public static GameObject TemperPanel;

	public static Sprite MapIconTreasureMap;

	public static Sprite MapIconBounty;

	public static AudioClip AbandonBountySFX;

	public static AudioClip DoubleJumpSFX;

	public static GameObject OffSetSFX;

	public static GameObject AbilityBar;

	public static GameObject ConfigMessagePrefab;

	public static GameObject SocketMessagePrefab;

	public static SE_Stats BulwarkStatusEffect;

	public static SE_Stats BerserkerStatusEffect;

	public static SE_Stats UndyingStatusEffect;

	public static SE_Stats DodgeBuffStatusEffect;

	public static GameObject IceSpikesVFX;

	public static GameObject BulwarkMagicShieldVFX;

	public static GameObject BulwarkMagicShieldSFX;

	public static GameObject BerserkerVFX;

	public static GameObject BerserkerSFX;

	public static GameObject UndyingVFX;

	public static GameObject UndyingSFX;

	public static GameObject DodgeBuffSFX;

	public const string Undying_SE_Name = "UndyingStatusEffect";

	public const string Bulwark_SE_Name = "BulwarkStatusEffect";

	public const string Berserker_SE_Name = "BerserkerStatusEffect";

	public const string DodgeBuff_SE_Name = "DodgeBuffStatusEffect";

	public const string ExplosiveArrow = "EL_ExplosiveArrow";

	public const string DummyName = "EL_DummyPrefab";

	public static GameObject DummyPrefab()
	{
		return PrefabManager.Instance.GetPrefab("EL_DummyPrefab");
	}

	public static bool AssertAssetIntegrety()
	{
		bool result = true;
		FieldInfo[] fields = typeof(EpicAssets).GetFields();
		foreach (FieldInfo fieldInfo in fields)
		{
			if (fieldInfo.GetValue(fieldInfo) == null)
			{
				EpicLoot.LogWarning("Asset for field " + fieldInfo.Name + " is null! This may cause problems.");
				result = false;
			}
		}
		return result;
	}
}
