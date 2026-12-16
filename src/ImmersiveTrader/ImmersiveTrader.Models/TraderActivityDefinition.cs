namespace ImmersiveTrader.Models;

public sealed record TraderActivityDefinition(string TraderId, string Id, string Title, TraderActivityType Type, string TargetPrefab, int RequiredAmount, Skills.SkillType RewardSkill, float RewardSkillLevels, string Description, int RewardValue = 0, bool Retired = false);
