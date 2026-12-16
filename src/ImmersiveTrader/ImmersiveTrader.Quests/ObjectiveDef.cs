using System.Collections.Generic;

namespace ImmersiveTrader.Quests;

internal sealed class ObjectiveDef
{
	private string text;
	public string Text { get => Tr.T(text); set => text = value; }

	public ObjectiveKind Kind;

	public float OffsetX;

	public float OffsetZ;

	public float Radius = 15f;

	public string Item;

	public int Count = 1;

	public float NearBuffer = 200f;

	private string prompt;
	public string Prompt { get => Tr.T(prompt); set => prompt = value; }

	public string Look;

	public string SiteKey = "site";

	public string Biome;

	public string GiveItem;

	public string NeedItem;

	public string Group;

	public float Spacing = 50f;

	public float Seconds;

	public int TrailFrom;

	public bool LockMove;

	public bool Investigate;

	public bool InDungeon;

	public bool NoModel;

	public string Creature;

	private string readTitle;
	public string ReadTitle { get => Tr.T(readTitle); set => readTitle = value; }

	private string readText;
	public string ReadText { get => Tr.T(readText); set => readText = value; }

	public string[] Pages;

	public bool KeepObject;

	public bool Persist;

	public int GiveCount = 1;

	public bool NeedCrouch;

	public string SneakWord;

	private string failText;
	public string FailText { get => Tr.T(failText); set => failText = value; }

	public float SpawnMin = 8f;

	public float SpawnMax = 18f;

	public List<string> AnyKills = new List<string>();

	public bool Search;

	public float Wake;

	public float SpawnDelay;

	public List<SpawnDef> Spawns = new List<SpawnDef>();

	public bool Ambush;

	private string shout;
	public string Shout { get => Tr.T(shout); set => shout = value; }

	public List<SpawnDef> Extras = new List<SpawnDef>();

	public List<TallyDef> Tallies = new List<TallyDef>();

	public string[] NoSkills;

	public bool TopUp;

	public int DeathBackTo = -1;

	private string deathText;
	public string DeathText { get => Tr.T(deathText); set => deathText = value; }

	public bool NeedInterior = true;

	public bool Circle = true;

	public float Observe = 25f;

	public float FleeDistance;

	public int FleeResetsTo = -1;

	public List<RewardDef> Needs = new List<RewardDef>();

	public string TargetTrader;

	private string dialogue;
	public string Dialogue { get => Tr.T(dialogue); set => dialogue = value; }

	public List<string> TrackKeys = new List<string>();

	public Dictionary<string, string> TextByOutcome = new Dictionary<string, string>();

	public bool OwnSite
	{
		get
		{
			if (Kind == ObjectiveKind.ReachNear && !string.IsNullOrEmpty(SiteKey))
			{
				return SiteKey != "site";
			}
			return false;
		}
	}

	public string PlaceKey
	{
		get
		{
			if (!OwnSite)
			{
				return "t";
			}
			return SiteKey;
		}
	}
}
