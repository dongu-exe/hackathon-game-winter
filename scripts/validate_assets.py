"""Validate deliverable geometry, real-unit dimensions, references and scene layout."""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODELS = ROOT / "SourceAssets" / "models"
catalog = json.loads((MODELS / "trees" / "catalog.json").read_text())
assert {'oak', 'maple', 'birch', 'pine', 'spruce'} <= {a['id'] for a in catalog['assets']}


def validate(path):
    data = json.loads(path.read_text())
    ids = [e["uuid"] for e in data["elements"]]
    references = []
    groups = []
    def visit(nodes):
        for node in nodes:
            if isinstance(node, str): references.append(node)
            else:
                groups.append(node['uuid'])
                visit(node['children'])
    visit(data['outliner'])
    assert len(groups) == len(set(groups)), path
    assert len(ids) == len(set(ids)) == len(references) and set(ids) == set(references), path
    assert data["meta"]["model_format"] == "free", path
    triangles = 0

    for element in data["elements"]:
        if element["type"] == "cube":
            assert all(b > a for a, b in zip(element["from"], element["to"])), element["name"]
            triangles += 12
            continue

        for vertex in element["vertices"].values():
            assert len(vertex) == 3 and all(math.isfinite(v) for v in vertex), element["name"]

        for face in element["faces"].values():
            keys = face["vertices"]
            assert len(keys) >= 3 and len(keys) == len(set(keys)), element["name"]
            assert all(key in element["vertices"] for key in keys), element["name"]
            triangles += len(keys) - 2

    obj = path.with_suffix(".obj")
    assert obj.exists() and obj.with_suffix(".mtl").exists(), path
    vertices = 0
    faces = []

    for line in obj.read_text().splitlines():
        if line.startswith("v "):
            vertices += 1
        elif line.startswith("f "):
            faces.append([int(token.split("/", 1)[0]) for token in line.split()[1:]])

    assert all(1 <= i <= vertices for face in faces for i in face), obj
    assert len(faces) == triangles and all(len(face) == 3 for face in faces), obj
    return data, triangles


for asset in catalog["assets"]:
    if isinstance(asset['files'], list):
        assert all((MODELS / 'trees' / name).exists() for name in asset['files'])
        continue
    path = MODELS / "trees" / asset["files"]["bbmodel"]
    data, triangles = validate(path)
    verts = [v for e in data["elements"] for v in e["vertices"].values()]
    assert abs(min(v[1] for v in verts)) < 0.0001, path
    assert triangles == asset["triangles"], path
    assert 8 <= max(v[1] for v in verts) <= 20, path
    print(asset["id"], triangles, "triangles; pivot at ground")

for name in ("donbass_arena_1to1", "park_environment"):
    data, triangles = validate(MODELS / "donbass-arena" / f"{name}.bbmodel")
    print(name, triangles, "triangles")

layout = json.loads((MODELS / "donbass-arena" / "park_layout.json").read_text())
assert len(layout["trees"]) == 281
asset_ids = {a["id"] for a in catalog["assets"]}
assert all(p["assetId"] in asset_ids and p["scale"] > 0 for p in layout["trees"])
print("281 valid placements reference five saved assets")

character, triangles = validate(MODELS / "characters/male-190/male-190.bbmodel")
verts = [v for e in character["elements"] for v in e["vertices"].values()]
assert abs(min(v[1] for v in verts)) < .00001
assert abs(max(v[1] for v in verts) - 1.90) < .00001
print("male-190", triangles, "triangles; height exactly 1.90 m")

ball, triangles = validate(MODELS / "props/football/football.bbmodel")
assert len(layout["balls"]) == 3
assert max(p["y"] for p in layout["trees"]) > 5
print("Rolling terrain and three standalone footballs valid")

assert {w["id"] for w in layout["waterBodies"]} == {"Lake", "Cascade", "Ball fountain"}
for water in layout["waterBodies"]:
    assert len(water["outline"]) >= 4
print("Three water contours exported for invisible collision barriers")

assert layout["furniture"]
assert all(item["pathClearance"] >= item["radius"] + .6 for item in layout["furniture"])
for item in layout["furniture"]:
    assert not (-219 < item["x"] < -153 and -64 < item["z"] < -24), ("Cascade steps", item)
print("Street furniture clears every path by at least 0.6 m beyond its footprint")

bench = MODELS / "forged-figures-park/Bench.bbmodel"
_, triangles = validate(bench)
assert bench.read_bytes() == (MODELS / "SharedWinter/park_bench.bbmodel").read_bytes()
assert bench.with_suffix(".obj").read_bytes() == (ROOT / "Assets/Art/Models/ForgedFiguresPark/Bench.obj").read_bytes()
print("Shared bench", triangles, "triangles; source and Unity export match")


def check_walkways(folder, model):
    layout = json.loads((MODELS / folder / "layout.json").read_text())
    for path in model["elements"]:
        if path["name"] != "Cleared walkway":
            continue
        for item in layout["lamps"] + layout["benches"]:
            x, z = item["x"], item["z"]
            dx, dz = (.32, .32)
            if "yaw" in item:
                dx, dz = (.4, 1) if item["yaw"] % 180 else (1, .4)
            assert (x + dx < path["from"][0] or x - dx > path["to"][0] or
                    z + dz < path["from"][2] or z - dz > path["to"][2]), (folder, item, path["name"])


for asset in json.loads((MODELS / "mascots/catalog.json").read_text())["assets"]:
    folder = MODELS / "mascots" / asset["id"]
    data, triangles = validate(folder / (asset["id"] + ".bbmodel"))
    assert triangles == asset["triangles"], asset["id"]
    manifest = json.loads((folder / "rig.json").read_text())
    seen = set()
    for joint in manifest["parts"]:
        assert not joint["parent"] or joint["parent"] in seen, joint
        seen.add(joint["name"])
        assert (folder / "parts" / (joint["name"] + ".obj")).exists()
    print(asset["id"], triangles, "triangles; articulated hierarchy valid")
def check_park_lamps():
    garden = json.loads((MODELS / "YugorskyPark/layout.json").read_bytes())
    details = json.loads((MODELS / "Details/yugorsky-layout.json").read_bytes())
    radii = {}
    for model in (MODELS / "trees").glob("*.obj"):
        radii[model.stem] = max(math.hypot(float(v[1]), float(v[3]))
                                for line in model.read_text().splitlines() if line.startswith("v ")
                                for v in [line.split()])
    for tree in garden["trees"] + details["trees"]:
        radius = radii[tree["assetId"]] * tree["scale"]
        for lamp in garden["lamps"] + details["lamps"]:
            d = math.hypot(tree["x"] - lamp["x"], tree["z"] - lamp["z"])
            assert d >= radius + 1, (tree, lamp, "lamp under tree crown")


check_park_lamps()
for folder in ("YugorskyPark", "CircusKosmos", "CentralPark"):
    for path in (MODELS / folder).glob("*.bbmodel"):
        model, triangles = validate(path)
        check_walkways(folder, model)
        print(path.stem, triangles, "triangles; hierarchy and OBJ match")

for folder in ("Apartments", "Shops"):
    for path in (MODELS / folder).glob("*.bbmodel"):
        _, triangles = validate(path)
        print(path.stem, triangles, "triangles; interior hierarchy and export valid")


for asset in json.loads((MODELS / "Details/catalog.json").read_text()):
    path = MODELS / "Details" / (asset["id"] + ".bbmodel")
    _, triangles = validate(path)
    assert triangles == asset["triangles"], asset["id"]
    for ext in (".obj", ".mtl"):
        source = path.with_suffix(ext)
        target = ROOT / "Assets/Art/Models/Details" / source.name
        assert target.read_bytes() == source.read_bytes(), source
    print(path.stem, triangles, "triangles; winter details and Unity export valid")
