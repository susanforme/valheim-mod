using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestDungeon
{
	private sealed class Placed
	{
		public Vector3 At;

		public float T;

		public bool Logged;
	}

	private static readonly Dictionary<string, GameObject> remains = new Dictionary<string, GameObject>();

	private static float nextReplenish;

	private static float nextRemainsTry;

	private static float nextGhostTry;

	private static float letterWait = -1f;

	private static readonly float[] GrowthAway = new float[3] { 0.7f, 1.1f, 1.5f };

	internal const string WardrobeQuest = "hrothgar_02_paper_cuts_deeper";

	private const float WardrobeFromWall = 0.65f;

	private static float shrineWait = -1f;

	private static float inSince = -1f;

	private static float nextWarn;

	private static readonly Dictionary<string, Placed> placed = new Dictionary<string, Placed>();

	private static readonly HashSet<string> tracked = new HashSet<string>();

	private const float TrollAway = 10f;

	private static float searching = -1f;

	private static float nextDoor;

	private static float trollAt = -100f;

	private const float DoorReach = 20f;

	private const float PlaceReach = 60f;

	private static Player entryPlayer;

	private static bool wasOutside;

	private static Vector3 lastOutside;

	private static readonly HashSet<string> entryJudged = new HashSet<string>();

	private const float GoneReach = 60f;

	private const float GoneWait = 5f;

	private static float goneSince = -1f;

	private static float nextGone;

	private const float GhostAway = 10f;

	private static readonly FieldInfo LoadedLocations = AccessTools.Field(typeof(Location), "s_allLocations");

	private static bool mikiRefused;

	internal const string GhostQuest = "midka_q5_ectoplasm";

	internal static bool FloorBelow(Vector3 from, float maxDown, float minY, float maxY, out Vector3 point)
	{
		point = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		RaycastHit[] array = Physics.RaycastAll(from, Vector3.down, maxDown, mask, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			if (raycastHit.point.y < minY)
			{
				break;
			}
			if (!(raycastHit.point.y > maxY) && !(raycastHit.normal.y < 0.85f) && Physics.Raycast(raycastHit.point + Vector3.up * 0.2f, Vector3.up, out var hitInfo, 10f, mask, QueryTriggerInteraction.Ignore) && !(hitInfo.distance < 2.2f))
			{
				point = raycastHit.point;
				return true;
			}
		}
		return false;
	}

	internal static List<Room> OwnRooms(Player player)
	{
		Room[] array = Alive<Room>.All().ToArray();
		Vector3 position = player.transform.position;
		Room room = null;
		float num = float.MaxValue;
		Room[] array2 = array;
		foreach (Room room2 in array2)
		{
			Vector3 vector = Quaternion.Inverse(room2.transform.rotation) * (position - room2.transform.position);
			Vector3 vector2 = new Vector3(room2.m_size.x, room2.m_size.y, room2.m_size.z) * 0.5f;
			if (!(Mathf.Abs(vector.x) > vector2.x + 3f) && !(Mathf.Abs(vector.z) > vector2.z + 3f) && !(Mathf.Abs(vector.y) > vector2.y + 8f) && vector.sqrMagnitude < num)
			{
				num = vector.sqrMagnitude;
				room = room2;
			}
		}
		if (!room)
		{
			array2 = array;
			foreach (Room room3 in array2)
			{
				float sqrMagnitude = (room3.transform.position - position).sqrMagnitude;
				if (sqrMagnitude < num && sqrMagnitude < 1600f)
				{
					num = sqrMagnitude;
					room = room3;
				}
			}
		}
		if (!room)
		{
			return new List<Room>();
		}
		Transform root = room.transform.parent;
		return array.Where((Room r) => r.transform.parent == root).ToList();
	}

	internal static List<Vector3> RoomSpots(Player player)
	{
		List<Vector3> list = new List<Vector3>();
		LayerMask.GetMask("Default", "static_solid", "Default_small");
		foreach (Room item in OwnRooms(player))
		{
			if (!item.m_entrance && !((item.transform.position - player.transform.position).magnitude > 120f) && FloorBelow(item.transform.position + Vector3.up * 3f, 14f, item.transform.position.y - 8f, item.transform.position.y + 8f, out var point))
			{
				list.Add(point + Vector3.up * 0.2f);
			}
		}
		return list.OrderByDescending((Vector3 p) => (p - player.transform.position).sqrMagnitude).ToList();
	}

	internal static List<Vector3> LevelSpots(Player player, int count)
	{
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3 position = player.transform.position;
		float num = (Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 40f, mask) ? hitInfo.point.y : position.y);
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < 700; i++)
		{
			if (list.Count >= 120)
			{
				break;
			}
			Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
			Vector3 vector2 = position + vector * UnityEngine.Random.Range(10f, 30f);
			if (FloorBelow(new Vector3(vector2.x, num + 3f, vector2.z), 9f, num - 3.2f, num + 0.8f, out var point) && !Physics.CheckCapsule(point + Vector3.up * 0.8f, point + Vector3.up * 2.2f, 0.6f, mask))
			{
				list.Add(point);
			}
		}
		List<Vector3> list2 = new List<Vector3>();
		if (list.Count == 0)
		{
			return list2;
		}
		float level = (from vector3 in list
			group vector3 by Mathf.Round(vector3.y * 2f) / 2f into g
			orderby g.Count() descending, g.Key
			select g).First().Key;
		foreach (Vector3 p in from vector3 in list
			where Mathf.Abs(vector3.y - level) <= 0.6f
			orderby UnityEngine.Random.value
			select vector3)
		{
			if (list2.Count >= count)
			{
				break;
			}
			if (!list2.Any((Vector3 r) => (r - p).sqrMagnitude < 64f))
			{
				list2.Add(p + Vector3.up * 0.3f);
			}
		}
		return list2;
	}

	internal static bool LetterSpot(Player player, out Vector3 spot, QuestDef quest)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		if (letterWait < 0f)
		{
			letterWait = Time.time;
		}
		bool flag = Time.time - letterWait < 45f;
		Vector3? vector = null;
		float num = -1f;
		int num2 = 0;
		int num3 = 0;
		List<Room> list = OwnRooms(player);
		Room room = list.FirstOrDefault((Room r) => r.m_entrance);
		Vector3 vector2 = (room ? room.transform.position : player.transform.position);
		bool flag2 = DryOnly(quest);
		if (flag2)
		{
			Vector3? vector3 = BesideGrowth(player, list, vector2, flag, mask, out var any);
			if (vector3.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + quest.Id + ": its thing lies on dry floor beside a yellow mushroom or a chest of the crypt, at " + vector3.Value.ToString("F0") + ".");
				letterWait = -1f;
				spot = vector3.Value;
				return true;
			}
			if (any & flag)
			{
				return false;
			}
		}
		foreach (Room item in list)
		{
			if (item.m_entrance)
			{
				continue;
			}
			Vector3 position = item.transform.position;
			if ((position - player.transform.position).magnitude > 120f)
			{
				continue;
			}
			Vector3 vector4 = new Vector3(item.m_size.x, item.m_size.y, item.m_size.z) * 0.5f;
			for (int num4 = 0; num4 < 30; num4++)
			{
				Vector3 vector5 = new Vector3(UnityEngine.Random.Range(0f - vector4.x, vector4.x) * 0.75f, 0f, UnityEngine.Random.Range(0f - vector4.z, vector4.z) * 0.75f);
				Vector3 vector6 = position + item.transform.rotation * vector5;
				RaycastHit[] array = (from h in Physics.RaycastAll(new Vector3(vector6.x, position.y + vector4.y + 2f, vector6.z), Vector3.down, vector4.y * 2f + 8f, mask)
					orderby h.distance
					select h).ToArray();
				for (int num5 = 0; num5 < array.Length; num5++)
				{
					RaycastHit raycastHit = array[num5];
					if (raycastHit.normal.y < 0.92f)
					{
						continue;
					}
					Vector3 point = raycastHit.point;
					if (Physics.CheckCapsule(point + Vector3.up * 0.5f, point + Vector3.up * 2.1f, 0.5f, mask) || !Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, out var hitInfo, 10f, mask) || hitInfo.distance < 2.4f)
					{
						continue;
					}
					bool flag3 = false;
					for (int num6 = 0; num6 < 8; num6++)
					{
						if (flag3)
						{
							break;
						}
						if (Physics.Raycast(point + Vector3.up * 0.9f, Quaternion.Euler(0f, (float)num6 * 45f, 0f) * Vector3.forward, 1.1f, mask))
						{
							flag3 = true;
						}
					}
					if (flag3 || (flag2 && Wet(point)))
					{
						continue;
					}
					num2++;
					bool flag4 = Pathfinding.instance != null && Pathfinding.instance.HavePath(player.transform.position, point, Pathfinding.AgentType.Humanoid);
					if (flag4)
					{
						num3++;
					}
					if (!(!flag4 & flag))
					{
						float num7 = (point - vector2).magnitude + (flag4 ? 300f : 0f);
						if (num7 > num)
						{
							num = num7;
							vector = point + Vector3.up * 0.15f;
						}
						break;
					}
				}
			}
		}
		if (!vector.HasValue && !flag)
		{
			vector = TightSpot(list, vector2, flag2);
		}
		if (!vector.HasValue && !flag)
		{
			QuestTrouble.NoItem(quest, "no free floor in the rooms of the crypt");
		}
		if (!vector.HasValue)
		{
			if (!flag && Time.time > nextWarn)
			{
				nextWarn = Time.time + 10f;
				Plugin.Instance.LoggerGarden("Quest: no reachable floor spot found yet (" + num2 + " tested, " + num3 + " on foot).");
			}
			return false;
		}
		Plugin.Instance.LoggerGarden("Quest: dungeon spot chosen at " + vector.Value.ToString("F0") + " (" + num2 + " candidates, " + num3 + " with a known way on foot).");
		letterWait = -1f;
		spot = vector.Value;
		return true;
	}

	internal static bool Wet(Vector3 floor)
	{
		return Floating.GetLiquidLevel(floor + Vector3.up * 0.05f) > floor.y + 0.02f;
	}

	internal static bool DryOnly(QuestDef q)
	{
		if (q != null)
		{
			if (!(q.Id == "mokra_03_who_slept") && !(q.Id == "encek_01_man_who_came_back"))
			{
				return q.Id == "encek_04_name_on_stone";
			}
			return true;
		}
		return false;
	}

	private static Room RoomAt(List<Room> rooms, Vector3 pos)
	{
		Room result = null;
		float num = float.MaxValue;
		foreach (Room room in rooms)
		{
			Vector3 vector = Quaternion.Inverse(room.transform.rotation) * (pos - room.transform.position);
			Vector3 vector2 = new Vector3(room.m_size.x, room.m_size.y, room.m_size.z) * 0.5f;
			if (!(Mathf.Abs(vector.x) > vector2.x + 0.5f) && !(Mathf.Abs(vector.z) > vector2.z + 0.5f) && !(Mathf.Abs(vector.y) > vector2.y + 2f) && vector.sqrMagnitude < num)
			{
				num = vector.sqrMagnitude;
				result = room;
			}
		}
		return result;
	}

	private static Vector3? BesideGrowth(Player player, List<Room> rooms, Vector3 from, bool patient, int mask, out bool any)
	{
		List<Vector3> list = new List<Vector3>();
		foreach (Pickable item in Alive<Pickable>.All())
		{
			if (item.name.StartsWith("Pickable_Mushroom_yellow"))
			{
				list.Add(item.transform.position);
			}
		}
		foreach (Container item2 in Alive<Container>.All())
		{
			if (item2.name.StartsWith("TreasureChest_sunkencrypt"))
			{
				list.Add(item2.transform.position);
			}
		}
		List<Vector3> list2 = new List<Vector3>();
		foreach (Vector3 item3 in list)
		{
			Room room = RoomAt(rooms, item3);
			if (!room || room.m_entrance)
			{
				continue;
			}
			float[] growthAway = GrowthAway;
			foreach (float num in growthAway)
			{
				for (int j = 0; j < 8; j++)
				{
					foreach (RaycastHit item4 in from h in Physics.RaycastAll(item3 + Quaternion.Euler(0f, (float)j * 45f, 0f) * Vector3.forward * num + Vector3.up * 1.2f, Vector3.down, 2.4f, mask, QueryTriggerInteraction.Ignore)
						orderby h.distance
						select h)
					{
						if (item4.normal.y < 0.92f)
						{
							continue;
						}
						Vector3 point = item4.point;
						if (!Wet(point) && !Physics.CheckCapsule(point + Vector3.up * 0.4f, point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore) && Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, out var hitInfo, 10f, mask, QueryTriggerInteraction.Ignore) && !(hitInfo.distance < 1.5f))
						{
							Room room2 = RoomAt(rooms, point);
							if ((bool)room2 && !room2.m_entrance)
							{
								list2.Add(point);
							}
						}
						break;
					}
				}
			}
		}
		any = list2.Count > 0;
		if (!any)
		{
			return null;
		}
		list2 = list2.OrderByDescending((Vector3 p) => (p - from).sqrMagnitude).ToList();
		for (int num2 = 0; num2 < list2.Count && num2 < 12; num2++)
		{
			if (Pathfinding.instance != null && Pathfinding.instance.HavePath(player.transform.position, list2[num2], Pathfinding.AgentType.Humanoid))
			{
				return list2[num2] + Vector3.up * 0.15f;
			}
		}
		if (!patient)
		{
			return list2[0] + Vector3.up * 0.15f;
		}
		return null;
	}

	private static Vector3? TightSpot(List<Room> rooms, Vector3 from, bool dry = false)
	{
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		foreach (Room item in from r in rooms
			where !r.m_entrance
			orderby (r.transform.position - @from).sqrMagnitude descending
			select r)
		{
			Vector3 position = item.transform.position;
			Vector3 vector = new Vector3(item.m_size.x, item.m_size.y, item.m_size.z) * 0.5f;
			for (float num = -0.8f; num <= 0.8f; num += 0.2f)
			{
				for (float num2 = -0.8f; num2 <= 0.8f; num2 += 0.2f)
				{
					Vector3 vector2 = position + item.transform.rotation * new Vector3(vector.x * num, 0f, vector.z * num2);
					foreach (RaycastHit item2 in from h in Physics.RaycastAll(new Vector3(vector2.x, position.y + vector.y + 2f, vector2.z), Vector3.down, vector.y * 2f + 8f, mask)
						orderby h.distance
						select h)
					{
						if (item2.normal.y < 0.85f)
						{
							continue;
						}
						Vector3 point = item2.point;
						if (Physics.CheckCapsule(point + Vector3.up * 0.4f, point + Vector3.up * 1.5f, 0.3f, mask) || !Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, out var hitInfo, 10f, mask) || hitInfo.distance < 1.5f)
						{
							continue;
						}
						bool flag = false;
						for (int num3 = 0; num3 < 8; num3++)
						{
							if (flag)
							{
								break;
							}
							if (Physics.Raycast(point + Vector3.up * 0.9f, Quaternion.Euler(0f, (float)num3 * 45f, 0f) * Vector3.forward, 0.6f, mask))
							{
								flag = true;
							}
						}
						if (!flag && (!dry || !Wet(point)))
						{
							return point + Vector3.up * 0.15f;
						}
					}
				}
			}
		}
		return null;
	}

	internal static bool WardrobeSpot(Player player, out Vector3 spot, out float? yaw)
	{
		spot = default;
		yaw = null;
		List<Room> source = OwnRooms(player);
		Room room = source.FirstOrDefault((Room r) => r.m_entrance);
		Vector3 from = (room ? room.transform.position : player.transform.position);
		List<Room> list = (from r in source
			where r.name.StartsWith("cave_shrine_shrine")
			orderby (r.transform.position - @from).sqrMagnitude descending
			select r).ToList();
		foreach (Room item in list)
		{
			if (ByWall(item, from, whole: true, out spot, out var yaw2) || ByWall(item, from, whole: false, out spot, out yaw2))
			{
				yaw = yaw2;
				shrineWait = -1f;
				ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_02_paper_cuts_deeper: the wardrobe stands against a wall of the cultists' room " + item.name + " at " + spot.ToString("F1") + ", " + (spot - from).magnitude.ToString("F0") + " m from the entrance room (" + list.Count + " such rooms here).");
				return true;
			}
		}
		if (shrineWait < 0f || Time.time - shrineWait > 60f)
		{
			shrineWait = Time.time;
		}
		if (Time.time - shrineWait < 15f)
		{
			return false;
		}
		if (!FarthestFree(player, out spot))
		{
			return false;
		}
		shrineWait = -1f;
		ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_02_paper_cuts_deeper: " + ((list.Count == 0) ? "no cultists' room in this cave" : ("no wall free for the wardrobe in the " + list.Count + " cultists' rooms")) + ", it stands on the farthest free floor in sight, at " + spot.ToString("F1") + ".");
		return true;
	}

	private static bool ByWall(Room room, Vector3 from, bool whole, out Vector3 spot, out float yaw)
	{
		spot = default;
		yaw = 0f;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3 position = room.transform.position;
		Quaternion rotation = room.transform.rotation;
		Vector3 vector = new Vector3(room.m_size.x, room.m_size.y, room.m_size.z) * 0.5f;
		List<Vector3> list = new List<Vector3>();
		for (int i = -5; i <= 5; i++)
		{
			for (int j = -5; j <= 5; j++)
			{
				Vector3 vector2 = position + rotation * new Vector3(vector.x * (float)i * 0.16f, 0f, vector.z * (float)j * 0.16f);
				if (FloorBelow(new Vector3(vector2.x, position.y + vector.y, vector2.z), vector.y * 2f + 4f, position.y - vector.y - 3f, position.y + vector.y, out var point))
				{
					list.Add(point);
				}
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		float key = (from f in list
			group f by Mathf.Round(f.y * 2f) / 2f into g
			orderby g.Count() descending, g.Key
			select g).First().Key;
		Vector3[] array = new Vector3[4]
		{
			rotation * Vector3.forward,
			rotation * Vector3.back,
			rotation * Vector3.right,
			rotation * Vector3.left
		};
		float num = -1f;
		foreach (Vector3 item in list)
		{
			if (Mathf.Abs(item.y - key) > 0.6f)
			{
				continue;
			}
			Vector3[] array2 = array;
			for (int num2 = 0; num2 < array2.Length; num2++)
			{
				Vector3 vector3 = array2[num2];
				Vector3 normalized = new Vector3(vector3.x, 0f, vector3.z).normalized;
				if (!Physics.Raycast(item + Vector3.up, normalized, out var hitInfo, 2f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hitInfo.normal.y) > 0.5f)
				{
					continue;
				}
				Vector3 vector4 = hitInfo.point - normalized * 0.65f;
				if (!Physics.Raycast(new Vector3(vector4.x, item.y + 0.8f, vector4.z), Vector3.down, out var hitInfo2, 1.6f, mask, QueryTriggerInteraction.Ignore) || hitInfo2.normal.y < 0.85f || Mathf.Abs(hitInfo2.point.y - key) > 0.6f)
				{
					continue;
				}
				vector4 = hitInfo2.point;
				Vector3 vector5 = Vector3.Cross(Vector3.up, normalized);
				if (whole)
				{
					bool flag = true;
					float[] array3 = new float[2] { -0.7f, 0.7f };
					foreach (float num4 in array3)
					{
						float[] array4 = new float[2] { 0.5f, 1.8f };
						foreach (float num6 in array4)
						{
							if (flag && !Physics.Raycast(vector4 + vector5 * num4 + Vector3.up * num6, normalized, 1.4f, mask, QueryTriggerInteraction.Ignore))
							{
								flag = false;
							}
						}
					}
					if (!flag)
					{
						continue;
					}
				}
				Quaternion orientation = Quaternion.LookRotation(-normalized);
				if (Physics.CheckBox(vector4 + Vector3.up * 1.3f, new Vector3(whole ? 0.9f : 0.6f, 1f, 0.35f), orientation, mask, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				Vector3 vector6 = vector4 - normalized * 1.3f;
				if (!Physics.CheckCapsule(vector6 + Vector3.up * 0.7f, vector6 + Vector3.up * 1.6f, 0.4f, mask, QueryTriggerInteraction.Ignore))
				{
					float sqrMagnitude = (vector4 - from).sqrMagnitude;
					if (sqrMagnitude > num)
					{
						num = sqrMagnitude;
						spot = vector4 + Vector3.up * 0.15f;
						yaw = orientation.eulerAngles.y;
					}
				}
			}
		}
		return num >= 0f;
	}

	internal static void AgainstWall(GameObject go, QuestDef q)
	{
		if (!float.TryParse(QuestProgress.Var(q, "isyaw"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return;
		}
		go.transform.rotation = Quaternion.Euler(0f, result, 0f);
		Vector3 vector = -go.transform.forward;
		float num = 0f;
		MeshFilter[] componentsInChildren = go.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if ((bool)meshFilter.sharedMesh && (bool)meshFilter.transform.parent && InModel(meshFilter.transform, go.transform))
			{
				Bounds bounds = meshFilter.sharedMesh.bounds;
				for (int j = 0; j < 8; j++)
				{
					Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
					num = Mathf.Max(num, Vector3.Dot(meshFilter.transform.TransformPoint(position) - go.transform.position, vector));
				}
			}
		}
		if (num > 0f && Physics.Raycast(go.transform.position + Vector3.up, vector, out var hitInfo, 2f, LayerMask.GetMask("Default", "static_solid", "Default_small"), QueryTriggerInteraction.Ignore))
		{
			go.transform.position += vector * Mathf.Clamp(hitInfo.distance - num - 0.05f, -0.6f, 0.6f);
		}
	}

	private static bool InModel(Transform t, Transform root)
	{
		while ((bool)t && t != root)
		{
			if (t.name.StartsWith("model "))
			{
				return true;
			}
			t = t.parent;
		}
		return false;
	}

	internal static bool InteriorFarSpot(Player player, float minDistance, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3? vector = null;
		float num = -1f;
		int num2 = 0;
		int num3 = 0;
		foreach (Room item in OwnRooms(player))
		{
			Vector3 position = item.transform.position;
			if ((position - player.transform.position).magnitude > 120f)
			{
				continue;
			}
			Vector3 vector2 = new Vector3(item.m_size.x, item.m_size.y, item.m_size.z) * 0.5f;
			for (int i = 0; i < 40; i++)
			{
				Vector3 vector3 = new Vector3(UnityEngine.Random.Range(0f - vector2.x, vector2.x) * 0.8f, 0f, UnityEngine.Random.Range(0f - vector2.z, vector2.z) * 0.8f);
				Vector3 vector4 = position + item.transform.rotation * vector3;
				RaycastHit[] array = (from h in Physics.RaycastAll(new Vector3(vector4.x, position.y + vector2.y + 2f, vector4.z), Vector3.down, vector2.y * 2f + 8f, mask)
					orderby h.distance
					select h).ToArray();
				for (int num4 = 0; num4 < array.Length; num4++)
				{
					RaycastHit raycastHit = array[num4];
					if (raycastHit.normal.y < 0.92f)
					{
						continue;
					}
					Vector3 point = raycastHit.point;
					if (Physics.CheckCapsule(point + Vector3.up * 0.5f, point + Vector3.up * 2.1f, 0.5f, mask) || !Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, out var hitInfo, 10f, mask) || hitInfo.distance < 2.4f)
					{
						continue;
					}
					bool flag = false;
					for (int num5 = 0; num5 < 8; num5++)
					{
						if (flag)
						{
							break;
						}
						if (Physics.Raycast(point + Vector3.up * 0.9f, Quaternion.Euler(0f, (float)num5 * 45f, 0f) * Vector3.forward, 1.1f, mask))
						{
							flag = true;
						}
					}
					if (flag)
					{
						continue;
					}
					float magnitude = (point - player.transform.position).magnitude;
					if (!(magnitude < minDistance))
					{
						num2++;
						bool flag2 = Pathfinding.instance != null && Pathfinding.instance.HavePath(player.transform.position, point, Pathfinding.AgentType.Humanoid);
						if (flag2)
						{
							num3++;
						}
						float num6 = magnitude + (flag2 ? 300f : 0f);
						if (num6 > num)
						{
							num = num6;
							vector = point + Vector3.up * 0.15f;
						}
						break;
					}
				}
			}
		}
		if (!vector.HasValue)
		{
			Plugin.Instance.LoggerGarden("Quest: no floor spot in the rooms yet (" + num2 + " tested).");
			return false;
		}
		Plugin.Instance.LoggerGarden("Quest: far dungeon spot " + vector.Value.ToString("F0") + " (" + num2 + " candidates, " + num3 + " with a way on foot).");
		spot = vector.Value;
		return true;
	}

	internal static bool FarthestFree(Player player, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3 position = player.transform.position;
		Vector3 start = position + Vector3.up * 1.5f;
		float num = 0f;
		for (int i = 0; i < 48; i++)
		{
			Vector3 vector = Quaternion.Euler(0f, (float)i * 7.5f, 0f) * Vector3.forward;
			float num2 = 24f;
			while (num2 >= 6f && !(num2 <= num))
			{
				if (FloorBelow(position + vector * num2 + Vector3.up * 3f, 8f, position.y - 3f, position.y + 3f, out var point) && !Physics.CheckCapsule(point + Vector3.up * 1f, point + Vector3.up * 2.5f, 0.6f, mask) && !Physics.Linecast(start, point + Vector3.up * 1.5f, mask))
				{
					num = num2;
					spot = point + Vector3.up * 0.2f;
					break;
				}
				num2 -= 2f;
			}
		}
		return num >= 6f;
	}

	internal static bool Settled(Player p)
	{
		if (!p.InInterior())
		{
			inSince = -1f;
			return false;
		}
		if (inSince < 0f)
		{
			inSince = Time.time;
		}
		return Time.time - inSince >= 5f;
	}

	internal static bool AroundPlayer(Player player, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3 position = player.transform.position;
		Vector3 start = position + Vector3.up * 1.5f;
		for (int i = 0; i < 80; i++)
		{
			Vector3 vector = Quaternion.Euler(0f, (i < 16) ? ((float)i * 22.5f) : UnityEngine.Random.Range(0f, 360f), 0f) * player.transform.forward;
			float num = ((i < 16) ? Mathf.Lerp(12f, 4f, (float)i / 16f) : UnityEngine.Random.Range(4f, 14f));
			if (FloorBelow(position + vector * num + Vector3.up * 3f, 8f, position.y - 3f, position.y + 3f, out var point))
			{
				Vector3 end = point + Vector3.up * 2.5f;
				if (!Physics.CheckCapsule(point + Vector3.up * 0.8f, end, 0.8f, mask) && !Physics.Linecast(start, point + Vector3.up * 1.5f, mask))
				{
					spot = point + Vector3.up * 0.2f;
					return true;
				}
			}
		}
		Vector3 vector2 = position + player.transform.forward * 2.5f;
		if (!Physics.CheckCapsule(vector2 + Vector3.up * 0.8f, vector2 + Vector3.up * 2.5f, 0.8f, mask))
		{
			spot = vector2 + Vector3.up * 0.2f;
			return true;
		}
		if (Time.time > nextWarn)
		{
			nextWarn = Time.time + 10f;
			Plugin.Instance.LoggerGarden("Quest: no free floor spot found around the player for the quest creature, retrying.");
		}
		return false;
	}

	private static Vector3 Floor(Vector3 p)
	{
		if (!FloorBelow(p + Vector3.up * 3f, 12f, p.y - 10f, p.y + 4f, out var point))
		{
			return p + Vector3.up * 0.5f;
		}
		return point + Vector3.up * 0.2f;
	}

	internal static void Remember(QuestDef q, string key, GameObject go)
	{
		ZDO zDO = go.GetComponent<ZNetView>()?.GetZDO();
		if (zDO != null)
		{
			zDO.Set("it_qcreature", value: true);
			string text = zDO.m_uid.UserID + ";" + zDO.m_uid.ID;
			QuestProgress.SetVar(q, key, text);
			tracked.Add(text);
			placed[q.Id + "|" + key] = new Placed
			{
				At = go.transform.position,
				T = Time.time
			};
		}
		QuestProgress.SetVar(q, key + ".seen", null);
		QuestProgress.SetVar(q, key + ".killed", null);
		QuestProgress.SetVar(q, key + ".stolen", null);
		QuestKillRange.Forget(q, key);
	}

	internal static bool Resolve(QuestDef q, string key)
	{
		string key2 = q.Id + "|" + key;
		if (!placed.TryGetValue(key2, out Placed value))
		{
			return false;
		}
		if (QuestProgress.Var(q, key + ".seen") != null)
		{
			placed.Remove(key2);
			return false;
		}
		if (AdoptStandIn(q, key, value))
		{
			return true;
		}
		if (Time.time - value.T < 2.5f)
		{
			return true;
		}
		if (!value.Logged)
		{
			value.Logged = true;
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": '" + key + "' is gone right after spawning (made at " + value.At.ToString("F1") + "; creatures within 20 m: " + NearbyNames(value.At) + ").");
		}
		return false;
	}

	private static bool AdoptStandIn(QuestDef q, string key, Placed p)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null)
		{
			return false;
		}
		string[] array = text.Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return false;
		}
		Character character = null;
		float num = float.MaxValue;
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!allCharacter || allCharacter.IsPlayer() || allCharacter.IsTamed() || allCharacter.IsDead())
			{
				continue;
			}
			ZDO zDO = allCharacter.GetComponent<ZNetView>()?.GetZDO();
			if (zDO != null && zDO.m_uid.UserID == result && zDO.m_uid.ID > result2 && zDO.m_uid.ID <= result2 + 64 && !tracked.Contains(zDO.m_uid.UserID + ";" + zDO.m_uid.ID))
			{
				float sqrMagnitude = (allCharacter.transform.position - p.At).sqrMagnitude;
				if (!(sqrMagnitude > 36f) && !(sqrMagnitude >= num))
				{
					character = allCharacter;
					num = sqrMagnitude;
				}
			}
		}
		if (!character)
		{
			return false;
		}
		Remember(q, key, character.gameObject);
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": '" + key + "' was swapped for '" + Utils.GetPrefabName(character.gameObject) + "' by another mod right after spawning, the new creature counts as the quest creature.");
		return true;
	}

	private static string NearbyNames(Vector3 at)
	{
		List<string> list = new List<string>();
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if ((bool)allCharacter && !allCharacter.IsPlayer() && !((allCharacter.transform.position - at).sqrMagnitude > 400f))
			{
				ZDO zDO = allCharacter.GetComponent<ZNetView>()?.GetZDO();
				list.Add(Utils.GetPrefabName(allCharacter.gameObject) + ((zDO != null) ? ("#" + zDO.m_uid.UserID + ";" + zDO.m_uid.ID) : ""));
			}
		}
		if (list.Count != 0)
		{
			return string.Join(", ", list.Take(12));
		}
		return "nothing";
	}

	private static bool OutsideSpot(Vector3 center, Vector3 keepFrom, float away, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "terrain");
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 60; j++)
			{
				Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
				if (Physics.Raycast(center + vector * ((i == 0) ? UnityEngine.Random.Range(9f, 18f) : UnityEngine.Random.Range(4f, 9f)) + Vector3.up * 40f, Vector3.down, out var hitInfo, 80f, mask) && !(Mathf.Abs(hitInfo.point.y - ZoneSystem.instance.GetGroundHeight(hitInfo.point)) > 1.5f) && !Physics.CheckCapsule(hitInfo.point + Vector3.up * 1.6f, hitInfo.point + Vector3.up * 4.8f, 1.3f, mask) && !((hitInfo.point - keepFrom).magnitude < away))
				{
					spot = hitInfo.point + Vector3.up * 0.4f;
					return true;
				}
			}
		}
		return false;
	}

	internal static bool SpotIsReal(Vector3 p)
	{
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		if (Physics.CheckSphere(p + Vector3.up * 0.4f, 0.3f, mask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		return Physics.Raycast(p + Vector3.up * 1f, Vector3.down, 3.5f, mask, QueryTriggerInteraction.Ignore);
	}

	internal static void WatchEntry(Player player, QuestDef q)
	{
		if (!q.Objectives.Any((ObjectiveDef x) => x.Kind == ObjectiveKind.EnterDungeon || x.InDungeon))
		{
			return;
		}
		if (entryPlayer != player)
		{
			entryPlayer = player;
			wasOutside = false;
			entryJudged.Clear();
		}
		if (!player.InInterior())
		{
			wasOutside = true;
			lastOutside = player.transform.position;
			entryJudged.Clear();
			if (QuestProgress.Var(q, "in") != null)
			{
				QuestProgress.SetVar(q, "in", null);
			}
		}
		else if (wasOutside && entryJudged.Add(q.Id))
		{
			Vector2? vector = QuestProgress.Vec(q, "d");
			Vector2? vector2 = vector ?? QuestProgress.Vec(q, "t");
			bool flag = vector2.HasValue && QuestObjectives.Flat(new Vector3(vector2.Value.x, 0f, vector2.Value.y), lastOutside) <= (vector.HasValue ? 20f : 60f);
			QuestProgress.SetVar(q, "in", flag ? "1" : null);
		}
	}

	internal static void WatchGone(Player player, QuestDef q, int step)
	{
		bool flag = q.Id == "encek_01_man_who_came_back" || q.Id == "encek_04_name_on_stone";
		bool flag2 = q.Id == "mokra_03_who_slept";
		if ((q.Id != "midka_q5_ectoplasm" && q.Id != "midka_q2_miki" && q.Id != "rudy_05_hunted" && !flag && !flag2) || step > ((q.Id == "encek_04_name_on_stone") ? 4 : ((flag | flag2) ? 3 : 2)) || player.InInterior() || Time.time < nextGone)
		{
			return;
		}
		nextGone = Time.time + 1f;
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (!vector.HasValue || QuestProgress.Var(q, "d") != null || ZNetScene.instance == null)
		{
			goneSince = -1f;
			return;
		}
		Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
		if (QuestObjectives.Flat(vector2, player.transform.position) > 60f)
		{
			goneSince = -1f;
			return;
		}
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (!ZNetScene.instance.IsAreaReady(vector2 + new Vector3((float)i * 64f, 0f, (float)j * 64f)))
				{
					goneSince = -1f;
					return;
				}
			}
		}
		foreach (Teleport item in DoorsRound(vector2))
		{
			if (OuterDoor(item) && QuestObjectives.Flat(vector2, item.transform.position) <= 60f)
			{
				goneSince = -1f;
				return;
			}
		}
		if (goneSince < 0f)
		{
			goneSince = Time.time;
		}
		else
		{
			if (Time.time - goneSince < 5f)
			{
				return;
			}
			goneSince = -1f;
			Teleport teleport = NearestDoor(UnityEngine.Object.FindObjectsByType<Teleport>(FindObjectsSortMode.None), vector2, 60f);
			if ((bool)teleport)
			{
				Vector3 position = teleport.transform.position;
				QuestProgress.SetVec(q, "d", new Vector2(position.x, position.z));
				return;
			}
			int result = 0;
			int.TryParse(QuestProgress.Var(q, "skip"), out result);
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no dungeon door within " + 60f.ToString("F0") + " m of the marked place " + vector.Value.ToString() + " (all of it loaded): this dungeon is not there, asking for the next one (" + (result + 1) + " gone so far).");
			QuestProgress.SetVar(q, "skip", (result + 1).ToString());
			QuestProgress.SetVar(q, "t", null);
			QuestProgress.SetVar(q, "d", null);
			QuestProgress.SetVar(q, "in", null);
			if (flag | flag2)
			{
				QuestProgress.SetVar(q, "isite", null);
				QuestProgress.SetVar(q, "native", null);
			}
			if (QuestProgress.Var(q, "troll") != null)
			{
				QuestObjectives.Despawn(q, "troll");
				QuestProgress.SetVar(q, "troll.seen", null);
			}
			for (int k = 0; k < q.Objectives.Count; k++)
			{
				QuestProgress.SetVar(q, "c" + k, null);
				QuestProgress.SetVar(q, "ti" + k, null);
			}
			QuestProgress.SetStep(q, 0);
			player.Message(MessageHud.MessageType.Center, Tr.T("This dungeon is gone. Another one is marked on your map."));
			QuestFind.AskAgain(q);
		}
	}

	internal static List<Vector3> FurtherRoomSpots(Player player, float away)
	{
		List<Vector3> list = new List<Vector3>();
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		List<Room> list2 = OwnRooms(player);
		Vector3 pos = player.transform.position;
		Room room = null;
		float num = float.MaxValue;
		foreach (Room item in list2)
		{
			Vector3 vector = Quaternion.Inverse(item.transform.rotation) * (pos - item.transform.position);
			Vector3 vector2 = new Vector3(item.m_size.x, item.m_size.y, item.m_size.z) * 0.5f;
			if (!(Mathf.Abs(vector.x) > vector2.x + 3f) && !(Mathf.Abs(vector.z) > vector2.z + 3f) && !(Mathf.Abs(vector.y) > vector2.y + 8f) && vector.sqrMagnitude < num)
			{
				num = vector.sqrMagnitude;
				room = item;
			}
		}
		foreach (Room item2 in list2)
		{
			if (!(item2 == room) && FloorBelow(item2.transform.position + Vector3.up * 3f, 14f, item2.transform.position.y - 8f, item2.transform.position.y + 8f, out var point) && !((point - pos).magnitude < away) && !Physics.CheckCapsule(point + Vector3.up * 0.8f, point + Vector3.up * 2.2f, 0.6f, mask))
			{
				list.Add(point + Vector3.up * 0.3f);
			}
		}
		return list.OrderBy((Vector3 p) => (p - pos).sqrMagnitude).ToList();
	}

	private static List<Vector3> GhostSpots(Player player, int count, int atLeast)
	{
		List<Vector3> list = LevelSpots(player, count);
		if (list.Count >= atLeast)
		{
			return list;
		}
		foreach (Vector3 s in FurtherRoomSpots(player, 10f))
		{
			if (list.Count >= count)
			{
				break;
			}
			if (!list.Any((Vector3 x) => (x - s).sqrMagnitude < 64f))
			{
				list.Add(s);
			}
		}
		if (list.Count < atLeast && FarthestFree(player, out var spot) && (spot - player.transform.position).magnitude >= 10f)
		{
			int num = 0;
			while (list.Count < atLeast)
			{
				list.Add(spot + Quaternion.Euler(0f, (float)num * 120f, 0f) * Vector3.forward * 0.8f);
				num++;
			}
		}
		return list;
	}

	internal static void WatchDoor(Player player, QuestDef q)
	{
		if (player.InInterior() || Time.time < nextDoor || QuestProgress.Var(q, "d") != null || !q.Objectives.Any((ObjectiveDef x) => x.Kind == ObjectiveKind.EnterDungeon || x.InDungeon))
		{
			return;
		}
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
		if (!(QuestObjectives.Flat(vector2, player.transform.position) > 150f))
		{
			nextDoor = Time.time + 2f;
			Teleport teleport = NearestDoor(DoorsRound(vector2), vector2, 60f);
			if ((bool)teleport)
			{
				Vector3 position = teleport.transform.position;
				QuestProgress.SetVec(q, "d", new Vector2(position.x, position.z));
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dungeon door is at " + position.ToString("F1") + ", " + QuestObjectives.Flat(vector2, position).ToString("F0") + " m from the quest target.");
			}
		}
	}

	private static IEnumerable<Teleport> DoorsRound(Vector3 place)
	{
		if (!(LoadedLocations?.GetValue(null) is List<Location> list))
		{
			yield break;
		}
		Location[] array = list.ToArray();
		foreach (Location location in array)
		{
			if ((bool)location && QuestObjectives.Flat(place, location.transform.position) <= 200f)
			{
				Teleport[] componentsInChildren = location.GetComponentsInChildren<Teleport>();
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					yield return componentsInChildren[j];
				}
			}
		}
	}

	private static bool OuterDoor(Teleport tp)
	{
		if ((bool)tp && tp.m_targetPoint != null && tp.transform.position.y <= 3000f)
		{
			return tp.m_targetPoint.transform.position.y > 3000f;
		}
		return false;
	}

	private static Teleport NearestDoor(IEnumerable<Teleport> doors, Vector3 place, float within)
	{
		Teleport result = null;
		float num = within;
		foreach (Teleport door in doors)
		{
			if (OuterDoor(door))
			{
				float num2 = QuestObjectives.Flat(place, door.transform.position);
				if (num2 < num)
				{
					num = num2;
					result = door;
				}
			}
		}
		return result;
	}

	internal static bool InOwnRoom(Player player, Vector3 p)
	{
		foreach (Room item in OwnRooms(player))
		{
			Vector3 vector = Quaternion.Inverse(item.transform.rotation) * (p - item.transform.position);
			Vector3 vector2 = new Vector3(item.m_size.x, item.m_size.y, item.m_size.z) * 0.5f;
			if (Mathf.Abs(vector.x) <= vector2.x + 2f && Mathf.Abs(vector.z) <= vector2.z + 2f && Mathf.Abs(vector.y) <= vector2.y + 3f)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool AheadSpot(Player player, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3 origin = player.transform.position;
		Vector3 start = origin + Vector3.up * 1.5f;
		Vector3 vector = player.transform.forward;
		vector.y = 0f;
		List<Room> list = OwnRooms(player);
		if (list.Count > 0)
		{
			Vector3 vector2 = list.OrderBy((Room r) => (r.transform.position - origin).sqrMagnitude).First().transform.position - origin;
			vector2.y = 0f;
			if (vector2.sqrMagnitude > 9f)
			{
				vector = vector2;
			}
		}
		if (vector.sqrMagnitude < 0.01f)
		{
			vector = Vector3.forward;
		}
		vector.Normalize();
		float[] array = new float[6] { 6f, 8f, 5f, 10f, 4f, 12f };
		foreach (float num2 in array)
		{
			float[] array2 = new float[5] { 0f, 15f, -15f, 30f, -30f };
			foreach (float y in array2)
			{
				Vector3 vector3 = Quaternion.Euler(0f, y, 0f) * vector;
				if (FloorBelow(origin + vector3 * num2 + Vector3.up * 3f, 8f, origin.y - 3f, origin.y + 3f, out var point) && !Physics.CheckCapsule(point + Vector3.up * 1f, point + Vector3.up * 2.5f, 0.6f, mask) && !Physics.Linecast(start, point + Vector3.up * 1.5f, mask) && InOwnRoom(player, point))
				{
					spot = point + Vector3.up * 0.2f;
					return true;
				}
			}
		}
		return false;
	}

	internal static void Troll(Player player, QuestDef q, int step)
	{
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
		Vector2? vector3 = QuestProgress.Vec(q, "d");
		Vector3 vector4 = (vector3.HasValue ? new Vector3(vector3.Value.x, 0f, vector3.Value.y) : vector2);
		if (step >= 3 && step <= 4 && !player.InInterior() && QuestProgress.Var(q, "read") == null && QuestObjectives.ItemCount("IT_MikiLetter") == 0)
		{
			QuestProgress.SetVar(q, "left", "1");
		}
		if (step >= 1 && step <= 3 && !player.InInterior() && vector3.HasValue && QuestObjectives.Flat(vector4, player.transform.position) <= 100f)
		{
			if (QuestProgress.Var(q, "troll") == null)
			{
				if (QuestObjectives.Flat(vector4, player.transform.position) <= 60f && Time.time - trollAt > 20f)
				{
					GameObject prefab = ZNetScene.instance.GetPrefab("Troll");
					Vector3 center = new Vector3(vector4.x, ZoneSystem.instance.GetGroundHeight(vector4), vector4.z);
					if ((bool)prefab && OutsideSpot(center, player.transform.position, 10f, out var spot))
					{
						GameObject gameObject = UnityEngine.Object.Instantiate(prefab, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
						Character component = gameObject.GetComponent<Character>();
						if ((bool)component)
						{
							component.SetLevel(3);
						}
						if (QuestProgress.TakenAgain(q))
						{
							QuestLoot.NoDrops(gameObject);
							Plugin.Instance.LoggerGarden("Quest " + q.Id + ": taken again after an abort, this quest troll leaves no loot.");
						}
						Remember(q, "troll", gameObject);
						trollAt = Time.time;
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": quest troll (2 stars) spawned at the cave entrance " + spot.ToString("F1") + ", target " + vector.Value.ToString() + ", player " + player.transform.position.ToString("F0") + ".");
					}
					else if (Time.time > nextWarn)
					{
						nextWarn = Time.time + 10f;
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no free ground at the cave entrance " + 10f.ToString("F0") + " m or more from the player yet, retrying.");
					}
				}
			}
			else
			{
				QuestObjectives.MarkSeen(q, "troll");
				if (QuestProgress.Var(q, "troll.seen") == null && QuestObjectives.Gone(q, "troll") && !QuestObjectives.AllowRespawn(q, "troll"))
				{
					QuestProgress.SetVar(q, "troll.seen", "1");
				}
				else if (QuestProgress.Var(q, "troll.seen") == null && QuestObjectives.Gone(q, "troll"))
				{
					QuestProgress.SetVar(q, "troll", null);
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the quest troll vanished right after spawning, spawning it again.");
				}
			}
		}
		if (step < 2 || step > 4 || !Settled(player) || !QuestObjectives.InTargetDungeon(player, q))
		{
			searching = -1f;
		}
		else
		{
			if (!QuestObjectives.WorldKnown())
			{
				return;
			}
			Vector2? vector5 = QuestProgress.Vec(q, "rp");
			if (vector5.HasValue && !QuestObjectives.SameZone(new Vector3(vector5.Value.x, 0f, vector5.Value.y), vector2) && QuestProgress.Var(q, "rpfix") == null && QuestProgress.Var(q, "read") == null && QuestObjectives.ItemCount("IT_MikiLetter") == 0)
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the saved remains lie " + QuestObjectives.Flat(new Vector3(vector5.Value.x, 0f, vector5.Value.y), vector2).ToString("F0") + " m from the cave entrance, outside the cave: placing them again.");
				QuestObjectives.Despawn(q, "sid");
				QuestProgress.SetVar(q, "rp", null);
				QuestProgress.SetVar(q, "rpy", null);
				QuestProgress.SetVar(q, "rpfix", "1");
				if (remains.TryGetValue(q.Id, out GameObject value) && (bool)value)
				{
					UnityEngine.Object.Destroy(value);
				}
				remains.Remove(q.Id);
			}
			if (QuestProgress.Var(q, "rp") == null)
			{
				if (!(Time.time < nextRemainsTry))
				{
					nextRemainsTry = Time.time + 1.5f;
					Vector3 spot2 = default;
					if (mikiRefused || (!InteriorFarSpot(player, 8f, out spot2) && !FarthestFree(player, out spot2) && !AroundPlayer(player, out spot2)))
					{
						spot2 = OwnFloor(player);
					}
					else if ((!QuestObjectives.SameZone(spot2, vector2) || !InOwnRoom(player, spot2)) && !AheadSpot(player, out spot2) && !FarthestFree(player, out spot2) && !AroundPlayer(player, out spot2))
					{
						spot2 = OwnFloor(player);
					}
					if (LayMiki(q, spot2))
					{
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": Miki's remains and letter placed inside at " + spot2.ToString("F1") + ", " + QuestObjectives.Flat(spot2, vector2).ToString("F0") + " m from the cave entrance and " + (spot2 - player.transform.position).magnitude.ToString("F0") + " m from the player.");
					}
				}
				return;
			}
			if (QuestProgress.Var(q, "read") == null && QuestObjectives.ItemCount("IT_MikiLetter") == 0)
			{
				if (searching < 0f)
				{
					searching = Time.time;
				}
				if (Time.time - searching > 30f && QuestProgress.Var(q, "rphelp") == null && (AheadSpot(player, out var spot3) || FarthestFree(player, out spot3) || AroundPlayer(player, out spot3)))
				{
					QuestProgress.SetVar(q, "rphelp", "1");
					QuestObjectives.Despawn(q, "sid");
					if (remains.TryGetValue(q.Id, out GameObject value2) && (bool)value2)
					{
						UnityEngine.Object.Destroy(value2);
					}
					remains.Remove(q.Id);
					if (LayMiki(q, spot3))
					{
						player.Message(MessageHud.MessageType.Center, Tr.T("Something pale lies on the cave floor, not far from you."));
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": half a minute inside without the letter, remains and letter moved to " + spot3.ToString("F1") + " near the player.");
					}
					return;
				}
			}
			else
			{
				searching = -1f;
			}
			if (QuestProgress.Var(q, "left") != null && QuestProgress.Var(q, "back") == null && QuestProgress.Var(q, "read") == null && QuestObjectives.ItemCount("IT_MikiLetter") == 0)
			{
				QuestProgress.SetVar(q, "back", "1");
				Vector2? vector6 = QuestProgress.Vec(q, "rp");
				float.TryParse(QuestProgress.Var(q, "rpy"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
				if ((!vector6.HasValue || !InOwnRoom(player, new Vector3(vector6.Value.x, result, vector6.Value.y))) && (AheadSpot(player, out var spot4) || FarthestFree(player, out spot4) || AroundPlayer(player, out spot4)))
				{
					QuestObjectives.Despawn(q, "sid");
					if (remains.TryGetValue(q.Id, out GameObject value3) && (bool)value3)
					{
						UnityEngine.Object.Destroy(value3);
					}
					remains.Remove(q.Id);
					if (LayMiki(q, spot4))
					{
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": back in the cave, the saved remains were not in its room: remains and letter laid again at " + spot4.ToString("F1") + ".");
					}
					return;
				}
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": back in the cave, the remains are where they were.");
			}
			Vector2? vector7 = QuestProgress.Vec(q, "rp");
			float.TryParse(QuestProgress.Var(q, "rpy"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
			if (vector7.HasValue)
			{
				Vector3 vector8 = new Vector3(vector7.Value.x, result2, vector7.Value.y);
				if ((!remains.TryGetValue(q.Id, out GameObject value4) || !value4) && QuestObjectives.Flat(vector8, player.transform.position) < 80f)
				{
					MakeRemains(q.Id, vector8);
				}
				if (QuestObjectives.Alive(q, "sid") && QuestObjectives.Fell(q, "sid"))
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the letter fell under its spot, the remains and the letter are laid again.");
					QuestObjectives.Despawn(q, "sid");
					mikiRefused = true;
					DropMiki(q);
				}
				else if (step >= 2 && QuestProgress.Var(q, "read") == null && QuestObjectives.ItemCount("IT_MikiLetter") == 0 && !QuestObjectives.Alive(q, "sid") && QuestObjectives.Flat(vector8, player.transform.position) < 80f && !QuestObjectives.SpawnAt(q, "sid", "IT_MikiLetter", LetterBeside(vector8)))
				{
					mikiRefused = true;
					DropMiki(q);
				}
			}
		}
	}

	private static bool LayMiki(QuestDef q, Vector3 at)
	{
		QuestProgress.SetVec(q, "rp", new Vector2(at.x, at.z));
		QuestProgress.SetVar(q, "rpy", at.y.ToString("R", CultureInfo.InvariantCulture));
		MakeRemains(q.Id, at);
		if (QuestObjectives.SpawnAt(q, "sid", "IT_MikiLetter", LetterBeside(at)))
		{
			mikiRefused = false;
			return true;
		}
		mikiRefused = true;
		DropMiki(q);
		return false;
	}

	private static void DropMiki(QuestDef q)
	{
		QuestProgress.SetVar(q, "rp", null);
		QuestProgress.SetVar(q, "rpy", null);
		if (remains.TryGetValue(q.Id, out GameObject value) && (bool)value)
		{
			UnityEngine.Object.Destroy(value);
		}
		remains.Remove(q.Id);
	}

	private static Vector3 OwnFloor(Player player)
	{
		Vector3 position = player.transform.position;
		if (!QuestObjectives.Surface(position, out Vector3 top, out string _))
		{
			return position;
		}
		return top + Vector3.up * 0.2f;
	}

	private static Vector3 LetterBeside(Vector3 rpos)
	{
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		Vector3[] array = new Vector3[6]
		{
			new Vector3(0.8f, 0.3f, 0.4f),
			new Vector3(-0.8f, 0.3f, 0.4f),
			new Vector3(0.4f, 0.3f, -0.9f),
			new Vector3(-0.4f, 0.3f, -0.9f),
			new Vector3(0f, 0.3f, 1f),
			new Vector3(0f, 0.35f, 0f)
		};
		foreach (Vector3 vector in array)
		{
			Vector3 vector2 = rpos + vector;
			if (!Physics.CheckSphere(vector2, 0.22f, mask, QueryTriggerInteraction.Ignore) && Physics.Raycast(vector2, Vector3.down, 1.2f, mask, QueryTriggerInteraction.Ignore))
			{
				return vector2;
			}
		}
		return rpos + Vector3.up * 0.35f;
	}

	private static void MakeRemains(string questId, Vector3 pos)
	{
		if (remains.TryGetValue(questId, out GameObject value) && (bool)value)
		{
			UnityEngine.Object.Destroy(value);
		}
		GameObject root = new GameObject("IT Miki's remains");
		root.transform.position = pos;
		root.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
		GameObject gameObject = QuestItems.FindRemainsPrefab();
		if ((bool)gameObject && QuestItems.CopyMeshes(gameObject, root.transform, 1f))
		{
			remains[questId] = root;
			return;
		}
		Shader shader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
		Material mat = new Material(shader)
		{
			color = new Color(0.86f, 0.82f, 0.7f)
		};
		Part(PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0.55f), new Vector3(0.22f, 0.2f, 0.24f), Vector3.zero);
		Part(PrimitiveType.Capsule, new Vector3(0f, 0.06f, 0f), new Vector3(0.12f, 0.5f, 0.12f), new Vector3(90f, 0f, 0f));
		for (int i = -1; i <= 1; i++)
		{
			Part(PrimitiveType.Capsule, new Vector3(0.18f, 0.08f, (float)i * 0.16f), new Vector3(0.05f, 0.2f, 0.05f), new Vector3(0f, 0f, 60f));
			Part(PrimitiveType.Capsule, new Vector3(-0.18f, 0.08f, (float)i * 0.16f), new Vector3(0.05f, 0.2f, 0.05f), new Vector3(0f, 0f, -60f));
		}
		Part(PrimitiveType.Capsule, new Vector3(0.35f, 0.05f, -0.35f), new Vector3(0.06f, 0.4f, 0.06f), new Vector3(80f, 20f, 0f));
		Part(PrimitiveType.Capsule, new Vector3(-0.3f, 0.05f, -0.5f), new Vector3(0.06f, 0.4f, 0.06f), new Vector3(85f, -30f, 0f));
		Part(PrimitiveType.Capsule, new Vector3(0.5f, 0.05f, 0.2f), new Vector3(0.05f, 0.3f, 0.05f), new Vector3(75f, 70f, 0f));
		remains[questId] = root;
		void Part(PrimitiveType type, Vector3 local, Vector3 scale, Vector3 euler)
		{
			GameObject gameObject2 = GameObject.CreatePrimitive(type);
			UnityEngine.Object.DestroyImmediate(gameObject2.GetComponent<Collider>());
			gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = local;
			gameObject2.transform.localScale = scale;
			gameObject2.transform.localEulerAngles = euler;
			gameObject2.GetComponent<Renderer>().sharedMaterial = mat;
		}
	}

	internal static void EctoTaken(int n)
	{
		QuestDef questDef = QuestCatalog.Get("midka_q5_ectoplasm");
		if (questDef != null && n > 0 && QuestProgress.GetState(questDef) == QuestState.Active)
		{
			int result = 0;
			int.TryParse(QuestProgress.Var(questDef, "ecto"), out result);
			QuestProgress.SetVar(questDef, "ecto", (result + n).ToString());
		}
	}

	internal static void EctoBack(QuestDef q)
	{
		int result = 0;
		int.TryParse(QuestProgress.Var(q, "ecto"), out result);
		int num = Mathf.Min(result, QuestObjectives.ItemCount("Ectoplasm"));
		if (num > 0)
		{
			QuestObjectives.Take("Ectoplasm", num);
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + " aborted: " + num + " Ectoplasm of its ghosts taken from the backpack (" + result + " picked up in this run).");
	}

	internal static void Ghosts(Player player, QuestDef q, int step)
	{
		if (step < 3 || step > 4 || !Settled(player) || !QuestObjectives.InTargetDungeon(player, q))
		{
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("Ectoplasm");
		GameObject prefab2 = ZNetScene.instance.GetPrefab("Ghost");
		if (!prefab || !prefab2)
		{
			return;
		}
		if (QuestProgress.Var(q, "ghosts") == null)
		{
			if (Time.time < nextGhostTry)
			{
				return;
			}
			nextGhostTry = Time.time + 2f;
			List<string> list = new string[3] { "g0", "g1", "g2" }.Where((string gk) => QuestProgress.Var(q, gk) == null).ToList();
			List<Vector3> list2 = GhostSpots(player, list.Count + 1, list.Count);
			for (int num = 0; num < list2.Count; num++)
			{
				bool flag = num < list.Count;
				GameObject go = SpawnGhost(prefab2, list2[num], prefab, flag ? 2 : 3, q.Id);
				if (flag)
				{
					Remember(q, list[num], go);
				}
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": ghost " + (flag ? (list[num] + " (1 star, drops Ectoplasm)") : "the fourth (2 stars, drops Ectoplasm)") + " spawned at " + list2[num].ToString("F1") + ", player " + player.transform.position.ToString("F0") + ".");
			}
			if (list2.Count >= list.Count)
			{
				QuestProgress.SetVar(q, "ghosts", "1");
				return;
			}
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + list2.Count + " spot(s) for " + list.Count + " ghost(s) here, the rest come as the player goes on.");
			return;
		}
		string[] array = new string[3] { "g0", "g1", "g2" };
		foreach (string key in array)
		{
			QuestObjectives.MarkSeen(q, key);
		}
		if (new string[3] { "g0", "g1", "g2" }.Any((string gk) => QuestProgress.Var(q, gk) != null && QuestProgress.Var(q, gk + ".seen") == null && QuestObjectives.Gone(q, gk)) && !QuestObjectives.AllowRespawn(q, "ghosts"))
		{
			array = new string[3] { "g0", "g1", "g2" };
			foreach (string text in array)
			{
				if (QuestProgress.Var(q, text) != null && QuestProgress.Var(q, text + ".seen") == null && QuestObjectives.Gone(q, text))
				{
					QuestProgress.SetVar(q, text + ".seen", "1");
				}
			}
		}
		else if (new string[3] { "g0", "g1", "g2" }.Any((string gk) => QuestProgress.Var(q, gk) != null && QuestProgress.Var(q, gk + ".seen") == null && QuestObjectives.Gone(q, gk)))
		{
			array = new string[3] { "g0", "g1", "g2" };
			foreach (string name in array)
			{
				QuestProgress.SetVar(q, name, null);
			}
			QuestProgress.SetVar(q, "ghosts", null);
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": a quest ghost vanished right after spawning, spawning them again.");
			return;
		}
		if (step == 3)
		{
			array = new string[3] { "g0", "g1", "g2" };
			foreach (string text2 in array)
			{
				if (!QuestObjectives.Dead(q, text2) || !QuestKillRange.Missed(q, text2))
				{
					continue;
				}
				if (!(Time.time < nextGhostTry))
				{
					nextGhostTry = Time.time + 2f;
					List<Vector3> list3 = GhostSpots(player, 1, 1);
					if (list3.Count != 0)
					{
						Remember(q, text2, SpawnGhost(prefab2, list3[0], prefab, 2, q.Id));
						QuestKillRange.Tell(player);
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": ghost " + text2 + " died more than 100 m from the player or to another monster, spawning it again.");
					}
				}
				return;
			}
		}
		if (Time.time < nextReplenish)
		{
			return;
		}
		nextReplenish = Time.time + 5f;
		int num3 = 0;
		array = new string[3] { "g0", "g1", "g2" };
		foreach (string text3 in array)
		{
			if (QuestProgress.Var(q, text3) != null && !QuestObjectives.Gone(q, text3))
			{
				num3++;
			}
		}
		int num4 = 0;
		while (QuestProgress.Var(q, "r" + num4) != null)
		{
			if (!QuestObjectives.Gone(q, "r" + num4))
			{
				num3++;
			}
			num4++;
		}
		if (3 - num3 - QuestObjectives.ItemCount("Ectoplasm") <= 0)
		{
			return;
		}
		List<Vector3> list4 = GhostSpots(player, 1, 1);
		if (list4.Count != 0 && QuestObjectives.AllowRespawn(q, "repl", 6))
		{
			int num5 = 0;
			while (QuestProgress.Var(q, "r" + num5) != null)
			{
				num5++;
			}
			Remember(q, "r" + num5, SpawnGhost(prefab2, list4[0], prefab, 2, q.Id));
		}
	}

	private static GameObject SpawnGhost(GameObject prefab, Vector3 at, GameObject dropsEctoplasm, int level, string questId)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
		Character component = gameObject.GetComponent<Character>();
		if ((bool)component)
		{
			component.SetLevel(level);
		}
		if ((bool)dropsEctoplasm)
		{
			CharacterDrop characterDrop = gameObject.GetComponent<CharacterDrop>() ?? gameObject.AddComponent<CharacterDrop>();
			characterDrop.m_drops.Clear();
			characterDrop.m_drops.Add(new CharacterDrop.Drop
			{
				m_prefab = dropsEctoplasm,
				m_amountMin = 1,
				m_amountMax = 1,
				m_chance = 1f,
				m_levelMultiplier = false
			});
			QuestLoot.Tag(gameObject, questId);
		}
		return gameObject;
	}
}
