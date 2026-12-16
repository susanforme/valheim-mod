using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class ChestFiller : MonoBehaviour
{
	private ZNetView view;

	private Container container;

	private float next;

	private const long BuiltBy = 1L;

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		container = GetComponent<Container>() ?? GetComponentInChildren<Container>();
		next = Time.time + 0.5f;
	}

	private void Start()
	{
		Piece component = GetComponent<Piece>();
		if (component == null)
		{
			return;
		}
		try
		{
			AccessTools.Field(typeof(Piece), "m_creator").SetValue(component, 1L);
			if (!component.m_targetNonPlayerBuilt)
			{
				component.m_primaryTarget = false;
				component.m_randomTarget = false;
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung chest: no creator set (" + ex.Message + ").");
		}
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		if (view == null || !view.IsValid() || container == null || !view.IsOwner())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		string text = zDO.GetString("td_loot");
		if (text.Length == 0 || zDO.GetInt("td_filled") == 1)
		{
			if (text.Length == 0 || zDO.GetInt("td_filled") == 1)
			{
				UnityEngine.Object.Destroy(this);
			}
		}
		else
		{
			TemplateRoom.FillChest(container, text);
			zDO.Set("td_filled", 1);
			Host.Log.LogInfo("IT dung chest: filled with " + container.GetInventory().GetAllItems().Count + " stack(s).");
			UnityEngine.Object.Destroy(this);
		}
	}
}
