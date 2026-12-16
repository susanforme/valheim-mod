using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HypnoCode.Pack;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderCaravan : MonoBehaviour, Hoverable, Interactable
{
	public string TraderId = string.Empty;

	private GameObject? _visual;

	private GameObject? _pad;

	private static readonly List<TraderCaravan> Active = new List<TraderCaravan>();

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
		if (!(TraderId != "mokra_dzika"))
		{
			MokraGround mokraGround = MokraGround.Of(gameObject);
			if (mokraGround.Empty)
			{
				mokraGround.Heap(Vector3.zero, 4f, 2.5f);
			}
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	internal static TraderCaravan? Standing(string traderId)
	{
		return Active.FirstOrDefault((TraderCaravan c) => c != null && c.TraderId == traderId);
	}

	internal static TraderCaravan? Find(string traderId)
	{
		return Active.FirstOrDefault((TraderCaravan c) => c != null && c._visual != null && c.TraderId == traderId);
	}

	internal static TraderCaravan? Nearest(Vector3 point, float range)
	{
		return (from c in Active
			where c != null
			orderby (c.transform.position - point).sqrMagnitude
			select c).FirstOrDefault((TraderCaravan c) => Vector3.Distance(c.transform.position, point) <= range);
	}

	private IEnumerator Start()
	{
		if (!MultiplayerNetwork.IsDedicatedServer)
		{
			yield return CampGroundPad.WaitForGround(transform);
			Build();
		}
	}

	internal void Relocate(Vector3 localPosition, float rotationY)
	{
		transform.localPosition = localPosition;
		transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
		if (_visual != null)
		{
			Build();
		}
	}

	private void Build()
	{
		if (_visual != null)
		{
			Object.Destroy(_visual);
		}
		if (TraderId == "encek")
		{
			if (_pad != null)
			{
				Object.Destroy(_pad);
				_pad = null;
			}
			EncekGround.Disc(gameObject, transform.position, 4f, transform.position.y, board: false);
			BuildVisual();
			return;
		}
		if (TraderId == "mokra_dzika")
		{
			Vector3 position = transform.position;
			position.y = MokraGround.Stand(position);
			transform.position = position;
			BuildVisual();
			return;
		}
		Vector3 vector = transform.position;
		CampGroundPad.RepairPit(vector, 9f);
		Vector3? vector2 = CampGroundPad.NearestLevelSpot(vector, transform.localPosition.y);
		if (vector2.HasValue)
		{
			vector = vector2.Value;
			transform.position = vector;
		}
		float? num = CampGroundPad.GroundSpot(vector, transform.localPosition.y) ?? CampGroundPad.TerraceSpot(vector, transform.localPosition.y);
		if (num.HasValue)
		{
			_pad = CampGroundPad.Level(transform, _pad, vector, num.Value, 4f, 0f);
			BuildVisual();
			return;
		}
		float fromY = vector.y + 3f;
		float num2 = TraderNoticeBoard.SurfaceBelow(vector, fromY, transform);
		float num3 = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : float.MinValue);
		if (num2 < num3 + 0.3f && transform.parent != null)
		{
			Vector3 vector3 = transform.parent.position - vector;
			vector3.y = 0f;
			if (vector3.sqrMagnitude > 0.01f)
			{
				vector3.Normalize();
				Vector3 vector4 = vector;
				for (float num4 = 1f; num4 <= 25f; num4++)
				{
					if (!(num2 < num3 + 0.3f))
					{
						break;
					}
					vector = vector4 + vector3 * num4;
					num2 = TraderNoticeBoard.SurfaceBelow(vector, fromY, transform);
				}
			}
		}
		vector.y = num2;
		transform.position = vector;
		_pad = CampGroundPad.Level(transform, _pad, vector, vector, 4f);
		if (TraderId == "mokra_dzika")
		{
			Plugin.Log.LogDebug($"Mokra Lox caravan: ground {num2 - num3:+0.00;-0.00} m relative to sea, " + $"position {vector.x:0.0},{vector.y:0.0},{vector.z:0.0}.");
		}
		BuildVisual();
	}

	private void BuildVisual()
	{
		GameObject gameObject = TraderNoticeBoard.SpawnVisual("Lox", transform);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Caravan " + TraderId + ": Lox prefab not found.");
			return;
		}
		_visual = gameObject;
		gameObject.name = "ImmersiveTrader_CaravanLox";
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.AddComponent<PackLook>().Variant = "lox";
	}

	public string GetHoverText()
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);
		string text = Tr.F("Caravan{0}", (traderDefinition != null) ? (" - " + Tr.T(traderDefinition.Name)) : string.Empty);
		if (traderDefinition != null && !ProgressionGate.CanAccessTrader(Player.m_localPlayer, traderDefinition))
		{
			return Tr.F("{0}\nLocked: defeat {1}.", text, RefusalReason.BossName(traderDefinition.BiomeTier));
		}
		return Tr.F("{0}\n[<color=yellow><b>E</b></color>] Goods", text);
	}

	public string GetHoverName()
	{
		return Tr.T("Caravan");
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || !(user is Player player))
		{
			return false;
		}
		TraderNpc traderNpc = (from x in TraderNpc.All()
			where x != null && x.TraderId == TraderId
			orderby (x.transform.position - transform.position).sqrMagnitude
			select x).FirstOrDefault((TraderNpc x) => (x.transform.position - transform.position).sqrMagnitude < 10000f);
		if (traderNpc == null)
		{
			user.Message(MessageHud.MessageType.Center, Tr.T("The camp is empty - its trader is away."));
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == TraderId);
		if (traderDefinition != null && !ProgressionGate.CanAccessTrader(player, traderDefinition))
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(Tr.T(traderDefinition.Name), RefusalReason.Progress(player, traderDefinition), Tr.F("{0}: You're not ready to deal with me yet.", Tr.T(traderDefinition.Name))));
			return true;
		}
		if (traderDefinition != null)
		{
			MultiplayerNetwork.SendHandshake();
			if (QuestWindow.OpenCargo(traderDefinition.Id, traderDefinition.Name, transform, traderNpc.transform.position))
			{
				return true;
			}
		}
		return traderNpc.Talk(user, hold, alt: false);
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
