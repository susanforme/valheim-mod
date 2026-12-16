using System;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class WreckView : MonoBehaviour
{
	private static readonly object[][] Parts = new object[6][]
	{
		new object[3] { "shipwreck_karve_bottomboards", 6f, 3f },
		new object[3] { "shipwreck_vikingship_front", 12f, 7f },
		new object[3] { "shipwreck_vikingship_frontpiece", 20f, 10f },
		new object[3] { "shipwreck_karve_dragonhead", 25f, 9f },
		new object[3] { "shipwreck_vikingship_mast1", 82f, 6f },
		new object[3] { "shipwreck_vikingship_rear", 10f, 12f }
	};

	private static GameObject holder;

	internal static WreckView Create(SeaSite site)
	{
		GameObject gameObject = new GameObject("SeaWreck " + site.Index);
		gameObject.transform.position = new Vector3(site.Pos.x, SeaWater.Level, site.Pos.z);
		WreckView wreckView = gameObject.AddComponent<WreckView>();
		try
		{
			wreckView.Build(site);
		}
		catch (Exception ex)
		{
			SeaLog.Warn("wreck: " + ex);
		}
		return wreckView;
	}

	private void Build(SeaSite site)
	{
		ZNetScene instance = ZNetScene.instance;
		if (holder == null)
		{
			holder = new GameObject("SeaWreckHolder");
			holder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(holder);
		}
		System.Random random = new System.Random(site.Index * 977 + 13);
		int num = 0;
		for (int i = 0; i < Parts.Length; i++)
		{
			string text = (string)Parts[i][0];
			GameObject prefab = instance.GetPrefab(text);
			if (prefab == null)
			{
				SeaLog.Limited("sea.wreck." + text, "wreck: the game has no " + text + ": the wreck lacks that piece.");
				continue;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, holder.transform);
			for (int j = 0; j < 4; j++)
			{
				MonoBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
				if (componentsInChildren.Length == 0)
				{
					break;
				}
				MonoBehaviour[] array = componentsInChildren;
				foreach (MonoBehaviour monoBehaviour in array)
				{
					if (monoBehaviour != null)
					{
						UnityEngine.Object.DestroyImmediate(monoBehaviour);
					}
				}
			}
			Rigidbody[] componentsInChildren2 = gameObject.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			for (int k = 0; k < componentsInChildren2.Length; k++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[k]);
			}
			IslandBuilder.StripWinter(gameObject);
			float f = (float)i / (float)Parts.Length * MathF.PI * 2f + (float)random.NextDouble() * 0.9f;
			float num2 = Convert.ToSingle(Parts[i][2]) * (0.8f + 0.4f * (float)random.NextDouble());
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
			float num3 = Convert.ToSingle(Parts[i][1]);
			gameObject.transform.localRotation = Quaternion.Euler((float)(random.NextDouble() * 2.0 - 1.0) * num3 * 0.5f, (float)random.NextDouble() * 360f, (float)(random.NextDouble() * 2.0 - 1.0) * num3 + ((num3 > 60f) ? num3 : 0f));
			Renderer[] componentsInChildren3 = gameObject.GetComponentsInChildren<Renderer>();
			if (componentsInChildren3.Length != 0)
			{
				Bounds bounds = componentsInChildren3[0].bounds;
				Renderer[] array2 = componentsInChildren3;
				foreach (Renderer renderer in array2)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				float y = SeaWater.Level - 0.5f * bounds.size.y - bounds.min.y;
				gameObject.transform.position += new Vector3(0f, y, 0f);
			}
			gameObject.AddComponent<WreckBob>();
			num++;
		}
		SeaLog.Info("wreck #" + site.Index + ": " + num + " piece(s) laid out.");
	}
}
