using System;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Components;

public sealed class RelicVfx : MonoBehaviour
{
	public string ItemId = "";

	private void Start()
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		RelicDefinition relicDefinition = RelicCatalog.Find(ItemId);
		if (relicDefinition == null || relicDefinition.Kind == RelicKind.Token)
		{
			return;
		}
		try
		{
			bool flag = relicDefinition.Kind == RelicKind.Core;
			string effect = (flag ? "vfx_Potion_health_medium" : "vfx_HitSparks");
			GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(effect) : null);
			gameObject = (gameObject ? gameObject : PrefabManager.Instance.GetPrefab(effect));
			if (!gameObject & flag)
			{
				GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab("MeadHealthMedium");
				gameObject = (gameObject2 ? gameObject2.GetComponent<ItemDrop>().m_itemData.m_shared.m_consumeStatusEffect : null)?.m_startEffects.m_effectPrefabs.FirstOrDefault((EffectList.EffectData x) => (bool)x.m_prefab && x.m_prefab.name == effect)?.m_prefab;
			}
			if (!gameObject)
			{
				throw new InvalidOperationException("Missing native effect " + effect);
			}
			Transform transform = base.transform.Find(relicDefinition.Asset) ?? base.transform.Find("attach/" + relicDefinition.Asset);
			if (!transform)
			{
				throw new InvalidOperationException("Missing relic visual " + relicDefinition.Asset);
			}
			int num = RelicCatalog.ColorHex(relicDefinition);
			Color tint = new Color((float)((num >> 16) & 0xFF) / 255f, (float)((num >> 8) & 0xFF) / 255f, (float)(num & 0xFF) / 255f);
			RelicParticles.Attach(transform, gameObject, tint, flag, transform.GetComponent<MeshFilter>().sharedMesh.bounds);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Relic VFX " + ItemId + ": " + ex.Message);
		}
	}
}
