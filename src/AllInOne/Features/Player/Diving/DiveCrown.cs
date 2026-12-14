// Adapted from blacks7ar VikingsDoSwim 1.4.2. See Modules.md.
using System;
using System.Linq;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using AllInOne.Diving.Utils;

namespace AllInOne.Diving.Utils
{
	public static class Helper
	{
		public static float tFloat(this float value, int digits)
		{
			double num = Math.Pow(10.0, digits);
			return (float)Math.Truncate(num * (double)value / num);
		}

		public static bool IsEnvAllowed()
		{
			return DiveSettings._EnvName != "SunkenCrypt";
		}

		public static void AddClonedObject(this ZNetScene zNetScene, GameObject gameObject, bool overWrite = true)
		{
			GameObject prefab;
			if ((prefab = zNetScene.GetPrefab(gameObject.name)) != null)
			{
				if (!overWrite)
				{
					return;
				}
				zNetScene.m_prefabs.Remove(prefab);
				zNetScene.m_namedPrefabs.Remove(gameObject.name.GetStableHashCode());
			}
			zNetScene.m_prefabs.Add(gameObject);
			zNetScene.m_namedPrefabs.Add(gameObject.name.GetStableHashCode(), gameObject);
		}

		public static void AddClonedObject(this ObjectDB objectDB, GameObject gameObject, bool overWrite = true)
		{
			GameObject itemPrefab;
			if ((itemPrefab = objectDB.GetItemPrefab(gameObject.name)) != null)
			{
				if (!overWrite)
				{
					return;
				}
				objectDB.m_items.Remove(itemPrefab);
				objectDB.m_itemByHash.Remove(gameObject.name.GetStableHashCode());
			}
			objectDB.m_items.Add(gameObject);
			objectDB.m_itemByHash.Add(gameObject.name.GetStableHashCode(), gameObject);
		}

		public static void AddRecipe(this ObjectDB objectDB, Recipe recipe, bool overWrite = true)
		{
			Recipe recipe2;
			if ((recipe2 = objectDB.GetRecipe(recipe.m_item.m_itemData)) != null)
			{
				if (!overWrite)
				{
					return;
				}
				objectDB.m_recipes.Remove(recipe2);
			}
			objectDB.m_recipes.Add(recipe);
		}

		public static bool ObjectDBAwake()
		{
			if (ObjectDB.instance != null && ObjectDB.instance.m_items.Count != 0)
			{
				return ObjectDB.instance.GetItemPrefab("Wood") != null;
			}
			return false;
		}

		public static bool ZNetSceneAwake()
		{
			if (ZNetScene.instance != null && ZNetScene.instance.m_prefabs.Count != 0)
			{
				return ZNetScene.instance.GetPrefab("piece_workbench") != null;
			}
			return false;
		}
	}
	public enum Toggle
	{
		On = 1,
		Off = 0
	}
}
namespace AllInOne.Diving.Functions
{
	public static class ConfigSetup
	{
		public static ConfigEntry<bool> _crownEnable;

		public static ConfigEntry<string> _crownMat1;

		public static ConfigEntry<string> _crownMat2;

		public static ConfigEntry<string> _crownMat3;

		public static ConfigEntry<string> _crownMat4;

		public static void Init()
		{

			const string section = "Diving - Atlantean Crown";
			string group = Loc.T("DiveCrown.Atlantean_Crown");
			_crownEnable = Settings.Module(section, "Recipe", true, group, Loc.T("DiveCrown.Recipe"), Loc.T("config.DiveCrown.Recipe.help"));
			ConfigEntry<string> Material(int index, string value) =>
				Settings.Module(section, "Required Material " + index, value, group, Loc.T("crown.material", index), Loc.T("config.DiveCrown.Required_Material.help"));
			_crownMat1 = Material(1, "Ruby:1");
			_crownMat2 = Material(2, "Silver:10");
			_crownMat3 = Material(3, "Iron:10");
			_crownMat4 = Material(4, "Bronze:10");
			Settings.File.SettingChanged += (_, e) =>
			{
				if (e.ChangedSetting.Definition.Section == _crownEnable.Definition.Section) ItemSetup.Refresh();
			};
		}
	}
	public static class ItemSetup
	{
		private static ZNetScene _zNetScene => ZNetScene.instance;

		private static ObjectDB _objectDB => ObjectDB.instance;

		private static readonly int[] OxygenEffects = new[] { 10, 20, 30, 60, 120 }
			.Select(seconds => ("__SE_Krump_OxygenBubble" + seconds).GetStableHashCode())
			.Concat(new[] { "vds_oxygenbuble".GetStableHashCode() }).ToArray();

		internal static bool HasOxygen(SEMan effects)
		{
			foreach (int id in OxygenEffects)
				if (effects.HaveStatusEffect(id)) return true;
			return false;
		}

		public static void RegisterToObjectDB()
		{
			if (Helper.ObjectDBAwake())
			{
				_objectDB.AddClonedObject(PrefabSetup._diveCrown);
				SE_OxygenBuble sE_OxygenBuble = ScriptableObject.CreateInstance<SE_OxygenBuble>();
				ItemDrop component = PrefabSetup._diveCrown.GetComponent<ItemDrop>();
				sE_OxygenBuble.name = "vds_oxygenbuble";
				sE_OxygenBuble.m_icon = component.m_itemData.GetIcon();
				component.m_itemData.m_shared.m_equipStatusEffect = sE_OxygenBuble;
				RegisterStatusEffects(component.m_itemData.m_shared.m_equipStatusEffect);

				foreach (int seconds in new[] { 10, 20, 30, 60, 120 })
				{
					var oxygen = ScriptableObject.CreateInstance<SE_OxygenBuble>();
					oxygen.name = "__SE_Krump_OxygenBubble" + seconds;
					oxygen.m_icon = PrefabSetup._vdsBundle.LoadAsset<Sprite>("VDS_StatusEffect_Oxygen");
					oxygen.m_ttl = seconds;
					RegisterStatusEffects(oxygen);
				}
			}
		}

		internal static void Refresh()
		{
			if (_objectDB && _zNetScene && PrefabSetup._diveCrown) RegisterRecipeToObjectDB();
		}

		public static void RegisterToZNetScene()
		{
			if (Helper.ZNetSceneAwake())
			{
				_zNetScene.AddClonedObject(PrefabSetup._diveCrown);
				_zNetScene.AddClonedObject(PrefabSetup._bubbleVFX);
			}
		}

		public static void RegisterRecipeToObjectDB()
		{
			if (Helper.ObjectDBAwake() && Helper.ZNetSceneAwake())
			{
				Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
				recipe.name = "Recipe_VDS_AtlantianCrown";
				recipe.m_item = PrefabSetup._diveCrown.GetComponent<ItemDrop>();
				recipe.m_amount = 1;
				recipe.m_enabled = ConfigSetup._crownEnable.Value;
				recipe.m_qualityResultAmountMultiplier = 1f;
				recipe.m_craftingStation = _zNetScene.GetPrefab("piece_workbench").GetComponent<CraftingStation>();
				recipe.m_repairStation = recipe.m_craftingStation;
				recipe.m_minStationLevel = 1;
				recipe.m_requireOnlyOneIngredient = false;
				var materials = new[] { ConfigSetup._crownMat1, ConfigSetup._crownMat2, ConfigSetup._crownMat3, ConfigSetup._crownMat4 };
				CommunityPatch.RecipeIndex.ResourcesChanged();
				recipe.m_resources = new Piece.Requirement[materials.Length];
				for (int i = 0; i < materials.Length; i++)
				{
					var pair = materials[i].Value.Split(new[] { ':', ' ' }, StringSplitOptions.RemoveEmptyEntries);
					var item = pair.Length == 2 ? _objectDB.GetItemPrefab(pair[0])?.GetComponent<ItemDrop>() : null;
					if (!item || !int.TryParse(pair[1], out int amount) || amount <= 0)
					{
						AllInOnePlugin.Log.LogWarning("Invalid crown material: " + materials[i].Value);
						recipe.m_enabled = false;
						recipe.m_resources = Array.Empty<Piece.Requirement>();
						break;
					}
					recipe.m_resources[i] = new Piece.Requirement { m_resItem = item, m_amount = amount, m_amountPerLevel = i == 3 ? 1 : 0, m_recover = true };
				}
				_objectDB.AddRecipe(recipe);
			}
		}

		private static void RegisterStatusEffects(StatusEffect statusEffect)
		{
			if ((object)statusEffect != null && !_objectDB.GetStatusEffect(statusEffect.name.GetStableHashCode()))
			{
				_objectDB.m_StatusEffects.Add(statusEffect);
			}
		}
	}
	public static class PrefabSetup
	{
		public static AssetBundle _vdsBundle;

		public static GameObject _diveCrown;

		public static GameObject _bubbleVFX;

		public static Shader _vdsShader;

		public static void Init()
		{
			_vdsBundle = GetAssetBundleFromResources("vdsbundle");
			_diveCrown = _vdsBundle.LoadAsset<GameObject>("VDS_AtlantianCrown");
			_bubbleVFX = _vdsBundle.LoadAsset<GameObject>("VDS_Krump_Bubbles_Small");
			_vdsShader = _vdsBundle.LoadAsset<Shader>("SimpleDepthOfField");
		}

		private static AssetBundle GetAssetBundleFromResources(string filename)
		{
			Assembly executingAssembly = Assembly.GetExecutingAssembly();
			string name = AllInOne.CommunityPatch.PackAssets.ResourcesFor(executingAssembly).Single((string x) => x.EndsWith(filename));
			using Stream stream = executingAssembly.GetManifestResourceStream(name);
			using var memory = new MemoryStream();
			stream.CopyTo(memory);
			return AssetBundle.LoadFromMemory(memory.ToArray());
		}
	}
	public class SE_OxygenBuble : StatusEffect
	{
		public void Awake()
		{
			m_name = "$aio_oxygen";
			m_tooltip = "";
		}

		public override void Setup(Character character)
		{
			m_startEffects = new EffectList
			{
				m_effectPrefabs = new EffectList.EffectData[2]
				{
					new EffectList.EffectData
					{
						m_prefab = ZNetScene.instance.GetPrefab("vfx_StaffShield"),
						m_enabled = true,
						m_variant = -1,
						m_attach = true,
						m_scale = true
					},
					new EffectList.EffectData
					{
						m_prefab = PrefabSetup._vdsBundle.LoadAsset<GameObject>("VDS_Krump_Bubbles_Small"),
						m_enabled = true,
						m_variant = -1,
						m_attach = true
					}
				}
			};
			base.Setup(character);
		}
	}
	[RequireComponent(typeof(Camera))]
	public class SimpleDepthOfField : MonoBehaviour
	{
		private static readonly int BlurAmount = Shader.PropertyToID("_BlurAmount");

		[Range(0f, 10f)]
		public float blurAmount;

		public float fadeSpeed = 2f;

		private float targetBlur;

		private Material _material;

		private void Awake()
		{
			if (_material == null && PrefabSetup._vdsShader != null)
			{
				_material = new Material(PrefabSetup._vdsShader);
			}
		}

		private void Update()
		{
			blurAmount = Mathf.Lerp(blurAmount, targetBlur, Time.deltaTime * fadeSpeed);
		}

		public void SetTargetBlur(float target)
		{
			targetBlur = Mathf.Clamp(target, 0f, 10f);
			base.enabled = targetBlur > 0.01f || blurAmount > 0.01f;
		}

		private void OnRenderImage(RenderTexture src, RenderTexture dest)
		{
			if (_material != null && blurAmount > 0.01f)
			{
				_material.SetFloat(BlurAmount, blurAmount);
				Graphics.Blit(src, dest, _material);
			}
			else
			{
				Graphics.Blit(src, dest);
			}
		}
	}
}
