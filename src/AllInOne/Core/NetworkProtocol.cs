namespace AllInOne;

internal static class NetworkProtocol
{
	internal const string PlayerRefresh = "AllInOne.Player.Refresh.v1";
	internal const string PlayerPresent = "AllInOne.Player.Present.v1";
	internal const string RescueIntent = "AllInOne.Rescue.Intent.v3";
	internal const string RescueState = "AllInOne.Rescue.State.v2";
	internal enum RescueAction : byte { Sync, Fall, Hold, Stop, Hurry, Release, Call, Died }
	internal enum RescuePhase : byte { Clear, Down, Revived, Dead, Wounded, Call }
	internal const string BaseStock = "AllInOne.Logistics.BaseStock.v3";
	internal const string CraftIntent = "AllInOne.Crafting.Intent.v2";
	internal const string CraftReply = "AllInOne.Crafting.Permit.v2";
	internal const string Breeding = "AllInOne.Skills.Breeding";
	internal const string Taming = "AllInOne.Skills.Taming";
	internal const string HandFeed = "AllInOne.Skills.HandFeed";
	internal const string FeedReply = "AllInOne.Skills.FeedReply";
	internal const string StarLevel = "AllInOne.Skills.StarLevel";
	internal const string Honey = "AllInOne.Skills.Honey";
	internal const string ShipChange = "AllInOne.Ship.Change";
	internal const string BoatDismantle = "AllInOne.Sailing.Dismantle";
	internal const string LineDispatch = "AllInOne.Production.Dispatch";
	internal const string LinePrepare = "AllInOne.Production.Prepare";
	internal const string LineEdit = "AllInOne.Production.GraphRequest.v2";
	internal const string LineState = "AllInOne.Production.GraphReply.v2";
	internal const string ManualOre = "AllInOne.Production.ManualOre.v2";
	internal const string StationRequest = "AllInOne.Production.Request.v2";
	internal const string StationApply = "AllInOne.Production.Apply.v2";
	internal const string StationDenied = "AllInOne.Production.Denied";
	internal const string GroundRules = "AllInOne.Logistics.GroundRules";
	internal const string GroundPause = "AllInOne.Logistics.GroundPause";
	internal const string Sailing = "AllInOne.Sailing";
	// Instance-only seats cannot use a prefab's child index.
	internal const int RaftRowingSeat = -2;
	internal const string Logistics = "AllInOne.Logistics.Transfer.v2";
	internal const string Wardrobe = "AllInOne.Wardrobe";
	internal const string ShipMapRequest = "AllInOne.Ship.MapRequest";
	internal const string ShipMapResponse = "AllInOne.Ship.MapResponse";
	internal const string ShipMapSubmit = "AllInOne.Ship.MapSubmit";
	internal const string MoveFurniture = "AllInOne.Building.MoveFurniture";
	internal const string PantryFeed = "AllInOne.Pantry.Feed";
	internal const string SignRequest = "AllInOne.Signs.Request";
	internal const string SignReply = "AllInOne.Signs.Reply";
	internal const string TorchIntent = "AllInOne.Torch.Intent.v2";
	internal const string TorchPermit = "AllInOne.Torch.Permit.v2";
	internal const string TorchCommit = "AllInOne.Torch.Commit.v2";
	internal const string TorchResult = "AllInOne.Torch.Result.v2";
	internal enum TorchAction : byte { Commit, Query, Acknowledge }
	internal const string TerrainIntent = "AllInOne.Terrain.Intent";
	internal const string TerrainPermit = "AllInOne.Terrain.Permit";
	internal const string TerrainApply = "AllInOne.Terrain.Apply";
	internal const string TameList = "AllInOne.Tame.List";
	internal const string TameRequest = "AllInOne.Tame.Request";
	internal const string TameReply = "AllInOne.Tame.Reply";
	internal const string VehicleName = "AllInOne.Compass.VehicleName";
	internal const string StackSort = "AllInOne.Stack.Sort";
	internal const string ReclaimAdmin = "AllInOne.Reclaim.Admin";
	internal const string TransportAdmin = "AllInOne.Transport.Admin";
	internal const string DraftDenied = "TransportAdmin.Only_server_administrators_can_submit_settings";
	internal const string DraftOutdated = "TransportAdmin.Server_rules_changed_Export_again";
	internal const string DraftAccepted = "TransportAdmin.Server_accepted_settings";
	internal const string CartAdmin = "AllInOne.Carts.Admin";
	internal const string BoatAdmin = "AllInOne.Boats.Admin";
	internal const string VehicleTransfer = "AllInOne.Vehicles.Transfer";
	internal const string TransportRequest = "AllInOne.Transport.Request";
	internal const string TransportReply = "AllInOne.Transport.Reply";
	internal const string FloraRemove = "AllInOne.Flora.Remove";
	internal const string FloraHarvest = "AllInOne.Flora.Harvest";
	internal const string FloraResources = "AllInOne.Flora.Resources";
	internal const string HarvestConfirmed = "AllInOne.Planting.HarvestConfirmed";
	internal const string BatchGrantRequest = "AllInOne.Crafting.Request";
	internal const string BatchGrantReply = "AllInOne.Crafting.Reply";
	internal const string PortalListRequest = "AllInOne.PortalList.Request";
	internal const string PortalListReply = "AllInOne.PortalList.Reply";
	internal const string PlayerLatency = "AllInOne.Network.PlayerLatency";
	internal const string HarvestDelivery = "AllInOne.Planting.Delivery";
	internal const string PublicPositions = "AllInOne.Network.PublicPositions";
	internal const string MapShare = "AllInOne.MapShare";
	internal const string PortalRequest = "AllInOne.PortalMap.Request";
	internal const string PortalReply = "AllInOne.PortalMap.Reply";

	// Little-endian "AIO2". Every custom RPC starts with this protocol marker.
	private const int Header = 0x324F4941;

	internal static ZPackage CreatePacket()
	{
		var packet = new ZPackage();
		packet.Write(Header);
		return packet;
	}

	internal static bool TryReadHeader(ZPackage packet) =>
		packet != null && packet.Size() - packet.GetPos() >= sizeof(int) && packet.ReadInt() == Header;

	// DirtyHoe
	internal const string HoeIntent = "AllInOne.DirtyHoe.Intent";
	internal const string HoeReply = "AllInOne.DirtyHoe.Reply";
	internal const string HoePondProtected = "MDH_PondProtected";
	internal const int HoeRadiusMagic = 1213154628;

	// MorePrefabs
	internal const string PrefabIntent = "AllInOne.Prefab.Intent";
	internal const string PrefabPermit = "AllInOne.Prefab.Permit";
	internal const string PrefabRemoval = "AllInOne.Prefab.Removal";
	internal const string PrefabOwner = "AllInOne.Prefab.Owner";

	// Planning. AreaPaste alone carries the radial, upper and lower bounds before the prefab count.
	internal const int BlueprintExtentBytes = 3 * sizeof(float);
	internal const string PlanRequest = "AllInOne.Planning.Request";
	internal const string PlanReply = "AllInOne.Planning.Reply";
	internal const string PlanProof = "AllInOne.Planning.Proof";
	internal const string PlanList = "AllInOne.Planning.List";
	internal const string PlanUpload = "AllInOne.Planning.Upload";
	internal const string PlanRemove = "AllInOne.Planning.Remove";

	// Encyclopedia
	internal const string EncyclopediaBlacklist = "AllInOne.Encyclopedia.Blacklist";
	internal const string EncyclopediaRequest = "AllInOne.Encyclopedia.Request";
	internal const string EncyclopediaReply = "AllInOne.Encyclopedia.Reply";

	// LittleUI
	internal const string LittleItemLink = "AllInOne.LittleUI.ItemLink";
	internal const string LittleAction = "AllInOne.LittleUI.Action";
	internal const string LittleReply = "AllInOne.LittleUI.Reply";
	internal const string LittleRename = "AllInOne.LittleUI.Rename";

	// MultiUser
	internal const string ChestHandoff = "AllInOne.Chest.Handoff";
	internal const string ChestHandoffReply = "AllInOne.Chest.HandoffReply";
	internal const byte SelectionTag = 0xff;
	internal const int SelectionLimit = 256;
	internal const string ChestTransfer = "AllInOne.Chest.Transfer";
	// Optional byte after a negative reply. Escrow and successful replies are unchanged.
	internal enum ChestFailure : byte { Changed = 0, Busy = 1, Access = 2, Range = 3, Connection = 4 }

	// HearthBelow
	internal const int CaveFlags = 1212306515;
	internal const string CaveIntent = "AllInOne.Cave.Intent";
	internal const string CavePermit = "AllInOne.Cave.Permit";
	internal const string CaveCommit = "AllInOne.Cave.Commit";
	internal const string CaveApply = "AllInOne.Cave.Apply";
}
