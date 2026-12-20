"""Build AllInOne, run offline checks and start a disposable local dedicated server."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "scripts"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--historical-yaml", action="store_true",
                        help="Also compare all creature properties with the standalone pack at 95ac17d")
    parser.add_argument("--no-restore", action="store_true", help="Use previously restored packages")
    parser.add_argument("--jobs", type=int, default=3)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--offline-only", action="store_true", help="Skip Docker and report incomplete acceptance")
    mode.add_argument("--server-only", action="store_true", help="Build and test the server without offline projects")
    mode.add_argument("--reload-world", action="store_true", help="Restart the test server to verify chunk loading from its own save")
    mode.add_argument("--serve", action="store_true", help="Build and keep a loopback server open until Ctrl+C")
    parser.add_argument("--refresh-server", action="store_true", help="Download the current public Steam server again")
    args = parser.parse_args()
    if args.offline_only and args.refresh_server:
        parser.error("--refresh-server requires a server run")
    options = ["-c", "Release"]
    if args.no_restore:
        options.append("--no-restore")
    for check in ("check-allinone-localization.py", "check-allinone-planting.py", "check-allinone-upgrade.py", "check-allinone-skills.py", "check-allinone-domains.py"):
        subprocess.run([sys.executable, str(SCRIPTS / check)], cwd=ROOT, check=True)
    subprocess.run(["dotnet", "build", "src/AllInOne/AllInOne.csproj", *options], cwd=ROOT, check=True)

    if not (args.server_only or args.serve):
        run_offline(args, options)
    if args.offline_only:
        print("Docker dedicated server and multiplayer not tested.")
        return
    sys.dont_write_bytecode = True
    from valheim_server import run_server
    run_server(args.refresh_server, args.serve, args.reload_world)


def run_offline(args, options):
    def run(project):
        command = ["dotnet", "run", "--project", str(project), *options]
        data = None
        if project.stem == "MigrationTests" and args.historical_yaml:
            data = subprocess.check_output(
                ["git", "show", "95ac17d:profiles/config/LetMeTameYou_DefaultTameList.yml"], cwd=ROOT)
            command += ["--", "--historical-yaml"]
        result = subprocess.run(command, cwd=ROOT, input=data, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        return project.stem, result.returncode, result.stdout.decode(errors="replace")

    projects = sorted(SCRIPTS.glob("*Tests/*Tests.csproj"))
    failures = []
    with ThreadPoolExecutor(max_workers=args.jobs) as pool:
        for name, code, output in pool.map(run, projects):
            print(f"[{name}] {output.strip()}", flush=True)
            if code:
                failures.append(name)
    if failures:
        raise SystemExit("Failed: " + ", ".join(failures))
    print(f"{len(projects)} offline test projects passed.")


if __name__ == "__main__":
    main()
