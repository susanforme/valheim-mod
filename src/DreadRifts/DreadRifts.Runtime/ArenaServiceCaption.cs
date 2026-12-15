using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace DreadRifts.Runtime;

internal sealed class ArenaServiceCaption : MonoBehaviour
{
	internal Vector3 Anchor;
	internal string Value;
	internal Color Colour;
	internal bool Visible;
	private GameObject panel;
	private Text text;
	private float nextOcclusion;
	private Vector3 lastCameraPosition;
	private Vector3 lastScreen;
	private Quaternion lastCameraRotation;
	private bool clear;
	private readonly RaycastHit[] hits = new RaycastHit[32];
	private void LateUpdate()
	{
		Camera mainCamera = Utils.GetMainCamera();
		bool flag = Visible && (bool)Plugin.Instance && (bool)mainCamera && (bool)GUIManager.CustomGUIFront && (bool)Player.m_localPlayer && !Plugin.Instance.Client.MenuOpen && !InventoryGui.IsVisible();
		Vector3 vector = transform.TransformPoint(Anchor);
		Vector3 vector2 = (flag ? mainCamera.WorldToScreenPoint(vector) : Vector3.zero);
		if (flag)
		{
			float num = Vector3.Distance(mainCamera.transform.position, vector);
			flag = vector2.z > 0f && num < 26f && vector2.x > 0f && vector2.x < (float)Screen.width && vector2.y > 0f && vector2.y < (float)Screen.height && Vector3.Dot(transform.forward, mainCamera.transform.position - transform.position) > 0.5f;
		}
		if (!flag)
		{
			if ((bool)panel)
			{
				panel.SetActive(value: false);
			}
			return;
		}
		if (!panel)
		{
			panel = GUIManager.Instance.CreateText("", GUIManager.CustomGUIFront.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, GUIManager.Instance.AveriaSerifBold, 24, Color.white, outline: true, Color.black, 280f, 76f, addContentSizeFitter: false);
			panel.name = "DreadRifts visible service caption";
			text = panel.GetComponent<Text>();
			text.alignment = TextAnchor.MiddleCenter;
			text.raycastTarget = false;
			text.supportRichText = true;
		}
		RectTransform rect = (RectTransform)panel.transform.parent;
		Canvas componentInParent = panel.GetComponentInParent<Canvas>();
		RectTransformUtility.ScreenPointToLocalPointInRectangle(cam: ((bool)componentInParent && componentInParent.renderMode != RenderMode.ScreenSpaceOverlay) ? componentInParent.worldCamera : null, rect: rect, screenPoint: vector2, localPoint: out var localPoint);
		panel.transform.localPosition = new Vector3(localPoint.x, localPoint.y, 0f);
		text.text = Value;
		text.color = Colour;
		float num2 = (componentInParent ? componentInParent.scaleFactor : 1f);
		Vector3 vector3 = mainCamera.WorldToScreenPoint(vector - transform.right * 1.8f);
		Vector3 vector4 = mainCamera.WorldToScreenPoint(vector + transform.right * 1.8f);
		float num3 = Vector2.Distance(new Vector2(vector3.x, vector3.y), new Vector2(vector4.x, vector4.y));
		float num4 = Mathf.Min(1f, num3 / (Mathf.Min(280f, text.preferredWidth) + 12f) / Mathf.Max(0.01f, num2));
		panel.transform.localScale = Vector3.one * num4;
		float num5 = (Mathf.Min(280f, text.preferredWidth) + 8f) * num2 * num4 * 0.5f;
		float num6 = (Mathf.Min(76f, text.preferredHeight) + 4f) * num2 * num4 * 0.5f;
		if (Time.unscaledTime >= nextOcclusion || (lastCameraPosition - mainCamera.transform.position).sqrMagnitude > 0.0025f || Quaternion.Angle(lastCameraRotation, mainCamera.transform.rotation) > 0.25f || (lastScreen - vector2).sqrMagnitude > 4f)
		{
			nextOcclusion = Time.unscaledTime + 0.1f;
			lastCameraPosition = mainCamera.transform.position;
			lastCameraRotation = mainCamera.transform.rotation;
			lastScreen = vector2;
			clear = Clear(mainCamera.transform.position, vector);
			for (int i = -1; i <= 1; i += 2)
			{
				if (!clear)
				{
					break;
				}
				for (int j = -1; j <= 1; j += 2)
				{
					if (!clear)
					{
						break;
					}
					clear = Clear(mainCamera.transform.position, mainCamera.ScreenToWorldPoint(vector2 + new Vector3((float)i * num5, (float)j * num6, 0f)));
				}
			}
		}
		panel.SetActive(clear);
	}

	private bool Clear(Vector3 from, Vector3 to)
	{
		Vector3 vector = to - from;
		int num = Physics.RaycastNonAlloc(from, vector.normalized, hits, vector.magnitude, -1, QueryTriggerInteraction.Ignore);
		if (num == hits.Length)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = hits[i].collider;
			if (!collider.transform.IsChildOf(transform) && !collider.GetComponentInParent<Character>())
			{
				return false;
			}
		}
		return true;
	}

	private void OnDestroy()
	{
		if ((bool)panel)
		{
			Object.Destroy(panel);
		}
	}
}
