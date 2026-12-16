using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampEditor
{
	private static TraderCampBlueprint? _camp;

	private static ZNet? _net;

	private static string _revision = "";

	private static string _pending = "";

	private static float _sentAt;

	private static readonly Stack<CampEditablePiece> Removed = new Stack<CampEditablePiece>();

	internal static bool Active
	{
		get
		{
			if (_camp != null && _net == ZNet.instance)
			{
				return Player.m_localPlayer != null;
			}
			return false;
		}
	}

	internal static bool IsEditing(TraderCampBlueprint camp)
	{
		if (Active)
		{
			return _camp == camp;
		}
		return false;
	}

	internal static bool CanEditAt(Vector3 point)
	{
		if (Active && _pending.Length == 0 && Admin.IsLocal(MultiplayerNetwork.ServerGrantsAdmin))
		{
			return Vector3.Distance(point, _camp.transform.position) <= 120f;
		}
		return false;
	}

	internal static bool Command(string[] args, Terminal output)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : "");
		if (text != "edit" && text != "save" && text != "cancel" && text != "remove" && text != "add" && (!(text == "undo") || !Active))
		{
			return false;
		}
		try
		{
			if (text == "edit")
			{
				if (Active)
				{
					output.AddString("Already editing. Use it camp save or it camp cancel first.");
					return true;
				}
				Player localPlayer = Player.m_localPlayer;
				TraderCampBlueprint traderCampBlueprint = ((localPlayer == null) ? null : TraderCampBlueprint.Nearest(localPlayer.transform.position, 120f));
				if (traderCampBlueprint?.Buildings == null)
				{
					throw new InvalidOperationException("No loaded camp building within 120 m.");
				}
				if (traderCampBlueprint.Busy)
				{
					throw new InvalidOperationException("The camp is still being built; try again in a moment.");
				}
				_revision = CampEdits.Revision();
				_camp = traderCampBlueprint;
				_net = ZNet.instance;
				_pending = "";
				Removed.Clear();
				output.AddString("Editing " + traderCampBlueprint.TraderId + ". Hammer: place / remove. Console: it camp add IT_BlacksmithTailorTable, it camp remove, it camp undo. Save: it camp save; discard: it camp cancel. Draft is visible only to you.");
				return true;
			}
			if (!Active)
			{
				throw new InvalidOperationException("Start with it camp edit near the trader's building.");
			}
			if (_pending.Length > 0 && Time.realtimeSinceStartup - _sentAt > 30f)
			{
				_pending = "";
				output.AddString("Server response timed out; draft retained. Retry save, or cancel and reconnect to obtain the host's current layout.");
			}
			if (text == "cancel")
			{
				if (_pending.Length > 0)
				{
					throw new InvalidOperationException("A save is in flight; wait for the server's answer before cancelling.");
				}
				End();
				TraderCampBlueprint.RebuildAll();
				output.AddString("Draft discarded; saved layout restored.");
				return true;
			}
			if (_pending.Length > 0)
			{
				throw new InvalidOperationException("Waiting for the server to save this draft.");
			}
			switch (text)
			{
			case "undo":
				while (Removed.Count > 0)
				{
					CampEditablePiece campEditablePiece2 = Removed.Pop();
					if (campEditablePiece2 != null)
					{
						campEditablePiece2.gameObject.SetActive(value: true);
						output.AddString("Last removed piece restored.");
						return true;
					}
				}
				output.AddString("No removed piece to restore.");
				return true;
			case "remove":
				output.AddString(RemoveAimed() ? "Piece removed from the draft." : "Look at a building piece within 10 m of your character.");
				return true;
			case "add":
			{
				Player localPlayer2 = Player.m_localPlayer;
				Vector3 vector2 = localPlayer2.transform.position + localPlayer2.transform.forward * 2.5f;
				vector2.y = TraderNoticeBoard.SurfaceBelow(vector2, vector2.y + 1.5f, localPlayer2.transform);
				string text3 = ((args.Length > 2) ? args[2] : "IT_BlacksmithTailorTable");
				if (!Add(text3, vector2, Quaternion.Euler(0f, localPlayer2.transform.eulerAngles.y + 180f, 0f)))
				{
					throw new InvalidOperationException("Cannot add this prefab here; use an existing, static building piece.");
				}
				output.AddString(text3 + " added to the draft. it camp save publishes it.");
				return true;
			}
			default:
			{
				List<string> list = new List<string>();
				CampEditSlot[] componentsInChildren = _camp.Buildings.GetComponentsInChildren<CampEditSlot>();
				foreach (CampEditSlot campEditSlot in componentsInChildren)
				{
					CampEdits.Snapshot snapshot = new CampEdits.Snapshot
					{
						Slot = campEditSlot.Index,
						Source = campEditSlot.Source
					};
					CampEditablePiece[] componentsInChildren2 = campEditSlot.GetComponentsInChildren<CampEditablePiece>();
					foreach (CampEditablePiece campEditablePiece in componentsInChildren2)
					{
						Vector3 vector = campEditSlot.Origin + campEditSlot.transform.InverseTransformPoint(campEditablePiece.transform.position);
						Quaternion quaternion = Quaternion.Normalize(Quaternion.Inverse(campEditSlot.transform.rotation) * campEditablePiece.transform.rotation);
						Vector3 lossyScale = campEditablePiece.transform.lossyScale;
						Vector3 lossyScale2 = campEditSlot.transform.lossyScale;
						Vector3 baseScale = campEditablePiece.BaseScale;
						snapshot.Pieces.Add(new CampEdits.SavedPiece
						{
							Prefab = campEditablePiece.Prefab,
							Seat = (campEditablePiece.GetComponentsInChildren<TraderSeatMarker>().FirstOrDefault()?.Prefab ?? ""),
							Position = new float[3] { vector.x, vector.y, vector.z },
							Rotation = new float[4] { quaternion.x, quaternion.y, quaternion.z, quaternion.w },
							Scale = new float[3]
							{
								lossyScale.x / lossyScale2.x / baseScale.x,
								lossyScale.y / lossyScale2.y / baseScale.y,
								lossyScale.z / lossyScale2.z / baseScale.z
							}
						});
					}
					list.Add(CampEdits.Encode(snapshot));
				}
				string traderId = _camp.TraderId;
				if (MultiplayerNetwork.IsServerAuthority)
				{
					string text2 = CampEdits.Save(traderId, _revision, list);
					End();
					TraderCampBlueprint.RebuildAll();
					MultiplayerNetwork.BroadcastCampEdit("", traderId, Tr.T("Camp layout saved."));
					output.AddString(traderId + ": layout saved. Backup: " + text2);
					break;
				}
				_pending = Guid.NewGuid().ToString("N");
				_sentAt = Time.realtimeSinceStartup;
				if (!MultiplayerNetwork.SaveCampEdit(_pending, traderId, _revision, list))
				{
					_pending = "";
					throw new InvalidOperationException("Could not contact the server; draft retained.");
				}
				output.AddString("Draft sent to the server. Wait for its confirmation.");
				break;
			}
			}
		}
		catch (Exception ex)
		{
			output.AddString("Camp editor: " + ex.Message);
		}
		return true;
	}

	internal static void Saved(string token, bool success)
	{
		if (_pending.Length != 0 && !(_pending != token))
		{
			_pending = "";
			if (success)
			{
				End();
			}
		}
	}

	private static void End()
	{
		_camp = null;
		_net = null;
		_pending = "";
		Removed.Clear();
	}

	internal static bool RemoveAimed()
	{
		if (!Active || GameCamera.instance == null || !CanEditAt(Player.m_localPlayer.transform.position))
		{
			return false;
		}
		Transform transform = GameCamera.instance.transform;
		int mask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
		if (!Physics.Raycast(transform.position, transform.forward, out var hitInfo, 50f, mask, QueryTriggerInteraction.Ignore) || Vector3.Distance(hitInfo.point, Player.m_localPlayer.GetEyePoint()) > 10f)
		{
			return false;
		}
		CampEditablePiece componentInParent = hitInfo.collider.GetComponentInParent<CampEditablePiece>();
		if (componentInParent == null || !componentInParent.transform.IsChildOf(_camp.Buildings.transform))
		{
			return false;
		}
		componentInParent.gameObject.SetActive(value: false);
		Removed.Push(componentInParent);
		return true;
	}

	internal static bool Add(string prefab, Vector3 at, Quaternion rotation)
	{
		if (!CanEditAt(at) || BlueprintLibrary.SkippedByDefault(prefab))
		{
			return false;
		}
		GameObject gameObject = ZNetScene.instance?.GetPrefab(prefab);
		if (gameObject == null || gameObject.GetComponent<Piece>() == null || gameObject.GetComponent<Character>() != null || gameObject.GetComponent<TerrainModifier>() != null || gameObject.GetComponent<TerrainOp>() != null)
		{
			return false;
		}
		CampEditSlot campEditSlot = (from s in _camp.Buildings.GetComponentsInChildren<CampEditSlot>()
			orderby (s.transform.position - at).sqrMagnitude
			select s).FirstOrDefault();
		if (campEditSlot == null)
		{
			return false;
		}
		GameObject gameObject2 = TraderNoticeBoard.SpawnVisual(prefab, campEditSlot.transform);
		if (gameObject2 == null)
		{
			return false;
		}
		gameObject2.transform.SetPositionAndRotation(at, rotation);
		return true;
	}
}
