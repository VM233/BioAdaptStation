import argparse
import hashlib
import json
from pathlib import Path
import re
import zipfile


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=Path)
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parents[1] / "Assets/GameResources/Configurations/Levels/Levels.json")
    args = parser.parse_args()
    with zipfile.ZipFile(args.archive) as archive:
        html = archive.read("index.html").decode("utf-8-sig")
    section = html.split("const LEVELS={", 1)[1].split("const devSettings=", 1)[0]
    blocks = re.findall(r"(\d):\s*\{(.*?)(?=\n  \d:|\n};)", section, re.S)
    levels = []
    for number, block in blocks:
        def strings(pattern):
            match = re.search(pattern, block, re.S)
            return re.findall(r'"([^"\n]+)"', match[1])
        flags = re.search(r"mechanics:\{([^}]+)\}", block)[1]
        levels.append({
            "number": int(number),
            "moveLimit": [8, 10, 12, 12, 24, 45, 30, 30, 10][int(number) - 1],
            "size": int(re.search(r"size:(\d+)", block)[1]),
            "title": re.search(r"goal:'([^']+)'", block)[1],
            "intro": re.search(r"intro:'([^']+)'", block)[1],
            "squid": "squid:true" in flags,
            "family": "family:true" in flags,
            "spore": "spore:true" in flags,
            "influx": "influx:true" in flags,
            "mask": strings(r"mask:maskFromRows\(\[(.*?)\]\)"),
            "board": strings(r"board:b\(\[(.*?)\]\)")
        })
    if len(levels) != 9:
        raise ValueError(f"Expected 9 levels, got {len(levels)}")
    for level in levels:
        n = level["size"]
        if len(level["mask"]) != n or len(level["board"]) != n:
            raise ValueError(f"Invalid row count in level {level['number']}")
        for mask, board in zip(level["mask"], level["board"]):
            tokens = board.split()
            if len(mask) != n or len(tokens) != n:
                raise ValueError("Invalid column count")
            if any((m == "0") != (token == "V") for m, token in zip(mask, tokens)):
                raise ValueError("Void/mask mismatch")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps({"sourceSha256": hashlib.sha256(html.encode()).hexdigest(), "levels": levels}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Imported {len(levels)} validated levels to {args.output}")


if __name__ == "__main__":
    main()
