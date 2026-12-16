using System.Text;
using BepInEx.Configuration;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Terrain.Caves.Digging;

internal static partial class DigHud
{
	public static string Describe()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return Loc.T("cave.command.world");
		}
		StringBuilder stringBuilder = new();
		stringBuilder.AppendLine(Loc.T("cave.preview.enabled", CaveSettings.VoxelDigging.Value, CaveSettings.DigPreview.Value));
		ItemDrop.ItemData rightItem = localPlayer.GetRightItem();
		string text = ((rightItem?.m_shared != null) ? global::Localization.instance.Localize(rightItem.m_shared.m_name) : Loc.T("cave.none"));
		if (rightItem?.m_shared == null)
		{
			stringBuilder.AppendLine(Loc.T("cave.preview.empty", text));
		}
		else if (rightItem.m_shared.m_spawnOnHitTerrain == null)
		{
			stringBuilder.AppendLine(Loc.T("cave.preview.missing", text));
		}
		else if (rightItem.m_shared.m_spawnOnHitTerrain.GetComponentInChildren<TerrainOp>(includeInactive: true) == null)
		{
			stringBuilder.AppendLine(Loc.T("cave.preview.op", text));
		}
		else
		{
			stringBuilder.AppendLine(Loc.T("cave.preview.tool", text));
		}
		stringBuilder.AppendLine(Loc.T("cave.preview.blocked", InputBlocked(), localPlayer.IsDead(), localPlayer.InPlaceMode()));
		string? value;
		if (_projectorFailed)
		{
			value = Loc.T("cave.preview.unavailable", _projectorSource);
		}
		else
		{
			value = ((_projector == null) ? Loc.T("cave.preview.notReady") : Loc.T("cave.preview.projector", new object[5]
			{
				_projector.gameObject.activeSelf ? Loc.T("cave.preview.visible") : Loc.T("cave.preview.hidden"),
				_projector.transform.position,
				_projector.Normal,
				_projectorSource,
				_projector.MaterialSource
			}));
		}
		stringBuilder.AppendLine(value);
		if (rightItem?.m_shared?.m_attack != null)
		{
			Attack attack = rightItem.m_shared.m_attack;
			stringBuilder.AppendLine(Loc.T("cave.preview.attack", new object[6] { attack.m_attackRange, attack.m_attackHeight, attack.m_attackOffset, attack.m_attackRayWidth, attack.m_attackAngle, attack.m_maxYAngle }));
			if (_projector != null && _projector.gameObject.activeSelf)
			{
				stringBuilder.AppendLine(Loc.T("cave.preview.aim", Vector3.Distance(AttackOrigin(localPlayer, attack), _projector.transform.position)));
			}
		}
		if (Attack_SpawnOnHitTerrain_Patch.LastHitPoint.HasValue && _projector != null)
		{
			stringBuilder.AppendLine(Loc.T("cave.preview.hit", Attack_SpawnOnHitTerrain_Patch.LastHitPoint.Value, Vector3.Distance(Attack_SpawnOnHitTerrain_Patch.LastHitPoint.Value, _projector.transform.position)));
		}
		stringBuilder.AppendLine(Loc.T("cave.preview.bar", CaveSettings.DigControlsModifier.Value, Held(CaveSettings.DigControlsModifier.Value), _bar != null));
		float num = ToolLimits.Radius(rightItem);
		string text2 = (float.IsPositiveInfinity(num) ? Loc.T("cave.none") : Loc.T("cave.preview.width", num * 2f));
		stringBuilder.Append(Loc.T("cave.preview.limit", new object[7]
		{
			DigSettings.Radius * 2f,
			DigSettings.Radius,
			DigSettings.Shape,
			DigSettings.Mode,
			DigSettings.MaxRadius * 2f,
			text2,
			DigSettings.CustomizationAllowed ? Loc.T("cave.preview.allowed") : Loc.T("cave.preview.locked")
		}));
		return stringBuilder.ToString();
	}
}
