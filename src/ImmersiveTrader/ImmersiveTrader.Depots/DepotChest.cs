using System;
using System.Collections.Generic;
using ImmersiveTrader.Components;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Depots;

internal sealed class DepotChest : MonoBehaviour
{
	private const string TraderKey = "it_depot_trader";

	private const string NameKey = "it_depot_name";

	private static readonly Color Gold = new Color(1f, 0.8f, 0.25f, 1f);

	internal static readonly List<DepotChest> All = new List<DepotChest>();

	private ZNetView view;

	private Piece piece;

	private bool written;

	private float next;

	internal long Owner
	{
		get
		{
			if (!(piece != null))
			{
				return 0L;
			}
			return piece.GetCreator();
		}
	}

	internal string Trader
	{
		get
		{
			if (!(view != null) || !view.IsValid())
			{
				return string.Empty;
			}
			return view.GetZDO().GetString("it_depot_trader", string.Empty);
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		piece = GetComponent<Piece>();
	}

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	internal void Claim(string trader, string playerName)
	{
		if (!(view == null) && view.IsValid())
		{
			view.GetZDO().Set("it_depot_trader", trader);
			view.GetZDO().Set("it_depot_name", playerName);
		}
	}

	private void Update()
	{
		if (written || Time.time < next)
		{
			return;
		}
		next = Time.time + 1f;
		if (view == null || !view.IsValid() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		string text = view.GetZDO().GetString("it_depot_name", string.Empty);
		if (text.Length == 0)
		{
			return;
		}
		TMP_FontAsset signFont = NoticeBoardNotes.SignFont;
		if (signFont == null)
		{
			return;
		}
		Bounds bounds = default;
		bool flag = false;
		MeshFilter[] componentsInChildren = GetComponentsInChildren<MeshFilter>(includeInactive: false);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh == null || meshFilter.name.IndexOf("snow", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				continue;
			}
			Bounds bounds2 = meshFilter.sharedMesh.bounds;
			Matrix4x4 matrix4x = transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			for (int j = 0; j < 8; j++)
			{
				Vector3 vector = matrix4x.MultiplyPoint3x4(bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f)));
				if (!flag)
				{
					bounds = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					bounds.Encapsulate(vector);
				}
			}
		}
		if (flag)
		{
			Vector2 size = new Vector2(Mathf.Max(0.5f, bounds.size.x * 0.8f), 0.24f);
			float y = bounds.min.y + bounds.size.y * 0.45f;
			Write(text, signFont, new Vector3(bounds.center.x, y, bounds.max.z + 0.02f), Quaternion.Euler(0f, 180f, 0f), size);
			Write(text, signFont, new Vector3(bounds.center.x, y, bounds.min.z - 0.02f), Quaternion.identity, size);
			written = true;
		}
	}

	private void Write(string text, TMP_FontAsset font, Vector3 position, Quaternion rotation, Vector2 size)
	{
		GameObject gameObject = new GameObject("IT_DepotName");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation;
		TextMeshPro textMeshPro = gameObject.AddComponent<TextMeshPro>();
		textMeshPro.font = font;
		gameObject.SetActive(value: true);
		textMeshPro.richText = false;
		textMeshPro.text = text;
		textMeshPro.color = Gold;
		textMeshPro.alignment = TextAlignmentOptions.Center;
		textMeshPro.fontStyle = FontStyles.Bold;
		textMeshPro.enableAutoSizing = true;
		textMeshPro.fontSizeMin = 0.05f;
		textMeshPro.fontSizeMax = 3f;
		textMeshPro.textWrappingMode = TextWrappingModes.NoWrap;
		textMeshPro.overflowMode = TextOverflowModes.Truncate;
		textMeshPro.rectTransform.sizeDelta = size;
	}
}
