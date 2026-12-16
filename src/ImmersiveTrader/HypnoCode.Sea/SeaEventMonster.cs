using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaEventMonster : MonoBehaviour
{
	[HarmonyPatch(typeof(MonsterAI), "Awake")]
	internal static class Wake
	{
		private static void Postfix(MonsterAI __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid() && component.GetZDO().GetInt(SeaNames.Key("monster")) == 1 && __instance.GetComponent<SeaEventMonster>() == null)
			{
				__instance.gameObject.AddComponent<SeaEventMonster>();
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class Home
	{
		private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
		{
			SeaEventMonster component = __instance.GetComponent<SeaEventMonster>();
			if (component == null || !component.Returning || !component.view.IsOwner())
			{
				return true;
			}
			component.GoHome(dt);
			__result = true;
			return false;
		}
	}

	private ZNetView view;

	private MonsterAI ai;

	private float next;

	private static readonly AccessTools.FieldRef<MonsterAI, Character> Target = AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

	private static readonly MethodInfo MoveTo = AccessTools.Method(typeof(BaseAI), "MoveTo");

	internal bool Returning
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return view.GetZDO().GetInt(SeaKeys.Return) == 1;
			}
			return false;
		}
	}

	private void Start()
	{
		view = GetComponent<ZNetView>();
		ai = GetComponent<MonsterAI>();
		if (!(ai == null))
		{
			ai.m_viewRange = 50f;
			ai.m_viewAngle = 360f;
			ai.m_hearRange = 9999f;
			ai.SetDespawnInDay(despawn: false);
			ai.SetEventCreature(despawn: false);
		}
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 1f;
		if (view == null || !view.IsValid() || !view.IsOwner() || Returning)
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		if (ai != null && zDO.GetInt(SeaNames.Key("hunter")) == 1)
		{
			ai.SetHuntPlayer(hunt: true);
			ai.Alert();
		}
		if (SeaEventClient.Over(zDO.GetInt(SeaKeys.Event)))
		{
			Vector3 vec = zDO.GetVec3(SeaKeys.Start, transform.position);
			bool flag = Flat(transform.position, vec) > 1000f;
			Player closestPlayer = Player.GetClosestPlayer(transform.position, 100000f);
			if (closestPlayer != null && Flat(closestPlayer.transform.position, vec) > 1000f)
			{
				flag = true;
			}
			if (flag)
			{
				zDO.Set(SeaKeys.Return, 1);
				SeaLog.Info("events: " + Utils.GetPrefabName(gameObject) + " turns back to where it came from.");
			}
		}
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	internal void GoHome(float dt)
	{
		Target(ai) = null;
		Vector3 vec = view.GetZDO().GetVec3(SeaKeys.Start, transform.position);
		if (MoveTo != null)
		{
			MoveTo.Invoke(ai, new object[4] { dt, vec, 10f, true });
		}
	}
}
