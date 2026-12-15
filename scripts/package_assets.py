"""Create portable archives without Unity caches or obsolete geometry."""
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "exports"
OUT.mkdir(exist_ok=True)

with zipfile.ZipFile(OUT / "trees_lowpoly_1to1.zip", "w", zipfile.ZIP_DEFLATED, strict_timestamps=False) as archive:
    for path in sorted((ROOT / "SourceAssets" / "models" / "trees").glob("*")):
        if path.suffix in (".bbmodel", ".obj", ".mtl", ".json") and not path.name.startswith("trees_gallery"):
            archive.write(path, "trees/" + str(path.relative_to(ROOT / "SourceAssets" / "models" / "trees")))

    archive.write(ROOT / "docs" / "previews" / "trees_preview.png", "trees/preview.png")

with zipfile.ZipFile(OUT / "game-hackathon-unity.zip", "w", zipfile.ZIP_DEFLATED, strict_timestamps=False) as archive:
    for folder in ("Assets", "Packages", "ProjectSettings", ".agents", "docs", "scripts"):
        for path in sorted((ROOT / folder).rglob("*")):
            if path.is_file() and "__pycache__" not in path.parts:
                archive.write(path, path.relative_to(ROOT))

    for name in ("README.md", "AGENTS.md", ".gitignore", ".gitattributes", ".editorconfig"):
        archive.write(ROOT / name, name)

    for folder in ("SourceAssets",):
        for path in sorted((ROOT / folder).rglob("*")):
            if not path.is_file() or "__pycache__" in path.parts:
                continue

            if path.name.startswith(("park_with_trees", "donbass_arena_with_park_1to1")):
                continue

            archive.write(path, path.relative_to(ROOT))

for path in sorted(OUT.glob("*.zip")):
    print(path.relative_to(ROOT), round(path.stat().st_size / 1024 / 1024, 2), "MiB")
