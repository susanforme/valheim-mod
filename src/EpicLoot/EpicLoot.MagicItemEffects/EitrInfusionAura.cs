using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class EitrInfusionAura : MonoBehaviour
{
	private struct AccentSource(string prefab, string branch, float scale)
	{
		public readonly string Prefab = prefab;

		public readonly string Branch = branch;

		public readonly float Scale = scale;
	}

	private const float FadeSeconds = 3f;

	private const float QuietSeconds = 1f;

	private static readonly Color[] Colors = new Color[4]
	{
		new Color(0.55f, 0.4f, 1f),
		new Color(1f, 0.5f, 0.15f),
		new Color(0.45f, 0.85f, 1f),
		new Color(0.6f, 0.7f, 1f)
	};

	private static readonly float[] LightIntensities = new float[4] { 0.8f, 1.2f, 0.8f, 1f };

	private const float LightRange = 3f;

	private const float GlowMinSize = 0.1f;

	private const float GlowMaxSize = 0.28f;

	private const float GlowAlpha = 0.3f;

	private const float GlowRate = 40f;

	private const float EitrGlowRate = 70f;

	private static readonly AccentSource[][] Accents = new AccentSource[4][]
	{
		new AccentSource[0],
		new AccentSource[2]
		{
			new AccentSource("SwordDyrnwyn", "Burny vfx", 1f),
			new AccentSource("Torch", "fx_Torch_Carried", 0.6f)
		},
		new AccentSource[1]
		{
			new AccentSource("vfx_Freezing", null, 0.3f)
		},
		new AccentSource[1]
		{
			new AccentSource("fx_Lightning", null, 0.3f)
		}
	};

	private static GameObject _templateRoot;

	private static readonly GameObject[] Templates = new GameObject[4];

	private Player _player;

	private int _shown;

	private GameObject _weapon;

	private GameObject _aura;

	private float _startTime;

	private void Awake()
	{
		_player = GetComponent<Player>();
		_startTime = Time.time;
	}

	private void LateUpdate()
	{
		int state = GetState();
		Transform hand = null;
		GameObject gameObject = ((state > 0) ? WeaponAuraKit.GetWeaponModel(((Humanoid)_player).m_visEquipment, out hand) : null);
		if (state != _shown || !(gameObject == _weapon))
		{
			EitrInfusion.Element element = (EitrInfusion.Element)(state - 1);
			bool num = state > 0 && state != _shown && Time.time - _startTime >= 1f;
			_shown = state;
			_weapon = gameObject;
			if (_aura != null)
			{
				_aura.AddComponent<AuraFade>().Begin(3f);
			}
			_aura = ((gameObject != null) ? Attach(gameObject, hand, element) : null);
			if (num)
			{
				EitrInfusion.PlayIgnite(element, (gameObject != null) ? gameObject.transform.position : _player.GetCenterPoint());
			}
		}
	}

	private int GetState()
	{
		ZDO zDO = ((_player != null && ((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null);
		if (zDO == null || _player.IsDead())
		{
			return 0;
		}
		int num = zDO.GetInt(EitrInfusion.AuraZdoHash);
		if (num <= 0 || num > 4)
		{
			return 0;
		}
		return num;
	}

	internal static void BuildTemplates()
	{
		if (!(_templateRoot != null) && !(ZNetScene.instance == null))
		{
			_templateRoot = new GameObject("EL_EitrInfusionAuras");
			_templateRoot.SetActive(value: false);
			Object.DontDestroyOnLoad(_templateRoot);
			ParticleSystem particleSystem = WeaponAuraKit.FindGlowSource();
			if (particleSystem == null)
			{
				EpicLoot.LogWarning("[EitrInfusion] found no weapon with an upgrade glow to copy; auras show without one.");
			}
			for (int i = 0; i < Templates.Length; i++)
			{
				Templates[i] = BuildTemplate((EitrInfusion.Element)i, particleSystem);
			}
		}
	}

	private static GameObject BuildTemplate(EitrInfusion.Element element, ParticleSystem glowSource)
	{
		Transform frame = WeaponAuraKit.NewTemplate(_templateRoot.transform, $"EL_EitrInfusionAura_{element}", out var root);
		if (glowSource != null)
		{
			WeaponAuraKit.AddGlow(glowSource, frame, Colors[(int)element], 0.3f, 0.1f, 0.28f, (element == EitrInfusion.Element.None) ? 70f : 40f);
		}
		bool flag = Accents[(int)element].Length == 0;
		AccentSource[] array = Accents[(int)element];
		for (int i = 0; i < array.Length; i++)
		{
			if (CopyAccent(array[i], frame))
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			EpicLoot.LogWarning($"[EitrInfusion] found none of the {element} aura's particles; it shows the glow only.");
		}
		WeaponAuraKit.AddLight(frame, Colors[(int)element], LightIntensities[(int)element], 3f);
		root.SetActive(value: false);
		return root;
	}

	private static bool CopyAccent(AccentSource source, Transform frame)
	{
		GameObject gameObject = WeaponAuraKit.FindPrefab(source.Prefab);
		Transform branch;
		if (gameObject == null)
		{
			branch = null;
		}
		else
		{
			branch = ((source.Branch == null) ? gameObject.transform : WeaponAuraKit.FindDeep(gameObject.transform, source.Branch));
		}
		return WeaponAuraKit.CopyBranch(branch, frame, source.Scale, includeRoot: false, clampLifetime: false).Count > 0;
	}

	private static GameObject Attach(GameObject weapon, Transform hand, EitrInfusion.Element element)
	{
		BuildTemplates();
		GameObject gameObject = Templates[(int)element];
		if (!(gameObject != null))
		{
			return null;
		}
		return WeaponAuraKit.AttachFitted(gameObject, weapon, hand);
	}
}
