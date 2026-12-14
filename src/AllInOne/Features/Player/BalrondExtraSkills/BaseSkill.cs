using System;
using UnityEngine;

namespace BalrondExtraSkills;

public abstract class BaseSkill
{
	public readonly int FixedSkillId;

	public readonly string InternalKey;

	private Sprite _icon;

	private readonly string _iconAssetName;

	public Skills.SkillType SkillType { get; internal set; } = Skills.SkillType.None;

	public Sprite Icon => (_icon != null) ? _icon : BalrondIconUtil.Placeholder;

	public string IconAssetName => _iconAssetName;

	public string NameToken => "$tag_skill_" + InternalKey + "_bal";

	public string DescToken => "$tag_skill_" + InternalKey + "_bal_description";

	public string SkillNameEnglish => BesLocalization.English(NameToken, InternalKey);

	public string DescriptionEnglish => BesLocalization.English(DescToken, string.Empty);

	public string LocalizedName => BesLocalization.Text(NameToken);

	public string LocalizedDescription => BesLocalization.Text(DescToken);

	protected BaseSkill(int fixedSkillId, string internalKey, string iconAssetName)
	{
		if (fixedSkillId <= 0)
		{
			throw new ArgumentOutOfRangeException("fixedSkillId", "Skill ID must be greater than 0.");
		}
		FixedSkillId = fixedSkillId;
		InternalKey = internalKey ?? throw new ArgumentNullException("internalKey");
		_iconAssetName = iconAssetName ?? "";
		if (!string.IsNullOrEmpty(_iconAssetName))
		{
			_icon = ModResourceLoader.skillIcons.Find((Sprite x) => x.name == _iconAssetName);
		}
		try
		{
			BalrondSkillSystem.RegisterSkill(this);
		}
		catch (Exception arg)
		{
			Debug.LogWarning($"[BalrondExtraSkills] Failed to auto-register skill '{InternalKey}': {arg}");
		}
	}

	public void SetIcon(Sprite icon)
	{
		if (icon != null)
		{
			_icon = icon;
		}
	}
}
