namespace DreadRifts.Core;

// Preserve the existing world file signature and recovery messages.
public sealed class AtomicStore<T>(string path) : ValheimCommon.Storage.AtomicStore<T>(
    path, 1146242644, revision => "⟦dr_recovered_revision⟧" + revision + "⟦dr_error_018⟧",
    "⟦dr_error_017⟧", "⟦dr_error_019⟧", "⟦dr_error_020⟧", "⟦dr_error_021⟧") where T : class, new();
