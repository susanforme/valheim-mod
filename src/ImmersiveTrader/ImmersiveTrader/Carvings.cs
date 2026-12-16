using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using ImmersiveTrader.Quests;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ImmersiveTrader;

internal static class Carvings
{
	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	internal static class UnlockPatch
	{
		private static void Postfix(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
		{
			if (mode == Player.RequirementMode.IsKnown && !(piece == null) && piece.gameObject.name.StartsWith("IT_Deco_", StringComparison.Ordinal))
			{
				bool flag = __instance.HaveUniqueKey(UnlockKey(piece.gameObject.name.Substring("IT_Deco_".Length).ToLowerInvariant()));
				bool flag2 = true;
				if (piece.m_craftingStation != null)
				{
					flag2 = Traverse.Create(__instance).Field("m_knownStations").GetValue<Dictionary<string, int>>()?.ContainsKey(piece.m_craftingStation.m_name) ?? false;
				}
				__result = flag & flag2;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "AddKnownPiece")]
	internal static class LearnGuardPatch
	{
		private static bool Prefix(Player __instance, Piece piece)
		{
			if (!(piece == null) && piece.gameObject.name.StartsWith("IT_Deco_", StringComparison.Ordinal))
			{
				return Knows(__instance, piece.gameObject.name);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned", new Type[] { typeof(bool) })]
	internal static class ForgetPatch
	{
		private static void Postfix(Player __instance)
		{
			if (__instance != Player.m_localPlayer)
			{
				return;
			}
			HashSet<string> value = Traverse.Create(__instance).Field("m_knownRecipes").GetValue<HashSet<string>>();
			if (value == null)
			{
				return;
			}
			(string, string)[] kinds = Kinds;
			for (int i = 0; i < kinds.Length; i++)
			{
				var (key, item) = kinds[i];
				if (!__instance.HaveUniqueKey(UnlockKey(key)))
				{
					value.Remove(item);
				}
			}
		}
	}

	[HarmonyPatch]
	internal static class ConsumePatch
	{
		internal static string? LearnedName;

		private static IEnumerable<MethodBase> TargetMethods()
		{
			return from m in typeof(Player).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				where m.Name == "ConsumeItem" && m.ReturnType == typeof(bool) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(ItemDrop.ItemData)) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(Inventory))
				select m;
		}

		private static bool Prepare()
		{
			return TargetMethods().Any();
		}

		private static bool Prefix(Player __instance, object[] __args, ref bool __result)
		{
			if ((object)__instance != Player.m_localPlayer)
			{
				return true;
			}
			string text = KeyOfScroll(__args.OfType<ItemDrop.ItemData>().FirstOrDefault());
			ItemDrop.ItemData itemData = __args.OfType<ItemDrop.ItemData>().FirstOrDefault();
			if (text == null || itemData == null)
			{
				return true;
			}
			if (__instance.HaveUniqueKey(UnlockKey(text)))
			{
				__instance.Message(MessageHud.MessageType.Center, Tr.F("You already know how to build the {0}.", DecorationName(text)));
				__result = false;
				return false;
			}
			Inventory inventory = __args.OfType<Inventory>().FirstOrDefault() ?? __instance.GetInventory();
			__instance.AddUniqueKey(UnlockKey(text));
			inventory.RemoveOneItem(itemData);
			LearnedName = DecorationName(text);
			try
			{
				Traverse.Create(__instance).Method("UpdateKnownRecipesList").GetValue();
			}
			finally
			{
				LearnedName = null;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(MessageHud), "QueueUnlockMsg")]
	internal static class LearnedMessagePatch
	{
		private static void Prefix(ref string topic, ref string description)
		{
			if (ConsumePatch.LearnedName != null && !(topic != "$msg_newpiece"))
			{
				topic = Tr.F("You learned {0}", ConsumePatch.LearnedName);
				description = "";
				ConsumePatch.LearnedName = null;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
	internal static class RecipeListPatch
	{
		private static void Postfix(InventoryGui __instance, Recipe recipe)
		{
			if (IsScrollRecipe(recipe) && !(__instance.m_recipeListRoot == null) && __instance.m_recipeListRoot.childCount != 0)
			{
				string key = recipe.m_item.name.Substring("IT_CarvingScroll_".Length).ToLowerInvariant();
				Transform child = __instance.m_recipeListRoot.GetChild(__instance.m_recipeListRoot.childCount - 1);
				TMP_Text tMP_Text = child.Find("name")?.GetComponent<TMP_Text>();
				if (tMP_Text != null)
				{
					tMP_Text.text = Localization.instance.Localize(DecorationName(key));
				}
				Image image = child.Find("icon")?.GetComponent<Image>();
				if (image != null)
				{
					image.sprite = CarvingIcon(key);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class RecipePanelPatch
	{
		private static void Postfix(InventoryGui __instance, InventoryGui.RecipeDataPair ___m_selectedRecipe)
		{
			Recipe recipe = ___m_selectedRecipe.Recipe;
			if (!(recipe == null) && IsScrollRecipe(recipe))
			{
				string key = recipe.m_item.name.Substring("IT_CarvingScroll_".Length).ToLowerInvariant();
				string text = DecorationName(key);
				__instance.m_recipeName.text = Localization.instance.Localize(text);
				__instance.m_recipeIcon.sprite = CarvingIcon(key);
				__instance.m_recipeDecription.text = Localization.instance.Localize(Tr.F("A carving from the cave of Astronikus. The scroll teaches you to build it with the hammer (Decor tab): 50 Stone and 1 Mountains Shard.", text));
			}
		}
	}

	internal const string ScrollPrefix = "IT_CarvingScroll_";

	internal const string UnlockPrefix = "IT_Carving_";

	internal const string PiecePrefix = "IT_Deco_";

	private const int StoneCost = 50;

	private const string ResourcePrefix = "IT.Decorations.";

	internal static readonly (string Key, string Name)[] Kinds = new (string, string)[5]
	{
		("claw", Tr.N("Stoneclaw Colossus")),
		("warden", Tr.N("Fallen Stone Warden")),
		("viking", Tr.N("Stonebound Viking")),
		("titan", Tr.N("Fallen Stone Titan")),
		("sentinel", Tr.N("Silent Sentinel"))
	};

	private static readonly Dictionary<string, Sprite> CarvingIcons = new Dictionary<string, Sprite>();

	internal static string PieceName(string key)
	{
		return "IT_Deco_" + char.ToUpperInvariant(key[0]) + key.Substring(1);
	}

	internal static string ScrollName(string key)
	{
		return "IT_CarvingScroll_" + char.ToUpperInvariant(key[0]) + key.Substring(1);
	}

	private static string UnlockKey(string key)
	{
		return "IT_Carving_" + key;
	}

	internal static ItemDrop? Scroll(ObjectDB db, string key)
	{
		return db.GetItemPrefab(ScrollName(key))?.GetComponent<ItemDrop>();
	}

	internal static bool IsScrollRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return recipe.m_item.name.StartsWith("IT_CarvingScroll_", StringComparison.Ordinal);
		}
		return false;
	}

	internal static void Start(Plugin plugin)
	{
		PrefabManager.OnVanillaPrefabsAvailable += RegisterScroll;
		PrefabManager.OnVanillaPrefabsAvailable += RegisterPieces;
	}

	private static void RegisterScroll()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= RegisterScroll;
		GameObject prefab = PrefabManager.Instance.GetPrefab("ImmersiveTrader_EnhancementScroll_embers");
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			Plugin.Log.LogError("Stone carving scrolls: the scroll to copy is missing.");
			return;
		}
		(string, string)[] kinds = Kinds;
		for (int i = 0; i < kinds.Length; i++)
		{
			var (text, english) = kinds[i];
			try
			{
				GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(ScrollName(text), prefab);
				WorldItemPhysics.NormalizeClone(gameObject);
				ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
				FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (FieldInfo fieldInfo in fields)
				{
					fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
				}
				gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
				{
					m_shared = sharedData,
					m_dropPrefab = gameObject
				};
				sharedData.m_name = Tr.F("Scroll: {0}", Tr.T(english));
				sharedData.m_description = Tr.F("Read it to learn to build the {0} with the hammer (Decor tab): 50 Stone and 1 Mountains Shard. You can give it to another player, who learns from it in his turn.", Tr.T(english));
				sharedData.m_maxStackSize = 1;
				sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
				ItemKit.Apply(sharedData, ScrollName(text), ItemRole.Loot);
				sharedData.m_value = 0;
				if (sharedData.m_icons != null && sharedData.m_icons.Length != 0)
				{
					sharedData.m_icons = new Sprite[1] { QuestItems.LetterIcon(new Color(0.68f, 0.7f, 0.85f), sharedData.m_icons[0]) };
				}
				sharedData.m_consumeStatusEffect = null;
				Color tint = new Color(0.78f, 0.78f, 0.74f);
				QuestItems.ScrollGlow(gameObject, tint, new Color(0.9f, 0.9f, 0.85f));
				if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
				{
					throw new Exception("Registration rejected: " + ScrollName(text));
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Stone carving scroll " + text + ": " + ex);
			}
		}
	}

	private static byte[] Bytes(string name)
	{
		using Stream stream = Packed.Open(Assembly.GetExecutingAssembly(), "IT.Decorations." + name) ?? throw new FileNotFoundException("Missing embedded carving resource: " + name);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private static T Keep<T>(T asset) where T : UnityEngine.Object
	{
		T val = asset;
		HideFlags hideFlags = val.hideFlags | HideFlags.DontUnloadUnusedAsset;
		val.hideFlags = hideFlags;
		return asset;
	}

	private static void ReadMeshes(string resource, out Mesh visual, out Mesh collision)
	{
		BinaryReader reader = new BinaryReader(new MemoryStream(Bytes(resource)));
		try
		{
			if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "COAHS100")
			{
				throw new InvalidDataException(resource + ": bad header");
			}
			int num = reader.ReadInt32();
			int count = reader.ReadInt32();
			int count2 = reader.ReadInt32();
			int count3 = reader.ReadInt32();
			Vector3[] vertices = Vectors(num);
			Vector3[] normals = Vectors(num);
			Vector2[] array = new Vector2[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			}
			visual = Keep(new Mesh
			{
				name = "IT carving " + resource
			});
			if (num > 65000)
			{
				visual.indexFormat = IndexFormat.UInt32;
			}
			visual.vertices = vertices;
			visual.normals = normals;
			visual.uv = array;
			visual.triangles = Ints(count);
			visual.RecalculateBounds();
			visual.RecalculateTangents();
			collision = Keep(new Mesh
			{
				name = "IT carving " + resource + " collider",
				vertices = Vectors(count2),
				triangles = Ints(count3)
			});
			collision.RecalculateBounds();
			collision.RecalculateNormals();
		}
		finally
		{
			if (reader != null)
			{
				((IDisposable)reader).Dispose();
			}
		}
		int[] Ints(int num2)
		{
			int[] array2 = new int[num2];
			for (int j = 0; j < num2; j++)
			{
				array2[j] = reader.ReadInt32();
			}
			return array2;
		}
		Vector3[] Vectors(int num2)
		{
			Vector3[] array2 = new Vector3[num2];
			for (int j = 0; j < num2; j++)
			{
				array2[j] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
			}
			return array2;
		}
	}

	private static Texture2D Texture(string resource, bool linear)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear);
		if (!texture2D.LoadImage(Bytes(resource)))
		{
			throw new InvalidDataException(resource);
		}
		texture2D.name = "IT carving " + resource;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.anisoLevel = 4;
		return Keep(texture2D);
	}

	private static Sprite CarvingIcon(string key)
	{
		if (!CarvingIcons.TryGetValue(key, out Sprite value) || value == null)
		{
			value = (CarvingIcons[key] = Icon("deco_" + key + "_icon.png"));
		}
		return value;
	}

	private static Sprite Icon(string resource)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		if (!texture2D.LoadImage(Bytes(resource)))
		{
			throw new InvalidDataException(resource);
		}
		texture2D.name = "IT carving " + resource;
		Keep(texture2D);
		return Keep(Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f)));
	}

	private static void SetFloat(Material m, string name, float v)
	{
		if (m.HasProperty(name))
		{
			m.SetFloat(name, v);
		}
	}

	private static Material MakeMaterial(string key)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("JotunWarrior");
		GameObject prefab2 = PrefabManager.Instance.GetPrefab("StoneGolem");
		Material material = prefab?.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).Where((SkinnedMeshRenderer r) => r.name == "bodymale").Select((SkinnedMeshRenderer r) => r.sharedMaterial)
			.FirstOrDefault((Material m) => m != null) ?? prefab?.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).Select((SkinnedMeshRenderer r) => r.sharedMaterial).FirstOrDefault((Material m) => m != null) ?? prefab2?.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).Select((SkinnedMeshRenderer r) => r.sharedMaterial).FirstOrDefault((Material m) => m != null);
		Material material2 = Keep((material != null) ? new Material(material) : new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse")));
		material2.name = "IT carving " + key;
		Texture2D texture2D = Texture("deco_" + key + ".jpg", linear: false);
		try
		{
			texture2D.Compress(highQuality: false);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug("Carving texture compression skipped for " + key + ": " + ex.Message);
		}
		material2.mainTexture = texture2D;
		material2.color = Color.white;
		if (material2.HasProperty("_BumpMap"))
		{
			material2.SetTexture("_BumpMap", Texture("deco_" + key + "_n.jpg", linear: true));
			SetFloat(material2, "_BumpScale", 1f);
			material2.EnableKeyword("_NORMALMAP");
		}
		string[] array = new string[2] { "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name in array)
		{
			if (material2.HasProperty(name))
			{
				material2.SetTexture(name, null);
			}
		}
		material2.DisableKeyword("_METALLICGLOSSMAP");
		material2.DisableKeyword("_EMISSION");
		array = new string[6] { "_Metallic", "_MetalGloss", "_UseGlossmap", "_Hue", "_Saturation", "_Value" };
		foreach (string name2 in array)
		{
			SetFloat(material2, name2, 0f);
		}
		SetFloat(material2, "_Glossiness", 0.06f);
		SetFloat(material2, "_GlossMapScale", 0.06f);
		if (material2.HasProperty("_EmissionColor"))
		{
			material2.SetColor("_EmissionColor", Color.black);
		}
		return material2;
	}

	private static void RegisterPieces()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= RegisterPieces;
		GameObject prefab = PrefabManager.Instance.GetPrefab("stone_wall_1x1");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Stone carvings are not registered: stone_wall_1x1 missing.");
			return;
		}
		Collider componentInChildren = prefab.GetComponentInChildren<Collider>(includeInactive: true);
		int layer = ((componentInChildren != null) ? componentInChildren.gameObject.layer : LayerMask.NameToLayer("piece"));
		(string, string)[] kinds = Kinds;
		for (int i = 0; i < kinds.Length; i++)
		{
			var (text, name) = kinds[i];
			try
			{
				ReadMeshes("deco_" + text + ".bin", out Mesh visual, out Mesh collision);
				GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(PieceName(text), prefab);
				for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
				{
					UnityEngine.Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
				}
				WearNTear[] components = gameObject.GetComponents<WearNTear>();
				for (int j = 0; j < components.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(components[j]);
				}
				Collider[] components2 = gameObject.GetComponents<Collider>();
				for (int j = 0; j < components2.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(components2[j]);
				}
				Renderer[] components3 = gameObject.GetComponents<Renderer>();
				for (int j = 0; j < components3.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(components3[j]);
				}
				MeshFilter[] components4 = gameObject.GetComponents<MeshFilter>();
				for (int j = 0; j < components4.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(components4[j]);
				}
				LODGroup[] components5 = gameObject.GetComponents<LODGroup>();
				for (int j = 0; j < components5.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(components5[j]);
				}
				GameObject gameObject2 = new GameObject("visual");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.layer = layer;
				gameObject2.AddComponent<MeshFilter>().sharedMesh = visual;
				gameObject2.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(text);
				GameObject gameObject3 = new GameObject("collider");
				gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject3.layer = layer;
				gameObject3.AddComponent<MeshCollider>().sharedMesh = collision;
				Piece component = gameObject.GetComponent<Piece>();
				component.m_name = name;
				component.m_description = Tr.T("A carving from the cave of Astronikus.");
				component.m_icon = CarvingIcon(text);
				component.m_allowedInDungeons = true;
				component.m_groundOnly = false;
				component.m_groundPiece = false;
				component.m_cultivatedGroundOnly = false;
				component.m_waterPiece = false;
				component.m_notOnWood = false;
				component.m_notOnTiltingSurface = false;
				component.m_inCeilingOnly = false;
				component.m_notOnFloor = false;
				component.m_onlyInTeleportArea = false;
				component.m_onlyInBiome = Heightmap.Biome.None;
				component.m_clipGround = true;
				component.m_clipEverything = true;
				component.m_noClipping = false;
				component.m_comfort = 0;
				component.m_enabled = true;
				component.m_canBeRemoved = true;
				component.m_category = Piece.PieceCategory.Misc;
				component.m_usage = Piece.UsageTagFlags.Decor;
				PieceConfig pieceConfig = new PieceConfig();
				pieceConfig.PieceTable = "Hammer";
				pieceConfig.Category = "Misc";
				pieceConfig.CraftingStation = "piece_stonecutter";
				pieceConfig.Requirements = new RequirementConfig[2]
				{
					new RequirementConfig("Stone", 50),
					new RequirementConfig("IT_MountainsShard", 1)
				};
				PieceConfig pieceConfig2 = pieceConfig;
				if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: false, pieceConfig2)))
				{
					throw new Exception("Registration rejected: " + PieceName(text));
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Stone carving " + text + ": " + ex);
			}
		}
		Plugin.Log.LogDebug("Stone carvings registered in the hammer, Decor tag: " + string.Join(", ", Kinds.Select(((string Key, string Name) k) => PieceName(k.Key))));
	}

	private static bool Knows(Player player, string pieceObjectName)
	{
		return player.HaveUniqueKey(UnlockKey(pieceObjectName.Substring("IT_Deco_".Length).ToLowerInvariant()));
	}

	private static string? KeyOfScroll(ItemDrop.ItemData? item)
	{
		string text = ((item?.m_dropPrefab != null) ? item.m_dropPrefab.name : null);
		if (text == null || !text.StartsWith("IT_CarvingScroll_", StringComparison.Ordinal))
		{
			return null;
		}
		return text.Substring("IT_CarvingScroll_".Length).ToLowerInvariant();
	}

	private static string DecorationName(string key)
	{
		return Tr.T(Kinds.FirstOrDefault(((string Key, string Name) k) => k.Key == key).Name ?? key);
	}
}
