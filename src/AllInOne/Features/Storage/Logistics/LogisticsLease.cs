namespace AllInOne.Logistics;

// A pooled ZDO can represent a different object before its handoff finishes.
// Reservations and cleanup always refer to the ID captured at request time.
internal readonly struct LogisticsLease(ZDO record)
{
	internal readonly ZDO Zdo = record;
	internal readonly ZDOID Id = record.m_uid;
	internal readonly long Owner = record.GetOwner();
	internal readonly int Revision = record.OwnerRevision;

	internal bool SameObject => Zdo.IsValid() && Zdo.m_uid == Id;

	internal bool HandedOver(long stamp) => SameObject && Zdo.IsOwner() &&
		Zdo.OwnerRevision == unchecked((ushort)(Revision + 1)) &&
		Zdo.GetLong(SaveKeys.LogisticsLease) == stamp;

	internal bool Current(long stamp) =>
		SameObject && Zdo.GetOwner() == Owner && Zdo.OwnerRevision == Revision || HandedOver(stamp);
}
