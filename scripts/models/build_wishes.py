"""Original props for the winter campaign. Run from the repository root."""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(".agents/skills/make-donetsk-object/scripts").resolve()))
from bbmodel import Model

palette = {"berry": (207, 47, 69), "ivory": (255, 242, 204), "amber": (255, 182, 51),
           "turquoise": (21, 143, 156), "ink": (38, 51, 80)}
folder = Path("SourceAssets/models/props/wishes")
catalog = []


def rounded(model, name, profile, color, offset=(0, 0, 0), axis="y", count=16):
    vertices, faces = [], []
    for j, (y, radius) in enumerate(profile):
        for i in range(count):
            a = math.tau * i / count
            x, z = radius * math.cos(a), radius * math.sin(a)
            point = (x, y, z) if axis == "y" else (x, -z, y)
            vertices.append(tuple(p + d for p, d in zip(point, offset)))
            if j:
                k, n = (j-1)*count + i, (j-1)*count + (i+1) % count
                faces.append((k, k+count, n+count, n))
    model.mesh(name, vertices, faces, color)


def save(model, ident):
    model.save(folder / (ident + ".bbmodel"))
    obj, _ = model.export_obj(folder / (ident + ".obj"))
    lines = obj.read_text().splitlines()
    points = [list(map(float, line.split()[1:])) for line in lines if line.startswith("v ")]
    dims = [round(max(axis)-min(axis), 4) for axis in zip(*points)]
    assert min(dims) > 0
    catalog.append(dict(id=ident, type=model.name, dimensions_m=dims, pivot=[0, 0, 0],
                        triangles=sum(line.startswith("f ") for line in lines),
                        source="scripts/models/build_wishes.py", license="Project original",
                        files=[ident+ext for ext in (".bbmodel", ".obj", ".mtl")]))


club = Model("Juggling club", palette)
club.group("Weighted handle and knob")
rounded(club, "Grip", [(0,.001),(0,.024),(.013,.028),(.03,.017),(.205,.016)], "ivory")
rounded(club, "Collar", [(.2,.018),(.22,.023)], "amber")
club.group("Striped barrel")
rounded(club, "Bell", [(.22,.023),(.3,.046),(.34,.053)], "berry")
rounded(club, "Wide band", [(.34,.053),(.38,.055)], "ivory")
rounded(club, "Gold band", [(.38,.055),(.395,.054)], "amber")
rounded(club, "Tip", [(.395,.054),(.44,.044),(.47,.021),(.47,.001)], "berry")
save(club, "club")

charm = Model("Forged snowflake key ring", palette)
charm.group("Enamel medallion")
rounded(charm, "Rim", [(-.005,.001),(-.005,.029),(0,.032),(.005,.029),(.005,.001)],
        "amber", (0,.032,0), "z", 12)
for side in (-1, 1):
    rounded(charm, "Inlay", [(-.001,.001),(-.001,.026),(.001,.026),(.001,.001)],
            "turquoise", (0,.032,.005*side), "z", 12)
    for i in range(3):
        charm.cube("Crystal", (0,.032,.006*side), (.044,.003,.002), "ivory", rotation=(0,0,i*60))
    for i in range(6):
        a = i*math.pi/3
        charm.cube("Star", (.017*math.cos(a), .032+.017*math.sin(a), .006*side),
                   (.007,.007,.0025), "ivory", rotation=(0,0,i*60+45))
charm.group("Forged loop")
rounded(charm, "Split ring", [(-.002,.014),(-.002,.018),(.002,.018),(.002,.014),(-.002,.014)],
        "amber", (0,.079,0), "z")
charm.cube("Bail", (0,.061,0), (.009,.012,.011), "amber")
save(charm, "keyring")
(folder / "catalog.json").write_text(json.dumps(catalog, indent=2)+"\n")
