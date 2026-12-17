"""Check standalone MOD imports, pack defaults and optionally a manual install ZIP."""

import argparse
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AIO = ROOT / "src" / "AllInOne"
PACK_DEFAULTS = "Anonymous.AllInOne.defaults.cfg"
USER_CONFIG = "Anonymous.AllInOne.cfg"
LEGACY = {
    "Azumatt-HearthBelow": "Azumatt.HearthBelow",
    "Chistix-DryPits": "local.valheim.drypits",
    "Smoothbrain-Network": "org.bepinex.plugins.network",
    "BarryWhite-ValPerfPatcher": "valheimmods.ValPerfPatcher",
    "MidnightMods-ValheimCommunityPatch": "MidnightsFX.ValheimCommunityPatch",
    "Balrond-balrond_extra_skills": "balrond.astafaraios.BalrondExtraSkills",
    "Vapok-AdventureBackpacks": "vapok.mods.adventurebackpacks",
    "shudnal-LongshipUpgrades": "shudnal.LongshipUpgrades",
    "ishid4-BetterArchery": "ishid4.mods.betterarchery",
    "ASharpPen-Spawn_That": "asharppen.valheim.spawn_that",
    "MidnightMods-ImpactfulSkills": "MidnightsFX.ImpactfulSkills",
    "Azumatt-Hooked": "Azumatt.Hooked",
    "mtnewton-ItemStacks": "net.mtnewton.itemstacks",
}
LEGACY_MANUAL = {
    "DFG-ShipSense": "com.dfg.shipsense",
    "fabenejr-VikingOarsmen": "com.fabenejr.vikingoarsmen",
    "KalellModding-BoatAnchor": "com.kalellmodding.BoatAnchor",
    "CDEVx-CDEV_EquipmentSlots": "cdev.equipmentslots",
    "CharmingBeaver-StorageMaster": "charmingbeaver.valheim.storagemaster",
    "Zellds-SmartCraftStorage": "com.zellds.smartcraftstorage",
    "Azumatt-AzuAutoStore": "Azumatt.AzuAutoStore",
    "ZenDragon-ZenDistributor": "ZenDragon.ZenDistributor",
}


def require(condition, problem):
    if not condition:
        raise SystemExit(problem)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def check_profile():
    profile = read(ROOT / "profiles" / "valheim.json")
    mods = {m["name"]: m for m in profile["mods"]}
    require(len(mods) == len(profile["mods"]), "Duplicate mod")
    require(not mods.keys() & (LEGACY.keys() | LEGACY_MANUAL.keys()), "Legacy plugin still in profile")
    require(not set(profile["configOwners"].values()) - mods.keys(), "Orphaned config owner")
    require(USER_CONFIG not in profile["configs"], "Installer must not seed user config before legacy import")
    require(profile["configOwners"].get(PACK_DEFAULTS) == "Anonymous-AllInOne", "Missing AllInOne defaults owner")
    require(profile["configs"].get(PACK_DEFAULTS), "Missing AllInOne defaults")
    for section, entries in profile["configs"][PACK_DEFAULTS].items():
        require(re.fullmatch(r"[A-Z]\w*(?:\.[A-Z]\w*)*", section), f"Invalid AllInOne section: {section}")
        for key in entries:
            require(re.fullmatch(r"[A-Z]\w*", key), f"Invalid AllInOne key: {section}.{key}")
    plugin = (AIO / "AllInOnePlugin.cs").read_text()
    legacy = (AIO / "Core" / "LegacyModuleConfig.cs").read_text()
    for name, guid in (LEGACY | LEGACY_MANUAL).items():
        require(f'BepInIncompatibility("{guid}")' in plugin, f"Conflict missing for {name}")
        if name in LEGACY and name != "ASharpPen-Spawn_That":
            require(f'Read("{guid}",' in legacy, f"Missing importer for {name}")
    migrated = {guid.casefold() for guid in (*LEGACY.values(), *LEGACY_MANUAL.values())}
    dictionaries = ROOT / "src" / "ValheimCN" / "assets" / "config" / "ValheimCN"
    for path in dictionaries.glob("*.zh-cn.json"):
        target = read(path).get("meta", {}).get("targetGuid", "")
        require(target.casefold() not in migrated, f"Migrated dictionary still in ValheimCN: {path.name}")
    for name in ("AllInOne", "ValheimCN"):
        version = mods["Anonymous-" + name]["version"]
        manifest = read(ROOT / "src" / name / "package" / "manifest.json")
        require(version == manifest["version_number"], f"Version mismatch for {name}")
        source = (ROOT / "src" / name / (name + "Plugin.cs")).read_text()
        require(f'"{version}"' in source, f"Plugin version mismatch for {name}")
    version = mods["Anonymous-AllInOne"]["version"]
    require(f'ReleaseVersion = "{version.split(".")[0]}"' in plugin, "Major plugin version mismatch")
    for project in [AIO / "AllInOne.csproj", AIO / "Features/CommunityPatch/Preloader/AllInOne.Preloader.csproj"]:
        require(f"<Version>{version}</Version>" in project.read_text(), f"Build version mismatch in {project.name}")
    rules = read(AIO / "Features" / "World" / "WorldSpawns.json")
    require(set(rules) >= {f"WorldSpawner.{n}" for n in range(40001, 40005)}, "Missing preset spawner")
    for key, rule in rules.items():
        require(re.fullmatch(r"WorldSpawner\.\d+", key) and rule["PrefabName"], key)
        require(0 <= rule["SpawnChance"] <= 100 and rule["SpawnInterval"] >= 1, key)
        require(1 <= rule["GroupSizeMin"] <= rule["GroupSizeMax"] <= rule["MaxSpawned"], key)
    print(f"Profile OK, {len(mods)} entries, {len(rules)} world spawners")
    return {name for name, m in mods.items() if m.get("enabled", True) and m.get("defaultInstall", True)}


def check_archive(file, expected):
    with zipfile.ZipFile(file) as archive:
        names = archive.namelist()
        require(len(names) == len(set(names)), "Duplicate file")
        folders = {n.split("/")[2] for n in names if n.startswith("BepInEx/plugins/")}
        expected.discard("denikson-BepInExPack_Valheim")
        if "kewb-Valheim_Universal_Upscaler" in expected:
            expected.remove("kewb-Valheim_Universal_Upscaler")
            expected.add("ValheimUpscalerLight")
            for path in ("BepInEx/plugins/ValheimUpscalerLight/ValheimUpscaler.Light.dll", "dxgi.dll"):
                require(path in names, f"Missing upscaler file: {path}")
        require(folders == expected, f"Unexpected or missing plugin folders: {folders ^ expected}")
        for name in ("AllInOne", "ValheimCN"):
            compiled = ROOT / "src" / name / "bin" / "Release" / "net48" / (name + ".dll")
            payload = archive.read(f"BepInEx/plugins/Anonymous-{name}/{name}.dll")
            require(payload == compiled.read_bytes(), f"Stale DLL: {name}")
        patcher = "BepInEx/patchers/Anonymous-AllInOne/AllInOne.Preloader.dll"
        require(archive.read(patcher) == (AIO / "bin/Release/net48/AllInOne.Preloader.dll").read_bytes(),
                "Stale preloader")
        require(f"BepInEx/config/{USER_CONFIG}" not in names, "Archive contains active user config")
        require(f"BepInEx/config/{PACK_DEFAULTS}" in names, "Archive is missing pack defaults")
        require(not any(Path(n).name.lower() in ("valperfpatcher.preloader.dll", "valperfpatcher.dll",
                                                "valheimcommunitypatch.dll", "network.dll") for n in names), "Standalone patch still installed")
        for config in (LEGACY | LEGACY_MANUAL).values():
            require(f"BepInEx/config/{config}.cfg" not in names, f"Obsolete preset: {config}")
        require(not any(n.startswith("BepInEx/config/spawn_that.") for n in names), "Legacy spawner")
        require(archive.testzip() is None, "Corrupt archive")
        print(f"Archive OK, {len(names)} files, {len(folders)} plugin folders")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path, nargs="?")
    args = parser.parse_args()
    enabled = check_profile()
    if args.archive:
        check_archive(args.archive, enabled)
