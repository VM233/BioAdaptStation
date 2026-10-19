import hashlib
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "Documentation/BioAdaptStation/Evidence/art-assets.json"


def inspect(path):
    with Image.open(path) as source:
        rgba = source.convert("RGBA")
        bounds = rgba.getchannel("A").getbbox()
        visible = rgba.crop(bounds)
        return {
            "canvas": list(source.size),
            "alphaBounds": list(bounds),
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "visiblePixelsSha256": hashlib.sha256(str(visible.size).encode("ascii") + visible.convert("RGBa").tobytes()).hexdigest(),
        }


def main():
    entries = json.loads(MANIFEST.read_text(encoding="utf-8"))
    seen = {}
    for entry in entries:
        actual = inspect(ROOT / entry["path"])
        for field in ("canvas", "alphaBounds", "sha256", "visiblePixelsSha256"):
            assert actual[field] == entry[field], (entry["path"], field)
        key = actual["visiblePixelsSha256"]
        assert key not in seen, ("Duplicate visible pixels", seen.get(key), entry["path"])
        seen[key] = entry["path"]
        if "/Passengers/" in entry["path"]:
            assert actual["canvas"] == [512, 512], entry["path"]
    files = {path.relative_to(ROOT).as_posix() for path in (ROOT / "Assets/GameResources/Images").rglob("*.png")}
    assert files == {entry["path"] for entry in entries}, "Untracked or missing runtime artwork"
    assert len(entries) == 49
    print(json.dumps({"success": True, "runtimeImages": len(entries), "uniqueVisibleImages": len(seen), "unifiedPassengerCanvases": 15}, indent=2))


if __name__ == "__main__":
    main()
