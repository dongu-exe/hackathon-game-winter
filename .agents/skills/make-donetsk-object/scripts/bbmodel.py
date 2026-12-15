"""Small Blockbench free-model writer. Coordinates and sizes are in metres."""

import base64
import io
import json
import math
import uuid
import copy
from pathlib import Path

from PIL import Image


FACE_NAMES = ("north", "east", "south", "west", "up", "down")


class Model:
    def __init__(self, name, colors):
        self.name = name
        self.colors = colors
        self.elements = []
        self.groups = []
        self.outliner = []
        self._active = None

    def group(self, name):
        group_id = str(uuid.uuid4())
        self.groups.append({"name": name, "uuid": group_id, "origin": [0, 0, 0], "color": 0})
        self._active = {"uuid": group_id, "isOpen": False, "children": []}
        self.outliner.append(self._active)

    def cube(self, name, center, size, color, rotation_y=0, rotation=None):
        if self._active is None:
            self.group("Building")
        if color not in self.colors:
            raise ValueError(f"unknown color: {color}")
        if any(s <= 0 for s in size):
            raise ValueError(f"nonpositive dimensions: {name}")
        x, y, z = center
        sx, sy, sz = size
        index = list(self.colors).index(color)
        face = {"uv": [index, 0, index + 1, 1], "texture": 0}
        element_id = str(uuid.uuid4())
        item = {
            "name": name,
            "type": "cube",
            "uuid": element_id,
            "from": [round(x-sx/2, 4), round(y-sy/2, 4), round(z-sz/2, 4)],
            "to": [round(x+sx/2, 4), round(y+sy/2, 4), round(z+sz/2, 4)],
            "origin": [round(x, 4), round(y, 4), round(z, 4)],
            "rotation": [round(v, 4) for v in (rotation if rotation is not None else (0, rotation_y, 0))],
            "faces": {direction: dict(face) for direction in FACE_NAMES},
        }
        self.elements.append(item)
        self._active["children"].append(element_id)
        return item

    def to_dict(self):
        img = Image.new("RGBA", (len(self.colors), 1))
        for i, rgb in enumerate(self.colors.values()):
            img.putpixel((i, 0), (*rgb, 255))
        stream = io.BytesIO()
        img.save(stream, format="PNG")
        source = "data:image/png;base64," + base64.b64encode(stream.getvalue()).decode("ascii")
        return {
            "meta": {"format_version": "5.0", "model_format": "free", "box_uv": False},
            "name": self.name,
            "asset_palette": list(self.colors),
            "resolution": {"width": len(self.colors), "height": 1},
            "elements": self.elements,
            "textures": [{"name": "architectural_palette.png", "uuid": str(uuid.uuid4()),
                          "id": "0", "particle": False, "uv_width": len(self.colors),
                          "uv_height": 1, "source": source}],
            "groups": self.groups,
            "outliner": self.outliner,
        }

    def mesh(self, name, vertices, faces, color):
        if self._active is None:
            self.group("Geometry")
        index = list(self.colors).index(color)
        uid = str(uuid.uuid4())
        verts = {f"v{i}": [round(c, 5) for c in point] for i, point in enumerate(vertices)}
        face_data = {}
        for i, face in enumerate(faces):
            keys = [f"v{j}" for j in face]
            face_data[f"f{i}"] = {"vertices": keys, "texture": 0,
                "uv": {k: [index+0.5, 0.5] for k in keys}}
        item = {"type": "mesh", "name": name, "uuid": uid, "origin": [0,0,0],
                "rotation": [0,0,0], "vertices": verts, "faces": face_data}
        self.elements.append(item)
        self._active["children"].append(uid)
        return item

    def instance(self, data, position=(0,0,0), yaw=0, scale=1, name="Instance"):
        """Copy a saved library model, remap palette UVs and transform geometry."""
        self.group(name)
        source_colors = data["asset_palette"]
        angle = math.radians(yaw)
        def transform(v):
            x,y,z = [c*scale for c in v]
            return [x*math.cos(angle)+z*math.sin(angle)+position[0], y+position[1],
                    -x*math.sin(angle)+z*math.cos(angle)+position[2]]
        for element in data["elements"]:
            item = copy.deepcopy(element)
            item["uuid"] = str(uuid.uuid4())
            item["origin"] = transform(item.get("origin",[0,0,0]))
            if item["type"] != "mesh":
                raise ValueError("Library instancing currently requires mesh elements")
            item["vertices"] = {key: transform(v) for key,v in item["vertices"].items()}
            for face in item["faces"].values():
                old_index = int(next(iter(face["uv"].values()))[0])
                new_index = list(self.colors).index(source_colors[old_index])
                face["uv"] = {key:[new_index+0.5,0.5] for key in face["vertices"]}
            self.elements.append(item)
            self._active["children"].append(item["uuid"])

    def save(self, path):
        data = self.to_dict()
        ids = [e["uuid"] for e in data["elements"]]
        references = [x for g in data["outliner"] for x in g["children"]]
        if len(set(ids)) != len(ids) or set(ids) != set(references) or len(ids) != len(references):
            raise ValueError("outliner does not match elements")
        path = Path(path)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
        return data

    def export_obj(self, path, chunk_size=None):
        """Export the same Y-up geometry as an OBJ plus simple color materials."""
        path = Path(path)
        path.parent.mkdir(parents=True, exist_ok=True)
        mtl = path.with_suffix(".mtl")
        mtl.write_text("\n".join(
            f"newmtl {name}\nKd {rgb[0]/255:.5f} {rgb[1]/255:.5f} {rgb[2]/255:.5f}\nKa 0.1 0.1 0.1\nKs 0.04 0.04 0.04\nillum 2\n"
            for name, rgb in self.colors.items()), encoding="utf-8")
        faces = ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
                 (3, 7, 6, 2), (0, 4, 7, 3), (1, 2, 6, 5))
        lines = [f"mtllib {mtl.name}", "# Y up; 1 coordinate unit = 1 metre", "o model"]
        offset = 0
        elements = self.elements
        def chunk(element):
            points = list(element.get("vertices", {}).values()) or [element["from"], element["to"]]
            return tuple(math.floor(sum(v[k] for v in points) / len(points) / chunk_size) for k in (0, 2))
        if chunk_size:
            if chunk_size <= 0: raise ValueError("chunk_size must be positive")
            elements = sorted(elements, key=chunk)
        previous_chunk = None
        for element in elements:
            if chunk_size:
                current_chunk = chunk(element)
                if current_chunk != previous_chunk:
                    lines.append("o tile_" + "_".join(str(k).replace("-", "m") for k in current_chunk))
                    previous_chunk = current_chunk
            origin = element.get("origin", [0,0,0])
            rx, ry, rz = (math.radians(v) for v in element.get("rotation",[0,0,0]))
            if element["type"] == "mesh":
                keys = list(element["vertices"])
                corners = list(element["vertices"].values())
                local_faces = [tuple(keys.index(k) for k in f["vertices"]) for f in element["faces"].values()]
                color_index = int(next(iter(next(iter(element["faces"].values()))["uv"].values()))[0])
            else:
                lo, hi = element["from"], element["to"]
                corners = ((lo[0],lo[1],lo[2]), (hi[0],lo[1],lo[2]),
                       (hi[0],hi[1],lo[2]), (lo[0],hi[1],lo[2]),
                       (lo[0],lo[1],hi[2]), (hi[0],lo[1],hi[2]),
                       (hi[0],hi[1],hi[2]), (lo[0],hi[1],hi[2]))
                local_faces = faces
                color_index = element["faces"]["north"]["uv"][0]
            lines.append(f"usemtl {list(self.colors)[color_index]}")
            for vertex in corners:
                x,y,z = (vertex[i]-origin[i] for i in range(3))
                y,z = y*math.cos(rx)-z*math.sin(rx), y*math.sin(rx)+z*math.cos(rx)
                x,z = x*math.cos(ry)+z*math.sin(ry), -x*math.sin(ry)+z*math.cos(ry)
                x,y = x*math.cos(rz)-y*math.sin(rz), x*math.sin(rz)+y*math.cos(rz)
                lines.append(f"v {x+origin[0]:.5f} {y+origin[1]:.5f} {z+origin[2]:.5f}")
            for face in local_faces:
                for j in range(1,len(face)-1):
                    lines.append("f " + " ".join(str(offset+idx+1) for idx in (face[0],face[j],face[j+1])))
            offset += len(corners)
        path.write_text("\n".join(lines)+"\n", encoding="utf-8")
        return path, mtl
