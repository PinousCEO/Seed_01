"""Offline glyph and entry label checks. Requires Pillow and fonttools."""
from pathlib import Path
import math
import re
import sys

from fontTools.ttLib import TTFont
from PIL import Image, ImageFont


GAME = Path(__file__).resolve().parents[2] / "Codex_01/Assets/SevenBells"
FONTS = (GAME / "Resources/NotoSansKR-SemiBold.ttf", GAME / "Art/NotoSansKR-Game.ttf")


def glyphs():
    # Check literal characters in runtime strings, including symbols such as dropdown arrows.
    used = {}
    for path in sorted(GAME.rglob("*.cs")):
        if "Editor" in path.parts or "Regression" in path.stem:
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            if line.lstrip().startswith("//"):
                continue
            for literal in re.findall(r'"((?:\\.|[^"\\])*)"', line):
                for char in set(literal):
                    if char.isprintable():
                        used.setdefault(ord(char), (path.name, number))
    for path in FONTS:
        with TTFont(path) as font:
            missing = used.keys() - font.getBestCmap().keys()
        if missing:
            for code in sorted(missing):
                name, line = used[code]
                print(f"{name}:{line}  {path.name} missing U+{code:04X} {chr(code)}")
            sys.exit("Missing runtime glyphs")
        print(f"PASS {path.name} covers {len(used)} literal characters")


def entry():
    def read(name):
        return (GAME / "Startup" / name).read_text(encoding="utf-8-sig")

    screen = read("EntryScreen.cs")
    labels = {name: (int(size), int(width)) for name, size, width in
              re.findall(r'Label\(\w+,"(\w+)",(\d+),-?\d+,(\d+),', screen)}

    def copies(source, prefix):
        matches = re.findall(prefix + r'Copy\("([^"]+)","([^"]+)"\)', source)
        if not matches:
            sys.exit(f"Update entry probes for {prefix}")
        return [text for pair in matches for text in pair]

    status = copies(screen, r'(?:Report\([^,]+,|opening=)')
    status += copies(read("EntryContent.cs"), r'(?:catalog=|menu=|Step\()GuildSettings\.')
    status += [s + "  999.9 MB / 999.9 MB" for s in copies(read("ContentTransfer.cs"), "downloading=")]
    guests = copies("\n".join(re.findall(r'(?:note\.text|problem)\s*=[^;]*;', screen)), "")
    # The number itself must fit without shrinking or overlapping the neighbouring status.
    if not re.search(r'percent\.text\s*=\s*next\s*\+\s*"%";', screen):
        sys.exit("Update progress percentage samples for the new label format")
    positions = re.findall(r'(status|percent)\.rectTransform\.anchoredPosition\s*\+=\s*Vector2\.(left|right)\s*\*\s*(\d+);', screen)
    x = {key: int(value) * (-1 if direction == "left" else 1) for key, direction, value in positions}
    gap = x["percent"] - x["status"] - (labels["Status"][1] + labels["Percent"][1]) / 2
    if gap < 4:
        sys.exit(f"Loading text outlines may overlap ({gap}px gap)")
    samples = {"Status": status, "GuestNotice": guests, "Percent": [f"{i}%" for i in range(101)]}
    for label, texts in samples.items():
        size, width = labels[label]
        font = ImageFont.truetype(str(FONTS[0]), size)
        longest = max(texts, key=font.getlength)
        pixels = font.getlength(longest)
        if pixels > width:
            sys.exit(f"{label} needs {pixels:.1f} of {width}px for {longest!r}")
        print(f"PASS {label} longest sample {pixels:.1f} of {width}px")


def caption_clearance(cut, x, y, width, height, style):
    # Match Fit's 1040..1256 logical sheet heights. Captions sit outside the
    # stencil, so test their corners against the four sloping edges as well.
    values = list(map(int, re.findall(r"\d+", cut)))
    xs, ys = values[::2], values[1::2]
    offsets = [(i*width/2, j*height/2) for i in (-1, 1) for j in (-1, 1)]
    if style == "Speech":
        offsets.extend([(-36, -height/2-22), (36, -height/2-22)])
    if style == "Sound":
        c, s = math.cos(math.radians(9)), math.sin(math.radians(9))
        offsets = [(u*c+v*s, v*c-u*s) for u, v in offsets]
    # Pose's .76 + .24 * Back(t) reaches just under 1.024.
    limits = []
    for sheet in range(1040, 1257):
        scale = sheet / 1040
        edges = list(zip(xs, [v*scale for v in ys]))
        cx = min(xs) + x
        cy = (min(ys) if y < 0 else max(ys))*scale - y
        for (ax, ay), (bx, by) in zip(edges, edges[1:]+edges[:1]):
            dx, dy = bx-ax, by-ay
            cross = min(dx*(cy+1.024*v-ay) - dy*(cx+1.024*u-ax) for u, v in offsets)
            limits.append(cross/math.hypot(dx, dy))
    return min(limits)


def story_crops(scenes, cuts, guild, band):
    # Source rectangles and focal points are in top-left pixels of the original.
    # Each panel must stay inside its artwork, including the bilinear border.
    for key, size in (("Raid", (1024, 1536)), ("Stand", (1122, 1402))):
        with Image.open(guild["Watermill/GuildUI/Prologue"+key]) as sheet:
            if sheet.size != size:
                sys.exit(f"Review the {key} UVs after changing the prologue sheet size")
    regions = {
        5: ((0, 510, 512, 1022), [(280, 695)]),                   # warning drum
        7: ((0, 0, 1024, 510), [(644, 277), (731, 287)]),         # floodgate
        9: ((512, 510, 1024, 1022), [(636, 806), (882, 806)]),    # eyes
        10: ((0, 1022, 1024, 1536), [(208, 1272), (623, 1253)]),  # claw and eye
        11: ((0, 0, 560, 541), [(302, 195), (317, 397)]),         # jeweler and gems
        12: ((562, 0, 1122, 541), [(675, 269), (835, 269), (997, 269)]),
        13: ((0, 542, 1122, 932), [(340, 692), (526, 740), (884, 723)]),
        14: ((0, 934, 1122, 1402), [(295, 1205), (757, 1111), (960, 1050)]),
    }
    calls = re.findall(r'case\s+(\d+):\s*(Raid|Stand)\(pane,\s*(\d+),\s*(\d+),\s*(\d+),\s*(\d+),\s*([\d.]+)f\)', scenes)
    if sorted(int(c[0]) for c in calls) != sorted(regions):
        sys.exit("Review the eight story panels in BellPrologue.Scenes.cs")
    for index, atlas, x, y, width, height, focus in calls:
        i, x, y, sw, sh = map(int, (index, x, y, width, height))
        if atlas != ("Raid" if i <= 10 else "Stand"):
            sys.exit(f"Wrong source sheet for panel {i+1}")
        fx, fy = (float(focus), .5) if atlas == "Raid" else (.5, float(focus))
        (x0, y0, x1, y1), points = regions[i]
        if min(x-x0, y-y0, x1-x-sw, y1-y-sh) < 4 or min(sw, sh) <= 0:
            sys.exit(f"Panel {i+1} touches another illustration")
        corners = list(map(int, re.findall(r"\d+", cuts[i])))
        xs, ys = corners[::2], corners[1::2]
        for sheet_height in range(1040, 1257):
            w = max(xs)-min(xs)
            h = (max(ys)-min(ys))*sheet_height/1040 - (band if i in (11, 12) else 0)
            scale = max(w/sw, h/sh)
            left = max(w-sw*scale, min(0, w/2-fx*sw*scale))
            top = max(h-sh*scale, min(0, h/2-fy*sh*scale))
            for px, py in points:
                u, v = left+(px-x)*scale, top+(py-y)*scale
                if min(u, w-u, v, h-v) < 24:
                    sys.exit(f"Panel {i+1} crops its subject at height {sheet_height}")
    print("PASS 8 story regions and focal points at 217 sheet heights")


def prologue():
    import json
    import wave

    def read(name):
        return re.sub(r"//[^\n]*", "", (GAME / "Startup" / name).read_text(encoding="utf-8-sig"))

    source = read("BellPrologue.cs")
    # Read caption data rather than matching the reader's event and layout code.
    story = re.findall(
        r'\(\s*("(?:\\.|[^"\\])*")\s*,\s*("(?:\\.|[^"\\])*")\s*,\s*(?:"([^"]+)"|null)\s*,'
        r'\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*Style\.(\w+)\s*,\s*(\d+)\s*,\s*(-?\d+)\s*\)', source)
    counts = {key: int(value) for key, value in re.findall(r'\b(Pages|PerPage)\s*=\s*(\d+)', source)}
    if counts != {"Pages": 3, "PerPage": 5} or len(story) != counts["Pages"] * counts["PerPage"]:
        sys.exit(f"Expected 3 pages of 5 prologue captions, found {len(story)} entries")
    spacing = re.search(r"\.lineSpacing\s*=\s*([\d.]+)", source)
    line_spacing = float(spacing[1]) if spacing else 1.0
    scenes = read("BellPrologue.Scenes.cs")
    band = float(re.search(r"const float DialogueBand\s*=\s*(\d+)", scenes)[1])
    if [i for i, row in enumerate(story) if row[6]=="Strip"] != [11,12]:
        sys.exit("Review the two dialogue strips in the counterattack")
    if any(row[2] == "prologue_bell" for row in story):
        sys.exit("The six bell chimes are already scheduled during the count")
    cuts = re.findall(r"\bnew\(\s*\d+(?:\s*,\s*\d+){7}\s*\)", scenes)
    if len(cuts) != len(story):
        sys.exit(f"Found {len(cuts)} quadrilaterals for {len(story)} prologue captions")
    clearances = {}

    # Use the width of the caption after its inset. Unity's text metrics may differ
    # slightly from FreeType, so this is an offline fit check, not a screenshot.
    for i, (ko, en, _, width, ko_size, en_size, style, x, y) in enumerate(story):
        available = int(width) - (20 if style == "Sound" else 24)
        for language, literal, size in (("ko", ko, ko_size), ("en", en, en_size)):
            name = f"Prologue page {i//5+1}, cut {i%5+1} ({language})"
            lines = json.loads(literal).split("\n")
            if len(lines) not in (1, 2) or not all(line.strip() for line in lines):
                sys.exit(f"{name} needs one or two nonempty caption lines")
            font = ImageFont.truetype(str(FONTS[0]), int(size))
            for line in lines:
                pixels = font.getlength(line)
                if pixels > available:
                    sys.exit(f"{name} needs {pixels:.1f} of {available}px at {size}px for {line!r}")
            # Leave some vertical breathing room inside the speech and note graphics.
            height = 60 if style == "Sound" else (40 if len(lines) == 1 else 76)
            ink = font.getbbox(lines[-1])[3] - font.getbbox(lines[0])[1]
            ink += (len(lines)-1) * sum(font.getmetrics()) * line_spacing
            if ink > height:
                sys.exit(f"{name} needs {ink:.1f} of {height}px height for {literal}")
            # Sound effects have a 3px outline and no backing card.
            if style == "Strip":
                # Text only. The fixed background fills the bottom of the frame.
                w, h = max(map(font.getlength, lines)), ink
                if abs(int(y)-band/2)+1.024*h/2 > band/2-10:
                    sys.exit(f"{name} exceeds the dialogue strip at peak scale")
            elif style == "Sound":
                w, h = max(map(font.getlength, lines))+6, ink+6
            else:
                w, h = int(width), 58 if len(lines) == 1 else 84
            clearances[name] = caption_clearance(cuts[i], int(x), int(y), w, h, style)
    closest = min(clearances, key=clearances.get)
    # Leave 8 logical pixels of paper next to the 4-pixel ink outline.
    if clearances[closest] < 12:
        sys.exit(f"{closest} too close to panel edge at peak scale ({clearances[closest]:.1f}px)")
    print(f"PASS 217 sheet heights x {len(clearances)} captions, min edge distance "
          f"{clearances[closest]:.1f}px at {closest}")

    # Direct play in Main can load loose files that would be missing after Entry.
    common = re.search(r"\bCommonPacks\s*=\s*\{([^}]+)\}", read("GameContent.cs"))

    def check_group(group, files, packed=True):
        path = GAME.parent / f"AddressableAssetsData/AssetGroups/SevenBells {group}.asset"
        entries = path.read_text(encoding="utf-8-sig").split("  - m_GUID: ")[1:]
        labels = ["- entry-required"]
        if packed:
            if not common or f'"{group}"' not in common[1]:
                sys.exit(f"{group} is not preloaded at login")
            labels.append("- sevenbells-session")
            pack = GAME / f"Content/Packs/{group}.asset"
            names, objects = pack.read_text(encoding="utf-8-sig").split("  objects:\n")
            paths = re.findall(r"^  - (.+)$", names, re.M)
            refs = re.findall(r"^  - \{fileID: -?\d+, guid: (\w+),", objects, re.M)
            if len(refs) != len(paths) or len(set(paths)) != len(paths):
                sys.exit(f"{group} pack index mismatch")
            references = dict(zip(paths, refs))
            files = {**files, f"pack/{group}": pack}
        for key, asset in files.items():
            meta = Path(str(asset) + ".meta")
            if not asset.is_file() or not meta.is_file():
                sys.exit(f"Missing prologue asset or metadata for {key}")
            guid = re.search(r"^guid: (\w+)$", meta.read_text(encoding="utf-8-sig"), re.M)[1]
            if packed and asset != pack and references.get(key) != guid:
                sys.exit(f"Broken {group} pack reference for {key}")
            rows = [e for e in entries if f"m_Address: {key}\n" in e]
            if len(rows) != 1 or not rows[0].startswith(guid + "\n") or not all(label in rows[0] for label in labels):
                sys.exit(f"Broken startup address for {key}")
            if asset.suffix in (".png", ".jpg"):
                with Image.open(asset) as image:
                    image.load()
            elif asset.suffix == ".wav":
                with wave.open(str(asset)) as sound:
                    if not sound.getnframes():
                        sys.exit(f"Empty prologue sound for {key}")

    drawn = {int(index) for index in re.findall(r"\bcase\s+(\d+)\s*:", scenes)}
    missing = set(range(len(story))) - drawn
    if missing:
        sys.exit(f"Prologue scenes missing for indices {sorted(missing)}")
    library = GAME / "Content/Library"
    art = set(re.findall(r'\b(?:Art|Sprite)\(\s*"([^"]+)"', scenes))
    if not art:
        sys.exit("Review prologue scene art references")
    guild = {}
    for name in art:
        key = "Watermill/" + name
        files = [p for p in library.glob(key + ".*") if p.suffix in (".png", ".jpg")]
        if len(files) != 1:
            sys.exit(f"Missing or ambiguous prologue artwork for {key}")
        guild[key] = files[0]
    check_group("Guild", guild)
    story_crops(scenes, cuts, guild, band)

    # Keep construction frames out of the prologue when changing the art.
    if "PrologueCats" in scenes or '"Carpenter"' in scenes or "PlazaVillage.Crew" in scenes:
        sys.exit("Unexpected construction artwork in the prologue")
    for source_file in ("Content/Packs/Guild.asset", "../AddressableAssetsData/AssetGroups/SevenBells Guild.asset"):
        if "Watermill/GuildUI/PrologueCats" in (GAME / source_file).read_text(encoding="utf-8-sig"):
            sys.exit(f"Retired prologue artwork is still registered in {source_file}")

    # PlazaVillage uses its own always-loaded textures, outside pack/Guild.
    names = re.findall(r'"(Village\w+|Plaza\w+)"', read("EntryContent.cs"))
    if "PlazaSpring" not in names:
        sys.exit("Missing prologue plaza sheet in EntryContent: PlazaSpring")
    plaza = {f"plaza/{name}": GAME / f"Content/Plaza/{name}.png" for name in names}
    check_group("Plaza", plaza, packed=False)

    sounds = {row[2] for row in story if row[2]}
    sounds.update(re.findall(r'"Guild/([\w-]+)"', source + scenes))
    audio = {f"Audio/SFX/Guild/{sound}" for sound in sounds}
    check_group("MenuAudio", {key: library / (key + ".wav") for key in audio})
    print(f"PASS prologue 3 pages x 5 cuts, 30 captions, {len(guild)} Guild assets, "
          f"{len(plaza)} plaza sheets, {len(sounds)} sounds")


if __name__ == "__main__":
    glyphs()
    entry()
    prologue()
