using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class PirateSpawner
{
	internal const int Ram = 0;

	internal const int Side = 1;

	internal const int Circle = 2;

	internal const int MaxCrew = 5;

	internal static int TierNow()
	{
		return SeaProgress.Tier();
	}

	internal static string KindName(int kind)
	{
		return kind switch
		{
			2 => "patrol",
			1 => "board",
			_ => "ram",
		};
	}

	internal static bool Spawn(Ship prey, int tier, int kind, float distance, string forcedHull, out string why, int crewKind = -1, bool exact = false)
	{
		why = null;
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || prey == null)
		{
			why = "no world or no ship";
			return false;
		}
		HullProfile hullProfile = ((forcedHull == null) ? HullProfile.ForTier(tier, prey) : HullProfile.Named(forcedHull));
		GameObject prefab = instance.GetPrefab(hullProfile.Prefab);
		if (prefab == null)
		{
			why = "the game has no hull " + hullProfile.Prefab;
			return false;
		}
		Rigidbody component = prey.GetComponent<Rigidbody>();
		Vector3 vector = ((component != null && component.linearVelocity.sqrMagnitude > 4f) ? SeaWater.Flat(component.linearVelocity) : SeaWater.Flat(prey.transform.forward));
		Vector3 vector2 = Vector3.zero;
		bool flag = false;
		for (int i = 0; i < 14; i++)
		{
			if (flag)
			{
				break;
			}
			float y = ((i == 0) ? 0f : UnityEngine.Random.Range(-70f, 70f));
			Vector3 vector3 = Quaternion.Euler(0f, y, 0f) * vector;
			float num = (exact ? distance : (distance * UnityEngine.Random.Range(0.92f, 1.08f)));
			Vector3 vector4 = prey.transform.position + vector3 * num;
			vector4.y = SeaWater.Level;
			if (SeaWater.OpenWater(vector4, 50f, 10f))
			{
				vector2 = vector4;
				flag = true;
			}
		}
		if (!flag)
		{
			why = "no open water " + distance.ToString("0") + " m ahead";
			return false;
		}
		Vector3 forward = SeaWater.Flat(prey.transform.position - vector2);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, new Vector3(vector2.x, SeaWater.Level + 0.4f, vector2.z), Quaternion.LookRotation(forward, Vector3.up));
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		Ship component3 = gameObject.GetComponent<Ship>();
		if (component2 == null || component2.GetZDO() == null || component3 == null)
		{
			UnityEngine.Object.Destroy(gameObject);
			why = "the hull prefab is not a ship";
			return false;
		}
		ZDO zDO = component2.GetZDO();
		zDO.Persistent = false;
		string text = Mark(zDO, tier, kind);
		zDO.Set(SeaKeys.Start, new Vector3(vector2.x, SeaWater.Level, vector2.z));
		if (kind != 1)
		{
			crewKind = 0;
		}
		else if (crewKind < 0 || crewKind > 1)
		{
			crewKind = UnityEngine.Random.Range(0, 2);
		}
		int num2 = SpawnCrew(instance, component3, component2, tier, kind, crewKind, out var men);
		if (num2 == 0)
		{
			UnityEngine.Object.Destroy(gameObject);
			why = "the corsairs of tier " + tier + " are not made (see the log)";
			return false;
		}
		Stock(component3, component2, tier);
		SeaLog.Info("pirates: a " + hullProfile.Prefab + " of tier " + tier + " with " + num2 + " aboard (" + men + "), " + KindName(kind) + ", addons " + ((text.Length > 0) ? text : "none") + ", " + Vector3.Distance(vector2, prey.transform.position).ToString("0") + " m from the " + Utils.GetPrefabName(prey.gameObject) + ".");
		return true;
	}

	internal static string Mark(ZDO zdo, int tier, int kind)
	{
		zdo.Set(SeaNames.Key("pirate"), 1);
		zdo.Set(SeaNames.Key("tier"), tier);
		zdo.Set(SeaNames.Key("style"), kind);
		zdo.Set(SeaNames.Key("born"), (ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 0);
		string text = ((zdo.GetPrefab() == HullProfile.Drakkar.Prefab.GetStableHashCode()) ? "" : PirateAddons.Stamp(tier));
		if (text.Length > 0)
		{
			zdo.Set(PirateAddons.Key, text);
		}
		return text;
	}

	internal static bool Board(Ship ship, ZNetView view, int tier, int kind)
	{
		int num = SpawnCrew(ZNetScene.instance, ship, view, tier, kind, (kind == 1) ? UnityEngine.Random.Range(0, 2) : 0, out var men);
		int num2 = view.GetZDO().GetInt(SeaKeys.Event);
		int num3 = 0;
		while (num2 != 0 && num3 < 5)
		{
			ZDOID zDOID = view.GetZDO().GetZDOID(SeaNames.Key("crew" + num3));
			if (!zDOID.IsNone())
			{
				SeaEventNet.Made(num2, zDOID);
			}
			num3++;
		}
		SeaLog.Info("pirates: the crew boards the " + Utils.GetPrefabName(ship.gameObject) + " of tier " + tier + " (" + KindName(kind) + "): " + num + " (" + men + ").");
		if (num > 0)
		{
			Stock(ship, view, tier);
		}
		return num > 0;
	}

	private static void Stock(Ship ship, ZNetView view, int tier)
	{
		ZDO zDO = view.GetZDO();
		if (zDO.GetInt(SeaNames.Key("stocked")) != 1)
		{
			Container componentInChildren = ship.GetComponentInChildren<Container>(includeInactive: true);
			Inventory inventory = ((componentInChildren != null) ? componentInChildren.GetInventory() : null);
			if (inventory == null)
			{
				SeaLog.Warn("pirates: the " + Utils.GetPrefabName(ship.gameObject) + " has no storage: no loot aboard.");
				return;
			}
			zDO.Set(SeaNames.Key("stocked"), 1);
			string text = SeaLoot.Fill(inventory, tier);
			SeaLog.Info("pirates: the storage of the " + Utils.GetPrefabName(ship.gameObject) + " (tier " + tier + ") holds " + text + ".");
		}
	}

	internal static Vector3[] Seats(Ship ship, int count)
	{
		BoxCollider floatCollider = ship.m_floatCollider;
		Vector3 vector = ((floatCollider != null) ? floatCollider.center : Vector3.zero);
		Vector3 vector2 = ((floatCollider != null) ? floatCollider.size : new Vector3(4f, 2f, 10f));
		Vector2[] array = new Vector2[4]
		{
			new Vector2(0f, -0.3f),
			new Vector2(-0.17f, 0.06f),
			new Vector2(0.17f, 0.06f),
			new Vector2(0f, 0.27f)
		};
		Vector3[] array2 = new Vector3[Mathf.Clamp(count, 1, 4)];
		for (int i = 0; i < array2.Length; i++)
		{
			Vector3 position = vector + new Vector3(array[i].x * vector2.x, 0f, array[i].y * vector2.z);
			Vector3 vector3 = ((floatCollider != null) ? floatCollider.transform.TransformPoint(position) : ship.transform.TransformPoint(position));
			vector3.y = DeckHeight(ship, vector3);
			array2[i] = ship.transform.InverseTransformPoint(vector3);
		}
		ShipControlls componentInChildren = ship.GetComponentInChildren<ShipControlls>();
		if (componentInChildren != null && componentInChildren.m_attachPoint != null)
		{
			array2[0] = ship.transform.InverseTransformPoint(componentInChildren.m_attachPoint.position);
		}
		return array2;
	}

	internal static float DeckHeight(Ship ship, Vector3 world)
	{
		RaycastHit[] array = Physics.RaycastAll(world + Vector3.up * 4f, Vector3.down, 9f, -1, QueryTriggerInteraction.Ignore);
		float num = float.NegativeInfinity;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (raycastHit.collider != null && raycastHit.collider.GetComponentInParent<Ship>() == ship && raycastHit.point.y > num)
			{
				num = raycastHit.point.y;
			}
		}
		if (!float.IsNegativeInfinity(num))
		{
			return num + 0.03f;
		}
		return ship.transform.position.y + 1.5f;
	}

	private static int SpawnCrew(ZNetScene scene, Ship ship, ZNetView hullView, int tier, int kind, int crewKind, out string men)
	{
		bool flag = Utils.GetPrefabName(ship.gameObject) == HullProfile.Drakkar.Prefab;
		CorsairRole[] array;
		if (flag)
		{
			array = new CorsairRole[5]
			{
				CorsairRole.Captain,
				CorsairRole.Raider,
				CorsairRole.Archer,
				CorsairRole.Archer,
				CorsairRole.Archer
			};
		}
		else if (kind != 2)
		{
			array = ((crewKind != 1) ? new CorsairRole[3]
			{
				CorsairRole.Captain,
				CorsairRole.Raider,
				CorsairRole.Archer
			} : new CorsairRole[3]
			{
				CorsairRole.Captain,
				CorsairRole.Raider,
				CorsairRole.Raider
			});
		}
		else
		{
			array = new CorsairRole[3]
			{
				CorsairRole.Captain,
				CorsairRole.Archer,
				CorsairRole.Archer
			};
		}
		Vector3[] array2 = Seats(ship, flag ? 2 : 3);
		if (flag)
		{
			Array.Resize(ref array2, array.Length);
		}
		Vector3[] array3 = new Vector3[array2.Length];
		bool[] array4 = new bool[array2.Length];
		for (int i = 1; i < array2.Length; i++)
		{
			if ((!flag || i < 2) && kind != 1)
			{
				continue;
			}
			if (Gunwale.Slot(ship, i, kind == 1, Gunwale.FirstSide(flag, i), out var start, out var end))
			{
				array2[i] = start;
				array3[i] = end;
				array4[i] = true;
				continue;
			}
			SeaLog.Warn("pirates: no place on the gunwale for post " + i);
			if (flag && i >= 2)
			{
				men = "";
				return 0;
			}
		}
		ZDOID uid = hullView.GetZDO().m_uid;
		List<string> list = new List<string>();
		int num = 0;
		for (int j = 0; j < array2.Length; j++)
		{
			CorsairRole corsairRole = array[j];
			string text = ((corsairRole == CorsairRole.Archer) ? SeaCorsairs.PickRanged(tier) : SeaCorsairs.Pick(tier, corsairRole));
			GameObject prefab = scene.GetPrefab(text);
			if (prefab == null)
			{
				SeaLog.Warn("pirates: no corsair " + text + ": the seat stays empty.");
				continue;
			}
			Vector3 position = ship.transform.TransformPoint(array2[j]);
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, ship.transform.rotation);
			ZDO zDO = ((gameObject.GetComponent<ZNetView>() != null) ? gameObject.GetComponent<ZNetView>().GetZDO() : null);
			if (zDO == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				continue;
			}
			int num2 = hullView.GetZDO().GetInt(SeaKeys.Event);
			zDO.Persistent = num2 != 0;
			if (num2 != 0)
			{
				zDO.Set(SeaKeys.Event, num2);
			}
			zDO.Set(SeaNames.Key("hull"), uid);
			zDO.Set(SeaNames.Key("seat"), j);
			if (array4[j])
			{
				zDO.Set(SeaNames.Key("railEnd"), array3[j]);
				zDO.Set(SeaNames.Key("gunwale"), 1);
			}
			zDO.Set(SeaNames.Key("seatx"), array2[j].x);
			zDO.Set(SeaNames.Key("seaty"), array2[j].y);
			zDO.Set(SeaNames.Key("seatz"), array2[j].z);
			hullView.GetZDO().Set(SeaNames.Key("crew" + j), zDO.m_uid);
			list.Add(text);
			num++;
		}
		men = string.Join(", ", list.ToArray());
		hullView.GetZDO().Set(SeaNames.Key("crewn"), num);
		hullView.GetZDO().Set(SeaNames.Key("helmx"), array2[0].x);
		hullView.GetZDO().Set(SeaNames.Key("helmy"), array2[0].y);
		hullView.GetZDO().Set(SeaNames.Key("helmz"), array2[0].z);
		return num;
	}
}
