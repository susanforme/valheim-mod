using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaBossLoot : MonoBehaviour
{
	public int Tier = 2;

	private void Start()
	{
		Character component = GetComponent<Character>();
		if (component != null)
		{
			component.m_onDeath = (Action)Delegate.Combine(component.m_onDeath, new Action(Leave));
		}
	}

	private void Leave()
	{
		if (UnityEngine.Random.value < 0.5f)
		{
			string text = SeaScrolls.Draw();
			if (text != null)
			{
				Drop(text);
			}
		}
		if (UnityEngine.Random.value >= 0.02f)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (string item in SeaCorsairs.SetPieces(Tier))
		{
			list.Add(Host.ItemId(item));
		}
		list.RemoveAll((string p) => ZNetScene.instance.GetPrefab(p) == null);
		if (list.Count > 0)
		{
			Drop(list[UnityEngine.Random.Range(0, list.Count)]);
		}
	}

	private void Drop(string name)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (!(gameObject == null))
		{
			UnityEngine.Object.Instantiate(gameObject, transform.position + Vector3.up * 1f, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
			SeaLog.Warn("pirates: the boss " + Utils.GetPrefabName(base.gameObject) + " leaves " + name + ".");
		}
	}
}
