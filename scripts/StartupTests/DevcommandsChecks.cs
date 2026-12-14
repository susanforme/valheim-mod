using AllInOne.Networking;
using HarmonyLib;

static class DevcommandsChecks
{
    internal static void Run()
    {
        Patch Hook(string name, string owner = DevcommandsCompat.Owner) =>
            new(typeof(ServerDevcommands.GhostFeatures).GetMethod(name)!, 0, owner, 400, [], [], false);
        var prefix = Hook("SendZDOsPrefix");
        var postfix = Hook("SendZDOsPostfix");
        var other = Hook("Other", "another_mod");
        if (!DevcommandsCompat.BindSendHooks(new Patches([prefix], [postfix], [other], [], [])))
            throw new Exception("Known ghost hooks reported as a scheduling conflict");
        var ghost = new ZDO(true);
        if (!DevcommandsCompat.HideHost || !DevcommandsCompat.HidePeer(ghost) || DevcommandsCompat.HidePeer(new ZDO(false)))
            throw new Exception("Wrong ghost visibility for public position snapshots");
        ServerDevcommands.Settings.GhostInvisibility = false;
        if (DevcommandsCompat.HideHost || DevcommandsCompat.HidePeer(ghost))
            throw new Exception("Visibility change not applied");
        ServerDevcommands.Settings.GhostInvisibility = true;
        if (DevcommandsCompat.BindSendHooks(new Patches([prefix], [postfix], [Hook("Other")], [], [])) ||
            DevcommandsCompat.BindSendHooks(new Patches([prefix], [], [], [], [])) ||
            DevcommandsCompat.BindSendHooks(new Patches([Hook("Other")], [postfix], [], [], [])))
            throw new Exception("Unrecognized SendZDOs hooks were silently ignored");
        DevcommandsCompat.BindSendHooks(new Patches([prefix], [postfix], [], [], []));
        DevcommandsCompat.Reset();
        if (DevcommandsCompat.HideHost || DevcommandsCompat.HidePeer(ghost))
            throw new Exception("Ghost settings survived a session change");
        Console.WriteLine("Independent Server Devcommands hooks, visibility, conflicts and reset checks passed.");
    }
}

// Stand-ins expose only the optional plugin's API and Unity object checks.
namespace ServerDevcommands
{
    static class Settings { public static bool GhostInvisibility { get; set; } = true; }
    static class GhostFeatures
    {
        public static readonly int HashGhost = 17;
        public static void SendZDOsPrefix() {}
        public static void SendZDOsPostfix() {}
        public static void Other() {}
    }
}
class Player
{
    public static Player m_localPlayer = new();
    public static implicit operator bool(Player value) => value != null;
    public bool InGhostMode() => true;
}
class ZDO(bool hidden) { public bool GetBool(int key) => key == ServerDevcommands.GhostFeatures.HashGhost && hidden; }
