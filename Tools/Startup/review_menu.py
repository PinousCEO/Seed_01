"""Review saved menu PNGs and navigation records offline. No device or Unity process."""
import argparse
from collections import Counter
from itertools import permutations
import json
from pathlib import Path
import sys

from PIL import Image

from test_navigation import TABS, PLAZA, game_levels, recognize, similarity


def inspect_frame(path):
    with Image.open(path) as image:
        low, high = game_levels(image)
        print(f"{path.name}: {image.width}x{image.height}, center brightness {low}..{high}")
        if high < 16:
            raise ValueError(f"Black game screen in {path.name}")


def check_steps(folder):
    summary = json.loads((folder / "summary.json").read_text(encoding="utf-8"))
    count = summary["planned"]
    pairs = list(permutations(TABS, 2))
    if count < len(pairs) or count % len(pairs):
        raise ValueError(f"Expected full blocks of {len(pairs)} transitions")
    if summary["status"] != "passed" or summary["passed"] != count or summary["unity_error_lines"]:
        raise ValueError("Incomplete or failed run")
    previous = TABS[PLAZA]
    seen = Counter()
    with (folder / "steps.jsonl").open(encoding="utf-8") as rows:
        for i, row in enumerate(rows, start=1):
            step = json.loads(row)
            current = step["to"]
            if (step["step"] != i or step["from"] != previous or step["observed"] != current
                    or not .94 <= step["title_similarity"] <= 1):
                raise ValueError(f"Navigation mismatch at step {i}")
            seen[previous, current] += 1
            previous = current
    times = count // len(pairs)
    if seen != Counter({pair: times for pair in pairs}) or previous != TABS[PLAZA]:
        raise ValueError("Missing or repeated tab pairs")
    print(f"PASS {count} recorded transitions, {len(pairs)} ordered pairs x {times}")


def check_tabs(folder):
    titles = []
    for index, tab in enumerate(TABS):
        image = folder / f"{tab}.png"
        result = recognize(image.read_bytes())
        if not result or result[0] != index:
            raise ValueError(f"Unexpected selection or missing title in {image.name}")
        title = result[1]
        if any(similarity(title, other) >= .94 for other in titles):
            raise ValueError(f"Repeated title in {image.name}")
        titles.append(title)
        old = folder / f"before-{tab}.png"
        if old.exists():
            baseline = recognize(old.read_bytes())
            if not baseline or baseline[0] != index or similarity(title, baseline[1]) < .94:
                raise ValueError(f"Header changed in {image.name}, compare it manually")
    print(f"PASS {len(titles)} title and tab markers")
    print("Navigation only. Run review_plaza.py on plaza.png to check roof proportions.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("saved", type=Path, help="Saved navigation folder or a single menu screenshot")
    saved = parser.parse_args().saved
    try:
        if saved.is_dir():
            check_steps(saved)
            check_tabs(saved)
        else:
            inspect_frame(saved)
    except (KeyError, OSError, RuntimeError, TypeError, ValueError) as error:
        sys.exit(str(error))
