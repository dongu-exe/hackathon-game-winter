"""Copy source library exports to Unity without replacing existing .meta GUIDs."""
import shutil
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "SourceAssets" / "models"
TARGET = ROOT / "Assets" / "Art" / "Models"

def sync_details():
    destination = TARGET / "Details"
    destination.mkdir(parents=True, exist_ok=True)
    for path in (SOURCE / "Details").iterdir():
        if path.suffix in (".obj", ".mtl", ".json"):
            shutil.copy2(path, destination / path.name)


sync_details()

for name in ("oak", "maple", "birch", "pine", "spruce"):
    for extension in ("obj", "mtl"):
        shutil.copy2(SOURCE / "trees" / f"{name}.{extension}", TARGET / "Trees")

for name in ("donbass_arena_1to1", "park_environment"):
    for extension in ("obj", "mtl"):
        shutil.copy2(SOURCE / "donbass-arena" / f"{name}.{extension}", TARGET / "DonbassArena")

layout = json.loads((SOURCE / "donbass-arena" / "park_layout.json").read_text())
for body in layout.get("waterBodies", []):
    body["boundary"] = [{"x": x, "y": z} for x, z in body["outline"]]
(TARGET / "DonbassArena" / "park_layout.json").write_text(json.dumps(layout, indent=2))
shutil.copy2(SOURCE / "trees" / "catalog.json", TARGET / "Trees")
print("Unity asset exports synchronized; .meta files preserved")

for path in (SOURCE / "characters").rglob("*"):
    if path.suffix in (".obj", ".mtl", ".json"):
        relative = path.relative_to(SOURCE / "characters" / "male-190")
        destination = TARGET / "Characters" / "Male190" / relative
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, destination)

for path in (SOURCE / "props").rglob("*"):
    if path.suffix in (".obj", ".mtl", ".json"):
        target = TARGET / "Props" / path.relative_to(SOURCE / "props")
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, target)

# Campaign exports share the source library and preserve existing Unity GUIDs.
for folder in ("SharedWinter", "YugorskyPark", "CircusKosmos", "CentralPark"):
    destination = TARGET / folder
    destination.mkdir(parents=True, exist_ok=True)
    for path in (SOURCE / folder).glob("*"):
        if path.suffix in (".obj", ".mtl", ".json"):
            shutil.copy2(path, destination / path.name)
for name in ("Lawns", "Bench"):
    for extension in ("obj", "mtl"):
        filename = f"{name}.{extension}"
        shutil.copy2(SOURCE / "forged-figures-park" / filename, TARGET / "ForgedFiguresPark" / filename)

for path in (SOURCE / "mascots").rglob("*"):
    if path.suffix in (".obj", ".mtl", ".json"):
        target = TARGET / "Mascots" / path.relative_to(SOURCE / "mascots")
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, target)

for folder in ("Shops",):
    destination = TARGET / folder
    destination.mkdir(parents=True, exist_ok=True)
    for path in (SOURCE / folder).glob("*"):
        if path.suffix in (".obj", ".mtl", ".json"):
            shutil.copy2(path, destination / path.name)
