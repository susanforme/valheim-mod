using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class DungeonDoor : MonoBehaviour, Hoverable, Interactable
{
	private Transform target;

	private string text;

	private bool zone;

	private Vector3 half;

	private static bool hoverLogged;

	private static float lastUse = -10f;

	internal static DungeonDoor Make(Transform parent, Vector3 localPosition, string text, Transform target)
	{
		GameObject gameObject = Scenery.Box("Doorway", parent, localPosition, new Vector3(4f, 2f, 0.1f), "piece_nonsolid", keepCollider: true);
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		if (component != null && component.sharedMaterial != null)
		{
			Material material = new Material(component.sharedMaterial);
			if (material.HasProperty("_Color"))
			{
				material.color = new Color(0.02f, 0.02f, 0.03f, 1f);
			}
			component.sharedMaterial = material;
		}
		DungeonDoor dungeonDoor = gameObject.AddComponent<DungeonDoor>();
		dungeonDoor.target = target;
		dungeonDoor.text = text;
		return dungeonDoor;
	}

	internal static DungeonDoor MakeZone(Transform parent, Vector3 centre, Vector3 halfSize, string text, Transform target)
	{
		DungeonDoor dungeonDoor = Scenery.Body("Hollow", parent, centre, halfSize * 2f, "piece_nonsolid").AddComponent<DungeonDoor>();
		dungeonDoor.target = target;
		dungeonDoor.text = text;
		dungeonDoor.zone = true;
		dungeonDoor.half = halfSize;
		return dungeonDoor;
	}

	public string GetHoverName()
	{
		return text;
	}

	public float GetHoverOffset()
	{
		return 0f;
	}

	public string GetHoverText()
	{
		if (!hoverLogged)
		{
			hoverLogged = true;
			Host.Log.LogInfo("IT dung door: the hover text works (" + text + ").");
		}
		return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] " + text);
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		Player player = user as Player;
		if (hold || player == null)
		{
			return false;
		}
		return Use(player);
	}

	private bool Use(Player player)
	{
		if (target == null || Time.time - lastUse < 3f)
		{
			return false;
		}
		bool flag = player.TeleportTo(target.position, target.rotation, distantTeleport: false);
		if (flag)
		{
			lastUse = Time.time;
		}
		Host.Log.LogInfo("IT dung door: " + text + (flag ? "" : " - the game refused the teleport"));
		return flag;
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || transform.parent == null)
		{
			return;
		}
		Vector3 vector = transform.parent.InverseTransformPoint(localPlayer.transform.position) - transform.localPosition;
		if (zone)
		{
			if (Mathf.Abs(vector.x) < half.x && vector.y > 0f - half.y - 1.2f && vector.y < half.y && Mathf.Abs(vector.z) < half.z)
			{
				Use(localPlayer);
			}
		}
		else if (Mathf.Abs(vector.x) < 1.9f && vector.y > -1.6f && vector.y < 0.6f && Mathf.Abs(vector.z) < 0.6f)
		{
			Use(localPlayer);
		}
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}
}
