using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Quests;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader;

internal static class Banners
{
	internal sealed record Kind(string Key, string Name, string Biome, int Tier, string File);

	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	internal static class UnlockPatch
	{
		private static void Postfix(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
		{
			if (mode == Player.RequirementMode.IsKnown && IsBanner(piece))
			{
				bool flag = __instance.HaveUniqueKey(UnlockKey(KeyOfPiece(piece.gameObject.name)));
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
			if (IsBanner(piece))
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
			Kind[] kinds = Kinds;
			foreach (Kind kind in kinds)
			{
				if (!__instance.HaveUniqueKey(UnlockKey(kind.Key)))
				{
					value.Remove(kind.Name);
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
			ItemDrop.ItemData itemData = __args.OfType<ItemDrop.ItemData>().FirstOrDefault();
			string text = KeyOfScroll(itemData);
			if (text == null || itemData == null)
			{
				return true;
			}
			if (__instance.HaveUniqueKey(UnlockKey(text)))
			{
				__instance.Message(MessageHud.MessageType.Center, Tr.F("You already know how to build the {0}.", BannerName(text)));
				__result = false;
				return false;
			}
			Inventory inventory = __args.OfType<Inventory>().FirstOrDefault() ?? __instance.GetInventory();
			__instance.AddUniqueKey(UnlockKey(text));
			inventory.RemoveOneItem(itemData);
			LearnedName = BannerName(text);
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
				string key = recipe.m_item.name.Substring("IT_BannerScroll_".Length);
				Transform child = __instance.m_recipeListRoot.GetChild(__instance.m_recipeListRoot.childCount - 1);
				TMP_Text tMP_Text = child.Find("name")?.GetComponent<TMP_Text>();
				if (tMP_Text != null)
				{
					tMP_Text.text = Localization.instance.Localize(BannerName(key));
				}
				Image image = child.Find("icon")?.GetComponent<Image>();
				if (image != null)
				{
					image.sprite = BannerIcon(key);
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
				string key = recipe.m_item.name.Substring("IT_BannerScroll_".Length);
				Kind kind = Kinds.First((Kind k) => k.Key == key);
				string text = BannerName(key);
				__instance.m_recipeName.text = Localization.instance.Localize(text);
				__instance.m_recipeIcon.sprite = BannerIcon(key);
				__instance.m_recipeDecription.text = Localization.instance.Localize(Tr.F("A banner of the traders. The scroll teaches you to build it with the hammer (Decor tab): {0}.", BuildCost(kind)));
			}
		}
	}

	internal const string ScrollPrefix = "IT_BannerScroll_";

	internal const string UnlockPrefix = "IT_Banner_";

	internal const string PiecePrefix = "it_banner";

	internal const int BiomeReputation = 3;

	internal const int HypnoReputation = 2;

	private const string ResourcePrefix = "ImmersiveTrader.Banners.";

	internal static readonly Kind[] Kinds = new Kind[8]
	{
		new Kind("meadows", Tr.N("Meadows Banner"), "Meadows", 0, "meadows"),
		new Kind("bf", Tr.N("Black Forest Banner"), "BlackForest", 1, "blackforest"),
		new Kind("swamp", Tr.N("Swamp Banner"), "Swamp", 2, "swamp"),
		new Kind("mountains", Tr.N("Mountains Banner"), "Mountains", 3, "mountains"),
		new Kind("plains", Tr.N("Plains Banner"), "Plains", 4, "plains"),
		new Kind("mistlands", Tr.N("Mistlands Banner"), "Mistlands", 5, "mistlands"),
		new Kind("ashlands", Tr.N("Ashlands Banner"), "Ashlands", 6, "ashlands"),
		new Kind("hypno", Tr.N("Hypnogoogic Banner"), "", -1, "hypno")
	};

	private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

	private const float LayerGap = 0.005f;

	internal static string PieceName(string key)
	{
		return "it_banner" + key;
	}

	internal static string ScrollName(string key)
	{
		return "IT_BannerScroll_" + key;
	}

	private static string UnlockKey(string key)
	{
		return "IT_Banner_" + key;
	}

	internal static ItemDrop? Scroll(ObjectDB db, string key)
	{
		return db.GetItemPrefab(ScrollName(key))?.GetComponent<ItemDrop>();
	}

	internal static bool IsScrollRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return recipe.m_item.name.StartsWith("IT_BannerScroll_", StringComparison.Ordinal);
		}
		return false;
	}

	private static string BuildCost(Kind kind)
	{
		if (kind.Biome.Length != 0)
		{
			return Tr.F("2 Finewood, 6 Leather scraps and 1 {0} Shard", Tr.T(BiomeWords(kind.Biome)));
		}
		return Tr.T("2 Finewood, 6 Leather scraps and 4 Raspberries");
	}

	private static string BiomeWords(string biome)
	{
		if (!(biome == "BlackForest"))
		{
			return biome;
		}
		return "Black Forest";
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
			Plugin.Log.LogError("Banner scrolls: the scroll to copy is missing.");
			return;
		}
		Kind[] kinds = Kinds;
		foreach (Kind kind in kinds)
		{
			try
			{
				GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(ScrollName(kind.Key), prefab);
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
				sharedData.m_name = Tr.F("Scroll: {0}", Tr.T(kind.Name));
				sharedData.m_description = Tr.F("Read it to learn to build the {0} with the hammer (Decor tab): {1}. You can give it to another player, who learns from it in his turn.", Tr.T(kind.Name), BuildCost(kind));
				sharedData.m_maxStackSize = 1;
				sharedData.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
				ItemKit.Apply(sharedData, ScrollName(kind.Key), ItemRole.Loot);
				sharedData.m_value = 0;
				if (sharedData.m_icons != null && sharedData.m_icons.Length != 0)
				{
					sharedData.m_icons = new Sprite[1] { QuestItems.LetterIcon(ScrollColour(kind), sharedData.m_icons[0]) };
				}
				sharedData.m_consumeStatusEffect = null;
				QuestItems.ScrollGlow(gameObject, ScrollColour(kind), Color.Lerp(ScrollColour(kind), Color.white, 0.5f));
				if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
				{
					throw new Exception("Registration rejected: " + ScrollName(kind.Key));
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("Banner scroll " + kind.Key + ": " + ex);
			}
		}
	}

	private static Color ScrollColour(Kind kind)
	{
		if (kind.Tier < 0 || kind.Tier >= ShipUpgrades.BiomeColors.Length)
		{
			return new Color(0.75f, 0.12f, 0.1f);
		}
		return ShipUpgrades.BiomeColors[kind.Tier];
	}

	private static byte[] Bytes(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Banners." + name) ?? throw new FileNotFoundException("Missing embedded banner resource: " + name);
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

	private static Texture2D Cloth(string file)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
		if (!texture2D.LoadImage(Bytes("it_banner" + file + ".png")))
		{
			throw new InvalidDataException("it_banner" + file);
		}
		texture2D.name = "IT banner " + file;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.anisoLevel = 4;
		try
		{
			texture2D.Compress(highQuality: false);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug("Banner texture compression skipped for " + file + ": " + ex.Message);
		}
		return Keep(texture2D);
	}

	internal static Sprite BannerIcon(string key)
	{
		if (Icons.TryGetValue(key, out Sprite value) && value != null)
		{
			return value;
		}
		string file = Kinds.First((Kind k) => k.Key == key).File;
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		if (!texture2D.LoadImage(Bytes("icon_" + file + ".png")))
		{
			throw new InvalidDataException("icon_" + file);
		}
		texture2D.name = "IT banner icon " + file;
		Keep(texture2D);
		return Icons[key] = Keep(Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f)));
	}

	private static Mesh AcrossMesh(Mesh source)
	{
		Vector3[] vertices = source.vertices;
		Vector3[] normals = source.normals;
		Vector4[] tangents = source.tangents;
		int[] triangles = source.triangles;
		float num = vertices.Min((Vector3 p) => p.z);
		float num2 = vertices.Max((Vector3 p) => p.z);
		float num3 = vertices.Min((Vector3 p) => p.y);
		float num4 = vertices.Max((Vector3 p) => p.y);
		int num5 = vertices.Length;
		Vector3[] array = new Vector3[num5 * 2];
		Vector3[] array2 = new Vector3[num5 * 2];
		Vector2[] array3 = new Vector2[num5 * 2];
		Vector4[] array4 = new Vector4[num5 * 2];
		for (int num6 = 0; num6 < num5; num6++)
		{
			float num7 = (vertices[num6].z - num) / (num2 - num);
			float y = (vertices[num6].y - num3) / (num4 - num3);
			array[num6] = vertices[num6] + new Vector3(0.005f, 0f, 0f);
			array2[num6] = normals[num6];
			array3[num6] = new Vector2(1f - num7, y);
			array[num6 + num5] = vertices[num6] - new Vector3(0.005f, 0f, 0f);
			array2[num6 + num5] = normals[num6];
			array3[num6 + num5] = new Vector2(num7, y);
			if (tangents.Length == num5)
			{
				array4[num6] = tangents[num6];
				array4[num6 + num5] = tangents[num6];
			}
		}
		int[] array5 = new int[triangles.Length * 2];
		for (int num8 = 0; num8 < triangles.Length; num8++)
		{
			array5[num8] = triangles[num8];
			array5[triangles.Length + num8] = triangles[num8] + num5;
		}
		Mesh mesh = Keep(new Mesh
		{
			name = "IT banner cloth",
			vertices = array,
			normals = array2,
			uv = array3,
			triangles = array5
		});
		if (tangents.Length == num5)
		{
			mesh.tangents = array4;
		}
		mesh.RecalculateBounds();
		return mesh;
	}

	private static void RegisterPieces()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= RegisterPieces;
		GameObject prefab = PrefabManager.Instance.GetPrefab("piece_banner01");
		Transform transform = ((prefab != null) ? prefab.transform.Find("default") : null);
		Mesh mesh = ((!(transform != null)) ? null : transform.GetComponent<MeshFilter>()?.sharedMesh);
		Material material = ((!(transform != null)) ? null : transform.GetComponent<MeshRenderer>()?.sharedMaterial);
		if (prefab == null || mesh == null || material == null)
		{
			Plugin.Log.LogWarning("Banners are not registered: piece_banner01 (its cloth) is missing.");
			return;
		}
		Mesh sharedMesh;
		try
		{
			sharedMesh = AcrossMesh(mesh);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Banners are not registered: the cloth mesh cannot be read (" + ex.Message + ")");
			return;
		}
		Kind[] kinds = Kinds;
		foreach (Kind kind in kinds)
		{
			try
			{
				GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(PieceName(kind.Key), prefab);
				Transform transform2 = gameObject.transform.Find("default");
				if (transform2 == null)
				{
					throw new Exception("the clone has no cloth");
				}
				transform2.GetComponent<MeshFilter>().sharedMesh = sharedMesh;
				Material material2 = Keep(new Material(material)
				{
					name = "IT banner " + kind.Key
				});
				material2.mainTexture = Cloth(kind.File);
				if (material2.HasProperty("_BumpMap"))
				{
					material2.SetTexture("_BumpMap", null);
				}
				material2.color = Color.white;
				transform2.GetComponent<MeshRenderer>().sharedMaterial = material2;
				Piece component = gameObject.GetComponent<Piece>();
				component.m_name = kind.Name;
				component.m_description = Tr.T("A banner of the traders.");
				component.m_icon = BannerIcon(kind.Key);
				component.m_enabled = true;
				component.m_usage = Piece.UsageTagFlags.Decor;
				List<RequirementConfig> list = new List<RequirementConfig>
				{
					new RequirementConfig("FineWood", 2),
					new RequirementConfig("LeatherScraps", 6)
				};
				if (kind.Biome.Length == 0)
				{
					list.Add(new RequirementConfig("Raspberry", 4));
				}
				else
				{
					list.Add(new RequirementConfig("IT_" + kind.Biome + "Shard", 1));
				}
				PieceConfig pieceConfig = new PieceConfig
				{
					PieceTable = "Hammer",
					Category = "Furniture",
					Requirements = list.ToArray()
				};
				if (!PieceManager.Instance.AddPiece(new CustomPiece(gameObject, fixReference: false, pieceConfig)))
				{
					throw new Exception("Registration rejected: " + PieceName(kind.Key));
				}
			}
			catch (Exception ex2)
			{
				Plugin.Log.LogError("Banner " + kind.Key + ": " + ex2);
			}
		}
		Plugin.Log.LogDebug("Banners registered in the hammer, Decor tag: " + string.Join(", ", Kinds.Select((Kind k) => PieceName(k.Key))));
	}

	private static bool IsBanner(Piece piece)
	{
		if (piece != null)
		{
			return piece.gameObject.name.StartsWith("it_banner", StringComparison.Ordinal);
		}
		return false;
	}

	private static string KeyOfPiece(string pieceObjectName)
	{
		return pieceObjectName.Substring("it_banner".Length);
	}

	private static bool Knows(Player player, string pieceObjectName)
	{
		return player.HaveUniqueKey(UnlockKey(KeyOfPiece(pieceObjectName)));
	}

	private static string? KeyOfScroll(ItemDrop.ItemData? item)
	{
		string text = ((item?.m_dropPrefab != null) ? item.m_dropPrefab.name : null);
		if (text == null || !text.StartsWith("IT_BannerScroll_", StringComparison.Ordinal))
		{
			return null;
		}
		return text.Substring("IT_BannerScroll_".Length);
	}

	private static string BannerName(string key)
	{
		return Tr.T(Kinds.FirstOrDefault((Kind k) => k.Key == key)?.Name ?? key);
	}
}
