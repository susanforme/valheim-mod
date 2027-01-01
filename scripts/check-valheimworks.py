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
    "repair": "bench far",
}


sizes = {"foundry": (3,2), "kettle": (3,2), "kneader": (3,2), "prep": (2,1), "fish": (2,2), "repair": (2,1)}


def check_stone(model, vertices, indices):
    # The exporter splits vertices at UV seams. Weld by position before checking edges.
    points = [tuple(round(n, 5) for n in v[:3]) for v in vertices]
    if model == "foundry":
        footprint = {(x, z) for x, y, z in points if y == 0}
        assert footprint == {(x, z) for x in (-1.5, 1.5) for z in (-1, 1)}, footprint
    edges = Counter()
    for i in range(0, len(indices), 3):
        triangle = [points[j] for j in indices[i:i+3]]
        # The vault starts at 1.414 m, just inside the cap stones at the top of each pier.
        if model == "foundry" and not all(y == 1.414 or y > 1.43 for _, y, _ in triangle):
            continue
        # The kettle ring sits on the new 24 cm base. Its bottom is at the
        # same height as the top of the flags, but the flags have no radial faces.
        if model == "kettle" and any(abs(x) > .82 or abs(z) > .82 or y < .24 for x,y,z in triangle):
            continue
        for j, a in enumerate(triangle):
            edges[tuple(sorted((a, triangle[j-1])))] += 1
    # Closed kettle ring or closed barrel vault, including both springing faces.
    assert edges and set(edges.values()) == {2}, (model, "open or overlapping masonry")
    neighbours = {}
    for a,b in edges:
        neighbours.setdefault(a, set()).add(b)
        neighbours.setdefault(b, set()).add(a)
    pending = [next(iter(neighbours))]
    while pending:
        pending.extend(neighbours.pop(pending.pop(), ()))
    assert not neighbours, (model, "detached stones")


def read_parts(mesh, model):
    def number():
        return int.from_bytes(mesh.read(4), "little")

    assert number() == 1
    parts = {}
    width, depth = sizes[model]
    corners = {(sx*width/2, sz*depth/2) for sx in (-1,1) for sz in (-1,1)}
    bases = {True:set(), False:set()}
    for _ in range(number()):
        name = mesh.read(mesh.read(1)[0]).decode()
        count = number()
        name, _, pivot = name.partition("@")
        coords = (0,0,0)
        if pivot:
            coords = list(map(float, pivot.split(",")))
            assert len(coords) == 3 and all(abs(c) < 4 for c in coords)
        assert 0 < count < 65536 and name not in parts
        vertices = list(struct.iter_unpack("<fffff", mesh.read(count * 20)))
        assert all(max(map(abs, (x, y, z))) <= 4 and 0 <= u <= 1 and 0 <= v <= 1 for x, y, z, u, v in vertices)
        size = number()
        indices = struct.unpack(f"<{size}H", mesh.read(size * 2))
        assert size > 0 and size % 3 == 0 and max(indices) < count
        if name == "stone":
            check_stone(model, vertices, indices)
        for x,y,z,_,_ in vertices:
            px,py,pz = x+coords[0],y+coords[1],z+coords[2]
            assert abs(px) <= width/2+1e-5 and abs(pz) <= depth/2+1e-5, (model,name,px,pz)
            if name in ("gear","paddle","stir") or name == "dough" and model == "kneader":
                radius = (x*x+z*z)**.5
                assert abs(coords[0])+radius <= width/2 and abs(coords[2])+radius <= depth/2
            if abs(py)<1e-5:
                bases[name=="far"].add((round(px,5),round(pz,5)))
        parts[name] = size // 3
    assert all(corners <= pts for pts in bases.values()), (model, "base corners missing")
    assert not mesh.read(1)
    return parts


for model, names in expected.items():
    with (root / f"Resources/{model}.mesh").open("rb") as file:
        parts = read_parts(file, model)
    assert set(parts) == set(names.split()), (model, parts)
    far = parts.pop("far")
    near = sum(parts.values())
    assert far < near
    icon = (root / f"Resources/{model}.png").read_bytes()
    assert struct.unpack(">II", icon[16:24]) == (128, 128)
    print(f"{model} triangles: near {near}, far {far}.")
