"""Rebuild the library and scene exports from their authoritative generators."""
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

for script in ("build_character.py", "build_trees.py", "build_donbass_arena.py", "build_park.py",
               "build_campaign.py", "build_mascots.py", "build_interiors.py", "refine_forged_terrain.py"):
    subprocess.run([sys.executable, str(ROOT / "scripts" / "models" / script)], cwd=ROOT, check=True)

subprocess.run([sys.executable, str(ROOT / "scripts" / "sync_assets.py")], cwd=ROOT, check=True)
subprocess.run([sys.executable, str(ROOT / "scripts" / "validate_assets.py")], cwd=ROOT, check=True)
