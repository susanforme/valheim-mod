using UnityEngine;

namespace EpicLoot.Adventure;

public class BountyTether : MonoBehaviour
{
	private const string ConnectionSourcePrefab = "piece_workbench_ext1";

	private Character m_from;

	private Character m_to;

	public static BountyTether Create(Character from)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("piece_workbench_ext1");
		StationExtension stationExtension = ((prefab != null) ? prefab.GetComponent<StationExtension>() : null);
		if (stationExtension == null || stationExtension.m_connectionPrefab == null)
		{
			return null;
		}
		BountyTether bountyTether = Object.Instantiate(stationExtension.m_connectionPrefab, from.GetCenterPoint(), Quaternion.identity).AddComponent<BountyTether>();
		bountyTether.m_from = from;
		return bountyTether;
	}

	public void SetTarget(Character to)
	{
		if (!(m_to == to))
		{
			m_to = to;
			UpdateConnection();
		}
	}

	public void LateUpdate()
	{
		if (m_from == null || m_to == null)
		{
			Object.Destroy(gameObject);
		}
		else
		{
			UpdateConnection();
		}
	}

	private void UpdateConnection()
	{
		Vector3 centerPoint = m_from.GetCenterPoint();
		Vector3 vector = m_to.GetCenterPoint() - centerPoint;
		float magnitude = vector.magnitude;
		if (!(magnitude < 0.1f))
		{
			transform.SetPositionAndRotation(centerPoint, Quaternion.LookRotation(vector / magnitude));
			transform.localScale = new Vector3(1f, 1f, magnitude);
		}
	}
}
