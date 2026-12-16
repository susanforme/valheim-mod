using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevBridge : MonoBehaviour
{
	internal const string Prefab = "piece_drawbridge_log";

	private static readonly Color Fresh = new Color(0.60273975f, 0.6528926f, 0.6875f);

	private static readonly Color Worn = new Color(88f / 111f, 79f / 104f, 0.835443f);

	private static readonly Dictionary<Material, Material> dark = new Dictionary<Material, Material>();

	private ZNetView view;

	private float next;

	internal static string Key => LevCastle.K("bridge");

	internal static bool Ours(Component thing)
	{
		ZNetView zNetView = ((thing != null) ? thing.GetComponent<ZNetView>() : null);
		ZDO zDO = ((zNetView != null && zNetView.IsValid()) ? zNetView.GetZDO() : null);
		if (zDO != null)
		{
			return zDO.GetInt(Key) == 1;
		}
		return false;
	}

	internal static bool Barred(Component thing)
	{
		if (!Ours(thing))
		{
			return false;
		}
		ZDO zDO = thing.GetComponent<ZNetView>().GetZDO();
		foreach (LevCastle item in LevCastle.All)
		{
			if (item != null && LevCastle.IsOf(zDO, item.Site))
			{
				return !item.Editing;
			}
		}
		return true;
	}

	private void Update()
	{
		if (!(Time.time < next))
		{
			next = Time.time + 0.5f;
			if (view == null)
			{
				view = GetComponent<ZNetView>();
			}
			if (Ours(this))
			{
				Darken();
				enabled = false;
			}
		}
	}

	private void Darken()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!(material == null) && material.name.StartsWith("drawbridg_log", StringComparison.Ordinal))
				{
					if (!dark.TryGetValue(material, out var value))
					{
						value = new Material(material)
						{
							name = "dark " + material.name
						};
						value.color = ((material.name.IndexOf("worn", StringComparison.Ordinal) >= 0) ? Worn : Fresh);
						dark[material] = value;
					}
					sharedMaterials[j] = value;
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}
}
