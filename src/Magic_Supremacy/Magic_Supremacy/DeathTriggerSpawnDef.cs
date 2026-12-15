
namespace Magic_Supremacy;

internal sealed class DeathTriggerSpawnDef
{
	internal string RequiredDeathSE;
	internal string RecipientPlayerSE;
	internal DeathTriggerSpawnLocationMode SpawnLocationMode;
	internal string SpawnPrefabName;
	internal float RecipientRadius;
	internal int RequiredDeathSEHash;
	internal int RecipientPlayerSEHash;
	internal void Cache()
	{
		RequiredDeathSEHash = ((!string.IsNullOrEmpty(RequiredDeathSE)) ? RequiredDeathSE.GetStableHashCode() : 0);
		RecipientPlayerSEHash = ((!string.IsNullOrEmpty(RecipientPlayerSE)) ? RecipientPlayerSE.GetStableHashCode() : 0);
	}

	internal string DebugString()
	{
		return "RequiredDeathSE=" + (RequiredDeathSE ?? "null") + ", RecipientPlayerSE=" + (string.IsNullOrEmpty(RecipientPlayerSE) ? "<empty>" : RecipientPlayerSE) + ", SpawnLocationMode=" + SpawnLocationMode.ToString() + ", SpawnPrefabName=" + (SpawnPrefabName ?? "null") + ", RecipientRadius=" + RecipientRadius;
	}
}
