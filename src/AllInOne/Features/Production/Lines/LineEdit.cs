namespace AllInOne;

internal sealed class LineEdit(string name, string target)
{
    internal readonly string Name = name, Target = target;

    internal bool Valid(ZDO record) => Settings.Ready && LineSettings.Naming.Value &&
        record.GetLong(ZDOVars.s_creator) != 0 && PreviewRules.Supported(LinePorts.Station(record)) &&
        LineCargo.Valid(Name, LineSettings.Limit.Value) && LineCargo.Valid(Target, LineSettings.Limit.Value) &&
        (Target.Length == 0 || Target == record.GetString(SaveKeys.StationTarget) ||
            LineSettings.Active && BaseDetection.MembershipAt(record.GetPosition()).Inside);

    internal bool Matches(ZDO record) => record.GetString(SaveKeys.StationName) == Name &&
        record.GetString(SaveKeys.StationTarget) == Target;

    internal void Write(ZPackage packet)
    {
        packet.Write(Name);
        packet.Write(Target);
    }

    internal bool Apply(ZDO record, int ownerRevision, int revision)
    {
        if (!Valid(record) || !record.IsOwner() || ownerRevision != record.OwnerRevision ||
            StationState.Revision(record) != revision || Matches(record)) return false;
        record.Set(SaveKeys.StationName, Name);
        record.Set(SaveKeys.StationTarget, Target);
        record.Set(SaveKeys.StationAutomation, unchecked(revision + 2));
        return true;
    }
}
