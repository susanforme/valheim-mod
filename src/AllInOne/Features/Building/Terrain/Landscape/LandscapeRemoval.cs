using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class LandscapeRemoval
{
	[HarmonyPatch(typeof(Player), "RemovePiece")]
	private static class Player_RemovePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, ref bool __result, PieceTable ___m_buildPieces, int ___m_removeRayMask, EffectList ___m_removeEffects)
		{
			if (!Selection_Patches.IsHoeTable(___m_buildPieces))
			{
				return true;
			}
			__result = false;
			if (!LandscapeTools.Enabled || !Aim(__instance, ___m_removeRayMask, out var hit))
			{
				return false;
			}
			Piece componentInParent = hit.collider.GetComponentInParent<Piece>();
			if (componentInParent != null && IsLandscaping(componentInParent))
			{
				var view = componentInParent.GetComponent<ZNetView>();
				if (!view || !view.IsValid()) return false;
				var obj = view.GetZDO();
				HoeAuthority.Run(HoeAuthority.Operation.Remove, obj.GetPosition(), 0, () =>
				{
					if (view && view.IsValid() && componentInParent && Selection_Patches.IsUsingHoe(__instance))
						Remove(__instance, componentInParent, ___m_removeEffects);
				}, obj.GetPrefab(), target: obj.m_uid);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateWearNTearHover")]
	private static class Player_UpdateWearNTearHover_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, PieceTable ___m_buildPieces, int ___m_removeRayMask, ref Piece ___m_hoveringPiece)
		{
			if (__instance != Player.m_localPlayer)
			{
				return true;
			}
			if (!__instance.InPlaceMode() || !Selection_Patches.IsHoeTable(___m_buildPieces))
			{
				SetHighlight(null);
				return true;
			}
			___m_hoveringPiece = null;
			SetHighlight(AimedTarget(__instance, ___m_removeRayMask));
			return false;
		}
	}

	private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

	private static readonly int MainColor = Shader.PropertyToID("_Color");

	private static readonly Color HighlightColor = new Color(0.6f, 0.8f, 1f);

	private static GameObject _highlighted;

	private static bool Aim(Player player, int rayMask, out RaycastHit hit)
	{
		Transform transform = GameCamera.instance.transform;
		if (Physics.Raycast(transform.position, transform.forward, out hit, 50f, rayMask))
		{
			return Vector3.Distance(hit.point, player.m_eye.position) < player.m_maxPlaceDistance;
		}
		return false;
	}

	private static GameObject AimedTarget(Player player, int rayMask)
	{
		if (!Aim(player, rayMask, out var hit))
		{
			return null;
		}
		Piece componentInParent = hit.collider.GetComponentInParent<Piece>();
		if (!(componentInParent != null) || !IsLandscaping(componentInParent))
		{
			return null;
		}
		return componentInParent.gameObject;
	}

	private static void SetHighlight(GameObject target)
	{
		if (!(target == _highlighted))
		{
			MaterialMan instance = MaterialMan.instance;
			if (_highlighted != null && instance != null)
			{
				instance.ResetValue(_highlighted, MainColor);
				instance.ResetValue(_highlighted, EmissionColor);
			}
			_highlighted = target;
			if (target != null && instance != null)
			{
				instance.SetValue(target, EmissionColor, HighlightColor * 0.4f);
				instance.SetValue(target, MainColor, HighlightColor);
			}
		}
	}

	private static bool IsLandscaping(Piece piece)
	{
		string prefabName = Utils.GetPrefabName(piece.gameObject);
		if (!prefabName.StartsWith("mm_place_"))
		{
			return prefabName == "mm_pond_frog";
		}
		return true;
	}

	private static void Remove(Player player, Piece piece, EffectList removeEffects)
	{
		if (Location.IsInsideNoBuildLocation(piece.transform.position))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_nobuildzone");
			return;
		}
		if (!PrivateArea.CheckAccess(piece.transform.position))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
			return;
		}
		ZNetView component = piece.GetComponent<ZNetView>();
		if (!(component == null) && component.IsValid())
		{
			Vector3 position = piece.transform.position;
			if (!component.IsOwner()) component.ClaimOwnership();
			if (!component.IsValid() || !component.IsOwner()) return;
			piece.GetComponent<IRemoved>()?.OnRemoved();
			WearNTear component2 = piece.GetComponent<WearNTear>();
			if (component2 != null)
			{
				component2.Remove();
			}
			else
			{
				piece.DropResources();
				(AddPrefabs.pickableDestroy ?? piece.m_placeEffect).Create(piece.transform.position, piece.transform.rotation, piece.transform, 1f, -1, player.GetZDOID());
				ZNetScene.instance.Destroy(piece.gameObject);
			}
			removeEffects.Create(position, Quaternion.identity, null, 1f, -1, player.GetZDOID());
		}
	}
}
