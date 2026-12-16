using System.Collections.Generic;
using UnityEngine;
using Valheim.UI;

namespace ImmersiveTrader;

internal sealed class CancellationConfirmConfig : ScriptableObject, IRadialConfig
{
	private Player _player;

	private MultiplayerIssuedLedger.ActiveJob _job;

	private string _title = string.Empty;

	public string LocalizedName => Tr.F("Cancel {0}?", _title);

	public Sprite? Sprite => null;

	internal void Setup(Player player, MultiplayerIssuedLedger.ActiveJob job, string title)
	{
		_player = player;
		_job = job;
		_title = title;
	}

	public void InitRadialConfig(RadialBase radial)
	{
		TraderBoardRadial.SetControls(radial);
		radial.ConstructRadial(new List<RadialMenuElement>
		{
			TraderBoardRadial.Element(Tr.T("Confirm cancellation"), _title, Tr.F("Frees one active slot. No refund. The original {0}-day cooldown remains. A lost item found later cannot earn a reward.", ActivitySettings.PurchaseDays(_job.Kind)), WheelIcons.Tick(), () =>
			{
				MultiplayerNetwork.RequestCancellation(_player, _job);
				return true;
			}, closeAfter: true),
			TraderBoardRadial.Element(Tr.T("Keep order"), _title, Tr.T("Leave the order active."), WheelIcons.Keep(), () => true, closeAfter: true)
		});
	}
}
