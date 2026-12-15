using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreadRifts.Runtime;

internal sealed class FortressPreview : MonoBehaviour
{
	[HarmonyPatch(typeof(Humanoid), "UseItem")]
	private static class UseBlueprintPatch
	{
		private static bool Prefix(Humanoid __instance, Inventory inventory, ItemDrop.ItemData item)
		{
			if (__instance != Player.m_localPlayer || !FortressAssets.IsBlueprint(item))
			{
				return true;
			}
			Plugin.Instance.Client.UseBlueprint(inventory ?? Player.m_localPlayer.GetInventory(), item);
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack")]
	private static class NoAttackWhilePlacing
	{
		private static bool Prefix(Humanoid __instance)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				return !Active;
			}
			return true;
		}
	}

	private RiftRequest request;
	private Inventory inventory;
	private ItemDrop.ItemData item;
	private GameObject visual;
	private Material material;
	private LineRenderer outline;
	private float rotation;
	private float nextHint;
	private float nextValidate;
	private bool valid;
	internal static bool Active { get; private set; }
	internal void Initialize(RiftRequest value, Inventory source, ItemDrop.ItemData blueprint)
	{
		request = value;
		inventory = source;
		item = blueprint;
		Active = true;
		visual = FortressAssets.Copy(transform);
		Collider[] componentsInChildren = visual.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		Light[] componentsInChildren2 = visual.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
		material = new Material(Shader.Find("Sprites/Default"))
		{
			color = new Color(0.15f, 0.85f, 1f, 0.22f)
		};
		Renderer[] componentsInChildren3 = visual.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren3)
		{
			renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
			renderer.shadowCastingMode = ShadowCastingMode.Off;
		}
		outline = new GameObject("Terrain footprint").AddComponent<LineRenderer>();
		outline.transform.SetParent(transform, worldPositionStays: false);
		outline.sharedMaterial = material;
		outline.useWorldSpace = false;
		outline.loop = true;
		outline.positionCount = 64;
		LineRenderer lineRenderer = outline;
		float startWidth = (outline.endWidth = 0.15f);
		lineRenderer.startWidth = startWidth;
		for (int j = 0; j < 64; j++)
		{
			float f = (float)Math.PI * 2f * (float)j / 64f;
			outline.SetPosition(j, new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * FortressAssets.Radius + Vector3.up * 0.2f);
		}
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || localPlayer.IsDead() || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) || Plugin.Instance.Client.InTrial)
		{
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		Camera main = Camera.main;
		if ((bool)main)
		{
			rotation += Input.mouseScrollDelta.y * 15f;
			bool flag = Physics.Raycast(main.transform.position, main.transform.forward, out var hitInfo, 45f, LayerMask.GetMask("terrain"), QueryTriggerInteraction.Ignore);
			if (flag)
			{
				transform.position = hitInfo.point;
				transform.rotation = Quaternion.Euler(0f, rotation, 0f);
			}
			if (Time.unscaledTime >= nextValidate)
			{
				nextValidate = Time.unscaledTime + 0.25f;
				valid = flag && hitInfo.point.y > ZoneSystem.instance.m_waterLevel + 0.5f;
				material.color = (valid ? new Color(0.15f, 0.85f, 1f, 0.22f) : new Color(1f, 0.15f, 0.1f, 0.3f));
			}
			if (Time.unscaledTime >= nextHint)
			{
				nextHint = Time.unscaledTime + 2f;
				RiftLocalization.Message(localPlayer, MessageHud.MessageType.TopLeft, "⟦dr_fortress_preview_controls⟧");
			}
			if (flag && valid && Input.GetMouseButtonDown(0) && !InventoryGui.IsVisible() && !Menu.IsVisible())
			{
				request.Position = RiftWire.Pos(transform.position);
				request.Amount = rotation;
				Plugin.Instance.Client.ConfirmFortressPreview(request, inventory, item);
			}
		}
	}

	private void OnDestroy()
	{
		Active = false;
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}
