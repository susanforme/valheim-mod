"""Validate ImmersiveTrader's two standalone dictionaries and generated UI keys."""
from pathlib import Path
import json
import re

root = Path(__file__).resolve().parents[1] / "src/ImmersiveTrader"
resources = root / "Resources"


def unique(entries):
    words = dict(entries)
    assert len(entries) == len(words), "Duplicate translation key"
    assert all(isinstance(v, str) and v.strip() for v in words.values()), "Empty translation"
    return words


files = [resources / f"ImmersiveTrader.Translations.{lang}.json" for lang in ("English", "Chinese")]
assert set(resources.glob("ImmersiveTrader.Translations.*.json")) == set(files)
en, zh = [json.loads(path.read_text(), object_pairs_hook=unique) for path in files]
assert en.keys() == zh.keys(), en.keys() ^ zh.keys()
parts = re.compile(r"\{\w+(?:[,:][^}]*)?\}|</?[A-Za-z][^<>]*>|\$\w+", re.ASCII)
for key in en:
    assert sorted(parts.findall(en[key])) == sorted(parts.findall(zh[key])), key

# Literal Tr calls and the keys passed to the item and animal registration helpers.
literal = r'("(?:[^"\\]|\\.)*")'
calls = re.compile(r'\bTr\.(?:T|N|F|Text|ChineseText)\(' + literal + r'\s*[,)]')
needed = set()
for path in root.rglob("*.cs"):
    if "obj" in path.parts:
        continue
    source = path.read_text()
    needed.update(json.loads(value) for value in calls.findall(source))
    for section, name in re.findall(r'\b(?:[Cc]onfig\.Bind|Number)\("([^"]+)", "([^"]+)"', source):
        needed.update(["section::" + section, f"config::{section}::{name}"])
    needed.update(json.loads(value) for value in re.findall(r'new ConfigDescription\(' + literal, source) if value != '""')
    if path.name == "ActivitySettings.cs":
        for biome, body in re.findall(r'Targets\("([^"]+)", ([^;]+)\);', source):
            section = "Settings - Hunting tasks - Tasks " + biome
            needed.add("section::" + section)
            for prefab in re.findall(r'\("(\w+)", \d+\)', body):
                needed.add(f"config::{section}::{prefab}")
                needed.add(f"Kills needed for a new {prefab} task, before the reputation discount.")
    if path.name.endswith("Gear.cs"):
        needed.update(json.loads(value) for value in re.findall(r'(?:Name|Desc)En = ' + literal, source))
    if path.name == "PackText.cs":
        needed.update(json.loads(value) for value in re.findall(r'Add\("\$td_juki_\w+", ' + literal, source))

for path in resources.glob("ImmersiveTrader.Armor.*.json"):
    data = json.loads(path.read_text())
    for item in data["pieces"]:
        text = item.get("text", {})
        assert set(text) <= {"English"}, path
        fields = text.get("English", item)
        needed.update([fields["name"], fields["description"]])
    effect = data.get("setBonus", {}).get("effect")
    if effect:
        needed.update([effect["name"], effect["tooltip"]])

for line in (resources / "ImmersiveTrader.Wiki.wiki-en.txt").read_text().splitlines():
    source = re.sub(r"^(?:== |# )", "", line).strip()
    if source and source not in zh:
        needed.add("wiki::" + source)
assert not needed - en.keys(), sorted(needed - en.keys())
print(f"ImmersiveTrader: {len(en)} matching keys, {len(needed)} referenced entries, placeholders and tags checked.")
