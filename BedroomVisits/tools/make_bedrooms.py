"""Builds the seven bedroom maps of the Bedroom Visits mod from an installed copy of the game.

    python make_bedrooms.py "<...>/Mount & Blade II Bannerlord/Modules" "<...>/Modules/BedroomVisits/SceneObj"

Each bedroom is its own scene (bedroom_<culture>). It starts from one furnished bedroom inside the
game's own keep interiors, and then:
  * everything outside that one room is removed, and so are siege rubble, passages and NPC spawn points
  * the doorway is closed with a door, curtains or a partition, and with invisible barriers
  * one spawn point for the player and one marker for the host are added
The scenes contain the game's own data, so they are generated on the player's PC and never committed.
"""
import math
import os
import shutil
import sys
import xml.etree.ElementTree as ET

# box: x0, y0, x1, y1 of the room; z: floor height; top: how far above the floor to keep things
# player/host: where they stand; props: (prefab, x, y, height above floor, rotation, scale)
# walls: invisible barriers as (x, y, rotation, width)
ROOMS = {
    "empire": dict(
        source="SandBox/SceneObj/empire_castle_keep_a_l2_interior", level=2, z=8.58, top=5,
        box=(235.0, 214.8, 243.0, 226.5), player=(237.2, 220.5), host=(239.3, 220.6),
        props=[("empire_castle_keep_a_l3_interior_door_a", 235.7, 220.47, 0, math.pi / 2, (1, 1, 1))],
        walls=[(236.3, 220.5, math.pi / 2, 4)]),
    "battania": dict(
        source="SandBox/SceneObj/battania_castle_keep_a_l1_interior", level=1, z=12.93, top=8,
        box=(20.5, -34.6, 38.0, -23.6), player=(25.3, -32.6), host=(29.0, -29.3),
        props=[("bd_cloth_stick_5m", 22.3, -31.3, 3.5, 0, (0.62, 1, 1)),
               ("curtain_battania_bed_a", 21.65, -31.3, 3.47, 0, (1.02, 1, 1)),
               ("curtain_battania_bed_a", 22.95, -31.28, 3.47, 0, (1.05, 1, 1))],
        walls=[(22.3, -31.45, 0, 4)]),
    "khuzait": dict(
        source="SandBox/SceneObj/khuzait_castle_keep_a_l2_interior", level=2, z=8.55, top=5,
        box=(12.6, 18.8, 21.0, 26.0), player=(14.2, 22.5), host=(16.2, 23.4),
        props=[("khuzait_castle_keep_l3_interior_door_close", 12.75, 22.55, 0, math.pi / 2, (1.5, 1, 1.08)),
               ("bd_torch_khuzait_lord_a", 13.35, 24.35, 0, 0, (1, 1, 1))],
        walls=[(13.0, 22.55, math.pi / 2, 4)]),
    "sturgia": dict(
        source="SandBox/SceneObj/sturgia_castle_keep_a_l3_interior", level=3, z=0.59, top=6,
        box=(42.0, 60.5, 54.0, 69.5), player=(47.9, 62.4), host=(49.0, 65.0),
        props=[("curtain_battania_bed_a", 47.33, 60.75, 3.78, 0, (1.0, 1, 1.09)),
               ("curtain_battania_bed_a", 48.55, 60.77, 3.78, 0, (1.0, 1, 1.09))],
        walls=[(47.9, 61.0, 0, 4)]),
    "nord": dict(
        source="NavalDLC/SceneObj/nord_keep_interior_lv2", level=2, z=1.92, top=6,
        box=(3.0, 14.1, 17.5, 22.0), player=(10.4, 15.9), host=(10.8, 18.4),
        props=[("nord_house_wall_a_4m_door_a_close", 8.42, 14.47, 0, math.pi, (1, 1, 1.19))],
        walls=[(10.35, 14.75, 0, 4.4)]),
    "vlandia": dict(
        source="SandBox/SceneObj/european_castle_keep_a_l3_interior", level=3, z=0.0, top=6,
        box=(15.0, 34.5, 28.5, 45.0), player=(19.8, 36.7), host=(23.3, 40.4),
        props=[],  # the closed door is already there
        walls=[(20.74, 35.47, -2.368, 2.4), (16.55, 34.5, 0, 2.4)]),
    "aserai": dict(
        source="SandBox/SceneObj/aserai_castle_keep_a_l1_interior", level=1, z=9.39, top=6,
        box=(0.0, 14.6, 10.6, 23.0), player=(6.2, 21.5), host=(5.8, 17.8),
        props=[("aserai_grandbazaar_shop_door_a", 10.7, 20.95, 0, 0, (1, 1, 1)),
               ("aserai_grandbazaar_shop_door_a", 10.7, 16.85, 0, 0, (1, 1, 1))],
        walls=[(10.5, 20.95, math.pi / 2, 4.4), (10.5, 16.85, math.pi / 2, 4.4)]),
}

# Kept wherever they are: sound, reflections and the room's own shell.
EVERYWHERE = ("envmap", "reverb_", "int_keep_ambient_sound")
SHELLS = ("empire_castle_keep_a_l2_interior", "battania_castle_keep_a_l1_interior",
          "khuzait_castle_keep_a_l2_interior", "sturgia_castle_keep_a_l3_interior",
          "nord_castle_keep_interior_l2", "european_castle_keep_a_l2_interior", "aserai_castle_keep_interior_l1")
# Never wanted in a quiet bedroom at night: spawn points, siege leftovers, daylight.
NEVER = ("sp_", "fight_area", "flee_position", "passage", "battleground", "burning_", "burned_", "ashes_",
         "_decal_", "dirty_", "light_outside_plane", "interior_open_window_light")
KEEP_TAG_DROP = ("spawnpoint_player",)
MARGIN = 0.6


def numbers(text, default):
    return tuple(float(v) for v in text.split(",")) if text else default


def transform(entity):
    t = entity.find("transform")
    if t is None:
        return (0.0, 0.0, 0.0), 0.0, 1.0
    return (numbers(t.get("position"), (0.0, 0.0, 0.0)), numbers(t.get("rotation_euler"), (0.0, 0.0, 0.0))[2],
            numbers(t.get("scale"), (1.0, 1.0, 1.0))[0])


def places(entity):
    """Positions of an entity and its direct children (groups can have a far away pivot)."""
    pos, rot, scale = transform(entity)
    yield pos
    for child in entity.findall("children/game_entity"):
        c, _, _ = transform(child)
        x, y = c[0] * scale, c[1] * scale
        yield (pos[0] + x * math.cos(rot) - y * math.sin(rot), pos[1] + x * math.sin(rot) + y * math.cos(rot), pos[2] + c[2])


def wanted(entity, room):
    name = entity.get("prefab") or entity.get("name") or ""
    levels = {lv.get("name") for lv in entity.findall("levels/level")}
    if levels and name not in SHELLS:
        here = "level_%d" % room["level"]
        if here not in levels and levels & {"level_1", "level_2", "level_3"}:
            return False
        if "siege" in levels and "civilian" not in levels:
            return False
    if name in SHELLS or any(k in name for k in EVERYWHERE):
        return True
    if any(name.startswith(k) or k in name for k in NEVER):
        return False
    if any(t.get("name") in KEEP_TAG_DROP for t in entity.iter("tag")):
        return False
    x0, y0, x1, y1 = room["box"]
    low, high = room["z"] - 1.5, room["z"] + room["top"]
    return any(x0 - MARGIN < x < x1 + MARGIN and y0 - MARGIN < y < y1 + MARGIN and low < z < high
               for x, y, z in places(entity))


def add(entities, x, y, z, rot, scale=None, prefab=None, name=None, tag=None):
    attributes = {"prefab": prefab} if prefab else {"name": name}
    e = ET.SubElement(entities, "game_entity", attributes)
    t = ET.SubElement(e, "transform", position="%.3f, %.3f, %.3f" % (x, y, z), rotation_euler="0.000, 0.000, %.3f" % rot)
    if scale:
        t.set("scale", "%.3f, %.3f, %.3f" % tuple(scale))
    if tag:
        ET.SubElement(ET.SubElement(e, "tags"), "tag", name=tag)
    return e


def facing(a, b):
    return math.atan2(-(b[0] - a[0]), b[1] - a[1])


def build(modules, out, culture):
    room = ROOMS[culture]
    source = os.path.join(modules, *room["source"].split("/"))
    if not os.path.isfile(os.path.join(source, "scene.xscene")):
        return "%-9s skipped: %s is not installed" % (culture, room["source"])
    scene = "bedroom_" + culture
    root = ET.parse(os.path.join(source, "scene.xscene")).getroot()
    for a in ("unique_token", "revision", "id_automatic"):
        root.attrib.pop(a, None)
    root.set("name", scene)
    entities = root.find("entities")
    before = len(entities)
    for e in list(entities):
        if not wanted(e, room):
            entities.remove(e)
    kept = len(entities)
    z, p, h = room["z"], room["player"], room["host"]
    for prefab, x, y, dz, rot, scale in room["props"]:
        add(entities, x, y, z + dz, rot, scale, prefab=prefab)
    for x, y, rot, width in room["walls"]:
        add(entities, x, y, z - 0.2, rot, (width, 1, 4), prefab="_barrier_04x04m")
        add(entities, x, y, z + 3.4, rot, (width, 1, 4), prefab="_barrier_04x04m")
    add(entities, p[0], p[1], z + 0.05, facing(p, h), prefab="sp_player")
    add(entities, h[0], h[1], z + 0.05, facing(h, p), name="bedroom_host", tag="bedroom_host")

    target = os.path.join(out, scene)
    os.makedirs(target, exist_ok=True)
    ET.indent(root, "\t")
    ET.ElementTree(root).write(os.path.join(target, "scene.xscene"), encoding="utf-8", xml_declaration=True)
    for f in ("navmesh.bin", "atmosphere.xml", "prt_data.bin"):
        if os.path.isfile(os.path.join(source, f)):
            shutil.copyfile(os.path.join(source, f), os.path.join(target, f))
    return "%-9s %s: kept %d of %d things, added %d" % (culture, scene, kept, before, len(entities) - kept)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    for c in ROOMS:
        print(build(sys.argv[1], sys.argv[2], c))
