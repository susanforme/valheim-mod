using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderLookAt : MonoBehaviour
{
	public float Range = 7f;

	private const float TurnSpeed = 4f;

	private Transform? _model;

	private float _nextFind;

	private void LateUpdate()
	{
		if (_model == null)
		{
			if (Time.time < _nextFind)
			{
				return;
			}
			_nextFind = Time.time + 1f;
			_model = transform.Find("ImmersiveTrader_PlayerVisual") ?? transform.Find("Visual");
			if (_model == null)
			{
				return;
			}
		}
		TraderSeated component = GetComponent<TraderSeated>();
		if (component != null && !component.Standing)
		{
			_model.localRotation = Quaternion.identity;
			return;
		}
		TraderWalk component2 = GetComponent<TraderWalk>();
		if (component2 != null && component2.IsSitting)
		{
			_model.localRotation = Quaternion.identity;
			return;
		}
		Player player = null;
		float num = ((component2 != null && component2.IsMoving) ? 0f : (Range * Range));
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null))
			{
				float sqrMagnitude = (allPlayer.transform.position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					player = allPlayer;
				}
			}
		}
		Quaternion b = transform.rotation;
		if (player != null)
		{
			Vector3 forward = player.transform.position - transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				b = Quaternion.LookRotation(forward);
			}
		}
		_model.rotation = Quaternion.Slerp(_model.rotation, b, Mathf.Clamp01(Time.deltaTime * 4f));
	}
}
