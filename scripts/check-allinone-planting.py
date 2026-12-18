"""Compare the integrated definitions against the pre-migration 1.21.4 catalog."""
import json
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
aio = root / "src/AllInOne"
flora = aio / "Features/Farming/Flora"
reference = (aio / "PlantEverything.md").read_text()
ids = re.findall(r"^\| .*? \| .*? \| `(\w+)` \|$", reference, re.M)
assert len(set(ids)) == 29
source = (flora / "StaticContent.cs").read_text()
pieces = source.split("List<PieceDB> BuiltInPieces", 1)[1].split("List<PieceDB> GeneratePieceRefs", 1)[0]
saplings = source.split("List<SaplingDB> GenerateCustomSaplingRefs", 1)[1].split("List<SaplingDB> GenerateVanilla", 1)[0]
for section, expected in [(pieces, ids[:25]), (saplings, ids[25:])]:
    actual = re.findall(r'key = "(\w+)"', section)
    assert set(actual) >= set(expected), set(expected) - set(actual)
    assert len(actual) == len(set(actual)), "Duplicate cultivator recipe"

native = re.findall(r'`(\w+)`', reference.split("## 保留的原版条目")[1])
assert len(set(native)) == 21
for name in native:
    assert f'"{name}"' in source, name
for language in ("en", "zh"):
    translations = json.loads((aio / f"Localization/Translations/{language}.json").read_text())
    for key in ids:
        definition = (pieces + saplings).split(f'key = "{key}"', 1)[1].split('key = "', 1)[0]
        alias = re.search(r'\bName = "(\w+)"', definition)
        name = alias[1] if alias else key.replace("_", "")
        assert translations[f"token.pe{name}Name"], (key, language)

defaults = json.loads((root / "profiles/valheim.json").read_text())["configs"]["Anonymous.AllInOne.defaults.cfg"]
general = defaults["Farming.Flora.General"]
assert general["EnableMiscFlora"] and general["EnableDebris"]
assert set(ids).isdisjoint(general.get("DisabledResourceNames", "").split(","))
assert defaults["Farming.Flora.Berries"]["BlueberryCost"] == 5
print("PlantEverything 1.21.4: 25 resources, 4 custom saplings, 21 native entries and both name catalogs passed.")
