using System.Linq;
using DreadRifts.Core;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class FortressGate : MonoBehaviour, Hoverable, Interactable
{
	internal FortressRuntime Root;
	internal Transform[] Moving;
	internal int DoorIndex;
	private Vector3[] closed;
	private float lift;
	private void Start()
	{
		if (Moving != null)
		{
			closed = Moving.Select((Transform door) => door.localPosition).ToArray();
		}
	}

	private void Update()
	{
		if (Moving == null || closed == null || !Root || !Root.View || !Root.View.IsValid())
		{
			return;
		}
		lift = Mathf.MoveTowards(lift, FortressAssets.GateIsOpen(Root.View.GetZDO(), DoorIndex) ? 1f : 0f, Time.deltaTime);
		for (int i = 0; i < Moving.Length; i++)
		{
			if ((bool)Moving[i])
			{
				Moving[i].localPosition = closed[i] + Vector3.up * (8f * lift);
			}
		}
	}

	public string GetHoverName()
	{
		return RiftLocalization.Text("⟦dr_fortress_gate⟧");
	}

	public string GetHoverText()
	{
		return GetHoverName() + "\n" + RiftLocalization.Text(((bool)Root && (bool)Root.View && Root.View.IsValid() && FortressAssets.GateIsOpen(Root.View.GetZDO(), DoorIndex)) ? "⟦dr_fortress_gate_close⟧" : "⟦dr_fortress_gate_open⟧");
	}

	public float GetHoverOffset()
	{
		return 1f;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || user != Player.m_localPlayer || !Root.View.IsValid())
		{
			return false;
		}
		FortressRecord fortressRecord = Root.Snapshot();
		Plugin.Instance.Wire.Request(new RiftRequest
		{
			Command = "fortress_door",
			RunId = fortressRecord.Run,
			EntryId = fortressRecord.Id,
			Number = fortressRecord.Revision,
			GateId = ((DoorIndex == 0) ? "0" : "1")
		});
		return true;
	}
}
