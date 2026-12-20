"""Verify a real Epic Loot 0.16.1 world through upgrade and a second restart."""
import base64
import hashlib
import json
from pathlib import Path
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
LEGACY = "0.16.1"
ITEMS = ("SwordIron", "Cultivator", "PickaxeAntler", "PickaxeBronze", "PickaxeIron", "PickaxeBlackMetal")
COMMON = json.loads((ROOT / "src/ValheimCommon/package/manifest.json").read_text())["version_number"]


def stage(work):
    for project in ("src/EpicLoot/EpicLoot.csproj", "scripts/EpicLootProbe/SaveProbe/SaveProbe.csproj"):
        subprocess.run(["dotnet", "build", project, "-c", "Release", "--nologo", "-p:NuGetAudit=false"],
                       check=True, cwd=ROOT)
    payload = work / "legacy"
    plugins = payload / "BepInEx/plugins"
    profile = json.loads((ROOT / "profiles/valheim.json").read_text())
    versions = {m["name"]: m["version"] for m in profile["mods"] if m.get("enabled")}
    if versions["Anonymous-ValheimCommon"] != COMMON:
        raise SystemExit("Profile and local ValheimCommon versions differ")
    versions["RandyKnapp-EpicLoot"] = LEGACY
    for name in ("denikson-BepInExPack_Valheim", "ValheimModding-YamlDotNet", "ValheimModding-Jotunn",
                 "ValheimModding-JsonDotNET", "RandyKnapp-EpicLoot"):
        version = versions[name]
        filename = f"{name}-{version}.zip"
        archive = ROOT / "temp/packages" / filename
        if not archive.is_file():
            archive = work / filename
            server.download(f"https://thunderstore.io/package/download/{name.replace('-', '/')}/{version}/", archive)
        with zipfile.ZipFile(archive) as package:
            manifest = json.loads(package.read("manifest.json").decode("utf-8-sig"))
            if manifest["version_number"] != version or manifest["name"] != name.split("-", 1)[1]:
                raise SystemExit(f"Unexpected package {filename}")
            if name == "denikson-BepInExPack_Valheim":
                package.extractall(work)
                shutil.copytree(work / "BepInExPack_Valheim", payload)
                plugins.mkdir(exist_ok=True)
            else:
                for file in package.namelist():
                    if file.endswith(".dll"):
                        with (plugins / Path(file).name).open("xb") as out:
                            out.write(package.read(file))
    shutil.copy(ROOT / "scripts/EpicLootProbe/SaveProbe/bin/Release/net48/SaveProbe.dll", plugins)
    if server.docker("info", "--format", "{{.Architecture}}") in ("arm64", "aarch64"):
        shutil.copy(ROOT / "scripts/mono-map.c", payload)
    for mod in ("EpicLoot", "ValheimCommon"):
        shutil.copy(ROOT / f"src/{mod}/bin/Release/net48/{mod}.dll", work)
    return payload


def verify(cid, payload, phase, version):
    required = ["Game server connected", "Opened Steam server", f"Loading [Epic Loot {version}]",
                f"EL_SAVE_OK {phase} count={len(ITEMS)}", "Genloc duration:" if phase == "legacy" else "ZDOMan.LoadChunks done ["]
    if phase != "legacy":
        required.append(f"Loading [ValheimCommon {COMMON}]")
    deadline = time.monotonic() + 480
    while True:
        log = server.logs(cid)
        server.check_errors(log)
        missing = [mark for mark in required if mark not in log]
        if ("EL_SAVE_FAIL" in log or time.monotonic() > deadline or
                server.docker("inspect", "--format", "{{.State.Running}}", cid) != "true"):
            print(log[-1800:])
            raise SystemExit(f"Failed {phase}, missing {missing}")
        if not missing:
            break
        time.sleep(2)
    for dll in (payload / "BepInEx/plugins").glob("*.dll"):
        digest = hashlib.sha256(dll.read_bytes()).hexdigest()
        if not server.docker("exec", cid, "sha256sum", f"BepInEx/plugins/{dll.name}").startswith(digest):
            raise SystemExit(f"Unexpected plugin binary {dll.name}")
    server.docker("stop", "-s", "SIGINT", "-t", "60", cid, timeout=75)
    log = server.logs(cid)
    server.check_errors(log)
    if server.docker("wait", cid) != "0" or "World save (5/5) done" not in log:
        raise SystemExit("Server did not save and exit cleanly")
    snapshots = {}
    for name in ITEMS:
        prefix = f"EL_SAVE_ITEM {phase} {name} "
        snapshot, = [line.split(prefix, 1)[1] for line in log.splitlines() if prefix in line]
        summary, encoded = snapshot.split(" data=")
        data = base64.b64decode(encoded, validate=True)
        if b"randyknapp.mods.epicloot#EpicLoot.MagicItemComponent=" not in data:
            raise SystemExit(f"Missing legacy Epic Loot custom-data key on {name}")
        print(f"{phase}: {name} {summary} customDataSha256={hashlib.sha256(data).hexdigest()}", flush=True)
        snapshots[name] = snapshot
    return snapshots


def test_world(payload, phase, run, version):
    start = server.START
    mounts_for_world = []
    if phase != "legacy":
        # Keep each snapshot immutable. Reusing a payload/saved bind path can
        # give the next container an earlier generation of the world.
        previous = "legacy" if phase == "upgrade" else "upgrade"
        source = payload.parent / f"world-{previous}"
        mounts_for_world = ["--mount", f"type=bind,src={source},dst=/snapshot,readonly"]
        start = f"""set -eu
cp -R --preserve=timestamps /snapshot /tmp/aio
(cd /tmp/aio && sha256sum --check /payload/world-{previous}.sha256)
""" + start
    cid, volumes = None, set()
    try:
        with server.container(server.SERVER, payload, start, *mounts_for_world, "--ulimit", "core=0",
                              "-e", f"TEST_PASSWORD={secrets.token_hex(8)}",
                              "-e", f"EL_SAVE_PHASE={phase}", "-e", f"EL_SAVE_RUN={run}") as cid:
            mounts = json.loads(server.docker("inspect", "--format", "{{json .Mounts}}", cid))
            volumes = {m["Name"] for m in mounts if m["Type"] == "volume"}
            print(f"Testing {phase} Epic Loot {version} in disposable container {cid}", flush=True)
            try:
                result = verify(cid, payload, phase, version)
                if phase != "reopen":
                    saved = payload.parent / f"world-{phase}"
                    server.docker("cp", f"{cid}:/tmp/aio", str(saved))
                    files = sorted(p for p in (saved / "worlds_local/Smoke").rglob("*") if p.is_file())
                    if not files:
                        raise SystemExit("Missing saved world")
                    (payload / f"world-{phase}.sha256").write_text("".join(
                        f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(saved)}\n" for p in files))
                config = payload / "BepInEx/config"
                config.rename(payload.parent / f"config-before-{phase}")
                server.docker("cp", f"{cid}:/home/steam/valheim/BepInEx/config", str(config))
                return result
            finally:
                for line in server.logs(cid).splitlines():
                    if any(mark in line for mark in ("Loading [Epic Loot", "Loading [ValheimCommon", "EL_SAVE_FAIL", "[Warning:",
                            "World save (5/5)", "Game server connected", "Valheim Version:", "ZDOMan.LoadChunks done")):
                        print(line)
    finally:
        if cid:
            remaining = volumes.intersection(server.docker("volume", "ls", "-q").splitlines())
            if remaining or server.docker("ps", "-aq", "--filter", f"id={cid}"):
                raise SystemExit(f"Test resources remain for {cid}: {sorted(remaining)}")
            print(f"Cleaned {phase} container and {len(volumes)} volumes.", flush=True)


def fingerprints(path):
    return {name: hashlib.sha256((path / name).read_bytes()).hexdigest()
            for name in ("adventuredata.json", "iteminfo.json", "loottables.json")}


def main():
    signal.signal(signal.SIGTERM, lambda *_: sys.exit(143))
    current = json.loads((ROOT / "src/EpicLoot/package/manifest.json").read_text())["version_number"]
    run = secrets.token_hex(16)
    with tempfile.TemporaryDirectory(prefix="valheim-epicloot-save-") as scratch:
        work = Path(scratch).resolve()
        if not server.docker("image", "ls", "-q", server.SERVER):
            server.install(work)
        payload = stage(work)
        original = test_world(payload, "legacy", run, LEGACY)
        config = Path("BepInEx/config/EpicLoot")
        legacy_files = fingerprints(payload / config / "baseconfig")
        print("Original configuration SHA-256:", legacy_files, flush=True)
        for mod in ("EpicLoot", "ValheimCommon"):
            shutil.copy(work / f"{mod}.dll", payload / "BepInEx/plugins")
        for phase in ("upgrade", "reopen"):
            payload = payload.rename(work / phase)
            if test_world(payload, phase, run, current) != original:
                raise SystemExit(f"Magic effects or custom data changed during {phase}")
            backup = fingerprints(payload / config / "baseconfig-backup/pre-pack-0.16.101")
            if backup != legacy_files:
                raise SystemExit(f"Unexpected backup in {phase}: {backup}")
            print(f"{phase} backup matches all three legacy hashes.", flush=True)
    print("World upgrade and second reload passed. Player saves and multiplayer not tested.")


if __name__ == "__main__":
    main()
