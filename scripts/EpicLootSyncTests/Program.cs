using System;
using EpicLoot.Config;
using UnityEngine;
using static EpicLoot.Config.ServerConfigSession;

static void Check(bool ok)
{
    if (!ok) throw new Exception("Unexpected Epic Loot config session state");
}

int lootReloads = 0, itemReloads = 0;
Require("loot", () => lootReloads++);
Require("items", () => itemReloads++);
Check(EpicLoot_WaitForConfig());
var net = ZNet.instance = new ZNet { Server = true };
int applied = 0;
Check(EpicLoot_WaitForConfig() && !Apply(1, "loot", () => applied++));
net.Server = false;
Check(!EpicLoot_WaitForConfig());
Time.realtimeSinceStartup = 120;
Check(!EpicLoot_WaitForConfig());
net.Peer = new Peer { m_uid = 2 };
Check(!Apply(1, "loot", () => applied++));
Check(!Apply(2, "other", () => applied++));
Check(Apply(2, "items", () => applied++));
Check(Apply(2, "items", () => applied++));
Check(!EpicLoot_WaitForConfig() && !net.Peer.m_socket.Closed);
Check(Apply(2, "loot", () => applied++) && applied == 3);
Check(EpicLoot_WaitForConfig());
Check(!Apply(2, "loot", () => throw new FormatException()));
Check(!EpicLoot_WaitForConfig() && net.Peer.m_socket.Closed);
Check(!Apply(2, "loot", () => applied++));
End();
Check(lootReloads == 1 && itemReloads == 1);
var menu = new FejdStartup();
EpicLoot_ShowSyncError(menu);
Check(menu.m_connectionFailedPanel.active && menu.m_connectionFailedError.text == "$el_config_sync_failed");
menu.m_connectionFailedError.text = "different error";
EpicLoot_ShowSyncError(menu);
Check(menu.m_connectionFailedError.text == "different error");
net.Peer = new Peer { m_uid = 3 };
Check(!EpicLoot_WaitForConfig() && !Apply(2, "items", () => applied++));
Check(Apply(3, "loot", () => applied++));
Time.realtimeSinceStartup += 61;
Check(!EpicLoot_WaitForConfig() && net.Peer.m_socket.Closed);
End();
Check(lootReloads == 2 && itemReloads == 2);
net.Server = true;
Check(EpicLoot_WaitForConfig());
End();
Check(lootReloads == 2 && itemReloads == 2);
Console.WriteLine("Epic Loot sync checks passed.");

class ZNet
{
    public static ZNet instance;
    public static implicit operator bool(ZNet net) => net != null;
    public bool Server;
    public bool IsServer() => Server;
    public Peer Peer;
    public Peer GetServerPeer() => Peer;
}
class Peer
{
    public long m_uid;
    public Socket m_socket = new();
}
class Socket
{
    public bool Closed;
    public void Close() => Closed = true;
}
class Game {}
class FejdStartup
{
    public Panel m_connectionFailedPanel = new(), m_connectionFailedError = new();
    public class Panel
    {
        public bool active;
        public string text;
        public void SetActive(bool value) => active = value;
    }
}
class Localization
{
    public static Localization instance = new();
    public string Localize(string key) => key;
}
namespace EpicLoot
{
    static class EpicLoot { public static void LogErrorForce(string text) {} }
}
namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch(Type type = null, string method = null) {} }
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
}
namespace UnityEngine
{
    static class Time { public static float realtimeSinceStartup; }
}
