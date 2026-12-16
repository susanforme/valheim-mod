using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestBannerAfloat : MonoBehaviour
{
	private const float Reach = 2.6f;

	private WreckBob wreck;

	private Vector3 local;

	private Vector3 rest;

	private Rigidbody body;

	private bool planks;

	internal void Set(WreckBob of)
	{
		wreck = of;
		rest = base.transform.position;
		planks = wreck != null && rest.y > Water(new Vector3(rest.x, SeaWater.Level, rest.z)) + 0.05f;
		if (planks)
		{
			local = wreck.transform.InverseTransformPoint(rest);
		}
		body = GetComponent<Rigidbody>();
		if (body != null)
		{
			body.isKinematic = true;
			body.interpolation = RigidbodyInterpolation.None;
		}
		Floating component = GetComponent<Floating>();
		if (component != null)
		{
			component.enabled = false;
		}
		QuestItemRest component2 = GetComponent<QuestItemRest>();
		if (component2 != null)
		{
			Object.Destroy(component2);
		}
		Transform transform = base.transform.Find("clansign");
		if (transform != null)
		{
			transform.localEulerAngles = Vector3.zero;
			transform.localPosition = new Vector3(0f, 0.31f, 0f);
		}
	}

	internal static float Water(Vector3 at)
	{
		float liquidLevel = Floating.GetLiquidLevel(at, 1f, LiquidType.Water);
		if (!(liquidLevel < -5000f))
		{
			return liquidLevel;
		}
		return SeaWater.Level;
	}

	private void LateUpdate()
	{
		bool flag = planks && wreck != null;
		Vector3 vector = (flag ? wreck.transform.TransformPoint(local) : rest);
		float num = Water(new Vector3(vector.x, SeaWater.Level, vector.z));
		vector.y = (flag ? Mathf.Max(vector.y, num) : num);
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer != null) || !(Vector3.Distance(vector, localPlayer.transform.position + Vector3.up) < 2.6f))
		{
			transform.position = vector;
			if (body != null)
			{
				body.position = vector;
			}
		}
	}
}
