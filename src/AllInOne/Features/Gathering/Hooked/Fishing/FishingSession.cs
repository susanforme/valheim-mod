using System;
using Hooked.UI;
using UnityEngine;

namespace Hooked.Fishing;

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
		if (HookedPlugin.minigameEnabled.Value != HookedPlugin.Toggle.Off && !(Player.m_localPlayer == null) && !(fishingFloat.GetOwner() != Player.m_localPlayer))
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

	public static void Ended(FishingFloat fishingFloat)
	{
		if (Active?.Float == fishingFloat)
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
		depthFactor = ((HookedPlugin.depthRewards.Value == HookedPlugin.Toggle.Off) ? 0f : Mathf.InverseLerp(HookedPlugin.shallowDepth.Value, Mathf.Max(HookedPlugin.shallowDepth.Value + 1f, HookedPlugin.fullDepth.Value), Depth));
		tierFactor = Mathf.InverseLerp(15f, 100f, fishProfile.Difficulty);
		rewardDifficulty = fishProfile.Difficulty;
		Lunker = RollLunker();
		float num = BeginnerAssist(skillFactor);
		baseDifficulty = Mathf.Max(15f, (fishProfile.Difficulty * preset.Difficulty + (Lunker ? HookedPlugin.lunkerDifficultyBonus.Value : 0f)) * Mathf.Lerp(1f, HookedPlugin.beginnerDifficultyScale.Value, num));
		float barHeight = (float)HookedPlugin.barHeightBase.Value + skillFactor * 10f * (float)HookedPlugin.barHeightPerLevel.Value + num * HookedPlugin.beginnerBarBonus.Value + tackle.BarBonus + preset.BarBonus;
		bool num2 = Lunker && HookedPlugin.lunkerTreasure.Value == HookedPlugin.Toggle.On && HookedPlugin.treasureEnabled.Value == HookedPlugin.Toggle.On;
		float bonus = (tackle.TreasureHunter ? (HookedPlugin.treasureChance.Value / 3f) : 0f) + depthFactor * HookedPlugin.depthTreasureBonus.Value + tierFactor * HookedPlugin.treasureTierBonus.Value;
		bool treasure = num2 || Treasure.Roll(skillFactor, bonus);
		Bar = new BobberBar(baseDifficulty, fishProfile.Motion, barHeight, treasure, StartingProgress(player))
		{
			Gravity = HookedPlugin.barGravity.Value,
			InBarGravityScale = HookedPlugin.inBarGravityScale.Value * ((tackle.ClingStrength > 0f) ? 0.5f : 1f),
			Cling = tackle.ClingStrength,
			Bounce = tackle.BounceScale,
			FillRate = HookedPlugin.fillRate.Value * Mathf.Lerp(1f, HookedPlugin.skillFillBonus.Value, skillFactor) * preset.Fill,
			DrainRate = HookedPlugin.drainRate.Value * Mathf.Lerp(1f, HookedPlugin.beginnerDrainScale.Value, num) * tackle.DrainScale * preset.Drain,
			TreasureFillRate = HookedPlugin.treasureFillRate.Value,
			TreasureDrainRate = HookedPlugin.treasureDrainRate.Value,
			TreasureProtectsFish = tackle.TreasureHunter,
			WanderScale = (Lunker ? HookedPlugin.lunkerWanderScale.Value : 1f)
		};
	}

	private static float StartingProgress(Player player)
	{
		if (player.m_customData.ContainsKey(FirstCatchKey))
		{
			return HookedPlugin.startingProgress.Value;
		}
		return Mathf.Min(HookedPlugin.firstCatchProgress.Value, HookedPlugin.startingProgress.Value);
	}

	private bool RollLunker()
	{
		if (HookedPlugin.lunkers.Value == HookedPlugin.Toggle.Off)
		{
			return false;
		}
		float num = HookedPlugin.lunkerChance.Value + skillFactor * HookedPlugin.lunkerSkillBonus.Value + depthFactor * HookedPlugin.depthLunkerBonus.Value + tierFactor * HookedPlugin.lunkerTierBonus.Value;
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
			HookedPlugin.HookedLogger.LogError($"Fight blew up, dropping it: {arg}");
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
		player.UseStamina(num * HookedPlugin.staminaScale.Value * fixedDeltaTime);
		bool flag = Reeling(player);
		if (flag)
		{
			float num2 = Float.m_pullStaminaUse + Fish.GetStaminaUse() * (float)startQuality;
			player.UseStamina(Mathf.Lerp(num2, num2 * Float.m_pullStaminaUseMaxSkillMultiplier, skillFactor) * HookedPlugin.reelStaminaScale.Value * fixedDeltaTime);
		}
		if (!player.HaveStamina())
		{
			Release("$msg_fishing_lost");
			return;
		}
		Bar.Difficulty = Mathf.Clamp(baseDifficulty + (Fish.IsEscaping() ? (HookedPlugin.escapeDifficultyBonus.Value * preset.Escape) : 0f), 15f, 100f);
		Bar.Update(flag, fixedDeltaTime);
		float b = Mathf.Max(HookedPlugin.minLineLength.Value, Float.m_maxDistance - Float.m_breakDistance);
		float num3 = Mathf.Min(startLineLength, b);
		float t = Mathf.InverseLerp(HookedPlugin.reelInFrom.Value, 1f, Bar.Progress);
		float num4 = Mathf.Lerp(num3, Mathf.Min(HookedPlugin.minLineLength.Value, num3), t);
		if (num4 > Float.m_lineLength || !Fish.IsOutOfWater())
		{
			Float.m_lineLength = num4;
		}
		float magnitude = (rodTop.position - Float.transform.position).magnitude;
		Float.m_rodLine.SetSlack((1f - Utils.LerpStep(Float.m_lineLength / 2f, Float.m_lineLength, magnitude)) * Float.m_maxLineSlack);
		if (HookedPlugin.lineBreaks.Value == HookedPlugin.Toggle.On && magnitude > Float.m_maxDistance)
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
		if (HookedPlugin.qualityFromSize.Value == HookedPlugin.Toggle.On)
		{
			num -= Bar.SizeLossSteps / Mathf.Max(1, HookedPlugin.qualityLossSteps.Value);
		}
		if (Bar.Perfect && HookedPlugin.perfectUpgradesQuality.Value == HookedPlugin.Toggle.On)
		{
			num++;
		}
		if (Lunker)
		{
			num += HookedPlugin.lunkerQualityBonus.Value;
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
			string text2 = Treasure.Award(player, Biome, Lunker ? HookedPlugin.lunkerTreasureRolls.Value : 0);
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
		player.RaiseSkill(Skills.SkillType.Fishing, Experience(num) * HookedPlugin.skillGainScale.Value);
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
		if (HookedPlugin.sizeFromSkill.Value == HookedPlugin.Toggle.Off || UnityEngine.Random.value >= skillFactor + depthFactor * HookedPlugin.depthSizeBonus.Value)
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
			num *= HookedPlugin.lunkerSkillScale.Value;
		}
		return num * Mathf.Lerp(1f, 1f + HookedPlugin.depthSkillBonus.Value, depthFactor);
	}

	private void RaiseSkillForLoss()
	{
		float num = HookedPlugin.skillGainOnLoss.Value * Bar.PeakProgress;
		if (num > 0f)
		{
			player.RaiseSkill(Skills.SkillType.Fishing, Experience(startQuality) * num * HookedPlugin.skillGainScale.Value);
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
		if (HookedPlugin.beginnerAssist.Value == HookedPlugin.Toggle.Off || HookedPlugin.beginnerSkillLevel.Value <= 0f)
		{
			return 0f;
		}
		return 1f - Mathf.Clamp01(skillFactor * 100f / HookedPlugin.beginnerSkillLevel.Value);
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
