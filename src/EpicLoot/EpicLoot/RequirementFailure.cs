namespace EpicLoot;

public enum RequirementFailure
{
	None,
	Other,
	NoRoll,
	ConflictingEffect,
	MissingRequiredEffect,
	ItemTypeNotAllowed,
	RarityNotAllowed,
	ItemPropertyMismatch
}
