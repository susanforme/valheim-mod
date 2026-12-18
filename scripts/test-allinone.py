"""Build and run offline checks. Real Valheim sessions are a separate acceptance step."""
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
    args = parser.parse_args()
    options = ["-c", "Release"]
    if args.no_restore:
        options.append("--no-restore")
    for check in ("check-allinone-localization.py", "check-allinone-planting.py", "check-allinone-upgrade.py", "check-allinone-skills.py", "check-allinone-domains.py"):
        subprocess.run([sys.executable, str(SCRIPTS / check)], cwd=ROOT, check=True)
    subprocess.run(["dotnet", "build", "src/AllInOne/AllInOne.csproj", *options], cwd=ROOT, check=True)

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
