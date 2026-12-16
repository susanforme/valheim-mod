using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;
using Valheim.UI;

namespace ImmersiveTrader;

internal sealed class BoardRootConfig : ScriptableObject, IRadialConfig
{
	private Player _player;

	private TraderDefinition _trader;

	private bool _goods;

	private Vector3 _origin;

	public string LocalizedName => _trader?.Name ?? Tr.T("Notice Board");

	public Sprite? Sprite => null;

	internal void Setup(Player player, TraderDefinition trader, bool goods = false, Vector3 origin = default(Vector3))
	{
		_player = player;
		_trader = trader;
		_goods = goods;
		_origin = origin;
	}

	public void InitRadialConfig(RadialBase radial)
	{
		TraderBoardRadial.SetControls(radial);
		if (_goods)
		{
			List<RadialMenuElement> list = (from cargo in TreasureRegistry.GetForTrader(_trader.Id)
				select TraderBoardRadial.CargoElement(cargo, () =>
				{
					QuestIssuing.TryBuyTreasure(_player, _trader, _origin, cargo.Id, 10);
					return true;
				})).ToList();
			list.Add(CancelElement(radial, "cargo"));
			radial.ConstructRadial(list);
			return;
		}
		int level = TraderReputation.GetLevel(_player, _trader.Id);
		List<RadialMenuElement> list2 = (from contract in TraderActivityRegistry.Activities
			where contract.TraderId == _trader.Id
			select TraderBoardRadial.ContractElement(_trader, contract, level, () =>
			{
				NativeContractBridge.TryIssue(_player, _trader, contract);
				return true;
			})).ToList();
		list2.Add(CancelElement(radial, "contract"));
		radial.ConstructRadial(list2);
	}

	private RadialMenuElement CancelElement(RadialBase radial, string kind)
	{
		return TraderBoardRadial.Element(Tr.F("Cancel active {0}", (kind == "cargo") ? "shipment" : "contract"), Tr.T("Recover a lost slot"), Tr.T("Select an active order even if its item was lost. No refund; the original purchase cooldown remains."), WheelIcons.Cross(), () =>
		{
			MultiplayerNetwork.RequestCancellationList(_player, kind, _trader.Id, (IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> jobs) =>
			{
				if (Hud.InRadial())
				{
					if (jobs.Count == 0)
					{
						_player.Message(MessageHud.MessageType.Center, Tr.F("{0}: You've nothing of that kind open with me.", _trader.Name));
					}
					else
					{
						CancellationListConfig cancellationListConfig = TraderBoardRadial.Create<CancellationListConfig>();
						cancellationListConfig.Setup(_player, jobs);
						radial.CanOpen = true;
						radial.Open(cancellationListConfig, this);
					}
				}
			});
			return true;
		}, closeAfter: false);
	}
}
