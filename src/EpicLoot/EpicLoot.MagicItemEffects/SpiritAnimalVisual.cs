using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public class SpiritAnimalVisual : MonoBehaviour
{
	private const string SourcePrefab = "Wolf_spiritcaller";

	private const string MarkerSuffix = " (ELSpirit)";

	private const float WatchSeconds = 3f;

	private const float WatchInterval = 0.25f;

	private const float ExpireGraceSeconds = 2f;

	private static readonly int MainTex = Shader.PropertyToID("_MainTex");

	private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");

	private static readonly int SkinBumpMap = Shader.PropertyToID("_SkinBumpMap");

	private static readonly int TintColor = Shader.PropertyToID("_TintColor");

	private static readonly Color SpiritTint = new Color(0.64f, 3f, 0.8f, 1f);

	private static Material _baseMaterial;

	private static bool _baseMissingLogged;

	private static readonly Dictionary<(Texture, Texture, Vector4), Material> Materials = new Dictionary<(Texture, Texture, Vector4), Material>();

	private static readonly HashSet<Material> SpiritMaterials = new HashSet<Material>();

	private static readonly HashSet<Character> Instances = new HashSet<Character>();

	private Character _character;

	private bool _drawn;

	private float _watchUntil;

	private float _nextWatch;

	internal static bool IsSpiritInstance(Character character)
	{
		if (character != null)
		{
			return Instances.Contains(character);
		}
		return false;
	}

	private void Awake()
	{
		_character = GetComponent<Character>();
		_drawn = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
		if (_character != null)
		{
			Instances.Add(_character);
		}
	}

	private void OnDestroy()
	{
		Instances.Remove(_character);
	}

	internal static void ResetCache()
	{
		Materials.Clear();
		SpiritMaterials.Clear();
		_baseMaterial = null;
		_baseMissingLogged = false;
	}

	internal static void Prewarm(GameObject prefab)
	{
		Material baseMaterial = GetBaseMaterial();
		if (prefab == null || baseMaterial == null)
		{
			return;
		}
		Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer))
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (material != null && material.renderQueue < 3000 && !SpiritMaterials.Contains(material))
				{
					GetSpiritMaterial(baseMaterial, material);
				}
			}
		}
	}

	private void Start()
	{
		Growup[] componentsInChildren = GetComponentsInChildren<Growup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i]);
		}
		Procreation[] componentsInChildren2 = GetComponentsInChildren<Procreation>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.Destroy(componentsInChildren2[i]);
		}
		Container[] componentsInChildren3 = GetComponentsInChildren<Container>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			Object.Destroy(componentsInChildren3[i]);
		}
		CharacterDrop component = GetComponent<CharacterDrop>();
		if (component != null)
		{
			component.SetDropsEnabled(enabled: false);
			component.m_drops = new List<CharacterDrop.Drop>();
		}
		if (_character != null && _character.GetBaseAI() is MonsterAI monsterAI)
		{
			monsterAI.m_consumeItems = new List<ItemDrop>();
			monsterAI.m_fallAsleepDistance = 0f;
		}
		if (_drawn)
		{
			Swap();
		}
		_watchUntil = Time.time + 3f;
		InvokeRepeating("OwnerCheck", 1f, 1f);
	}

	private void Update()
	{
		if (_drawn && !(Time.time > _watchUntil) && !(Time.time < _nextWatch))
		{
			_nextWatch = Time.time + 0.25f;
			Swap();
		}
	}

	private void OwnerCheck()
	{
		ZNetView zNetView = ((_character != null) ? _character.m_nview : null);
		if (!(zNetView == null) && zNetView.IsValid() && zNetView.IsOwner() && !(ZNet.instance == null))
		{
			long num = zNetView.GetZDO().GetLong(SpiritAnimal.ExpireHash, 0L);
			if ((num != 0L && ZNet.instance.GetTime().Ticks > num + 20000000) || !SpiritAnimal.IsTracked(_character))
			{
				SpiritAnimal.Fade(_character);
			}
		}
	}

	private void Swap()
	{
		Material baseMaterial = GetBaseMaterial();
		if (baseMaterial == null)
		{
			return;
		}
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer))
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!(material == null) && material.renderQueue < 3000 && !SpiritMaterials.Contains(material))
				{
					sharedMaterials[j] = GetSpiritMaterial(baseMaterial, material);
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}

	private static Material GetSpiritMaterial(Material baseMaterial, Material source)
	{
		bool flag = source.HasProperty(MainTex);
		Texture texture = (flag ? source.GetTexture(MainTex) : null);
		Texture texture2 = (source.HasProperty(BumpMap) ? source.GetTexture(BumpMap) : null);
		Vector2 value = (flag ? source.GetTextureScale(MainTex) : Vector2.one);
		Vector2 value2 = (flag ? source.GetTextureOffset(MainTex) : Vector2.zero);
		(Texture, Texture, Vector4) key = (texture, texture2, new Vector4(value.x, value.y, value2.x, value2.y));
		if (Materials.TryGetValue(key, out var value3) && value3 != null)
		{
			return value3;
		}
		value3 = new Material(baseMaterial)
		{
			name = baseMaterial.name + " (ELSpirit)"
		};
		SpiritMaterials.Add(value3);
		if (texture != null && value3.HasProperty(MainTex))
		{
			value3.SetTexture(MainTex, texture);
			value3.SetTextureScale(MainTex, value);
			value3.SetTextureOffset(MainTex, value2);
		}
		if (value3.HasProperty(SkinBumpMap))
		{
			value3.SetTexture(SkinBumpMap, texture2);
		}
		if (value3.HasProperty(TintColor))
		{
			value3.SetColor(TintColor, SpiritTint);
		}
		Materials[key] = value3;
		return value3;
	}

	internal static Material GetBaseMaterial()
	{
		if (_baseMaterial != null)
		{
			return _baseMaterial;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("Wolf_spiritcaller") : null);
		SkinnedMeshRenderer skinnedMeshRenderer = ((gameObject != null) ? gameObject.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true) : null);
		_baseMaterial = ((skinnedMeshRenderer != null) ? skinnedMeshRenderer.sharedMaterial : null);
		if (_baseMaterial == null && !_baseMissingLogged)
		{
			_baseMissingLogged = true;
			EpicLoot.LogWarning("[SpiritAnimal] could not find the 'Wolf_spiritcaller' material; spirits look like the creature.");
		}
		return _baseMaterial;
	}
}
