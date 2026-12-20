using System;
using UnityEngine;

namespace EpicLoot;

public abstract class ConfirmPrompt : MessagePanelBase
{
	public Action OnAccept;

	public Action OnDeny;

	protected static T Create<T>(GameObject prefab, Transform parent, string title, string body) where T : ConfirmPrompt
	{
		if (prefab == null)
		{
			EpicLoot.LogWarningForce("A message prefab is missing from the asset bundle, so the " + typeof(T).Name + " confirmation cannot be shown.");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays: false);
		gameObject.name = prefab.name;
		gameObject.transform.SetAsLastSibling();
		gameObject.SetActive(value: true);
		T val = gameObject.AddComponent<T>();
		val.SetMessage(title, body);
		return val;
	}

	public override void OnAcceptClick()
	{
		Action onAccept = OnAccept;
		OnAccept = null;
		OnDeny = null;
		Close();
		onAccept?.Invoke();
	}

	public override void OnDenyClick()
	{
		Action onDeny = OnDeny;
		OnAccept = null;
		OnDeny = null;
		Close();
		onDeny?.Invoke();
	}
}
