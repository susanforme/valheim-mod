using System;

namespace AllInOne.SkillFeatures;

internal static class VanillaSkillTypes
{
	internal static readonly Skills.SkillType Fists = Resolve("Fists", "Unarmed");

	private static Skills.SkillType Resolve(params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			try
			{
				object obj = Enum.Parse(typeof(Skills.SkillType), names[i], ignoreCase: true);
				if (obj != null)
				{
					return (Skills.SkillType)obj;
				}
			}
			catch
			{
			}
		}
		return Skills.SkillType.None;
	}
}
