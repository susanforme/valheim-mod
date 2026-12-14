using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

[Serializable]
public class VisEquipmentCustomItemState
{
	public string m_item = "";

	public List<GameObject> m_instances;

	public int m_hash = 0;
}
