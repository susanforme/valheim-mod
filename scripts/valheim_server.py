"""Run the AllInOne Release build in a disposable local Linux dedicated server."""
from contextlib import contextmanager
import configparser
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

ROOT = Path(__file__).resolve().parents[1]
MOD = ROOT / "src/AllInOne"
BASE = "mbround18/valheim:3"
SERVER = "valheim-mod-local/server:public"
# Never follow a DOCKER_HOST/context pointing to a remote deployment.
SOCKET = Path.home() / ".orbstack/run/docker.sock" if sys.platform == "darwin" else Path("/var/run/docker.sock")
DOCKER = ["docker", "--host", f"unix://{SOCKET}"]


def docker(*args, timeout=60):
    return subprocess.check_output([*DOCKER, *args], text=True, timeout=timeout).strip()


@contextmanager
def container(image, source, script, *options):
    cidfile = source.with_suffix(".cid")
    try:
        cid = docker("create", "--platform", "linux/amd64", "--entrypoint", "bash",
                     "--cidfile", str(cidfile), "--mount", f"type=bind,src={source},dst=/payload,readonly",
                     *options, image, "-ec", script, timeout=600)
        docker("start", cid)
        yield cid
    finally:
        if cidfile.exists() and cidfile.stat().st_size:
            docker("rm", "-fv", cidfile.read_text().strip())


def download(url, path):
    subprocess.run(["curl", "-fsSL", "--retry", "2", "--max-time", "180",
                    "-o", path, url], check=True)


def install(work):
    print("Downloading Linux dedicated server from Steam (anonymous, public branch)...", flush=True)
    archive = work / "downloader.zip"
    download("https://github.com/SteamRE/DepotDownloader/releases/download/"
             "DepotDownloader_3.4.0/DepotDownloader-linux-x64.zip", archive)
    if hashlib.sha256(archive.read_bytes()).hexdigest() != (
            "a999dec66b4850fc961bd50366696d23c2d0fad7b18790e6a5647b2f19097a53"):
        raise SystemExit("DepotDownloader checksum mismatch")
    tools = work / "tools"
    with zipfile.ZipFile(archive) as package:
        Path(package.extract("DepotDownloader", tools)).chmod(0o755)
    # 32-bit SteamCMD crashes under emulation on Apple Silicon.
    with container(BASE, tools, """
        DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 /payload/DepotDownloader \
            -app 896660 -os linux -dir /home/steam/valheim -validate
        test -s valheim_server.x86_64
        chmod +x valheim_server.x86_64
        rm -rf .DepotDownloader
    """) as cid:
        try:
            if docker("wait", cid, timeout=1800) != "0":
                raise SystemExit("Steam server download failed")
        finally:
            print(docker("logs", "--tail", "8", cid))
        docker("commit", "--change", 'CMD ["-l"]', cid, SERVER, timeout=300)


def stage(work, manifest):
    payload = work / "payload"
    bep = payload / "BepInEx"
    (bep / "plugins").mkdir(parents=True)
    (bep / "patchers").mkdir()
    # ConfigurationManager requires ConditionalConfigSync. The bundled world
    # spawn rules and MonsterLabZ both control natural spawns.
    profile = json.loads((ROOT / "profiles/valheim.json").read_text())
    versions = {m["name"]: m["version"] for m in profile["mods"] if m.get("enabled")}
    deps = list(manifest["dependencies"])
    for name in ("shudnal-ConditionalConfigSync", "MonsterLabZFix-MonsterLabZ", "Smoothbrain-CreatureLevelAndLootControl"):
        deps.append(f"{name}-{versions[name]}")
    for dep in dict.fromkeys(deps):
        if not re.fullmatch(r"\w+-\w+-\d+\.\d+\.\d+", dep):
            raise SystemExit(f"Unexpected dependency: {dep}")
        archive = ROOT / "temp/packages" / (dep + ".zip")
        if not archive.is_file():
            archive = work / (dep + ".zip")
            download(f"https://thunderstore.io/package/download/{dep.replace('-', '/')}/", archive)
        with zipfile.ZipFile(archive) as package:
            if dep.startswith("denikson-BepInExPack_Valheim-"):
                package.extractall(work / "loader")
                shutil.copytree(work / "loader/BepInExPack_Valheim", payload, dirs_exist_ok=True)
                continue
            for name in package.namelist():
                if name.endswith(".dll"):
                    dest = bep / "plugins" / Path(name).name
                    with dest.open("xb") as out:
                        with package.open(name) as src:
                            shutil.copyfileobj(src, out)
    build = MOD / "bin/Release/net48"
    shutil.copy(build / "AllInOne.dll", bep / "plugins")
    shutil.copy(build / "AllInOne.Preloader.dll", bep / "patchers")
    (bep / "config/Anonymous.AllInOne.cfg").write_text("[Display.Menu]\nLogLevel = Info\n")
    # Exercise the actual pack presets through the normal defaults loader.
    defaults = profile["configs"]["Anonymous.AllInOne.defaults.cfg"]
    production = defaults["Production"]
    death = defaults["Death"]
    rates = {key: production[key] for key in ("ProductionCapacity", "ProductionSpeed")}
    (bep / "config/Anonymous.AllInOne.defaults.cfg").write_text(
        "[Production]\n" + "".join(f"{key} = {value}\n" for key, value in rates.items()) +
        "[Death]\n" + "".join(f"{key} = {str(value).lower()}\n" for key, value in death.items()) +
        "[World.Spawning]\nRules = " + defaults["World.Spawning"]["Rules"] + "\n")
    for filename in ("MonsterLabZ.cfg", "org.bepinex.plugins.creaturelevelcontrol.cfg"):
        (bep / "config" / filename).write_text("".join(
            f"[{name}]\n" + "".join(f"{key} = {value}\n" for key, value in section.items())
            for name, section in profile["configs"][filename].items()))
    if docker("info", "--format", "{{.Architecture}}") in ("arm64", "aarch64"):
        shutil.copy(Path(__file__).with_name("mono-map.c"), payload)
    return payload, rates


START = r"""
set -eu
cp -R /payload/. .
if [ -f mono-map.c ]; then
    gcc -O2 -fPIC -shared mono-map.c -o mono-map.so
    export LD_PRELOAD=./mono-map.so
fi
mkdir -p ~/.steam/sdk64
ln -sf "$PWD/linux64/steamclient.so" ~/.steam/sdk64/steamclient.so
export DOORSTOP_ENABLED=1 DOORSTOP_TARGET_ASSEMBLY=./BepInEx/core/BepInEx.Preloader.dll
export LD_LIBRARY_PATH="./linux64:./doorstop_libs:${LD_LIBRARY_PATH:-}" LD_PRELOAD=${LD_PRELOAD:+$LD_PRELOAD:}libdoorstop_x64.so SteamAppId=892970
exec ./valheim_server.x86_64 -nographics -batchmode -name AIO-Test -world Smoke -port 2456 -public 0 -backups 0 -password "$TEST_PASSWORD" -savedir /tmp/aio -logFile -
"""


def logs(cid):
    return subprocess.check_output([*DOCKER, "logs", cid], stderr=subprocess.STDOUT,
                                   timeout=30, text=True, errors="replace")


def check_errors(output):
    failures = re.findall(
        r"^.*(?:\[(?:Error|Fatal)\s*:|Caught fatal signal|\w+Exception:|"
        r"Patch failed:|patches failed\.|Could not load \[|\d+ skipped, [1-9]\d* failed).*$",
        output, re.MULTILINE)
    if failures:
        raise SystemExit(f"Server reported {len(failures)} errors:\n" + "\n".join(failures[:10]))


def verify_spawns(cid, config):
    settings = configparser.ConfigParser(interpolation=None, strict=False)
    settings.read_string(config)
    # BepInEx escapes quotes inside string values when saving the live file.
    rules = json.loads(settings["World.Spawning"]["Rules"].replace(r'\"', '"'))
    enabled = {row["PrefabName"]: row.get("Enabled", True) for row in rules.values()}
    if not settings.getboolean("World.Spawning", "Enabled") or not enabled.get("ML_BlueMistile_Passive"):
        raise SystemExit("Expected the Mistlands Blue Mistile spawn to remain enabled")
    for name in ("ForestSpider", "FrostSpider", "FrigidSpider"):
        if enabled.get(name) is not False:
            raise SystemExit(f"Expected disabled AllInOne spawn for {name}")
    monsters = configparser.ConfigParser(interpolation=None, strict=False)
    monsters.read_string(docker("exec", cid, "cat", "BepInEx/config/MonsterLabZ.cfg"))
    for name in ("enemy_jumpingspider", "enemy_treespider"):
        # Unbound sections survive a save too. Only registered entries have a biome.
        if monsters.get(name, "Biome", fallback=None) != "Meadows" or monsters[name]["Spawn"] != "Disabled":
            raise SystemExit(f"Expected registered, disabled MonsterLabZ spawn for {name}")
    print("Dedicated spider spawn settings and Blue Mistile verified.")


def verify_loot(cid):
    config = docker("exec", cid, "cat", "BepInEx/config/org.bepinex.plugins.creaturelevelcontrol.cfg")
    settings = configparser.ConfigParser(interpolation=None, strict=False)
    settings.read_string(config)
    section = settings["3 - Loot"]
    for key, expected in (("Loot system to be used", "Linear"),
                          ("Chance for additional loot per star for creatures", "100"),
                          ("Chance for additional loot per star for bosses", "100")):
        # Orphan keys keep their input values but do not have a generated description.
        if section.get(key) != expected or not re.search(r"^#.*\n" + re.escape(key) + r"\s*=", config, re.MULTILINE):
            raise SystemExit(f"Missing or unexpected registered CLLC setting: {key}")
    print("Dedicated linear loot and per-star chances verified.")


def verify(cid, manifest, rates, reloading=False):
    version = manifest["version_number"]
    required = [
        f"[AllInOne.Preloader {version}.0]",
        "Patching [SoftReferenceableAssets] with [AllInOne.Preloader.SoftReferenceCompatibility]",
        "Loading [Jotunn ", f"AllInOne v{version} loaded (server).",
        f"Loading [AllInOne Portal Map Server {version}]",
        " loaded, 0 skipped, 0 failed)", "Game server connected", "Temporary torch registered on the hammer.",
        "ZNet.LoadWorld: Smoke" if reloading else "Load world: Smoke",
        "Opened Steam server", "ZDOMan.LoadChunks done [" if reloading else "Genloc duration:",
    ]
    deadline = time.monotonic() + 480
    while True:
        output = logs(cid)
        check_errors(output)
        missing = [mark for mark in required if mark not in output]
        if docker("inspect", "--format", "{{.State.Running}}", cid) != "true" or time.monotonic() > deadline:
            print("\n".join(output.splitlines()[-15:]))
            raise SystemExit(f"Server stopped or timed out. Missing: {missing}")
        if not missing:
            config = docker("exec", cid, "cat", "BepInEx/config/Anonymous.AllInOne.cfg")
            verify_spawns(cid, config)
            verify_loot(cid)
            if not re.search(r"^InstantLootDrop *= *true\s*$", config, re.MULTILINE):
                raise SystemExit("Dedicated instant loot default missing or disabled")
            for key, value in (("WildHighlight", "true"), ("WildHighlightRange", "15"), ("WildHighlightKey", "LeftAlt")):
                if not re.search(rf"^{key} *= *{value}\s*$", config, re.MULTILINE):
                    raise SystemExit(f"Missing or unexpected wilderness highlight default for {key}")
            print("Dedicated wilderness highlight defaults verified.")
            for key, value in (("TeamRescue", "true"), ("RescueContributionPercent", "50"),
                               ("ReviveHealthPercent", "50"),
                               ("WoundedSeconds", "30"), ("InterruptOnDamage", "false")):
                if not re.search(rf"^{key} *= *{value}\s*$", config, re.MULTILINE):
                    raise SystemExit(f"Dedicated rescue preset mismatch for {key}")
            print("Dedicated rescue verified: 50% health, 30s wounded, damage does not interrupt.")
            for key, value in rates.items():
                match = re.search(rf"^{key}\s*=\s*([\d.]+)\s*$", config, re.MULTILINE)
                if not match or float(match.group(1)) != value:
                    raise SystemExit(f"Dedicated production preset mismatch for {key}, expected {value}")
                print(f"Dedicated preset verified: {key} = {value}")
            for line in output.splitlines():
                if any(mark in line for mark in ("Valheim Version:", "loaded (server).",
                        "Critical gameplay patches", "Chainloader startup complete", "[Warning:",
                        "ZDOMan.LoadChunks verified", "ZDOMan.LoadChunks done [",
                        "Game server connected", "Genloc duration:")):
                    print(line)
            return
        time.sleep(2)


def run_server(refresh=False, serve=False, reload_world=False):
    if not SOCKET.is_socket():
        raise SystemExit(f"Local Docker unavailable at {SOCKET}. Start OrbStack on macOS.")
    manifest = json.loads((MOD / "package/manifest.json").read_text(encoding="utf-8"))
    signal.signal(signal.SIGTERM, lambda *_: sys.exit(143))
    with tempfile.TemporaryDirectory(prefix="valheim-test-") as scratch:
        work = Path(scratch).resolve()
        if refresh or not docker("image", "ls", "-q", SERVER):
            install(work)
        payload, rates = stage(work, manifest)
        password = secrets.token_hex(6)
        options = ["--ulimit", "core=0", "-e", f"TEST_PASSWORD={password}"]
        if serve:
            options += ["-p", "127.0.0.1:2456-2458:2456-2458/udp"]
        for reloading in ([False, True] if reload_world else [False]):
            start = START
            if reloading:
                # New container, same saved world. No startup state, log output
                # or runtime-generated binaries carry over from the first run.
                payload = payload.rename(work / "reload")
                start = "set -eu\ncp -R /payload/saved /tmp/aio\n" + START
                print("Reloading the saved test world in a fresh container...", flush=True)
            else:
                print("Starting local Valheim dedicated server...", flush=True)
            with container(SERVER, payload, start, *options) as cid:
                verify(cid, manifest, rates, reloading)
                if serve:
                    print(f"Join 127.0.0.1:2456 with password {password}. Ctrl+C to stop and clean up.", flush=True)
                    subprocess.run([*DOCKER, "logs", "-f", "--tail", "0", cid], check=True)
                    raise SystemExit("Server exited unexpectedly")
                # Some rules are only evaluated on the first running world tick.
                time.sleep(5)
                docker("stop", "-s", "SIGINT", "-t", "60", cid, timeout=75)
                output = logs(cid)
                check_errors(output)
                if docker("wait", cid) != "0" or "World save (5/5) done" not in output:
                    print("\n".join(output.splitlines()[-25:]))
                    raise SystemExit("Server failed to save and shut down cleanly")
                if reload_world and not reloading:
                    docker("cp", f"{cid}:/tmp/aio", str(payload / "saved"))
    print("Dedicated startup, world generation, save and shutdown passed. Multiplayer not tested.")
