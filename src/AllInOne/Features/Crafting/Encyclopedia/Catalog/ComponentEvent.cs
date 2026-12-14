using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VNEI.Logic;

public class ComponentEvent
{
	private readonly Dictionary<Component, Action> listener = new Dictionary<Component, Action>();

	public void AddListener(Component component, Action action)
	{
		if (!listener.ContainsKey(component))
		{
			listener.Add(component, action);
		}
	}

	public void RemoveListener(Component component)
	{
		listener.Remove(component);
	}

	public void Invoke()
	{
		bool flag = false;
		foreach (KeyValuePair<Component, Action> item in listener)
		{
			if (!item.Key)
			{
				flag = true;
			}
			else
			{
				item.Value?.Invoke();
			}
		}
		if (flag)
		{
			RemoveDestroyedKeys();
		}
	}

	private void RemoveDestroyedKeys()
	{
		listener.Keys.Where((Component i) => !i).ToList().ForEach(delegate(Component i)
		{
			listener.Remove(i);
		});
	}
}
