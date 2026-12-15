using System;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public abstract class BaseSkill
{
	public readonly int FixedSkillId;

	public readonly string InternalKey;

	private Sprite _icon;

	private readonly string _iconAssetName;

	public Skills.SkillType SkillType { get; internal set; } = Skills.SkillType.None;

	public Sprite Icon => (_icon != null) ? _icon : SkillIcons.Placeholder;

	public string IconAssetName => _iconAssetName;

	public string NameToken => "$tag_skill_" + InternalKey + "_bal";

	public string DescToken => "$tag_skill_" + InternalKey + "_bal_description";

	public string SkillNameEnglish => SkillLocalization.English(NameToken, InternalKey);

	public string DescriptionEnglish => SkillLocalization.English(DescToken, string.Empty);

	public string LocalizedName => SkillLocalization.Text(NameToken);

	public string LocalizedDescription => SkillLocalization.Text(DescToken);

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
			SkillRegistry.RegisterSkill(this);
		}
		catch (Exception arg)
		{
			AllInOnePlugin.Log.LogWarning($"[BalrondExtraSkills] Failed to auto-register skill '{InternalKey}': {arg}");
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
