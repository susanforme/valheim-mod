"""Exercise the profile's actual equipment plugins in an isolated Linux server."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import secrets
import shutil
import signal
import subprocess
import sys
import tempfile
import time
import zipfile

sys.dont_write_bytecode = True
import valheim_server as server

ROOT = server.ROOT
COMMON = (
    "denikson-BepInExPack_Valheim", "ValheimModding-YamlDotNet", "ValheimModding-Jotunn",
    "ValheimModding-JsonDotNET", "Anonymous-ValheimCommon", "RandyKnapp-EpicLoot",
)
INTEGRATION = (
    "shudnal-ConditionalConfigSync", "shudnal-ConfigurationManager", "MonsterLabZFix-MonsterLabZ",
    "Anonymous-ValheimWorks", "Anonymous-AllInOne",
)
# Only server plugins. Shapekeys and Blacksmith's Tools are client visuals.
# Monstrum supplies creatures and crafting resources but no equipment list.
GROUPS = {
    "base": {
        "HugotheDwarf-Hugos_Armory": "htd.armory",
        "blacks7ar-WeaponAdditions": "blacks7ar.WeaponAdditions",
        "AeehyehssReeper-ChaosArmor": "ReepusDeepusDelmeepus4902761.ChaosArmor",
    },
    "therzie": {
        "Therzie-Warfare": "Therzie.Warfare", "Therzie-Armory": "Therzie.Armory",
        "Therzie-Wizardry": "Therzie.Wizardry", "Therzie-Monstrum": None,
    },
    "misc": {
        "OdinPlus-OdinHorse": "Raelaziel.OdinHorse",
        "Balrond-balrond_shipyard": "balrond.astafaraios.BalrondShipyard",
    },
    "magic": {"Dreanegade-Magic_Supremacy": "Dreanegade.Magic_Supremacy"},
    "hunter": {"Dreanegade-Hunter_Legacy": "Dreanegade.Hunter_Legacy"},
    "warrior": {"Dreanegade-Warrior_Glory": "Dreanegade.Warrior_Glory"},
}


# The three smaller upstream mods, OdinHorse and the shipyard also fit in one world.
GROUPS["all"] = {name: guid for group in GROUPS.values() for name, guid in group.items()}
GROUPS["extras"] = {**GROUPS["base"], **GROUPS["misc"]}


def check_resources(equipment):
    packs = equipment["EquipmentByMod"]
    expected = {guid for group in GROUPS.values() for guid in group.values() if guid}
    names = [name for entries in packs.values() for name in entries]
    if set(packs) != expected or len(names) != len(set(names)) or set(names).intersection(equipment["ManualOnly"]):
        raise SystemExit("Missing equipment group or duplicate prefab")
    for field in ("MinimumBoss", "LootOnly", "Categories"):
        if set(equipment[field]).difference(names):
            raise SystemExit(f"Unknown equipment in {field}")
    resources = ROOT / "src/EpicLoot/Resources"
    en, zh = (json.loads((resources / f"EpicLoot.localizations.{lang}.json").read_text())
              for lang in ("English", "Chinese"))
    def tokens(value):
        return sorted(re.findall(r"\{\d+[^}]*\}|\$[a-zA-Z_0-9]+", value))
    if set(en) != set(zh) or any(tokens(en[k]) != tokens(zh[k]) for k in en):
        raise SystemExit("Epic Loot language keys or placeholders differ")
    vcn = ROOT / "src/ValheimCN/assets/config/ValheimCN"
    if (vcn / "EpicLoot.zh-cn.json").exists():
        raise SystemExit("Conflicting VCN translation for local Epic Loot")
    for mod, guid in GROUPS["base"].items():
        filename = mod.split("-", 1)[1] + ".zh-cn.json"
        data = json.loads((vcn / filename).read_text(encoding="utf-8-sig"))
        if data["meta"]["targetGuid"] != guid:
            raise SystemExit(f"Incorrect VCN target in {filename}")
        if data.get("itemPrefabNames"):
            if set(data["itemPrefabNames"]) != set(packs[guid]) or not all(
                    data["prefabText"].get(title) for title in data["itemPrefabNames"].values()):
                raise SystemExit(f"Incomplete prefab translations in {filename}")
        elif len(data["tokens"]) < 2 * len(packs[guid]) or not all(
                entry["src"] and entry["zh"] for entry in data["tokens"].values()):
            raise SystemExit(f"Incomplete token translations in {filename}")
    print(f"Checked {len(names)} unique equipment prefabs and {len(en)} language keys.")


def build(project):
    subprocess.run(["dotnet", "build", project, "-c", "Release", "--nologo", "-p:NuGetAudit=false"],
                   check=True, cwd=ROOT)
    return project.parent / f"bin/Release/net48/{project.stem}.dll"


def stage(work, profile, mods, group, names, integration):
    payload = work / "payload"
    plugins = payload / "BepInEx/plugins"
    for name in (*COMMON, *GROUPS[group], *integration):
        if mods[name]["source"] == "Local":
            dll = build(ROOT / mods[name]["project"])
            shutil.copy(dll, plugins)
            if name == "Anonymous-AllInOne":
                patchers = payload / "BepInEx/patchers"
                patchers.mkdir(exist_ok=True)
                shutil.copy(dll.with_name("AllInOne.Preloader.dll"), patchers)
            continue
        version = mods[name]["version"]
        filename = f"{name}-{version}.zip"
        archive = ROOT / "temp/packages" / filename
        if not archive.exists():
            archive = work / filename
            server.download(f"https://thunderstore.io/package/download/{name.replace('-', '/')}/{version}/", archive)
        with zipfile.ZipFile(archive) as package:
            metadata = json.loads(package.read("manifest.json").decode("utf-8-sig"))
            if metadata["version_number"] != version or metadata["name"] != name.split("-", 1)[1]:
                raise SystemExit(f"Unexpected package {filename}")
            if name == COMMON[0]:
                package.extractall(work)
                shutil.copytree(work / "BepInExPack_Valheim", payload)
                plugins.mkdir(exist_ok=True)
            else:
                for file in package.namelist():
                    if file.endswith(".dll"):
                        with (plugins / Path(file).name).open("xb") as out:
                            out.write(package.read(file))
    shutil.copy(build(ROOT / "scripts/EpicLootProbe/EpicLootProbe.csproj"), plugins)
    config = payload / "BepInEx/config"
    for path, data in profile["configs"].items():
        if path.startswith("EpicLoot/patches/"):
            dest = config / path
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_text(json.dumps(data))
    config.mkdir(parents=True, exist_ok=True)
    epic_cfg = "randyknapp.mods.epicloot.cfg"
    if profile["configOwners"].get(epic_cfg) != "RandyKnapp-EpicLoot":
        raise SystemExit("Epic Loot must own its profile settings")
    (config / epic_cfg).write_text("".join(
        f"[{section}]\n" + "".join(f"{key} = {str(value).lower() if isinstance(value, bool) else value}\n"
                                  for key, value in settings.items())
        for section, settings in profile["configs"][epic_cfg].items()))
    (config / "EpicLootProbe.txt").write_text("\n".join(names))
    if integration:
        (config / "Anonymous.AllInOne.cfg").write_text("[Display.Menu]\nLogLevel = Info\n")
    if server.docker("info", "--format", "{{.Architecture}}") in ("arm64", "aarch64"):
        shutil.copy(ROOT / "scripts/mono-map.c", payload)
    return payload


def verify(cid, payload, group, names, loot_only, mods, integration):
    required = ["Game server connected", "Opened Steam server", "Genloc duration:",
                "EL_PROBE_DONE", f"Loading [Epic Loot {mods['RandyKnapp-EpicLoot']['version']}]",
                f"Loading [ValheimCommon {mods['Anonymous-ValheimCommon']['version']}]"]
    if integration:
        version = mods["Anonymous-AllInOne"]["version"]
        required.extend([f"[AllInOne.Preloader {version}.0]", f"AllInOne v{version} loaded (server).",
                         f"Loading [AllInOne Portal Map Server {version}]",
                         f"Loading [ValheimWorks {mods['Anonymous-ValheimWorks']['version']}]"])
    deadline = time.monotonic() + 480
    while time.monotonic() < deadline:
        log = server.logs(cid)
        server.check_errors(log)
        if "Could not apply the patches in " in log:
            raise SystemExit("Epic Loot Harmony patch failure")
        if "Applying patches for " in log and "failed!" in log:
            raise SystemExit("Epic Loot patch failure")
        if all(mark in log for mark in required):
            break
        if server.docker("inspect", "--format", "{{.State.Running}}", cid) != "true":
            print(server.docker("inspect", "--format", "{{json .State}}", cid))
            print(log[-1000:])
            raise SystemExit("Server stopped unexpectedly")
        time.sleep(2)
    else:
        raise SystemExit(f"Missing server output: {[mark for mark in required if mark not in log]}")
    for dll in (payload / "BepInEx").glob("*/*.dll"):
        if dll.parent.name not in ("plugins", "patchers"):
            continue
        digest = hashlib.sha256(dll.read_bytes()).hexdigest()
        if not server.docker("exec", cid, "sha256sum", dll.relative_to(payload).as_posix()).startswith(digest):
            raise SystemExit(f"Unexpected plugin binary {dll.name}")
    server.docker("stop", "-s", "SIGINT", "-t", "60", cid, timeout=75)
    log = server.logs(cid)
    server.check_errors(log)
    if server.docker("wait", cid) != "0" or "World save (5/5) done" not in log:
        raise SystemExit("Server did not save and exit cleanly")
    total = len(names)
    summary = f"EL_PROBE_DONE total={total} passed={total} failed=0 noRecipe={len(loot_only)}"
    if not any(line.endswith(summary) for line in log.splitlines()):
        raise SystemExit(f"Equipment checks failed in {group}, expected {summary}")
    checked = [line.split("EL_PROBE_ITEM ", 1)[1].split(" PASS ", 1)[0]
               for line in log.splitlines() if "EL_PROBE_ITEM " in line and " PASS " in line]
    if sorted(checked) != sorted(names):
        raise SystemExit("Unexpected, skipped or duplicate equipment checks")
    exempt = {line.split("EL_PROBE_ITEM ", 1)[1].split(" PASS ", 1)[0]
              for line in log.splitlines() if "EL_PROBE_ITEM " in line and "recipe=NO_RECIPE_EXPECTED" in line}
    if exempt != loot_only:
        raise SystemExit(f"Unexpected recipe exemptions in {group}: {sorted(exempt ^ loot_only)}")
    tools = [line for line in log.splitlines() if "EL_PROBE_TOOL " in line]
    if len(tools) != (11 if group in ("therzie", "all") else 9) or any(
            not line.endswith("manual=True random=False") for line in tools):
        raise SystemExit("Manual enchant or random tool exclusion failed")
    if group in ("hunter", "all") and any(
            f"EL_PROBE_HUNTER enabled={on} count=9 passed=True" not in log for on in (False, True)):
        raise SystemExit("Hunter server switches did not refresh crafting and loot tables")
    if "EL_PROBE_SCAN_ABORT" in log:
        raise SystemExit("Additional equipment scan aborted")
    if group in ("base", "extras", "all"):
        flametal = [name for name in names if name.startswith("Flametal") and name.endswith("HTD")]
        if len(flametal) != 5 or any(
                f"EL_PROBE_FLAMETAL {name} FlametalNew=True gate=defeated_fader" not in log
                for name in flametal):
            raise SystemExit("Hugo's Armory flametal recipe or progression check failed")


def run_group(group, profile, mods, equipment, integration):
    packs = equipment["EquipmentByMod"]
    names = []
    for mod, guid in GROUPS[group].items():
        if mod not in mods:
            raise SystemExit(f"Missing enabled profile mod: {mod}")
        if guid is not None:
            if not packs.get(guid):
                raise SystemExit(f"Missing equipment list: {guid}")
            names.extend(packs[guid])
    if len(set(names)) != len(names) or (group == "base" and len(names) != 97):
        raise SystemExit(f"Unexpected equipment list for {group}")
    loot_only = set(names).intersection(equipment.get("LootOnly", {}))
    if group in ("base", "extras", "all") and loot_only != {"BoneGreatMaceHTD", "BoneGreatSwordHTD"}:
        raise SystemExit("Unexpected base loot-only equipment")
    print(f"Testing {group} with {len(names)} equipment prefabs", flush=True)
    with tempfile.TemporaryDirectory(prefix="valheim-epicloot-") as scratch:
        work = Path(scratch).resolve()
        if not server.docker("image", "ls", "-q", server.SERVER):
            server.install(work)
        payload = stage(work, profile, mods, group, names, integration)
        cid, volumes = None, set()
        try:
            with server.container(server.SERVER, payload, server.START, "--ulimit", "core=0",
                                  "-e", f"TEST_PASSWORD={secrets.token_hex(8)}") as cid:
                mounts = json.loads(server.docker("inspect", "--format", "{{json .Mounts}}", cid))
                volumes = {m["Name"] for m in mounts if m["Type"] == "volume"}
                print("Testing equipment in local container", cid, flush=True)
                try:
                    verify(cid, payload, group, names, loot_only, mods, integration)
                finally:
                    for line in server.logs(cid).splitlines():
                        if "EL_PROBE_EXTRA " in line and " PASS " in line:
                            continue
                        if any(mark in line for mark in ("EL_PROBE_", "Loading [", "[Warning:", "[Error",
                                "Exception:", "config patch(es)", "Localized ", "recipes.", "Genloc duration:",
                                "World save (5/5)", "Game server connected", "Valheim Version:")):
                            print(line)
        finally:
            if cid:
                remaining = volumes.intersection(server.docker("volume", "ls", "-q").splitlines())
                if remaining or server.docker("ps", "-aq", "--filter", f"id={cid}"):
                    raise SystemExit(f"Test resources remain for {cid}: {sorted(remaining)}")
                print(f"Cleaned {group} container and {len(volumes)} volumes.", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--with-allinone", action="store_true",
                        help="Also load AllInOne, its preloader, ValheimWorks and their server dependencies")
    parser.add_argument("groups", nargs="*", metavar="GROUP", help="Run one or more of " + ", ".join(GROUPS))
    args = parser.parse_args()
    if "local" in args.groups:
        args.groups.remove("local")
        args.groups.extend(["magic", "hunter", "warrior"])
    for group in args.groups:
        if group not in GROUPS:
            parser.error(f"Unknown group {group!r}, choose from {', '.join(GROUPS)}")
    signal.signal(signal.SIGTERM, lambda *_: sys.exit(143))
    profile = json.loads((ROOT / "profiles/valheim.json").read_text())
    mods = {m["name"]: m for m in profile["mods"] if m.get("enabled")}
    equipment = json.loads((ROOT / "src/EpicLoot/Resources/EpicLoot.Equipment.json").read_text())
    check_resources(equipment)
    for group in args.groups or ("extras", "therzie", "hunter", "magic", "warrior"):
        run_group(group, profile, mods, equipment, INTEGRATION if args.with_allinone else ())


if __name__ == "__main__":
    main()
