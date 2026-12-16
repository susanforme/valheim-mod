using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class VisualGroundSnap : MonoBehaviour
{
	public string VisualName = "";

	public float VisualBottomLocal;

	private static int _mask = -1;

	private Transform? _visual;

	private Rigidbody? _body;

	private Vector3 _baseLocal;

	private float _nextCheck;

	private Vector3 _lastPos;

	private void Start()
	{
		_visual = transform.Find(VisualName);
		_body = GetComponent<Rigidbody>();
		if (_visual != null)
		{
			_baseLocal = _visual.localPosition;
		}
		if (_mask == -1)
		{
			_mask = LayerMask.GetMask("terrain", "Default", "static_solid", "piece", "Default_small");
		}
		_nextCheck = Time.time + 0.6f;
	}

	private void Update()
	{
		if (_visual == null || Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 0.5f;
		if ((!(_body == null) && !_body.IsSleeping() && !(_body.linearVelocity.sqrMagnitude < 0.0004f)) || ((transform.position - _lastPos).sqrMagnitude < 1E-06f && _lastPos != Vector3.zero))
		{
			return;
		}
		_lastPos = transform.position;
		_visual.localPosition = _baseLocal;
		float y = _visual.TransformPoint(new Vector3(0f, VisualBottomLocal, 0f)).y;
		if (Physics.Raycast(new Vector3(_visual.position.x, y + 0.6f, _visual.position.z), Vector3.down, out var hitInfo, 1.6f, _mask, QueryTriggerInteraction.Ignore))
		{
			float num = y - hitInfo.point.y;
			if (num > 0.01f && num < 0.6f)
			{
				float num2 = Mathf.Max(0.0001f, transform.lossyScale.y);
				_visual.localPosition = _baseLocal - transform.InverseTransformDirection(Vector3.up) * (num / num2);
			}
		}
	}
}
