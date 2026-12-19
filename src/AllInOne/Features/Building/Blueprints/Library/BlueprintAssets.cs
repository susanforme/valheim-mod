using System.Collections.Generic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using PlanBuild.Blueprints.Components;
using PlanBuild.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintAssets
{
	public const string BlueprintTooltipName = "BlueprintTooltip";

	public static GameObject BlueprintTooltip;

	internal static Sprite BlueprintIcon { get; private set; }

	public const string BlueprintGUIName = "BlueprintGUI";

	public const string SelectionGUIName = "SelectionGUI";

	public const string SelectionSaveGUIName = "SelectionSaveGUI";

	public const string TerrainModGUIName = "TerrainModGUI";

	public const string StandingBlueprintRuneName = "piece_world_standing_blueprint_rune";

	public const string BlueprintRuneStackName = "piece_world_blueprint_rune_stack";

	public const string BlueprintRuneName = "BlueprintRune";

	public const string BlueprintRuneItemName = "$item_blueprintrune";

	public const string PieceTableName = "_BlueprintPieceTable";

	public const string CategoryTools = "Tools";

	public const string CategoryClipboard = "Clipboard";

	public const string CategoryBlueprints = "Blueprints";

	public const string PieceSnapPointName = "piece_bpsnappoint";

	public const string PieceSnapPointInstanceName = "piece_bpsnappointinstance";

	public const string PieceCenterPointName = "piece_bpcenterpoint";

	public const string PieceCenterPointInstanceName = "piece_bpcenterpointinstance";

	public const string PieceTerrainModName = "piece_bpterrainmod";

	public const string PieceTerrainModInstanceName = "piece_bpterrainmodinstance";

	public const string PieceCaptureName = "piece_bpcapture";

	public const string PieceSelectAddName = "piece_bpselectadd";

	public const string PieceSelectRemoveName = "piece_bpselectremove";

	public const string PieceSelectEditName = "piece_bpselectedit";

	public const string PieceDeletePlansName = "piece_bpdelete";

	public const string PieceDeleteObjectsName = "piece_bpobjects";

	public const string PieceTerrainName = "piece_bpterrain";

	public const string PiecePaintName = "piece_bppaint";

	private static KeyHintConfig TerrainKeyHint;

	private static KeyHintConfig PaintKeyHint;

	public static void Load(AssetBundle assetBundle)
	{
		GameObject[] array = assetBundle.LoadAllAssets<GameObject>();
		Dictionary<string, GameObject> dictionary = new Dictionary<string, GameObject>(array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			dictionary.Add(array[i].name, array[i]);
		}
		BlueprintGUI.Init(dictionary["BlueprintGUI"]);
		SelectionGUI.Init(dictionary["SelectionGUI"]);
		SelectionSaveGUI.Init(dictionary["SelectionSaveGUI"]);
		TerrainModGUI.Init(dictionary["TerrainModGUI"]);
		BlueprintTooltip = dictionary["BlueprintTooltip"];
		GUIManager.OnCustomGUIAvailable += InitTooltipGUI;
		GUIManager.OnCustomGUIAvailable += CreateCustomKeyHints;
		string[] array2 = new string[2] { "piece_world_standing_blueprint_rune", "piece_world_blueprint_rune_stack" };
		foreach (string key in array2)
		{
			CustomPiece customPiece = new CustomPiece(dictionary[key], fixReference: false, new PieceConfig
			{
				PieceTable = "Hammer",
				Usage = new string[1] { PieceUsages.Misc },
				Requirements = new RequirementConfig[1]
				{
					new RequirementConfig
					{
						Item = "Stone",
						Amount = 5,
						Recover = true
					}
				}
			});
			customPiece.PiecePrefab.AddComponent<WorldBlueprintRune>();
			customPiece.FixReference = true;
			PieceManager.Instance.AddPiece(customPiece);
		}
		CustomPieceTable customPieceTable = new CustomPieceTable("_BlueprintPieceTable", new PieceTableConfig
		{
			CanRemovePieces = false,
			GuessUsage = false
		});
		PieceManager.Instance.AddPieceTable(customPieceTable);
		CustomItem customItem = new CustomItem(dictionary["BlueprintRune"], fixReference: false, new ItemConfig
		{
			Amount = 1,
			Requirements = new RequirementConfig[1]
			{
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1
				}
			}
		});
		customItem.ItemDrop.m_itemData.m_shared.m_buildPieces = customPieceTable.PieceTable;
		ItemManager.Instance.AddItem(customItem);
		GameObject prefab = dictionary["piece_blueprint"];
		BlueprintIcon = prefab.GetComponent<Piece>().m_icon;
		PrefabManager.Instance.AddPrefab(prefab);
		string[] array3 = new string[11]
		{
			"piece_bpcapture", "piece_bpselectadd", "piece_bpselectremove", "piece_bpselectedit", "piece_bpsnappoint", "piece_bpcenterpoint", "piece_bpterrainmod", "piece_bpdelete", "piece_bpterrain", "piece_bpobjects",
			"piece_bppaint"
		};
		foreach (string text in array3)
		{
			CustomPiece customPiece2 = new CustomPiece(dictionary[text], fixReference: false, new PieceConfig
			{
				PieceTable = "_BlueprintPieceTable",
				Category = "Tools"
			});
			PieceManager.Instance.AddPiece(customPiece2);
			switch (text)
			{
			case "piece_bpcapture":
				dictionary[text].AddComponent<CaptureComponent>();
				break;
			case "piece_bpselectadd":
				dictionary[text].AddComponent<SelectAddComponent>();
				break;
			case "piece_bpselectremove":
				dictionary[text].AddComponent<SelectRemoveComponent>();
				break;
			case "piece_bpselectedit":
				dictionary[text].AddComponent<SelectEditComponent>();
				break;
			case "piece_bpsnappoint":
			{
				MarkerComponent markerComponent3 = dictionary[text].AddComponent<MarkerComponent>();
				markerComponent3.PieceInstanceName = "piece_bpsnappointinstance";
				CustomPrefab customPrefab3 = new CustomPrefab(dictionary["piece_bpsnappointinstance"], fixReference: false);
				PrefabManager.Instance.AddPrefab(customPrefab3);
				break;
			}
			case "piece_bpcenterpoint":
			{
				MarkerComponent markerComponent2 = dictionary[text].AddComponent<MarkerComponent>();
				markerComponent2.PieceInstanceName = "piece_bpcenterpointinstance";
				CustomPrefab customPrefab2 = new CustomPrefab(dictionary["piece_bpcenterpointinstance"], fixReference: false);
				PrefabManager.Instance.AddPrefab(customPrefab2);
				break;
			}
			case "piece_bpterrainmod":
			{
				MarkerComponent markerComponent = dictionary[text].AddComponent<MarkerComponent>();
				markerComponent.PieceInstanceName = "piece_bpterrainmodinstance";
				CustomPrefab customPrefab = new CustomPrefab(dictionary["piece_bpterrainmodinstance"], fixReference: false);
				PrefabManager.Instance.AddPrefab(customPrefab);
				dictionary["piece_bpterrainmodinstance"].AddComponent<TerrainModMarker>();
				dictionary["piece_bpterrainmodinstance"].AddComponent<ShapedProjector>();
				break;
			}
			case "piece_bpdelete":
				dictionary[text].AddComponent<DeletePlansComponent>();
				break;
			case "piece_bpobjects":
				dictionary[text].AddComponent<DeleteObjectsComponent>();
				break;
			case "piece_bpterrain":
				dictionary[text].AddComponent<TerrainComponent>();
				break;
			case "piece_bppaint":
				dictionary[text].AddComponent<PaintComponent>();
				break;
			}
		}
		static void InitTooltipGUI()
		{
			BlueprintTooltip.transform.Find("Background").Find("BPText").GetComponent<Text>()
				.font = GUIManager.Instance.AveriaSerif;
			GUIManager.OnCustomGUIAvailable -= InitTooltipGUI;
		}
	}

	private static void CreateCustomKeyHints()
	{
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			ButtonConfigs = new ButtonConfig[1]
			{
				new ButtonConfig
				{
					Name = "BuildMenu",
					HintToken = "$hud_buildmenu"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpcapture",
			ButtonConfigs = new ButtonConfig[5]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpcapture"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_bpcapture_vanilla"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_bpcapture_highlight"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bpradius"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpselectadd",
			ButtonConfigs = new ButtonConfig[6]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_blueprint_select_add"
				},
				new ButtonConfig
				{
					Name = Config.ToggleButton.Name,
					Config = Config.ToggleConfig,
					HintToken = "$hud_blueprint_select_add_switch"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_blueprint_select_add_connected"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_blueprint_select_add_radius"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_blueprint_select_add_between"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpselectremove",
			ButtonConfigs = new ButtonConfig[6]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_blueprint_select_remove"
				},
				new ButtonConfig
				{
					Name = Config.ToggleButton.Name,
					Config = Config.ToggleConfig,
					HintToken = "$hud_blueprint_select_remove_switch"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_blueprint_select_remove_connected"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_blueprint_select_remove_radius"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_blueprint_select_clear"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpselectedit",
			ButtonConfigs = new ButtonConfig[1]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_blueprint_select_edit"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpsnappoint",
			ButtonConfigs = new ButtonConfig[4]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpsnappoint"
				},
				new ButtonConfig
				{
					Name = "Remove",
					HintToken = "$hud_bpremovemarker"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bprotate"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpcenterpoint",
			ButtonConfigs = new ButtonConfig[4]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpcenterpoint"
				},
				new ButtonConfig
				{
					Name = "Remove",
					HintToken = "$hud_bpremovemarker"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bprotate"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpterrainmod",
			ButtonConfigs = new ButtonConfig[4]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpterrainmod"
				},
				new ButtonConfig
				{
					Name = "Remove",
					HintToken = "$hud_bpremovemarker"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bprotate"
				}
			}
		});
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpdelete",
			ButtonConfigs = new ButtonConfig[3]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpdelete"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_bpdelete_radius"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				}
			}
		});
		CreateTerrainKeyHints();
		KeyHintManager.Instance.AddKeyHint(new KeyHintConfig
		{
			Item = "BlueprintRune",
			Piece = "piece_bpobjects",
			ButtonConfigs = new ButtonConfig[5]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpobjects_deleteveg"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_bpobjects_deletepieces"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_bpobjects_deleteall"
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bpradius"
				}
			}
		});
		GUIManager.OnCustomGUIAvailable -= CreateCustomKeyHints;
	}

	private static string GetBoundKeyName(ButtonConfig button)
	{
		return LocalizationManager.Instance.TryTranslate(ZInput.instance.GetBoundKeyString(button.Name)).Replace("[", null).Replace("]", null);
	}

	internal static void CreateTerrainKeyHints()
	{
		if (ZInput.instance != null)
		{
			if (TerrainKeyHint != null)
			{
				KeyHintManager.Instance.RemoveKeyHint(TerrainKeyHint);
			}
			if (PaintKeyHint != null)
			{
				KeyHintManager.Instance.RemoveKeyHint(PaintKeyHint);
			}
			string boundKeyName = GetBoundKeyName(Config.ShiftModifierButton);
			string hint = Localization.instance.Localize("$hud_bpsquare_width", boundKeyName);
			string hint2 = Localization.instance.Localize("$hud_bpsquare_depth", boundKeyName);
			string hint3 = Localization.instance.Localize("$hud_bpterrain_tilt", GetBoundKeyName(Config.AltModifierButton));
			KeyHintConfig keyHintConfig = new KeyHintConfig();
			keyHintConfig.Item = "BlueprintRune";
			keyHintConfig.Piece = "piece_bpterrain";
			keyHintConfig.ButtonConfigs = new ButtonConfig[9]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bpterrain_flatten"
				},
				new ButtonConfig
				{
					Name = Config.ToggleButton.Name,
					Config = Config.ToggleConfig,
					HintToken = "$hud_bpterrain_marker"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_bpterrain_alt"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_bpterrain_ctrl"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					Hint = hint
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					Hint = hint2
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					Hint = hint3
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bpradius"
				}
			};
			TerrainKeyHint = keyHintConfig;
			KeyHintManager.Instance.AddKeyHint(TerrainKeyHint);
			keyHintConfig = new KeyHintConfig();
			keyHintConfig.Item = "BlueprintRune";
			keyHintConfig.Piece = "piece_bppaint";
			keyHintConfig.ButtonConfigs = new ButtonConfig[8]
			{
				new ButtonConfig
				{
					Name = "Attack",
					HintToken = "$hud_bppaint_reset"
				},
				new ButtonConfig
				{
					Name = Config.ToggleButton.Name,
					Config = Config.ToggleConfig,
					HintToken = "$hud_bppaint_marker"
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					HintToken = "$hud_bppaint_alt"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					HintToken = "$hud_bppaint_ctrl"
				},
				new ButtonConfig
				{
					Name = Config.CtrlModifierButton.Name,
					Config = Config.CtrlModifierConfig,
					Hint = hint
				},
				new ButtonConfig
				{
					Name = Config.AltModifierButton.Name,
					Config = Config.AltModifierConfig,
					Hint = hint2
				},
				new ButtonConfig
				{
					Name = Config.ShiftModifierButton.Name,
					Config = Config.ShiftModifierConfig,
					HintToken = "$hud_bpcamera"
				},
				new ButtonConfig
				{
					Name = "Scroll",
					Axis = "Mouse ScrollWheel",
					HintToken = "$hud_bpradius"
				}
			};
			PaintKeyHint = keyHintConfig;
			KeyHintManager.Instance.AddKeyHint(PaintKeyHint);
		}
	}
}
