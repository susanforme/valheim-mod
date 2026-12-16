using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;
using Valheim.UI;

namespace ImmersiveTrader;

internal sealed class CancellationListConfig : ScriptableObject, IRadialConfig
{
	private Player _player;

	private IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> _jobs;

	public string LocalizedName => Tr.T("Cancel an order");

	public Sprite? Sprite => null;

	internal void Setup(Player player, IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> jobs)
	{
		_player = player;
		_jobs = jobs;
	}

	private static Sprite OrderIcon(MultiplayerIssuedLedger.ActiveJob job)
	{
		try
		{
			Sprite sprite = null;
			if (job.Kind == "contract")
			{
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == job.Subject);
				if (traderActivityDefinition != null)
				{
					sprite = ContractIconRegistry.ForSkill(traderActivityDefinition.RewardSkill);
				}
			}
			else
			{
				TreasureDefinition treasureDefinition = TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == job.Subject);
				if (treasureDefinition != null)
				{
					sprite = CargoPresentation.IconFor(treasureDefinition.Id, treasureDefinition.DisplayName);
				}
			}
			if (sprite != null)
			{
				return sprite;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Order icon: " + ex.Message);
		}
		return WheelIcons.Cross();
	}

	public void InitRadialConfig(RadialBase radial)
	{
		TraderBoardRadial.SetControls(radial);
		radial.ConstructRadial(_jobs.Select((MultiplayerIssuedLedger.ActiveJob job) =>
		{
			string title = ((!(job.Kind == "contract")) ? (TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == job.Subject)?.DisplayName ?? job.Subject) : (TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == job.Subject)?.Title ?? job.Subject));
			bool flag = MultiplayerNetwork.CarriedOrderTokens(_player).Contains(job.Token);
			return TraderBoardRadial.Element(flag ? title : Tr.F("{0} (not in your backpack)", title), flag ? Tr.T("Select to cancel") : Tr.T("Not in your backpack: lost? Select to cancel"), Tr.T("Opens a confirmation. Payment is not refunded; the original seven-day purchase cooldown continues."), OrderIcon(job), () =>
			{
				CancellationConfirmConfig cancellationConfirmConfig = TraderBoardRadial.Create<CancellationConfirmConfig>();
				cancellationConfirmConfig.Setup(_player, job, title);
				radial.CanOpen = true;
				radial.Open(cancellationConfirmConfig, this);
				return true;
			}, closeAfter: false);
		}).ToList());
	}
}
