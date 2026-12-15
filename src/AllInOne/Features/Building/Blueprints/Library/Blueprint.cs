using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Managers;
using Jotunn.Utils;
using PlanBuild.Blueprints.Components;
using PlanBuild.Utils;
using SimpleJson;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlanBuild.Blueprints;

internal class Blueprint
{
	public enum Format
	{
		VBuild,
		Blueprint
	}

	private enum ParserState
	{
		SnapPoints,
		Terrain,
		Pieces,
		Skip
	}

	public const string PieceBlueprintName = "piece_blueprint";

	public const string PieceBlueprintPrefix = "piece_blueprint:";

	public const string PlaceColliderName = "place_collider";

	public const string AdditionalInfo = AllInOne.SaveKeys.PlanText;

	private const string HeaderName = "#Name:";

	private const string HeaderCreator = "#Creator:";

	private const string HeaderDescription = "#Description:";

	private const string HeaderCategory = "#Category:";

	private const string HeaderSnapPoints = "#SnapPoints";

	private const string HeaderTerrain = "#Terrain";

	private const string HeaderPieces = "#Pieces";

	private const int ThumbnailSize = 256;

	public string FileLocation;

	public Format FileFormat;

	public string ThumbnailLocation;

	public string ID;

	public string Name;

	public string Creator;

	public string Description = string.Empty;

	public string Category = "Blueprints";

	public PieceEntry[] PieceEntries;

	public SnapPointEntry[] SnapPoints;

	public TerrainModEntry[] TerrainMods;

	private Texture2D ResizedThumbnail;

	private GameObject Prefab;

	private KeyHintConfig KeyHint;

	private Bounds Bounds;

	internal float GhostActiveTime;

	private PieceEntry[] MirroredPieceEntries;

	private string DescriptionWithMaterialCost;

	private TerrainModEntry[] MirroredTerrainMods;

	private static readonly Dictionary<Material, Material> GhostMaterials = new Dictionary<Material, Material>();

	public Texture2D Thumbnail
	{
		get
		{
			return ResizedThumbnail;
		}
		set
		{
			if (value.width > 256)
			{
				PlanBuild.Utils.ShaderHelper.ScaleTexture(value, 256);
			}
			ResizedThumbnail = value;
		}
	}

	private string PrefabName => "piece_blueprint:" + EscapePrefabID(ID);

	internal Piece PiecePrefab
	{
		get
		{
			if (!Prefab)
			{
				return null;
			}
			return Prefab.GetComponent<Piece>();
		}
	}

	internal bool IsMirrored { get; private set; }

	private static string EscapePrefabID(string id)
	{
		return id.Replace("%", "%25").Replace(" ", "%20").Replace("(", "%28")
			.Replace(")", "%29");
	}

	internal static string UnescapePrefabID(string escapedID)
	{
		return Uri.UnescapeDataString(escapedID);
	}

	internal PieceEntry[] GetViewPieceEntries()
	{
		if (!IsMirrored)
		{
			return PieceEntries;
		}
		return MirroredPieceEntries ?? (MirroredPieceEntries = PieceEntries.Select((PieceEntry x) => x.Mirrored(BlueprintMirror.GetCorrection(x.name))).ToArray());
	}

	internal TerrainModEntry[] GetViewTerrainMods()
	{
		if (!IsMirrored)
		{
			return TerrainMods;
		}
		return MirroredTerrainMods ?? (MirroredTerrainMods = TerrainMods.Select((TerrainModEntry x) => x.Mirrored()).ToArray());
	}

	internal void SetMirrorView(bool mirrored)
	{
		IsMirrored = mirrored;
		MirroredPieceEntries = null;
		MirroredTerrainMods = null;
		if ((bool)Prefab)
		{
			CreateKeyHint();
		}
	}

	internal void MirrorEntries()
	{
		PieceEntries = PieceEntries.Select((PieceEntry x) => x.Mirrored(BlueprintMirror.GetCorrection(x.name))).ToArray();
		SnapPoints = SnapPoints.Select((SnapPointEntry x) => x.Mirrored()).ToArray();
		TerrainMods = TerrainMods.Select((TerrainModEntry x) => x.Mirrored()).ToArray();
		Bounds = default(Bounds);
		SetMirrorView(mirrored: false);
	}

	public static string CreateIDString(string name)
	{
		if (Config.AddPlayerNameConfig.Value)
		{
			name = Player.m_localPlayer.GetPlayerName() + "_" + name;
		}
		string text = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
		return text.Replace(' ', '_').Trim();
	}

	public static Blueprint FromFile(string fileLocation)
	{
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileLocation);
		string text = Path.GetExtension(fileLocation).ToLowerInvariant();
		Format format;
		if (!(text == ".vbuild"))
		{
			if (!(text == ".blueprint"))
			{
				throw new Exception("Format " + text + " not recognized");
			}
			format = Format.Blueprint;
		}
		else
		{
			format = Format.VBuild;
		}
		string[] array = File.ReadAllLines(fileLocation);
		AllInOne.AllInOnePlugin.Log.LogDebug($"Read {array.Length} lines from {fileLocation}");
		Blueprint blueprint = FromArray(fileNameWithoutExtension, array, format);
		blueprint.FileFormat = format;
		blueprint.FileLocation = fileLocation;
		blueprint.ThumbnailLocation = fileLocation.Replace(text, ".png");
		if (!AllInOne.Settings.Dedicated && File.Exists(blueprint.ThumbnailLocation))
		{
			blueprint.Thumbnail = AssetUtils.LoadTexture(blueprint.ThumbnailLocation, relativePath: false);
			AllInOne.AllInOnePlugin.Log.LogDebug("Read thumbnail data from " + blueprint.ThumbnailLocation);
		}
		return blueprint;
	}

	public static Blueprint FromZPackage(ZPackage pkg)
	{
		string id = pkg.ReadString();
		if (string.IsNullOrWhiteSpace(id) || id.Length > 240 || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
			id.Contains("/") || id.Contains("\\") || id.Contains(":") || id == "." || id == "..")
			throw new InvalidDataException(Loc.T("Blueprint.Invalid_blueprint_filename"));
		return FromBlob(id, pkg.ReadByteArray());
	}

	public static Blueprint FromBlob(string id, byte[] payload)
	{
		List<string> list = new List<string>();
		using MemoryStream input = new MemoryStream(global::Utils.Decompress(payload));
		Blueprint blueprint;
		using (BinaryReader binaryReader = new BinaryReader(input))
		{
			int num = binaryReader.ReadInt32();
			for (int i = 0; i < num; i++)
			{
				list.Add(binaryReader.ReadString());
			}
			blueprint = FromArray(id, list.ToArray(), Format.Blueprint);
			int num2 = binaryReader.ReadInt32();
			if (num2 > 0 && !AllInOne.Settings.Dedicated)
			{
				byte[] data = binaryReader.ReadBytes(num2);
				blueprint.Thumbnail = AssetUtils.LoadImage(data);
			}
		}
		return blueprint;
	}

	public static Blueprint FromArray(string id, string[] lines, Format format)
	{
		Blueprint blueprint = new Blueprint();
		blueprint.ID = id;
		blueprint.FileFormat = Format.Blueprint;
		blueprint.FileLocation = Path.Combine(Config.BlueprintSaveDirectoryConfig.Value, id + ".blueprint");
		blueprint.ThumbnailLocation = Path.Combine(Config.BlueprintSaveDirectoryConfig.Value, id + ".png");
		List<PieceEntry> list = new List<PieceEntry>();
		List<SnapPointEntry> list2 = new List<SnapPointEntry>();
		List<TerrainModEntry> list3 = new List<TerrainModEntry>();
		ParserState parserState = ParserState.Pieces;
		foreach (string text in lines)
		{
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			if (text.StartsWith("#Name:"))
			{
				blueprint.Name = text.Substring("#Name:".Length);
				continue;
			}
			if (text.StartsWith("#Creator:"))
			{
				blueprint.Creator = text.Substring("#Creator:".Length);
				continue;
			}
			if (text.StartsWith("#Description:"))
			{
				blueprint.Description = text.Substring("#Description:".Length);
				if (blueprint.Description.StartsWith("\""))
				{
					blueprint.Description = global::SimpleJson.SimpleJson.DeserializeObject<string>(blueprint.Description);
				}
				continue;
			}
			if (text.StartsWith("#Category:"))
			{
				blueprint.Category = text.Substring("#Category:".Length);
				if (string.IsNullOrEmpty(blueprint.Category))
				{
					blueprint.Category = "Blueprints";
				}
				continue;
			}
			switch (text)
			{
			case "#SnapPoints":
				parserState = ParserState.SnapPoints;
				continue;
			case "#Terrain":
				parserState = ParserState.Terrain;
				continue;
			case "#Pieces":
				parserState = ParserState.Pieces;
				continue;
			}
			if (text.StartsWith("#"))
			{
				parserState = ParserState.Skip;
				continue;
			}
			switch (parserState)
			{
			case ParserState.SnapPoints:
				list2.Add(new SnapPointEntry(text));
				break;
			case ParserState.Terrain:
				list3.Add(new TerrainModEntry(text));
				break;
			case ParserState.Pieces:
				switch (format)
				{
				case Format.VBuild:
					list.Add(PieceEntry.FromVBuild(text));
					break;
				case Format.Blueprint:
					list.Add(PieceEntry.FromBlueprint(text));
					break;
				}
				break;
			}
		}
		if (string.IsNullOrEmpty(blueprint.Name))
		{
			blueprint.Name = blueprint.ID;
		}
		blueprint.PieceEntries = list.ToArray();
		blueprint.SnapPoints = list2.ToArray();
		blueprint.TerrainMods = list3.ToArray();
		return blueprint;
	}

	public string[] ToArray()
	{
		if (PieceEntries == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		list.Add("#Name:" + Name);
		list.Add("#Creator:" + Creator);
		list.Add("#Description:" + global::SimpleJson.SimpleJson.SerializeObject(Description));
		list.Add("#Category:" + Category);
		if (SnapPoints.Any())
		{
			list.Add("#SnapPoints");
			SnapPointEntry[] snapPoints = SnapPoints;
			foreach (SnapPointEntry snapPointEntry in snapPoints)
			{
				list.Add(snapPointEntry.line);
			}
		}
		if (TerrainMods.Any())
		{
			list.Add("#Terrain");
			TerrainModEntry[] terrainMods = TerrainMods;
			foreach (TerrainModEntry terrainModEntry in terrainMods)
			{
				list.Add(terrainModEntry.line);
			}
		}
		list.Add("#Pieces");
		PieceEntry[] pieceEntries = PieceEntries;
		foreach (PieceEntry pieceEntry in pieceEntries)
		{
			list.Add(pieceEntry.line);
		}
		return list.ToArray();
	}

	public byte[] ToBlob(bool includeThumbnail = false)
	{
		string[] array = ToArray();
		if (array == null || array.Length == 0)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream))
		{
			binaryWriter.Write(array.Length);
			string[] array2 = array;
			foreach (string value in array2)
			{
				binaryWriter.Write(value);
			}
			if (!includeThumbnail || Thumbnail == null)
			{
				binaryWriter.Write(0);
			}
			else
			{
				byte[] array3 = AllInOne.UiImages.EncodeToPNG(Thumbnail);
				binaryWriter.Write(array3.Length);
				binaryWriter.Write(array3);
			}
		}
		return global::Utils.Compress(memoryStream.ToArray());
	}

	public ZPackage ToZPackage()
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(ID);
		zPackage.Write(ToBlob());
		return zPackage;
	}

	public bool ToFile()
	{
		string[] array = ToArray();
		if (array == null || array.Length == 0)
		{
			return false;
		}
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FileLocation)));
		using (TextWriter textWriter = new StreamWriter(FileLocation))
		{
			string[] array2 = array;
			foreach (string value in array2)
			{
				textWriter.WriteLine(value);
			}
			AllInOne.AllInOnePlugin.Log.LogDebug($"Wrote {PieceEntries.Length} pieces to {FileLocation}");
		}
		if (FileFormat == Format.VBuild)
		{
			string text = FileLocation.Replace(".vbuild", ".blueprint");
			File.Move(FileLocation, text);
			FileLocation = text;
			FileFormat = Format.Blueprint;
		}
		if (Thumbnail != null)
		{
			File.WriteAllBytes(ThumbnailLocation, AllInOne.UiImages.EncodeToPNG(Thumbnail));
			AllInOne.AllInOnePlugin.Log.LogDebug("Wrote thumbnail data to " + ThumbnailLocation);
		}
		return true;
	}

	public override string ToString()
	{
		return Localization.instance.Localize(ID + " ($gui_bpmarket_pieces)", GetPieceCount().ToString());
	}

	public string ToGUIString()
	{
		return Localization.instance.Localize("<b>" + Name + "</b>\n ($gui_bpmarket_pieces)", GetPieceCount().ToString());
	}

	public int GetPieceCount()
	{
		return PieceEntries.Length;
	}

	public int GetSnapPointCount()
	{
		return SnapPoints.Length;
	}

	public int GetTerrainModCount()
	{
		return TerrainMods.Length;
	}

	public Bounds GetBounds()
	{
		if (Bounds.size.magnitude != 0f)
		{
			return Bounds;
		}
		PieceEntry[] pieceEntries = PieceEntries;
		foreach (PieceEntry pieceEntry in pieceEntries)
		{
			Bounds.Encapsulate(pieceEntry.GetPosition());
		}
		return Bounds;
	}

	public bool Capture(Selection selection, bool captureCurrentSnapPoints = false, bool keepMarkers = false)
	{
		if (!PlanAuthority.Rune) return false;
		AllInOne.AllInOnePlugin.Log.LogDebug("Collecting piece information");
		int num = 0;
		List<Piece> list = new List<Piece>();
		List<Vector3> list2 = new List<Vector3>();
		Transform transform = null;
		List<TerrainModEntry> list3 = new List<TerrainModEntry>();
		foreach (ZDOID item2 in selection)
		{
			GameObject gameObject = BlueprintManager.GetGameObject(item2, required: true);
			if (gameObject.name.StartsWith("piece_bpsnappoint"))
			{
				list2.Add(gameObject.transform.position);
				if (!keepMarkers && PrivateArea.CheckAccess(gameObject.transform.position, 0, false))
				{
					WearNTear component = gameObject.GetComponent<WearNTear>();
					component.Remove();
				}
				continue;
			}
			if (gameObject.name.StartsWith("piece_bpcenterpoint"))
			{
				if (transform == null)
				{
					transform = gameObject.transform;
				}
				else
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"Multiple center points! Ignoring @ {gameObject.transform.position}");
				}
				if (!keepMarkers && PrivateArea.CheckAccess(gameObject.transform.position, 0, false))
				{
					WearNTear component2 = gameObject.GetComponent<WearNTear>();
					component2.Remove();
				}
				continue;
			}
			if (gameObject.name.StartsWith("piece_bpterrainmod"))
			{
				ZDO zDO = gameObject.GetComponent<ZNetView>().GetZDO();
				TerrainModEntry item = new TerrainModEntry(zDO.GetString(AllInOne.SaveKeys.MarkerShape), gameObject.transform.position, float.Parse(zDO.GetString(AllInOne.SaveKeys.MarkerRadius), CultureInfo.InvariantCulture), int.Parse(zDO.GetString(AllInOne.SaveKeys.MarkerRotation), CultureInfo.InvariantCulture), float.Parse(zDO.GetString(AllInOne.SaveKeys.MarkerSmooth), CultureInfo.InvariantCulture), zDO.GetString(AllInOne.SaveKeys.MarkerPaint));
				list3.Add(item);
				if (!keepMarkers && PrivateArea.CheckAccess(gameObject.transform.position, 0, false))
				{
					WearNTear component3 = gameObject.GetComponent<WearNTear>();
					component3.Remove();
				}
				continue;
			}
			Piece component4 = gameObject.GetComponent<Piece>();
			if (!BlueprintManager.CanCapture(component4))
			{
				AllInOne.AllInOnePlugin.Log.LogWarning($"Ignoring piece {component4}, not able to make blueprint");
				continue;
			}
			if (captureCurrentSnapPoints)
			{
				Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
				foreach (Transform transform2 in componentsInChildren)
				{
					if (transform2.name.StartsWith("$hud_snappoint"))
					{
						list2.Add(transform2.position);
					}
				}
			}
			list.Add(component4);
			num++;
		}
		if (!list.Any())
		{
			return false;
		}
		AllInOne.AllInOnePlugin.Log.LogDebug($"Found {num} pieces");
		Vector3 vector;
		if (transform == null)
		{
			float num2 = 10000000f;
			float num3 = 10000000f;
			float num4 = 10000000f;
			foreach (Piece item3 in list)
			{
				num3 = Math.Min(item3.m_nview.GetZDO().m_position.x, num3);
				num2 = Math.Min(item3.m_nview.GetZDO().m_position.z, num2);
				num4 = Math.Min(item3.m_nview.GetZDO().m_position.y, num4);
			}
			AllInOne.AllInOnePlugin.Log.LogDebug($"{num3} - {num4} - {num2}");
			vector = new Vector3(num3, num4, num2);
		}
		else
		{
			vector = transform.position;
		}
		IOrderedEnumerable<Piece> orderedEnumerable = from x in list
			orderby x.transform.position.y, x.transform.position.x, x.transform.position.z
			select x;
		int num5 = orderedEnumerable.Count();
		if (PieceEntries == null)
		{
			PieceEntries = new PieceEntry[num5];
		}
		else if (PieceEntries.Length != 0)
		{
			Array.Clear(PieceEntries, 0, PieceEntries.Length - 1);
			Array.Resize(ref PieceEntries, num5);
		}
		uint num6 = 0u;
		foreach (Piece item4 in orderedEnumerable)
		{
			Vector3 pos = item4.m_nview.GetZDO().GetPosition() - vector;
			Quaternion rotation = item4.m_nview.GetZDO().GetRotation();
			rotation.eulerAngles = item4.transform.eulerAngles;
			string text = string.Empty;
			TextReceiver component5 = item4.GetComponent<TextReceiver>();
			if (component5 != null)
			{
				text = component5.GetText();
			}
			ItemStand component6 = item4.GetComponent<ItemStand>();
			if (component6 != null && component6.HaveAttachment() && (bool)component6.m_nview)
			{
				string text2 = ObjectDB.instance.GetItemPrefab(component6.m_nview.m_zdo.GetInt("item"))?.name ?? "";
				text = FormattableString.Invariant(FormattableStringFactory.Create("{0}:{1}:{2}:{3}", text2, component6.m_nview.m_zdo.GetInt("variant"), component6.m_nview.m_zdo.GetInt("quality"), component6.m_nview.m_zdo.GetInt("type")));
			}
			ArmorStand component7 = item4.GetComponent<ArmorStand>();
			if (component7 != null && (bool)component7.m_nview)
			{
				text = FormattableString.Invariant($"{component7.m_pose}:");
				text += FormattableString.Invariant($"{component7.m_slots.Count}:");
				for (int num7 = 0; num7 < component7.m_slots.Count; num7++)
				{
					string text3 = ObjectDB.instance.GetItemPrefab(component7.m_nview.m_zdo.GetInt($"{num7}_item"))?.name ?? "";
					text += FormattableString.Invariant($"{text3}:{component7.m_slots[num7].m_visualVariant}:");
				}
			}
			Door component8 = item4.GetComponent<Door>();
			if (component8 != null && (bool)component8.m_nview)
			{
				text = FormattableString.Invariant(FormattableStringFactory.Create("{0}", component8.m_nview.m_zdo.GetInt("state")));
			}
			PrivateArea component9 = item4.GetComponent<PrivateArea>();
			if (component9 != null && (bool)component9.m_nview)
			{
				text = string.Format("{0}", component9.m_nview.m_zdo.GetBool("enabled"));
			}
			Container component10 = item4.GetComponent<Container>();
			if (component10 != null && (bool)component10.m_nview)
			{
				byte[] byteArray = component10.m_nview.GetZDO().GetByteArray(ZDOVars.s_items);
				text = ((byteArray != null) ? Convert.ToBase64String(byteArray) : string.Empty);
			}
			Vector3 localScale = item4.transform.localScale;
			string text4 = item4.name.Split(new char[1] { '(' })[0];
			ZNetView component11 = item4.gameObject.GetComponent<ZNetView>();
			if ((object)component11 != null && component11.m_zdo != null)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(component11.m_zdo.m_prefab);
				if ((object)prefab != null)
				{
					text4 = prefab.name;
				}
			}
			if (text4.EndsWith("_planned"))
			{
				text4 = text4.Replace("_planned", null);
			}
			PieceEntries[num6++] = new PieceEntry(text4, item4.m_category.ToString(), pos, rotation, text, localScale);
		}
		List<Vector3> list4 = (from x in list2
			group x by x into x
			where x.Count() == 1
			select x.Key).ToList();
		if (SnapPoints == null)
		{
			SnapPoints = new SnapPointEntry[list4.Count];
		}
		else if (SnapPoints.Length != 0)
		{
			Array.Clear(SnapPoints, 0, SnapPoints.Length - 1);
			Array.Resize(ref SnapPoints, list4.Count);
		}
		for (int num8 = 0; num8 < list4.Count; num8++)
		{
			SnapPoints[num8] = new SnapPointEntry(list4[num8] - vector);
		}
		if (TerrainMods == null)
		{
			TerrainMods = new TerrainModEntry[list3.Count];
		}
		else if (TerrainMods.Length != 0)
		{
			Array.Clear(TerrainMods, 0, TerrainMods.Length - 1);
			Array.Resize(ref TerrainMods, list3.Count);
		}
		uint num9 = 0u;
		foreach (TerrainModEntry item5 in list3)
		{
			TerrainMods[num9++] = new TerrainModEntry(item5.shape, item5.GetPosition() - vector, item5.radius, item5.rotation, item5.smooth, item5.paint);
		}
		return true;
	}

	public bool CreatePiece(bool preview = false)
	{
		if ((bool)Prefab)
		{
			return false;
		}
		AllInOne.AllInOnePlugin.Log.LogDebug("Creating dynamic prefab " + PrefabName);
		if (PieceEntries == null)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning("Could not create blueprint prefab: No pieces loaded");
			return false;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("piece_blueprint");
		if (prefab == null)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning("Could not load blueprint stub from prefabs");
			return false;
		}
		bool disabled = ZNetView.m_forceDisableInit;
		try
		{
			ZNetView.m_forceDisableInit = true;
			Prefab = UnityEngine.Object.Instantiate(prefab);
		}
		finally { ZNetView.m_forceDisableInit = disabled; }
		Prefab.name = PrefabName;
		Piece component = Prefab.GetComponent<Piece>();
		component.m_name = Name;
		component.m_enabled = true;
		component.m_description = CreateDescription(null);
		DescriptionWithMaterialCost = null;
		if (Thumbnail != null)
		{
			component.m_icon = Sprite.Create(Thumbnail, new Rect(0f, 0f, Thumbnail.width, Thumbnail.height), Vector2.zero);
		}
		if (preview) return true;
		PieceManager.Instance.RegisterPieceInPieceTable(Prefab, "_BlueprintPieceTable", Category);
		CreateKeyHint();
		Prefab.AddComponent<PlacementComponent>();
		return true;
	}

	private string CreateDescription(string materialCost)
	{
		string text = Localization.instance.Localize("$gui_desc_id") + " " + ID;
		text += string.Format("{0}{1} {2}", Environment.NewLine, Localization.instance.Localize("$gui_desc_pieces"), PieceEntries.Length);
		if (!string.IsNullOrEmpty(materialCost))
		{
			text = text + Environment.NewLine + materialCost;
		}
		if (!string.IsNullOrEmpty(Description))
		{
			text = text + Environment.NewLine + Localization.instance.Localize("$gui_desc_description") + Environment.NewLine + Description;
		}
		return text;
	}

	internal string GetDescriptionWithMaterialCost()
	{
		return DescriptionWithMaterialCost ?? (DescriptionWithMaterialCost = CreateDescription(CalculateMaterialCost()));
	}

	private string CalculateMaterialCost()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		bool flag = false;
		foreach (IGrouping<string, PieceEntry> item in from x in PieceEntries
			group x by x.name)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(item.Key);
			if (!prefab)
			{
				flag = true;
			}
			else
			{
				if (!prefab.TryGetComponent<Piece>(out var component))
				{
					continue;
				}
				foreach (Piece.Requirement item2 in component.m_resources.Where((Piece.Requirement x) => x.m_resItem))
				{
					string name = item2.m_resItem.m_itemData.m_shared.m_name;
					dictionary.TryGetValue(name, out var value);
					dictionary[name] = value + item2.m_amount * item.Count();
				}
			}
		}
		if (dictionary.Count == 0 && !flag)
		{
			return null;
		}
		string text = string.Join(", ", from x in dictionary
			orderby x.Value descending
			select $"{x.Value} {Localization.instance.Localize(x.Key)}");
		string text2 = Localization.instance.Localize("$gui_desc_materials") + " " + text;
		if (flag)
		{
			text2 = text2 + " " + Localization.instance.Localize("$gui_desc_materials_incomplete");
		}
		return text2;
	}

	public void CreateKeyHint()
	{
		if (AllInOne.Settings.Dedicated || ZInput.instance == null) return;
		if (KeyHint != null)
		{
			KeyHintManager.Instance.RemoveKeyHint(KeyHint);
		}
		string text = Localization.instance.Localize("$hud_bpoffsetpiece");
		string text2 = LocalizationManager.Instance.TryTranslate(ZInput.instance.GetBoundKeyString(Config.CtrlModifierButton.Name));
		string text3 = LocalizationManager.Instance.TryTranslate(ZInput.instance.GetBoundKeyString(Config.AltModifierButton.Name));
		string text4 = text + " " + text2 + " + " + text3 + " = Y\n" + text2 + " = Z, " + text3 + " = X";
		text4 = text4.Replace("[", null);
		text4 = text4.Replace("]", null);
		string hint = Localization.instance.Localize(IsMirrored ? "$hud_bpunmirror" : "$hud_bpmirror") + "\n" + text2.Replace("[", null).Replace("]", null) + " = " + Localization.instance.Localize("$hud_bpmirrorcopy");
		KeyHint = new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = PrefabName,
			ButtonConfigs = new ButtonConfig[7]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpplace"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = (Config.DirectBuildDefault ? "$hud_bpplanned" : "$hud_bpdirect")
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = Config.ToggleButton.Name,
					Config = Config.ToggleConfig,
					HintToken = "$hud_bpresetoffset"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bprotatepiece"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					Hint = text4
				},
				new ButtonConfig
				{
					Name = Config.MirrorButton.Name,
					Config = Config.MirrorConfig,
					Hint = hint
				}
			}
		};
		KeyHintManager.Instance.AddKeyHint(KeyHint);
	}

	public bool CreateThumbnail(int additionalRotation = 0, bool flush = true)
	{
		bool flag = !HasGhost();
		if (!InstantiateGhost())
		{
			return false;
		}
		Sprite sprite;
		try
		{
			RenderManager.RenderRequest renderRequest = new RenderManager.RenderRequest(Prefab)
			{
				Rotation = RenderManager.IsometricRotation * Quaternion.Euler(0f, additionalRotation, 0f),
				Width = 256,
				Height = 256
			};
			sprite = RenderManager.Instance.Render(renderRequest);
		}
		finally
		{
			if (flag)
			{
				DestroyGhost(immediate: true);
			}
		}
		if (sprite == null)
		{
			return false;
		}
		Texture2D thumbnail = Thumbnail;
		Thumbnail = sprite.texture;
		UnityEngine.Object.Destroy(sprite);
		if ((bool)thumbnail && thumbnail != Thumbnail)
		{
			UnityEngine.Object.Destroy(thumbnail);
		}
		Piece component = Prefab.GetComponent<Piece>();
		if ((bool)component.m_icon && (bool)thumbnail && component.m_icon.texture == thumbnail)
		{
			UnityEngine.Object.Destroy(component.m_icon);
		}
		component.m_icon = Sprite.Create(Thumbnail, new Rect(0f, 0f, Thumbnail.width, Thumbnail.height), Vector2.zero);
		if (flush)
		{
			File.WriteAllBytes(ThumbnailLocation, AllInOne.UiImages.EncodeToPNG(Thumbnail));
		}
		return true;
	}

	public bool InstantiateGhost()
	{
		if (!Prefab)
		{
			return false;
		}
		if (HasGhost())
		{
			return true;
		}
		GameObject prefab = Prefab;
		bool result = true;
		bool disabled = ZNetView.m_forceDisableInit;
		bool terrainDisabled = TerrainOp.m_forceDisableTerrainOps;
		ZNetView.m_forceDisableInit = true;
		TerrainOp.m_forceDisableTerrainOps = true;
		try
		{
			List<PieceEntry> list = new List<PieceEntry>(PieceEntries);
			SnapPointEntry[] snapPoints = SnapPoints;
			foreach (SnapPointEntry snapPointEntry in snapPoints)
			{
				GameObject gameObject = new GameObject
				{
					name = "$hud_snappoint",
					layer = LayerMask.NameToLayer("piece"),
					tag = "snappoint"
				};
				gameObject.SetActive(value: false);
				gameObject.transform.SetParent(prefab.transform, false);
				gameObject.transform.localPosition = snapPointEntry.GetPosition();
			}
			GameObject gameObject3 = new GameObject("place_collider");
			gameObject3.transform.SetParent(prefab.transform);
			gameObject3.layer = LayerMask.NameToLayer("piece_nonsolid");
			SphereCollider sphereCollider = gameObject3.AddComponent<SphereCollider>();
			sphereCollider.radius = 0.002f;
			Transform transform = prefab.transform;
			Dictionary<string, GameObject> dictionary = new Dictionary<string, GameObject>();
			foreach (PieceEntry item in from x in list
				group x by x.name into x
				select x.FirstOrDefault())
			{
				GameObject prefab2 = PrefabManager.Instance.GetPrefab(item.name);
				if (!prefab2)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning("No prefab found for " + item.name + "! You are probably missing a dependency for blueprint " + Name);
				}
				else
				{
					dictionary.Add(item.name, prefab2);
				}
			}
			for (int num = 0; num < list.Count; num++)
			{
				PieceEntry pieceEntry = list[num];
				try
				{
					Vector3 position = transform.position + pieceEntry.GetPosition();
					Quaternion rotation = transform.rotation * pieceEntry.GetRotation();
					Vector3 scale = pieceEntry.GetScale();
					if (dictionary.TryGetValue(pieceEntry.name, out var value))
					{
						GameObject gameObject4 = UnityEngine.Object.Instantiate(value, position, rotation, transform);
						gameObject4.transform.localScale = scale;
						PrepareGhostPiece(gameObject4);
					}
				}
				catch (Exception arg)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning($"Error while creating ghost of line: {pieceEntry.line}\n{arg}");
				}
			}
			if (Config.ShowGridConfig.Value)
			{
				DebugUtils.InitLaserGrid(prefab, GetBounds());
			}
		}
		catch (Exception arg2)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning($"Error caught while instantiating {Name}: {arg2}");
			result = false;
		}
		finally
		{
			ZNetView.m_forceDisableInit = disabled;
			TerrainOp.m_forceDisableTerrainOps = terrainDisabled;
		}
		return result;
	}

	private void PrepareGhostPiece(GameObject child)
	{
		MonoBehaviour[] componentsInChildren = child.GetComponentsInChildren<MonoBehaviour>();
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (!(monoBehaviour == null) && !(monoBehaviour is TMP_Text))
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		Collider[] componentsInChildren2 = child.GetComponentsInChildren<Collider>();
		foreach (Collider obj in componentsInChildren2)
		{
			UnityEngine.Object.DestroyImmediate(obj);
		}
		Transform[] componentsInChildren3 = child.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren3)
		{
			if (transform.name.StartsWith("$hud_snappoint"))
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
		}
		MeshRenderer[] componentsInChildren4 = child.GetComponentsInChildren<MeshRenderer>();
		MeshRenderer[] array = componentsInChildren4;
		foreach (MeshRenderer meshRenderer in array)
		{
			if (meshRenderer.sharedMaterial != null)
			{
				Material[] sharedMaterials = meshRenderer.sharedMaterials;
				for (int m = 0; m < sharedMaterials.Length; m++)
				{
					sharedMaterials[m] = GetGhostMaterial(sharedMaterials[m]);
				}
				meshRenderer.sharedMaterials = sharedMaterials;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			}
		}
	}

	private static Material GetGhostMaterial(Material source)
	{
		if (source == null)
		{
			return null;
		}
		if (GhostMaterials.TryGetValue(source, out var value) && (bool)value)
		{
			return value;
		}
		value = new Material(source);
		value.SetFloat("_RippleDistance", 0f);
		value.SetFloat("_ValueNoise", 0f);
		GhostMaterials[source] = value;
		return value;
	}

	private bool HasGhost()
	{
		if ((bool)Prefab)
		{
			return Prefab.transform.childCount > 1;
		}
		return false;
	}

	public void DestroyGhost(bool immediate = false)
	{
		if (!HasGhost())
		{
			return;
		}
		List<GameObject> list = new List<GameObject>();
		foreach (Transform item in Prefab.transform)
		{
			if (item.name != "_GhostOnly")
			{
				list.Add(item.gameObject);
			}
		}
		foreach (GameObject item2 in list)
		{
			if (immediate)
			{
				UnityEngine.Object.DestroyImmediate(item2);
			}
			else
			{
				UnityEngine.Object.Destroy(item2);
			}
		}
		GhostActiveTime = 0f;
	}

	internal void DestroyPreview()
	{
		if (Prefab) UnityEngine.Object.Destroy(Prefab);
		Prefab = null;
	}

	public void DestroyBlueprint(bool deleteFile = true)
	{
		if ((bool)Prefab)
		{
			PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_BlueprintPieceTable");
			if (pieceTable == null)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning("_BlueprintPieceTable not found");
				return;
			}
			if (pieceTable.m_pieces.Contains(Prefab))
			{
				AllInOne.AllInOnePlugin.Log.LogInfo("Removing " + PrefabName + " from BlueprintRune");
				pieceTable.m_pieces.Remove(Prefab);
			}
			if (PieceManager.Instance.GetPiece(PrefabName) != null)
			{
				PieceManager.Instance.RemovePiece(PrefabName);
			}
			PrefabManager.Instance.DestroyPrefab(PrefabName);
			if ((bool)Player.m_localPlayer && Player.m_localPlayer.m_knownRecipes.Contains(PrefabName))
			{
				Player.m_localPlayer.m_knownRecipes.Remove(PrefabName);
			}
			Prefab = null;
		}
		if (KeyHint != null)
		{
			KeyHintManager.Instance.RemoveKeyHint(KeyHint);
			KeyHint = null;
		}
		if (!deleteFile) return;
		if (File.Exists(FileLocation))
		{
			File.Delete(FileLocation);
		}
		if (File.Exists(ThumbnailLocation))
		{
			File.Delete(ThumbnailLocation);
		}
	}
}
