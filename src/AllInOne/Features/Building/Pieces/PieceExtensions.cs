// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BuildingPieces.Extensions
{
	internal static class DropTableExtensions
	{
		internal struct Amount(int min, int max, float chance = 1f)
		{
			public int min = min;

			public int max = max;

			public float chance = chance;

			public readonly float GetAvgAmount()
			{
				return (float)(min + max) * chance / 2f;
			}
		}

		internal class AvgItemDrop
		{
			public ItemDrop item;

			public float amount;

			public AvgItemDrop(ItemDrop item, float amount)
			{
				this.item = item;
				this.amount = amount;
			}
		}

		internal static List<AvgItemDrop> GetAvgDrops(this DropTable dropTable)
		{
			float avgAmount = new Amount(dropTable.m_dropMin, dropTable.m_dropMax, dropTable.m_dropChance).GetAvgAmount();
			float num = dropTable.m_drops.Sum((DropTable.DropData i) => i.m_weight);
			List<AvgItemDrop> list = new List<AvgItemDrop>();
			float num2 = Mathf.Max(1f, Game.m_resourceRate);
			foreach (DropTable.DropData drop in dropTable.m_drops)
			{
				float num3 = ((num == 0f) ? 1f : (drop.m_weight / num));
				float avgAmount2 = new Amount(drop.m_stackMin, drop.m_stackMax).GetAvgAmount();
				float num4 = avgAmount * num3 * avgAmount2;
				if (!drop.m_dontScale)
				{
					num4 *= num2;
				}
				if ((bool)drop.m_item && drop.m_item.TryGetComponent<ItemDrop>(out var component))
				{
					list.Add(new AvgItemDrop(component, num4));
				}
			}
			return list;
		}
	}
	internal static class GameObjectExtensions
	{
		private const string MineRock5Name = "___MineRock5";

		internal static string GetPrefabName(this GameObject gameObject)
		{
			if (gameObject.name.Contains("___MineRock5") && gameObject.TryGetComponent<MineRock5Extensions.MineRock5Tracker>(out var component))
			{
				return component.m_prefabName;
			}
			return global::Utils.GetPrefabName(gameObject);
		}

		internal static bool IsRootPrefab(this GameObject gameObject)
		{
			return !gameObject.transform.parent;
		}

		internal static GameObject DeepCopy(this GameObject obj)
		{
			bool activeSelf = obj.activeSelf;
			obj.SetActive(value: false);
			GameObject result = UnityEngine.Object.Instantiate(obj);
			obj.SetActive(activeSelf);
			return result;
		}

		public static Transform FindDeepChild(this GameObject gameObject, string childName, global::Utils.IterativeSearchType searchType = global::Utils.IterativeSearchType.BreadthFirst)
		{
			return gameObject.transform.FindDeepChild(childName, searchType);
		}

		internal static bool TryGetMesh(this GameObject gameObject, string meshName, out Mesh mesh)
		{
			MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Mesh mesh2 = componentsInChildren[i].mesh;
				if (!(mesh2 == null) && (mesh2.name.EndsWith("Instance", StringComparison.Ordinal) ? mesh2.name.Substring(0, mesh2.name.Length - 8) : mesh2.name).Trim() == meshName)
				{
					mesh = mesh2;
					return true;
				}
			}
			Log.LogWarning("Could not find Mesh: " + meshName + " for GameObject: " + gameObject.name);
			mesh = null;
			return false;
		}

		public static bool TryGetComponentInChildren<T>(this GameObject gameObject, out T component, bool includeInactive = false) where T : UnityEngine.Component
		{
			component = gameObject.GetComponentInChildren<T>(includeInactive);
			return component;
		}
	}
	[HarmonyPatch]
	internal static class MineRock5Extensions
	{
		internal class MineRock5Tracker : MonoBehaviour
		{
			public string m_prefabName;
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(MineRock5), "Awake")]
		private static void TrackMineRock5PrefabName(MineRock5 __instance)
		{
			if (!__instance.GetComponent<MineRock5Tracker>())
			{
				__instance.gameObject.AddComponent<MineRock5Tracker>().m_prefabName = global::Utils.GetPrefabName(__instance.gameObject);
			}
		}

		internal static void DestroyMineRock5Piece(this MineRock5 mineRock5)
		{
			if (!mineRock5 || mineRock5.m_nview == null || !mineRock5.m_nview.IsValid() || !mineRock5.m_nview.IsOwner())
			{
				return;
			}
			HitData hitData = new HitData();
			hitData.m_damage.m_damage = mineRock5.m_health;
			hitData.m_toolTier = 100;
			hitData.m_hitType = HitData.HitType.Structural;
			hitData.m_attacker = ZDOID.None;
			for (int i = 0; i < mineRock5.m_hitAreas.Count; i++)
			{
				MineRock5.HitArea hitArea = mineRock5.m_hitAreas[i];
				if (hitArea.m_health > 0f)
				{
					hitData.m_point = hitArea.m_collider.bounds.center;
					mineRock5.DamageArea(i, hitData);
				}
			}
			if ((bool)mineRock5 && !mineRock5.m_allDestroyed)
			{
				mineRock5.m_nview.Destroy();
				mineRock5.m_allDestroyed = true;
			}
		}

		internal static List<DropTableExtensions.AvgItemDrop> GetAvgDrops(this MineRock5 mineRock5)
		{
			if (!mineRock5)
			{
				return new List<DropTableExtensions.AvgItemDrop>();
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock5.m_dropItems.GetAvgDrops();
			int num = mineRock5.gameObject.GetComponentsInChildren<Collider>().Length;
			foreach (DropTableExtensions.AvgItemDrop item in avgDrops)
			{
				item.amount *= num;
			}
			return avgDrops;
		}
	}
	internal static class MineRockExtensions
	{
		internal static void DestroyMineRockPiece(this MineRock mineRock)
		{
			if (!mineRock || mineRock.m_nview == null || !mineRock.m_nview.IsValid() || !mineRock.m_nview.IsOwner())
			{
				return;
			}
			HitData hitData = new HitData();
			hitData.m_damage.m_damage = mineRock.m_health;
			hitData.m_toolTier = 100;
			hitData.m_hitType = HitData.HitType.Structural;
			hitData.m_attacker = ZDOID.None;
			for (int i = 0; i < mineRock.m_hitAreas.Length; i++)
			{
				if ((bool)mineRock && mineRock.m_nview != null && mineRock.m_nview.IsValid() && mineRock.m_nview.IsOwner())
				{
					Collider collider = mineRock.m_hitAreas[i];
					if (!collider)
					{
						Log.LogWarning($"Missing hit area {i}");
						continue;
					}
					hitData.m_point = collider.bounds.center;
					Log.LogInfo($"Hitting area {i}");
					mineRock.m_nview.InvokeRPC("Hit", hitData, i);
				}
			}
			if ((bool)mineRock && mineRock.m_nview != null && mineRock.m_nview.IsValid() && mineRock.m_removeWhenDestroyed && mineRock.AllDestroyed())
			{
				mineRock.m_nview.Destroy();
			}
		}

		internal static List<DropTableExtensions.AvgItemDrop> GetAvgDrops(this MineRock mineRock)
		{
			if (!mineRock)
			{
				return new List<DropTableExtensions.AvgItemDrop>();
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock.m_dropItems.GetAvgDrops();
			int num = mineRock.gameObject.GetComponentsInChildren<Collider>().Length;
			foreach (DropTableExtensions.AvgItemDrop item in avgDrops)
			{
				item.amount *= num;
			}
			return avgDrops;
		}
	}
	internal static class PickableExtensions
	{
		internal static int GetScaledDropAmount(this Pickable pickable)
		{
			if (Game.instance == null)
			{
				return pickable.m_amount;
			}
			if (!pickable.m_dontScale)
			{
				return Mathf.Max(pickable.m_minAmountScaled, Game.instance.ScaleDrops(pickable.m_itemPrefab, pickable.m_amount));
			}
			return pickable.m_amount;
		}
	}
	internal static class TypeExtensions
	{
		internal static List<T> GetAllPublicConstantValues<T>(this Type type)
		{
			return (from x in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy)
				where x.IsLiteral && !x.IsInitOnly && x.FieldType == typeof(T)
				select (T)x.GetRawConstantValue()).ToList();
		}
	}
	internal static class StringExtensions
	{
		internal static bool ContainsAny(this string str, params string[] substrings)
		{
			foreach (string value in substrings)
			{
				if (str.Contains(value))
				{
					return true;
				}
			}
			return false;
		}
	}
	public static class TransformExtensions
	{
		public static Transform FindDeepChild(this Transform transform, string childName, global::Utils.IterativeSearchType searchType = global::Utils.IterativeSearchType.BreadthFirst)
		{
			return global::Utils.FindChild(transform, childName, searchType);
		}
	}
}
