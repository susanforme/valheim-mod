using System.Collections.Generic;
using Jotunn.Utils;

namespace PlanBuild.Blueprints;

internal class UndoRemove : UndoActions.UndoRemove
{
	public UndoRemove(IEnumerable<ZDO> data)
		: base(data)
	{
	}

	public override void Redo()
	{
		ZDO[] data = Data;
		foreach (ZDO zDO in data)
		{
			Selection.Instance.Remove(zDO.m_uid);
		}
		base.Redo();
	}
}
