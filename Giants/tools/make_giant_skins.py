"""
Builds Giants/Module/ModuleData/giant_skins.xml from the game's own skins.xml.

Why a script instead of a checked-in file?
  The game's body definitions (meshes, hair, face sliders...) live in
  Modules/Native/ModuleData/skins.xml. A giant is a human with a bigger body, so we take
  the "human" race from that file, rename it "giant", and multiply its size values.
  Running this again after a game update keeps the giants in step with the game.

Usage:
  python make_giant_skins.py <path to Native/ModuleData/skins.xml> [size multiplier]
  The default multiplier is 1.25 (25% taller than a human of the same height slider).
"""
import os
import sys
import xml.etree.ElementTree as ET

SCALE_ATTRIBUTES = ("min_scale", "max_scale")


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    native_skins = sys.argv[1]
    factor = float(sys.argv[2]) if len(sys.argv) > 2 else 1.25

    tree = ET.parse(native_skins)
    human = next(r for r in tree.getroot().findall("race") if r.get("id") == "human")

    # Our new file holds just one race: the giant.
    human.set("id", "giant")
    changed = 0
    for skin in human.findall("skin"):
        for attr in SCALE_ATTRIBUTES:
            if skin.get(attr) is not None:
                skin.set(attr, f"{float(skin.get(attr)) * factor:.4f}")
                changed += 1

    root = ET.Element("skins")
    root.append(human)
    out = os.path.join(os.path.dirname(__file__), "..", "Module", "ModuleData", "giant_skins.xml")
    ET.ElementTree(root).write(out, encoding="utf-8", xml_declaration=True)
    print(f"Wrote {os.path.normpath(out)} (x{factor}, {changed} size values changed)")


if __name__ == "__main__":
    main()
