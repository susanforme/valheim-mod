using UnityEngine;

namespace AllInOne.Angling;

public class BobberBar
{
	public const float TrackHeight = 568f;

	public const float FishTrackHeight = 548f;

	public const float MinDifficulty = 15f;

	public const float MaxDifficulty = 100f;

	private const float StepSeconds = 1f / 60f;

	private const float SizeReductionSeconds = 0.8f;

	public float Difficulty;

	public float Gravity = 0.25f;

	public float InBarGravityScale = 0.6f;

	public float FillRate = 0.002f;

	public float DrainRate = 0.003f;

	public float TreasureFillRate = 0.0135f;

	public float TreasureDrainRate = 0.01f;

	public bool TreasureProtectsFish;

	public float WanderScale = 1f;

	public float Cling;

	public float Bounce = 1f;

	public readonly FishMotion Motion;

	public readonly float BarHeight;

	public readonly bool HasTreasure;

	private float fishSpeed;

	private float fishTarget;

	private float floaterSinker;

	private float barSpeed;

	private float treasureTimer;

	private float sizeTimer = 0.8f;

	private float accumulator;

	private bool fishHasBeenInBar;

	public float FishPosition { get; private set; } = 508f;

	public float BarPosition { get; private set; }

	public float Progress { get; private set; }

	public float PeakProgress { get; private set; }

	public float TreasurePosition { get; private set; }

	public float TreasureProgress { get; private set; }

	public float TreasureScale { get; private set; }

	public bool TreasureCaught { get; private set; }

	public bool TreasureVisible => TreasureScale > 0f;

	public bool TreasureInBar { get; private set; }

	public bool FishInBar { get; private set; }

	public bool Reeling { get; private set; }

	public bool Perfect { get; private set; } = true;

	public BarResult Result { get; private set; }

	public int SizeLossSteps { get; private set; }

	public BobberBar(float difficulty, FishMotion motion, float barHeight, bool treasure, float startProgress)
	{
		Difficulty = Mathf.Clamp(difficulty, 15f, 100f);
		Motion = motion;
		BarHeight = Mathf.Clamp(barHeight, 16f, 568f);
		HasTreasure = treasure;
		BarPosition = 568f - BarHeight;
		Progress = Mathf.Clamp01(startProgress);
		fishTarget = (100f - Difficulty) / 100f * 548f;
		treasureTimer = Random.Range(1f, 3f);
	}

	public void Update(bool reeling, float deltaTime)
	{
		if (Result != BarResult.Running)
		{
			return;
		}
		accumulator += Mathf.Min(deltaTime, 0.25f);
		while (accumulator >= 1f / 60f)
		{
			accumulator -= 1f / 60f;
			MoveFish();
			MoveBar(reeling);
			MoveTreasure();
			Score();
			if (Result != BarResult.Running)
			{
				break;
			}
		}
	}

	private void MoveFish()
	{
		if (Chance(Difficulty * ((Motion == FishMotion.Smooth) ? 20f : 1f) / 4000f * WanderScale) && (Motion != FishMotion.Smooth || fishTarget < 0f))
		{
			float num = 548f - FishPosition;
			float num2 = Mathf.Min(99f, Difficulty + (float)Random.Range(10, 45)) / 100f;
			fishTarget = FishPosition + (float)Random.Range(-(int)FishPosition, (int)num) * num2;
		}
		floaterSinker = Motion switch
		{
			FishMotion.Floater => Mathf.Max(floaterSinker - 0.01f, -1.5f),
			FishMotion.Sinker => Mathf.Min(floaterSinker + 0.01f, 1.5f),
			_ => floaterSinker,
		};
		if (Mathf.Abs(FishPosition - fishTarget) > 3f && fishTarget >= 0f)
		{
			float num3 = (fishTarget - FishPosition) / ((float)Random.Range(10, 30) + (100f - Mathf.Min(100f, Difficulty)));
			fishSpeed += (num3 - fishSpeed) / 5f;
		}
		else if (Motion != FishMotion.Smooth && Chance(Difficulty / 2000f * WanderScale))
		{
			fishTarget = FishPosition + (float)(Chance(0.5f) ? Random.Range(-100, -51) : Random.Range(50, 101));
		}
		else
		{
			fishTarget = -1f;
		}
		if (Motion == FishMotion.Dart && Chance(Difficulty / 1000f * WanderScale))
		{
			int num4 = (int)Difficulty * 2;
			fishTarget = FishPosition + (float)(Chance(0.5f) ? Random.Range(-100 - num4, -51) : Random.Range(50, 101 + num4));
		}
		fishTarget = Mathf.Clamp(fishTarget, -1f, 548f);
		FishPosition = Mathf.Clamp(FishPosition + fishSpeed + floaterSinker, 0f, 532f);
	}

	private void MoveBar(bool reeling)
	{
		Reeling = reeling;
		FishInBar = FishPosition + 12f <= BarPosition - 32f + BarHeight && FishPosition - 16f >= BarPosition - 32f;
		if (FishPosition >= 548f - BarHeight && BarPosition >= 568f - BarHeight - 4f)
		{
			FishInBar = true;
		}
		float num = (reeling ? (0f - Gravity) : Gravity);
		if (reeling && (BarPosition <= 0f || BarPosition >= 568f - BarHeight))
		{
			barSpeed = 0f;
		}
		if (FishInBar)
		{
			num *= InBarGravityScale;
			if (Cling > 0f)
			{
				barSpeed += ((FishPosition + 16f < BarPosition + BarHeight / 2f) ? (0f - Cling) : Cling);
			}
		}
		barSpeed += num;
		BarPosition += barSpeed;
		if (BarPosition + BarHeight > 568f)
		{
			BarPosition = 568f - BarHeight;
			barSpeed = (0f - barSpeed) * 2f / 3f * Bounce;
		}
		else if (BarPosition < 0f)
		{
			BarPosition = 0f;
			barSpeed = (0f - barSpeed) * 2f / 3f;
		}
	}

	private void MoveTreasure()
	{
		if (!HasTreasure)
		{
			return;
		}
		float num = treasureTimer;
		treasureTimer -= 1f / 60f;
		if (treasureTimer > 0f)
		{
			return;
		}
		if (TreasureScale < 1f && !TreasureCaught)
		{
			if (num > 0f)
			{
				bool num2 = BarPosition > 284f;
				float a = (num2 ? 8f : Mathf.Min(528f, BarPosition + BarHeight));
				float b = (num2 ? (BarPosition - 20f) : 500f);
				TreasurePosition = Random.Range(Mathf.Min(a, b), Mathf.Max(a, b));
			}
			TreasureScale = Mathf.Min(1f, TreasureScale + 0.1f);
		}
		TreasureInBar = TreasurePosition + 12f <= BarPosition - 32f + BarHeight && TreasurePosition - 16f >= BarPosition - 32f;
		if (TreasureInBar && !TreasureCaught)
		{
			TreasureProgress += TreasureFillRate;
			if (TreasureProgress >= 1f)
			{
				TreasureProgress = 1f;
				TreasureCaught = true;
			}
		}
		else if (TreasureCaught)
		{
			TreasureScale = Mathf.Max(0f, TreasureScale - 0.1f);
		}
		else
		{
			TreasureProgress = Mathf.Max(0f, TreasureProgress - TreasureDrainRate);
		}
	}

	private void Score()
	{
		if (FishInBar)
		{
			Progress += FillRate;
			fishHasBeenInBar = true;
		}
		else if (!TreasureProtectsFish || !TreasureInBar || TreasureCaught)
		{
			if (fishHasBeenInBar)
			{
				Perfect = false;
			}
			sizeTimer -= 1f / 60f;
			if (sizeTimer <= 0f)
			{
				sizeTimer = 0.8f;
				int sizeLossSteps = SizeLossSteps + 1;
				SizeLossSteps = sizeLossSteps;
			}
			Progress -= DrainRate;
		}
		Progress = Mathf.Clamp01(Progress);
		PeakProgress = Mathf.Max(PeakProgress, Progress);
		float progress = Progress;
		BarResult result = ((progress <= 0f) ? BarResult.Lost : ((progress >= 1f) ? BarResult.Caught : Result));
		Result = result;
	}

	private static bool Chance(float probability)
	{
		return Random.value < probability;
	}
}
