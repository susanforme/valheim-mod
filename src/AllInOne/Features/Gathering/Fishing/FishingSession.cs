using System;
using AllInOne.Angling.UI;
using UnityEngine;

namespace AllInOne.Angling;

public class FishingSession
{
	public readonly FishingFloat Float;

	public readonly Fish Fish;

	public readonly BobberBar Bar;

	public readonly Sprite? Icon;

	public readonly float SkillLevel;

	public readonly bool Lunker;

	public readonly Heightmap.Biome Biome;

	public readonly float Depth;

	private readonly Player player;

	private readonly ItemDrop? drop;

	private readonly Tackle tackle;

	private readonly DifficultyTuning preset;

	private readonly string fishPrefab;

	private readonly float baseDifficulty;

	private readonly float rewardDifficulty;

	private readonly float skillFactor;

	private readonly float depthFactor;

	private readonly float tierFactor;

	private readonly float startLineLength;

	private readonly int startQuality;

	private Transform? rodTop;

	private bool finished;

	private bool won;

	private const string FirstCatchKey = AllInOne.SaveKeys.FirstCatch;

	public static FishingSession? Active { get; private set; }

	public static void Start(FishingFloat fishingFloat, Fish fish)
	{
		if (FishingModule.minigameEnabled.Value != FishingModule.Toggle.Off && !(Player.m_localPlayer == null) && !(fishingFloat.GetOwner() != Player.m_localPlayer))
		{
			Active?.End();
			Active = new FishingSession(fishingFloat, fish, Player.m_localPlayer);
			BobberBarView.Show(Active);
			if (Active.Lunker)
			{
				fishingFloat.Message("$hooked_lunker_hooked", prioritized: true);
			}
		}
	}

	internal static void Reset() => Active?.End();

	public static void Ended(FishingFloat fishingFloat)
	{
		if (Active != null && Active.Float == fishingFloat)
		{
			Active.End();
		}
	}

	public bool Owns(FishingFloat fishingFloat)
	{
		return Float == fishingFloat;
	}

	private FishingSession(FishingFloat fishingFloat, Fish fish, Player player)
	{
		Float = fishingFloat;
		Fish = fish;
		this.player = player;
		fishPrefab = Utils.GetPrefabName(fish.gameObject);
		drop = fish.GetComponent<ItemDrop>();
		Icon = ((drop == null) ? null : drop.m_itemData.GetIcon());
		startQuality = ((drop == null) ? 1 : Mathf.Max(1, drop.m_itemData.m_quality));
		startLineLength = fishingFloat.m_lineLength;
		FishProfile fishProfile = FishTuning.For(fish);
		preset = Presets.Current;
		skillFactor = player.GetSkillFactor(Skills.SkillType.Fishing);
		SkillLevel = skillFactor * 100f;
		tackle = BaitTackle.For(fishingFloat.GetBait());
		Vector3 position = fishingFloat.transform.position;
		Biome = Waters.Biome(position);
		Depth = Waters.Depth(position);
		depthFactor = ((FishingModule.depthRewards.Value == FishingModule.Toggle.Off) ? 0f : Mathf.InverseLerp(FishingModule.shallowDepth.Value, Mathf.Max(FishingModule.shallowDepth.Value + 1f, FishingModule.fullDepth.Value), Depth));
		tierFactor = Mathf.InverseLerp(15f, 100f, fishProfile.Difficulty);
		rewardDifficulty = fishProfile.Difficulty;
		Lunker = RollLunker();
		float num = BeginnerAssist(skillFactor);
		baseDifficulty = Mathf.Max(15f, (fishProfile.Difficulty * preset.Difficulty + (Lunker ? FishingModule.lunkerDifficultyBonus.Value : 0f)) * Mathf.Lerp(1f, FishingModule.beginnerDifficultyScale.Value, num));
		float barHeight = (float)FishingModule.barHeightBase.Value + skillFactor * 10f * (float)FishingModule.barHeightPerLevel.Value + num * FishingModule.beginnerBarBonus.Value + tackle.BarBonus + preset.BarBonus;
		bool num2 = Lunker && FishingModule.lunkerTreasure.Value == FishingModule.Toggle.On && FishingModule.treasureEnabled.Value == FishingModule.Toggle.On;
		float bonus = (tackle.TreasureHunter ? (FishingModule.treasureChance.Value / 3f) : 0f) + depthFactor * FishingModule.depthTreasureBonus.Value + tierFactor * FishingModule.treasureTierBonus.Value;
		bool treasure = num2 || Treasure.Roll(skillFactor, bonus);
		Bar = new BobberBar(baseDifficulty, fishProfile.Motion, barHeight, treasure, StartingProgress(player))
		{
			Gravity = FishingModule.barGravity.Value,
			InBarGravityScale = FishingModule.inBarGravityScale.Value * ((tackle.ClingStrength > 0f) ? 0.5f : 1f),
			Cling = tackle.ClingStrength,
			Bounce = tackle.BounceScale,
			FillRate = FishingModule.fillRate.Value * Mathf.Lerp(1f, FishingModule.skillFillBonus.Value, skillFactor) * preset.Fill,
			DrainRate = FishingModule.drainRate.Value * Mathf.Lerp(1f, FishingModule.beginnerDrainScale.Value, num) * tackle.DrainScale * preset.Drain,
			TreasureFillRate = FishingModule.treasureFillRate.Value,
			TreasureDrainRate = FishingModule.treasureDrainRate.Value,
			TreasureProtectsFish = tackle.TreasureHunter,
			WanderScale = (Lunker ? FishingModule.lunkerWanderScale.Value : 1f)
		};
	}

	private static float StartingProgress(Player player)
	{
		if (player.m_customData.ContainsKey(FirstCatchKey))
		{
			return FishingModule.startingProgress.Value;
		}
		return Mathf.Min(FishingModule.firstCatchProgress.Value, FishingModule.startingProgress.Value);
	}

	private bool RollLunker()
	{
		if (FishingModule.lunkers.Value == FishingModule.Toggle.Off)
		{
			return false;
		}
		float num = FishingModule.lunkerChance.Value + skillFactor * FishingModule.lunkerSkillBonus.Value + depthFactor * FishingModule.depthLunkerBonus.Value + tierFactor * FishingModule.lunkerTierBonus.Value;
		return UnityEngine.Random.value < num;
	}

	public void PhysicsStep()
	{
		try
		{
			Step();
		}
		catch (Exception arg)
		{
			FishingModule.Log.LogError($"Fight blew up, dropping it: {arg}");
			Release("");
		}
	}

	private void Step()
	{
		float fixedDeltaTime = Time.fixedDeltaTime;
		if (player != null && rodTop == null)
		{
			rodTop = Float.GetRodTop(player);
		}
		if (player == null || rodTop == null || Fish == null)
		{
			Release("");
			return;
		}
		if (player.InAttack() || player.IsDrawingBow() || player.IsDead())
		{
			Float.ReturnBait();
			Release("");
			return;
		}
		float num = Mathf.Lerp(Float.m_hookedStaminaPerSec, Float.m_hookedStaminaPerSecMaxSkill, skillFactor);
		player.UseStamina(num * FishingModule.staminaScale.Value * fixedDeltaTime);
		bool flag = Reeling(player);
		if (flag)
		{
			float num2 = Float.m_pullStaminaUse + Fish.GetStaminaUse() * (float)startQuality;
			player.UseStamina(Mathf.Lerp(num2, num2 * Float.m_pullStaminaUseMaxSkillMultiplier, skillFactor) * FishingModule.reelStaminaScale.Value * fixedDeltaTime);
		}
		if (!player.HaveStamina())
		{
			Release("$msg_fishing_lost");
			return;
		}
		Bar.Difficulty = Mathf.Clamp(baseDifficulty + (Fish.IsEscaping() ? (FishingModule.escapeDifficultyBonus.Value * preset.Escape) : 0f), 15f, 100f);
		Bar.Update(flag, fixedDeltaTime);
		float b = Mathf.Max(FishingModule.minLineLength.Value, Float.m_maxDistance - Float.m_breakDistance);
		float num3 = Mathf.Min(startLineLength, b);
		float t = Mathf.InverseLerp(FishingModule.reelInFrom.Value, 1f, Bar.Progress);
		float num4 = Mathf.Lerp(num3, Mathf.Min(FishingModule.minLineLength.Value, num3), t);
		if (num4 > Float.m_lineLength || !Fish.IsOutOfWater())
		{
			Float.m_lineLength = num4;
		}
		float magnitude = (rodTop.position - Float.transform.position).magnitude;
		Float.m_rodLine.SetSlack((1f - Utils.LerpStep(Float.m_lineLength / 2f, Float.m_lineLength, magnitude)) * Float.m_maxLineSlack);
		if (FishingModule.lineBreaks.Value == FishingModule.Toggle.On && magnitude > Float.m_maxDistance)
		{
			Float.m_lineBreakEffect.Create(Float.transform.position, Quaternion.identity);
			Release("$msg_fishing_linebroke");
			return;
		}
		Utils.Pull(Float.m_body, Fish.transform.position, 0.5f, Float.m_moveForce, 0.5f, 0.3f);
		Utils.Pull(Float.m_body, rodTop.position, Float.m_lineLength, Float.m_moveForce, 1f, 0.3f);
		switch (Bar.Result)
		{
		case BarResult.Caught:
			Win();
			break;
		case BarResult.Lost:
			Release("$msg_fishing_lost");
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case BarResult.Running:
			break;
		}
	}

	private void Win()
	{
		won = true;
		int num = startQuality + SizeBonus();
		if (FishingModule.qualityFromSize.Value == FishingModule.Toggle.On)
		{
			num -= Bar.SizeLossSteps / Mathf.Max(1, FishingModule.qualityLossSteps.Value);
		}
		if (Bar.Perfect && FishingModule.perfectUpgradesQuality.Value == FishingModule.Toggle.On)
		{
			num++;
		}
		if (Lunker)
		{
			num += FishingModule.lunkerQualityBonus.Value;
		}
		num += tackle.QualityBonus;
		num = ((drop == null) ? num : Mathf.Clamp(num, 1, Mathf.Max(1, drop.m_itemData.m_shared.m_maxQuality)));
		if (drop != null)
		{
			drop.SetQuality(num);
			drop.Save();
		}
		string text = FishingFloat.Catch(Fish, player);
		BeachIfNoRoom();
		if (SecondFish(num))
		{
			text += " x2";
		}
		if (Bar.TreasureCaught)
		{
			string text2 = Treasure.Award(player, Biome, Lunker ? FishingModule.lunkerTreasureRolls.Value : 0);
			if (text2 != null && text2.Length > 0)
			{
				text = text + " & " + text2;
			}
		}
		if (Bar.Perfect)
		{
			text = "$hooked_perfect " + text;
		}
		if (Lunker)
		{
			text = "$hooked_lunker " + text;
		}
		player.m_customData[FirstCatchKey] = "1";
		player.RaiseSkill(Skills.SkillType.Fishing, Experience(num) * FishingModule.skillGainScale.Value);
		FreshCatch.Apply(player, Icon, Bar.Perfect, Lunker);
		Release(text);
	}

	private bool SecondFish(int quality)
	{
		if (Lunker || tackle.DoubleChance <= 0f || UnityEngine.Random.value >= tackle.DoubleChance)
		{
			return false;
		}
		if (player.GetInventory().AddItem(fishPrefab, 1, quality, 0, player.GetPlayerID(), player.GetPlayerName(), cheated: false) != null)
		{
			return true;
		}
		if (!(ZNetScene.instance == null))
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(fishPrefab);
			if ((object)prefab != null)
			{
				Loot.Give(player, prefab, 1);
				return true;
			}
		}
		return false;
	}

	private void BeachIfNoRoom()
	{
		if (!(Fish == null) && !(Fish.m_nview == null) && Fish.m_nview.IsValid())
		{
			Vector3 position = Loot.DropSpot(player);
			Fish.transform.position = position;
			Fish.m_body.position = position;
			Fish.m_body.linearVelocity = Vector3.zero;
		}
	}

	private int SizeBonus()
	{
		if (FishingModule.sizeFromSkill.Value == FishingModule.Toggle.Off || UnityEngine.Random.value >= skillFactor + depthFactor * FishingModule.depthSizeBonus.Value)
		{
			return 0;
		}
		if (!(UnityEngine.Random.value < 0.4f))
		{
			return 1;
		}
		return 2;
	}

	private float Experience(int quality)
	{
		float num = Mathf.Max(1f, (float)quality * 3f + rewardDifficulty / 3f);
		if (Bar.TreasureCaught)
		{
			num += num * 1.2f;
		}
		if (Bar.Perfect)
		{
			num += num * 1.4f;
		}
		if (Lunker)
		{
			num *= FishingModule.lunkerSkillScale.Value;
		}
		return num * Mathf.Lerp(1f, 1f + FishingModule.depthSkillBonus.Value, depthFactor);
	}

	private void RaiseSkillForLoss()
	{
		float num = FishingModule.skillGainOnLoss.Value * Bar.PeakProgress;
		if (num > 0f)
		{
			player.RaiseSkill(Skills.SkillType.Fishing, Experience(startQuality) * num * FishingModule.skillGainScale.Value);
		}
	}

	private void Release(string message)
	{
		if (finished)
		{
			return;
		}
		finished = true;
		try
		{
			if (!won)
			{
				RaiseSkillForLoss();
			}
			if (message.Length > 0)
			{
				Float.Message(message, prioritized: true);
			}
			Float.SetCatch(null);
			if (Fish != null)
			{
				Fish.OnHooked(null);
			}
			Float.m_nview.Destroy();
		}
		finally
		{
			End();
		}
	}

	private void End()
	{
		if (Active == this)
		{
			Active = null;
		}
		BobberBarView.Finish(Bar.Result, Bar.Perfect);
	}

	private static float BeginnerAssist(float skillFactor)
	{
		if (FishingModule.beginnerAssist.Value == FishingModule.Toggle.Off || FishingModule.beginnerSkillLevel.Value <= 0f)
		{
			return 0f;
		}
		return 1f - Mathf.Clamp01(skillFactor * 100f / FishingModule.beginnerSkillLevel.Value);
	}

	private static bool Reeling(Player player)
	{
		if (player.TakeInput())
		{
			if (!ZInput.GetButton("Block"))
			{
				return ZInput.GetButton("JoyBlock");
			}
			return true;
		}
		return false;
	}
}
