#!/usr/bin/env python3
"""Confere se Level/ModelCatalog.cs bate com os arquivos glTF: python3 tools/preview/check_catalog.py"""
import glob, json, math, os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CATALOG = os.path.join(ROOT, "Assets/_Project/Scripts/Level/ModelCatalog.cs")
MODELS = os.path.join(ROOT, "Assets/_Project/Art/Models/PolyHaven")


def rotate(q, v):
    x, y, z, w = q
    tx, ty, tz = 2 * (y * v[2] - z * v[1]), 2 * (z * v[0] - x * v[2]), 2 * (x * v[1] - y * v[0])
    return (v[0] + w * tx + y * tz - z * ty, v[1] + w * ty + z * tx - x * tz, v[2] + w * tz + x * ty - y * tx)


def bounds(path):
    doc = json.load(open(path, encoding="utf-8"))
    low, high = [math.inf] * 3, [-math.inf] * 3

    def visit(index, chain):
        node = doc["nodes"][index]
        if "matrix" in node:
            sys.exit(f"{path}: nó com matrix não é suportado")
        chain = [node] + chain
        if "mesh" in node:
            for prim in doc["meshes"][node["mesh"]]["primitives"]:
                a = doc["accessors"][prim["attributes"]["POSITION"]]
                for i in range(8):
                    p = [(a["max"] if i >> k & 1 else a["min"])[k] for k in range(3)]
                    for n in chain:
                        s, t = n.get("scale", [1, 1, 1]), n.get("translation", [0, 0, 0])
                        p = rotate(n.get("rotation", [0, 0, 0, 1]), [p[k] * s[k] for k in range(3)])
                        p = [p[k] + t[k] for k in range(3)]
                    for k in range(3):
                        low[k], high[k] = min(low[k], p[k]), max(high[k], p[k])
        for child in node.get("children", []):
            visit(child, chain)

    for root in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        visit(root, [])
    return low + high


source = open(CATALOG, encoding="utf-8").read()
known = {name: [float(v) for v in re.findall(r"-?\d+\.\d+", nums)]
         for name, nums in re.findall(r'\["([^"]+)"\]\s*=\s*new Box\(([^)]*)\)', source)}
errors = []
for path in sorted(glob.glob(os.path.join(MODELS, "*", "*_1k.gltf"))):
    name = os.path.basename(os.path.dirname(path))
    if name.startswith("modular_"):
        continue
    real = bounds(path)
    text = ", ".join(f"{v:.2f}f" for v in real)
    if name not in known:
        errors.append(f'falta ["{name}"] = new Box({text})')
    elif any(abs(a - b) > 0.02 for a, b in zip(real, known[name])):
        errors.append(f'["{name}"] deveria ser new Box({text})')
if errors:
    sys.exit("\n".join(errors))
print(f"catálogo: OK ({len(known)} modelos)")
