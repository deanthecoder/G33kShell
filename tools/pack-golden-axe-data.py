"""Convert loose arcade JSON to G33kShell assets, or restore it with --unpack.

Usage: python tools/pack-golden-axe-data.py SOURCE_DIRECTORY OUTPUT_DIRECTORY [--unpack]
Requires the Python Brotli package.
"""

import argparse
import base64
import json
from pathlib import Path

import brotli


def encode64(data):
    return base64.b64encode(data).decode("ascii")


def pack_level(level):
    heights = base64.b64decode(level["height"])
    if len(heights) != 256 * 64:
        raise ValueError("Expected a 256-column arcade height map.")
    columns = [heights[i:i + 64] for i in range(0, len(heights), 64)]
    indices = {column: i for i, column in enumerate(dict.fromkeys(columns))}
    level["height"] = {"columns": encode64(b"".join(indices)),
                       "indices": encode64(bytes(indices[column] for column in columns))}
    for key in ("fg", "bg", "sky"):
        if key not in level:
            continue
        layer = level[key]
        cells = base64.b64decode(layer.pop("cells"))
        words = [cells[i:i + 4] for i in range(0, len(cells), 4)]
        if len(cells) != 4 * layer["w"] * layer["h"] or any(
                w != b"\xff" * 4 and (w[3] != 0 or w[:3] == b"\xff" * 3) for w in words):
            raise ValueError(f"Layer {key} contains a cell that cannot use the 24-bit format.")
        layer["tiles24"] = encode64(b"".join(w[:3] for w in words))


def unpack_level(level):
    height = level["height"]
    columns = base64.b64decode(height["columns"])
    level["height"] = encode64(b"".join(columns[i * 64:(i + 1) * 64]
                                        for i in base64.b64decode(height["indices"])))
    for key in ("fg", "bg", "sky"):
        if key not in level:
            continue
        layer = level[key]
        packed = base64.b64decode(layer.pop("tiles24"))
        tiles = (packed[i:i + 3] for i in range(0, len(packed), 3))
        layer["cells"] = encode64(b"".join(t + (b"\xff" if t == b"\xff" * 3 else b"\0") for t in tiles))


def pack_spells(spells):
    frames = []
    indices = {}
    timelines = {}
    for hero, levels in spells.items():
        timelines[hero] = []
        for ticks in levels:
            timeline = []
            for frame in ticks:
                key = tuple(tuple(draw) for draw in frame)
                if key not in indices:
                    indices[key] = len(frames)
                    frames.append(frame)
                timeline.append(indices[key])
            timelines[hero].append(timeline)
    return {"frames": frames, "spells": timelines}


def convert(name, data, unpack):
    if name.startswith("level"):
        if unpack:
            unpack_level(data)
        else:
            pack_level(data)
    elif name == "sprites.json":
        for table_name in ("anims", "riders", "attacks"):
            table = data[table_name]
            originals = {}
            for address, value in table.items():
                if unpack:
                    if isinstance(value, str):
                        table[address] = table[value]
                else:
                    key = json.dumps(value, separators=(",", ":"))
                    canonical = originals.setdefault(key, address)
                    if canonical != address:
                        table[address] = canonical
    elif name == "magic.json":
        if unpack:
            return {hero: [[data["frames"][i] for i in timeline] for timeline in levels]
                    for hero, levels in data["spells"].items()}
        return pack_spells(data)
    return data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--unpack", action="store_true")
    args = parser.parse_args()
    files = sorted(args.source.glob("*.json.br" if args.unpack else "*.json"))
    if not files:
        parser.error("No matching JSON assets in the source directory.")
    args.output.mkdir(parents=True, exist_ok=True)
    for path in files:
        raw = path.read_bytes()
        name = path.stem if args.unpack else path.name
        data = json.loads(brotli.decompress(raw) if args.unpack else raw)
        result = json.dumps(convert(name, data, args.unpack), separators=(",", ":")).encode("utf-8")
        if args.unpack:
            (args.output / name).write_bytes(result)
        else:
            (args.output / (name + ".br")).write_bytes(brotli.compress(result, quality=11))


if __name__ == "__main__":
    main()
