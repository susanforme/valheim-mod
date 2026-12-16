using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class ScrollFxDriver : MonoBehaviour
{
	private sealed class Entry
	{
		internal Player Owner;

		internal readonly List<FxRig> Rigs = new List<FxRig>();

		internal float RetryAt;

		internal bool Built;
	}

	private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

	internal void Forget(string name)
	{
		if (!entries.TryGetValue(name, out var value))
		{
			return;
		}
		foreach (FxRig rig in value.Rigs)
		{
			if (rig != null)
			{
				Object.Destroy(rig.gameObject);
			}
		}
		entries.Remove(name);
	}

	private void LateUpdate()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		List<string> active = ScrollFx.Active;
		List<string> list = null;
		foreach (string key in entries.Keys)
		{
			if (!active.Contains(key))
			{
				if (list == null)
				{
					list = new List<string>();
				}
				list.Add(key);
			}
		}
		if (list != null)
		{
			foreach (string item in list)
			{
				Forget(item);
			}
		}
		for (int i = 0; i < active.Count; i++)
		{
			ScrollFx.Def def = ScrollFx.Find(active[i]);
			if (def == null || def.Build == null)
			{
				continue;
			}
			if (!entries.TryGetValue(def.Name, out var value))
			{
				value = new Entry();
				entries[def.Name] = value;
			}
			if ((value.Built && value.Owner == localPlayer && value.Rigs.Count > 0 && value.Rigs.TrueForAll((FxRig r) => r != null)) || Time.time < value.RetryAt)
			{
				continue;
			}
			foreach (FxRig rig in value.Rigs)
			{
				if (rig != null)
				{
					Object.Destroy(rig.gameObject);
				}
			}
			value.Rigs.Clear();
			value.Owner = localPlayer;
			value.Rigs.AddRange(ScrollFx.BuildRigs(def, localPlayer));
			value.Built = value.Rigs.Count > 0;
			if (!value.Built)
			{
				value.RetryAt = Time.time + 1f;
			}
		}
	}
}
