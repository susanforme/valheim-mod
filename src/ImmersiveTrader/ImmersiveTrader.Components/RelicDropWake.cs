using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class RelicDropWake : MonoBehaviour
{
	private Rigidbody? _body;

	private ZNetView? _view;

	private bool _wasOwner;

	private void Awake()
	{
		_body = GetComponent<Rigidbody>();
		_view = GetComponent<ZNetView>();
	}

	private void FixedUpdate()
	{
		if ((bool)_view && _view.IsValid() && (bool)_body)
		{
			bool flag = _view.IsOwner();
			if (flag && !_wasOwner)
			{
				_body.useGravity = true;
				_body.WakeUp();
			}
			_wasOwner = flag;
		}
	}
}
