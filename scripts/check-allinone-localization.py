"""Check the embedded AllInOne catalogs and literal C# translation references."""

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "src" / "AllInOne"
CATALOGS = ROOT / "Localization" / "Translations"


def unique_strings(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate key: {key}")
        if not key.strip() or not isinstance(value, str) or not value.strip():
            raise ValueError(f"Expected non-empty text: {key}")
        result[key] = value
    return result


def read(language):
    path = CATALOGS / f"{language}.json"
    return json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_strings)


def placeholders(text):
    return set(re.findall(r"\{\d+[^}]*\}|\$\d+|\$[A-Za-z][A-Za-z0-9_]*", text))


def references(path, text):
    # Skip concatenated keys here. Check common module wrappers below.
    yield from re.findall(r'(?:Loc\.(?:T|Comment)|LocalizedDescription)\("([^"]+)"\s*[,)]', text)
    yield from re.findall(r'const string Draft\w+ = "(TransportAdmin\.[^"]+)"', text)
    if "World" in path.parts and "Terrain" in path.parts:
        for module, group, key in re.findall(r'ExtensionSettings\.Bind\("(DryPits|HearthBelow)", "([^"]+)", "([^"]+)"', text):
            yield f"{module}.{group}.group"
            yield f"{module}.{group}.{key}.name"
            yield f"{module}.{group}.{key}.help"
        if path.name == "CaveSettings.cs":
            for key in re.findall(r'ExtensionSettings\.Bind\("CommunityPatch", "Fixes", "([^"]+)"', text):
                yield f"CommunityPatch.Fixes.{key}.name"
                yield f"CommunityPatch.Fixes.{key}.help"
        if path.name == "TerrainReport.cs":
            for method in re.findall(r'\(typeof\(\w+\), "(\w+)"\)', text):
                yield f"cave.report.{method}"
    if "Network" in path.parts:
        for section, key in re.findall(r'ExtensionSettings\.Bind\("Network",\s*"([^"]+)",\s*"([^"]+)"', text):
            yield f"Network.{section}.group"
            yield f"Network.{section}.{key}.name"
            yield f"Network.{section}.{key}.help"
    if "CommunityPatch" in path.parts:
        # ExtensionSettings.Bind constructs these IDs at runtime, including punctuation.
        bindings = re.findall(r'ExtensionSettings\.Bind\("CommunityPatch",\s*"([^"]+)",\s*"([^"]+)"', text)
        if path.name == "Rules.cs":
            groups = dict(re.findall(r'const string (\w+) = "([^"]+)";', text))
            for group, key in re.findall(r'ExtensionSettings\.Bind\("CommunityPatch",\s*(\w+),\s*"([^"]+)"', text):
                bindings.append((groups[group], key))
            for key, group in re.findall(r'\bFix\("([^"]+)"(?:,\s*(\w+)\s*(?=[,)]))?', text):
                bindings.append((groups[group or "correctness"], key))
            bindings.extend((groups["performance"], k) for k in re.findall(r'\bBudget\("([^"]+)"', text))
        if path.name == "Performance.cs":
            bindings.extend(("Fixes", k) for k in re.findall(r'\bFix\("([^"]+)"', text))
        for section, key in bindings:
            yield f"CommunityPatch.{section}.group"
            yield f"CommunityPatch.{section}.{key}.name"
            yield f"CommunityPatch.{section}.{key}.help"
    for token in re.findall(r'\$((?:hearthbelow_|lu_|hooked_|vapok_mod_|mod_betterarchery_|tag_bes_|aio_|vnei_|aaa_|exsl_|allinone_reclaim_|pe[A-Z])\w+)\b', text):
        yield "token." + token
    if "Skills" in path.parts and "Player" in path.parts:
        for skill in re.findall(r': base\((?:\d+|SkillPairs\.\w+), "(\w+)",', text):
            yield f"token.tag_skill_{skill}_bal"
            yield f"token.tag_skill_{skill}_bal_description"
            yield f"ImpactfulSkills.SkillRates.{skill}SkillGainRate.name"
            yield f"ImpactfulSkills.SkillRates.{skill}SkillGainRate.help"
    if "Crafting" in path.parts and "Tracking" in path.parts:
        for key in re.findall(r'GetText\("([^"]+)"\s*\)', text):
            yield "pins." + key
    if "Building" in path.parts and "Terrain" in path.parts:
        for key in re.findall(r'RampText.Get\("([^"]+)"\s*[,)]', text):
            yield "token." + key
        if path.name in {"ClutterCatalog.cs", "RockBootstrap.cs"}:
            prefix = "clutter_" if path.name == "ClutterCatalog.cs" else "piece_hoe_rock_"
            for names in re.findall(r'\b(?:Bundle)?PrefabNames\s*=\s*new string\[\d*\]\s*\{([^}]+)\}', text):
                for name in re.findall(r'"(\w+)"', names):
                    yield "token." + prefix + name.lower()
    if "Flora" in path.parts and path.name == "StaticContent.cs":
        # PieceDB.Name defaults to key. Match the outer initializer even for nested resource lists.
        for _, body in re.findall(r'new PieceDB\s*\n([ \t]*)\{(.*?)^\1\}', text, re.M | re.S):
            name = re.search(r'\bName\s*=\s*"(\w+)"', body) or re.search(r'\bkey\s*=\s*"(\w+)"', body)
            if name:
                yield "token.pe" + name[1] + "Name"
                yield "token.pe" + name[1] + "Description"
    if "Storage" in path.parts:
        for key in re.findall(r'GetRelevantTranslation\([^,]+, "([^"]+)"\)', text):
            yield "token.quickstackstore_" + key.lower()
    if "Transport" in path.parts:
        for key in re.findall(r'"\$(tc_\w+)"', text):
            yield "transport." + key


def main():
    errors = []
    expected = {CATALOGS / name for name in ("en.json", "zh.json")}
    if set((ROOT / "Localization").rglob("*.json")) != expected:
        errors.append("Expected only Localization/Translations/{en,zh}.json")
    en, zh = read("en"), read("zh")
    for key in sorted(en.keys() ^ zh.keys()):
        errors.append(f"Missing {'zh' if key in en else 'en'}: {key}")
    for key in sorted(en.keys() & zh.keys()):
        if placeholders(en[key]) != placeholders(zh[key]):
            errors.append(f"Placeholders differ: {key}")
        # Configuration help contains literal examples, e.g. prefab tokens.
        # In live hints Valheim will swallow adjacent Chinese punctuation.
        if not key.endswith(".help") and not key.startswith("ExtraSlots."):
            for language, text in (("en", en[key]), ("zh", zh[key])):
                if re.search(r"\$[A-Za-z][A-Za-z0-9_]*[^\x00-\x7f]", text):
                    errors.append(f"{language}: missing separator after game token in {key}")
    for path in sorted(ROOT.rglob("*.cs")):
        if {"obj", "bin"} & set(path.parts):
            continue
        text = path.read_text(encoding="utf-8-sig")
        for key in sorted(set(references(path, text)) - en.keys()):
            errors.append(f"{path.relative_to(ROOT)}: missing {key}")
        for number, line in enumerate(text.splitlines(), 1):
            if line.lstrip().startswith("//"):
                continue
            if re.search(r'"[^"\n]*[\u3400-\u9fff][^"\n]*"|\bLoc\.F\(', line):
                errors.append(f"{path.relative_to(ROOT)}:{number}: use Loc.T")
    if errors:
        raise SystemExit("\n".join(errors))
    print(f"AllInOne: {len(en)} keys per language, matching placeholders and literal references.")


if __name__ == "__main__":
    main()
