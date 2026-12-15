"""Remove only unreferenced generated materials; keep every serialized GUID reference."""
import argparse
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GUID = re.compile(r'guid:\s*([0-9a-f]{32})')


def clean(root, apply=False):
    assets = root / 'Assets'
    references = set()
    suffixes = {'.unity', '.prefab', '.asset', '.meta', '.mat'}
    candidates = []
    for directory in ('Winter', 'LowPoly'):
        candidates.extend((assets / 'Art/Materials' / directory).glob('*.mat'))
    for path in assets.rglob('*'):
        if not path.is_file() or path.suffix not in suffixes:
            continue
        content = path.read_text(errors='ignore')
        if path.suffix == '.meta':
            content = re.sub(r'^guid: [0-9a-f]{32}\s*$', '', content, flags=re.MULTILINE)
        references.update(GUID.findall(content))
    removed = []
    for path in candidates:
        meta = Path(str(path) + '.meta')
        match = GUID.search(meta.read_text()) if meta.exists() else None
        if match is None or match.group(1) in references:
            continue
        # Keep assets explicitly loaded by path in source code as well.
        relative = path.relative_to(root).as_posix()
        if any(relative in source.read_text(errors='ignore') for source in (assets / 'Editor').rglob('*.cs')):
            continue
        removed.append(relative)
        if apply:
            path.unlink()
            meta.unlink()
    print(('Removed' if apply else 'Unused generated materials:'), len(removed))
    return removed


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    clean(ROOT, args.apply)
