using System.Collections.Generic;
using System.Linq;

namespace PlanBuild.Blueprints;

internal class ZDOIDSet : HashSet<ZDOID>
{
	public static ZDOIDSet From(ZPackage package)
	{
		ZDOIDSet zDOIDSet = new ZDOIDSet();
		int num = package.ReadInt();
		for (int i = 0; i < num; i++)
		{
			zDOIDSet.Add(package.ReadZDOID());
		}
		return zDOIDSet;
	}

	public ZPackage ToZPackage()
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(this.Count());
		using Enumerator enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			ZDOID current = enumerator.Current;
			zPackage.Write(current);
		}
		return zPackage;
	}
}
