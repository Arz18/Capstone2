"""Convert the WebXR Touch Plus GLBs to static OBJ assets without extra packages.

Usage: python Tools/ImportQuestTouchPlus.py <directory-with-left/right.glb>
The neutral node hierarchy is baked into vertices; button meshes keep their names.
"""

import json
import math
from pathlib import Path
import struct
import sys


IDENTITY = [[float(r == c) for c in range(4)] for r in range(4)]


def multiply(a, b):
    return [[sum(a[r][k] * b[k][c] for k in range(4)) for c in range(4)] for r in range(4)]


def transform(node):
    if "matrix" in node:
        return [[node["matrix"][c * 4 + r] for c in range(4)] for r in range(4)]
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    scale = node.get("scale", [1, 1, 1])
    rotation = [
        [1 - 2 * (y*y + z*z), 2 * (x*y - z*w), 2 * (x*z + y*w)],
        [2 * (x*y + z*w), 1 - 2 * (x*x + z*z), 2 * (y*z - x*w)],
        [2 * (x*z - y*w), 2 * (y*z + x*w), 1 - 2 * (x*x + y*y)],
    ]
    translation = node.get("translation", [0, 0, 0])
    return [[rotation[r][c] * scale[c] for c in range(3)] + [translation[r]] for r in range(3)] + [[0, 0, 0, 1]]


def point(matrix, value):
    return [sum(matrix[r][c] * value[c] for c in range(3)) + matrix[r][3] for r in range(3)]


def normal(matrix, value):
    # Inverse transpose of the affine 3x3, including nonuniform scale.
    a, b, c = [row[:3] for row in matrix[:3]]
    cofactors = [
        [b[1]*c[2]-b[2]*c[1], b[2]*c[0]-b[0]*c[2], b[0]*c[1]-b[1]*c[0]],
        [c[1]*a[2]-c[2]*a[1], c[2]*a[0]-c[0]*a[2], c[0]*a[1]-c[1]*a[0]],
        [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]],
    ]
    determinant = sum(a[i] * cofactors[0][i] for i in range(3))
    v = [sum(cofactors[r][k] * value[k] for k in range(3)) / determinant for r in range(3)]
    length = math.sqrt(sum(x*x for x in v))
    return [x / length for x in v]


def convert(source, output, hand):
    raw = source.read_bytes()
    magic, version, length = struct.unpack_from("<4sII", raw)
    assert magic == b"glTF" and version == 2 and length == len(raw)
    chunks = {}
    offset = 12
    while offset < len(raw):
        size, kind = struct.unpack_from("<II", raw, offset)
        chunks[kind] = raw[offset+8:offset+8+size]
        offset += 8 + size
    document = json.loads(chunks[0x4E4F534A])
    binary = chunks[0x004E4942]
    assert not document.get("extensionsRequired"), "Compressed assets need a glTF decoder."

    def accessor(index):
        data = document["accessors"][index]
        view = document["bufferViews"][data["bufferView"]]
        formats = {5121: "B", 5123: "H", 5125: "I", 5126: "f"}
        count = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[data["type"]]
        fmt = "<" + formats[data["componentType"]] * count
        stride = view.get("byteStride", struct.calcsize(fmt))
        start = view.get("byteOffset", 0) + data.get("byteOffset", 0)
        return [struct.unpack_from(fmt, binary, start + i*stride) for i in range(data["count"])]

    image = document["images"][0]
    assert image["mimeType"] == "image/png"
    view = document["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    texture = f"QuestTouchPlus_{hand}_BaseColor.png"
    (output / texture).write_bytes(binary[start:start+view["byteLength"]])
    stem = f"QuestTouchPlus_{hand}"
    (output / f"{stem}.mtl").write_text(
        f"newmtl QuestTouchPlus_{hand}\nKd 1 1 1\nKa 0 0 0\nKs 0.2 0.2 0.2\nd 1\nmap_Kd {texture}\n", encoding="utf-8")
    lines = [f"# WebXR Input Profiles / meta-quest-touch-plus / {hand}; MIT", f"mtllib {stem}.mtl"]
    vertex_offset = 1
    triangle_count = 0

    def visit(index, parent):
        nonlocal vertex_offset, triangle_count
        node = document["nodes"][index]
        world = multiply(parent, transform(node))
        if "mesh" in node:
            for primitive in document["meshes"][node["mesh"]]["primitives"]:
                assert primitive.get("mode", 4) == 4
                attrs = primitive["attributes"]
                positions = accessor(attrs["POSITION"])
                normals = accessor(attrs["NORMAL"])
                uvs = accessor(attrs["TEXCOORD_0"])
                indices = [x[0] for x in accessor(primitive["indices"])]
                lines.extend([f"g {node['name']}", f"usemtl QuestTouchPlus_{hand}"])
                for v in positions:
                    lines.append("v " + " ".join(f"{x:.9g}" for x in point(world, v)))
                for u, v in uvs:
                    lines.append(f"vt {u:.9g} {1-v:.9g}")
                for n in normals:
                    lines.append("vn " + " ".join(f"{x:.9g}" for x in normal(world, n)))
                for i in range(0, len(indices), 3):
                    face = [vertex_offset + indices[j] for j in range(i, i+3)]
                    lines.append("f " + " ".join(f"{j}/{j}/{j}" for j in face))
                vertex_offset += len(positions)
                triangle_count += len(indices) // 3
        for child in node.get("children", []):
            visit(child, world)

    for index in document["scenes"][document.get("scene", 0)]["nodes"]:
        visit(index, IDENTITY)
    (output / f"{stem}.obj").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"{stem}: {vertex_offset-1} vertices, {triangle_count} triangles")


if __name__ == "__main__":
    source = Path(sys.argv[1])
    output = Path(__file__).resolve().parents[1] / "Assets/Capstone2/Models/QuestTouchPlus"
    output.mkdir(parents=True, exist_ok=True)
    for hand in ("left", "right"):
        convert(source / f"{hand}.glb", output, hand)
