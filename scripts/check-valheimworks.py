"""Check both embedded catalogs and the low-poly mesh before packaging."""
import json
import re
import struct
from pathlib import Path
from collections import Counter

root = Path(__file__).resolve().parents[1] / "src/ValheimWorks"


def unique(pairs):
    result = dict(pairs)
    assert len(pairs) == len(result), "Duplicate localization keys"
    assert all(isinstance(v, str) and v.strip() for v in result.values())
    return result


def catalog(code):
    return json.loads((root / "Localization/Translations" / (code + ".json")).read_text(), object_pairs_hook=unique)


def placeholders(value):
    return Counter(re.findall(r"\{\d+[^}]*\}|\$[a-zA-Z0-9_]+|</?[^>]+>", value))


en, zh = catalog("en"), catalog("zh")
assert en.keys() == zh.keys(), en.keys() ^ zh.keys()
for key in en:
    assert placeholders(en[key]) == placeholders(zh[key]), key
sources = "\n".join(p.read_text() for p in root.rglob("*.cs") if not {"bin", "obj"}.intersection(p.parts))
tokens = set(re.findall(r"\$(vw_\w+)", sources + "\n" + "\n".join(en.values())))
used = {"token." + key for key in tokens}
used.update(re.findall(r'Loc\.T\("([^"]+)"', sources))
for call in re.findall(r'Loc\.Describe\(([^)]*)\)', sources):
    used.update(re.findall(r'"([^"]+)"', call))
assert used == en.keys(), used ^ en.keys()
assert not re.search(r"[\u4e00-\u9fff]", sources), "Move player text to the JSON catalogs"
print(f"ValheimWorks: {len(en)} keys per language, references and placeholders match.")

expected = {
    "foundry": "wood stone frame pot melt embers stream copper tin far",
    "kettle": "wood stone frame stir liquid embers far",
    "kneader": "wood frame paddle gear dough far",
    "prep": "wood frame knife roller dough far",
    "fish": "wood frame knife fillet far",
}


def read_parts(mesh):
    def number():
        return int.from_bytes(mesh.read(4), "little")

    assert number() == 1
    parts = {}
    for _ in range(number()):
        name = mesh.read(mesh.read(1)[0]).decode()
        count = number()
        name, _, pivot = name.partition("@")
        if pivot:
            coords = list(map(float, pivot.split(",")))
            assert len(coords) == 3 and all(abs(c) < 4 for c in coords)
        assert 0 < count < 65536 and name not in parts
        vertices = struct.iter_unpack("<fffff", mesh.read(count * 20))
        assert all(max(map(abs, (x, y, z))) <= 4 and 0 <= u <= 1 and 0 <= v <= 1 for x, y, z, u, v in vertices)
        size = number()
        assert size > 0 and size % 3 == 0 and max(struct.unpack(f"<{size}H", mesh.read(size * 2))) < count
        parts[name] = size // 3
    assert not mesh.read(1)
    return parts


for model, names in expected.items():
    with (root / f"Resources/{model}.mesh").open("rb") as file:
        parts = read_parts(file)
    assert set(parts) == set(names.split()), (model, parts)
    far = parts.pop("far")
    near = sum(parts.values())
    assert far < near
    icon = (root / f"Resources/{model}.png").read_bytes()
    assert struct.unpack(">II", icon[16:24]) == (128, 128)
    print(f"{model} triangles: near {near}, far {far}.")
