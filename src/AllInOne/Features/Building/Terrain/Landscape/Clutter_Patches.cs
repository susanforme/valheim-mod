using System;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class Clutter_Patches
{
	[HarmonyPatch(typeof(ZNetScene), "CreateObject")]
	private static class ZNetScene_CreateObject_Patch
	{
		private static bool _logged;

		private static bool Prefix(ZNetScene __instance, ZDO zdo, ref GameObject __result)
		{
			int prefab = zdo.GetPrefab();
			if (prefab == 0 || __instance.GetPrefab(prefab) != null || !IsLegacyClutter(zdo))
			{
				return true;
			}
			__result = null;
			if (!_logged)
			{
				_logged = true;
				AllInOnePlugin.Log.LogInfo("[MyDirtyHoe] Removing clutter painted with 2.1.0, which the current version no longer supports");
			}
			if (ZNet.instance.IsServer())
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zdo);
				zdo.Created = true;
			}
			return false;
		}

		private static bool IsLegacyClutter(ZDO zdo)
		{
			float value2;
			if (!zdo.GetString(SaveKeys.HoeClutterId, out var value) && !zdo.GetString(SaveKeys.HoeClutter, out value))
			{
				return zdo.GetFloat(SaveKeys.HoeRadius, out value2);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetScene_Awake_Patch
	{
		[HarmonyPriority(0)]
		private static void Postfix()
		{
			ClutterBootstrap.TryRegister();
			RockBootstrap.TryRegister();
		}
	}

	[HarmonyPatch(typeof(ClutterSystem), "Awake")]
	private static class ClutterSystem_Awake_Patch
	{
		[HarmonyPriority(0)]
		private static void Postfix()
		{
			ClutterCatalog.Invalidate();
			ClutterBootstrap.TryRegister();
		}
	}

	[HarmonyPatch(typeof(ClutterSystem), "ResetGrass")]
	private static class ClutterSystem_ResetGrass_Patch
	{
		private static void Postfix(Vector3 center, float radius)
		{
			ClutterPatch.OnTerrainChanged(center, radius);
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece", new Type[] { typeof(Piece) })]
	private static class Player_TryPlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Piece piece, ref bool __result)
		{
			ClutterBrush clutterBrush = ((piece == null) ? null : piece.GetComponent<ClutterBrush>());
			if (clutterBrush == null || clutterBrush.EraseMode || TryConsumePlaceClick())
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "PlacePiece", new Type[]
	{
		typeof(Piece),
		typeof(Vector3),
		typeof(Quaternion),
		typeof(bool),
		typeof(bool)
	})]
	private static class Player_PlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Piece piece, Vector3 pos)
		{
			ClutterBrush clutterBrush = ((piece == null) ? null : piece.GetComponent<ClutterBrush>());
			if (clutterBrush != null && clutterBrush.ClearForestry)
			{
				ClearForestry(piece, clutterBrush, pos);
				return false;
			}
			if (clutterBrush == null || !clutterBrush.EraseMode)
			{
				return true;
			}
			float currentRadius = clutterBrush.CurrentRadius;
			bool flag = false;
			for (int num = ClutterPatch.All.Count - 1; num >= 0; num--)
			{
				ClutterPatch clutterPatch = ClutterPatch.All[num];
				if (!(clutterPatch == null) && clutterPatch.OverlapsCircle(pos, currentRadius))
				{
					if (!PrivateArea.CheckAccess(clutterPatch.transform.position, 0f, flash: false))
					{
						flag = true;
					}
					else if (clutterPatch.IsInsideCircle(pos, currentRadius))
					{
						clutterPatch.DestroyNetworked();
					}
					else
					{
						clutterPatch.ApplyEraseCircle(pos, currentRadius);
					}
				}
			}
			if (flag && Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_privatezone");
			}
			piece.m_placeEffect.Create(pos, Quaternion.identity);
			return false;
		}

		private static void ClearForestry(Piece piece, ClutterBrush brush, Vector3 pos)
		{
			if (LandscapeSettings.enableClearForestry.Value)
			{
				if (!RemoveForestry.Clear(pos, brush.CurrentRadius, flat: true) && Player.m_localPlayer != null)
				{
					Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_privatezone");
				}
				piece.m_placeEffect.Create(pos, Quaternion.identity);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix()
		{
			ClutterPatch.SuspendPlacementColliders(suspended: true);
		}

		private static Exception Finalizer(Exception __exception)
		{
			ClutterPatch.SuspendPlacementColliders(suspended: false);
			return __exception;
		}

		private static void Postfix(GameObject ___m_placementGhost)
		{
			if (___m_placementGhost != null && ___m_placementGhost.activeInHierarchy)
			{
				___m_placementGhost.GetComponent<ClutterBrushGhost>()?.Draw();
			}
		}
	}

	private const float PlaceClickBuffer = 0.3f;

	private static float _pendingClickAt = -9999f;

	private static int _clickUsedFrame = -1;

	internal static void RecordPlaceClick()
	{
		if (PlaceButtonDown() && _clickUsedFrame != Time.frameCount)
		{
			_pendingClickAt = Time.time;
		}
	}

	private static bool PlaceButtonDown()
	{
		if (!ZInput.GetButtonDown("Attack"))
		{
			return ZInput.GetButtonDown("JoyPlace");
		}
		return true;
	}

	internal static bool TryConsumePlaceClick()
	{
		if (HoeAuthority.Replaying) return true;
		if (PlaceButtonDown())
		{
			_clickUsedFrame = Time.frameCount;
			_pendingClickAt = -9999f;
			return true;
		}
		if (Time.time - _pendingClickAt < 0.3f)
		{
			_pendingClickAt = -9999f;
			return true;
		}
		return false;
	}
}
