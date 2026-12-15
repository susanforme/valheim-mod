using DreadRifts.Core;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaRescueMarker : MonoBehaviour, Hoverable, Interactable
{
	internal Member Member;
	private float nextPulse;
	private float started;
	private bool holding;
	private string run;
	private Material material;
	internal static ArenaRescueMarker Create(Member member, string run)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		gameObject.name = "DreadRifts rescue " + member.PlayerId;
		gameObject.transform.position = RiftWire.Vec(member.DeathPosition) + Vector3.up * 0.6f;
		gameObject.transform.localScale = Vector3.one * 0.7f;
		gameObject.layer = LayerMask.NameToLayer("piece");
		ArenaRescueMarker arenaRescueMarker = gameObject.AddComponent<ArenaRescueMarker>();
		arenaRescueMarker.Member = member;
		arenaRescueMarker.run = run;
		arenaRescueMarker.material = new Material(Shader.Find("Unlit/Color"))
		{
			color = new Color(0.95f, 0.18f, 0.25f)
		};
		gameObject.GetComponent<Renderer>().sharedMaterial = arenaRescueMarker.material;
		return arenaRescueMarker;
	}

	private void Update()
	{
		if (holding)
		{
			RiftClient client = Plugin.Instance.Client;
			if (!ZInput.GetButton("Use") || !Player.m_localPlayer || Player.m_localPlayer.IsDead() || client.MenuOpen || InventoryGui.IsVisible() || Vector3.Distance(Player.m_localPlayer.transform.position, transform.position) > 3.5f)
			{
				Stop();
			}
			else if (!(Time.unscaledTime < nextPulse))
			{
				nextPulse = Time.unscaledTime + 0.2f;
				Plugin.Instance.Wire.Request(new RiftRequest
				{
					Command = "revive_presence",
					RunId = run,
					TargetPlayer = Member.PlayerId,
					Serial = Member.DeathSerial,
					Flag = true
				});
			}
		}
	}

	private void Stop()
	{
		if (holding && (bool)Plugin.Instance)
		{
			Plugin.Instance.Wire.Request(new RiftRequest
			{
				Command = "revive_presence",
				RunId = run,
				Flag = false
			});
		}
		holding = false;
	}

	internal void Interrupt()
	{
		Stop();
		nextPulse = Time.unscaledTime + 0.5f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (user != Player.m_localPlayer || Time.unscaledTime < nextPulse)
		{
			return false;
		}
		if (!holding)
		{
			started = Time.unscaledTime;
			holding = true;
		}
		return true;
	}

	public string GetHoverName()
	{
		return RiftLocalization.Text("⟦dr_rescue⟧") + Member.Name;
	}

	public string GetHoverText()
	{
		return GetHoverName() + "\n" + RiftLocalization.Text("⟦dr_rescue_hold⟧") + (holding ? (" " + Mathf.Clamp((Time.unscaledTime - started) / 5f, 0f, 1f).ToString("P0")) : "");
	}

	public float GetHoverOffset()
	{
		return 0.5f;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	private void OnDestroy()
	{
		Stop();
		if ((bool)material)
		{
			Object.Destroy(material);
		}
	}
}
