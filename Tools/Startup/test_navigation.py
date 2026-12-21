"""Exercise only the seven footer tabs of an already-open, Korean SevenBellsQA plaza.

Requires Pillow. No installation, log clearing, device configuration, purchases or
battle inputs. The playtest itself may record ordinary tab visits. Inspect the first
PNG for each tab manually. Later visits compare the header against that baseline.
"""
import argparse
from io import BytesIO
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time

from PIL import Image


PACKAGE = "com.sevenbells.playtest"
AVD = "SevenBellsQA"
TABS = ("gear", "accessories", "pets", "plaza", "dungeon", "summon", "shop")
PLAZA = 3
CENTERS = (72, 168, 264, 360, 456, 552, 648)
SIZE = (720, 1560)
TIMEOUT = 50


def route(cycle):
    # A balanced Latin square. Every six cycles cover all 42 directed tab pairs.
    others = (0, 1, 2, 4, 5, 6)
    return [others[(n + cycle) % 6] for n in (0, 1, 5, 2, 4, 3)] + [PLAZA]


def inks(region):
    pixels = region.get_flattened_data() if hasattr(region, "get_flattened_data") else region.getdata()
    teal = set()
    cream = 0
    for n, (r, g, b) in enumerate(pixels):
        if r < 68 and g > 61 and b > 60 and g - r > 45 and b - r > 30 and abs(g - b) < 21:
            teal.add(n)
        elif r > 222 and g > 184 and b > 133 and r - b > 27:
            cream += 1
    return teal, cream / (region.width * region.height)


def recognize(png):
    """Return the selected marker and title ink, or None for a wipe/obscured menu."""
    with Image.open(BytesIO(png)) as frame:
        if frame.size != SIZE or frame.format != "PNG":
            raise RuntimeError("Expected a 720x1560 PNG from the QA emulator")
        screen = frame.convert("RGB")
    selected = []
    for i, x in enumerate(CENTERS):
        label = screen.crop((x - 34, 1498, x + 34, 1522))
        ink, cream = inks(label)
        teal = len(ink) / (label.width * label.height)
        if teal > .60 and cream < .25:
            selected.append(i)
        elif teal > .03 or cream < .65:
            return None
    if len(selected) != 1:
        return None
    title, cream = inks(screen.crop((35, 157, 203, 203)))
    if cream < .70 or len(title) < 140:
        return None
    xs = [index % 168 for index in title]
    if abs((max(xs) + min(xs)) / 2 - 83) > 3:
        return None
    return selected[0], title


def similarity(left, right):
    return len(left & right) / len(left | right)


def game_levels(image):
    # Exclude status icons, the gesture bar and cutout from black-frame detection.
    w, h = image.size
    return image.crop((w // 5, h // 4, w * 4 // 5, h * 3 // 4)).convert("L").getextrema()


def find_adb():
    project = Path(__file__).resolve().parents[2] / "Codex_01"
    version = (project / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]
    editor = Path(os.getenv("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor" / version
    data = Path(os.getenv("UNITY_DATA") or editor / "Editor/Data")
    bundled = data / "PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
    return bundled if bundled.is_file() else shutil.which("adb") or "adb"


class Emulator:
    def __init__(self, serial):
        if not re.fullmatch(r"emulator-[0-9]+", serial):
            raise ValueError("Specify an emulator serial, e.g. emulator-5564")
        self.command = [find_adb(), "-s", serial]
        self.pid = None
        self.error_lines = 0
        self.last_png = None

    def adb(self, *args):
        result = subprocess.run([*self.command, *args], capture_output=True, timeout=10)
        if result.returncode:
            raise RuntimeError(f"ADB {args[0]} failed ({result.returncode})")
        return result.stdout

    def shell(self, command):
        return self.adb("shell", command).decode("utf-8", "replace").strip()

    def verify(self):
        if self.adb("emu", "avd", "name").splitlines()[:1] != [AVD.encode()]:
            raise RuntimeError(f"Expected the dedicated {AVD} emulator")
        if self.shell("wm size") != "Physical size: 720x1560":
            raise RuntimeError("Expected physical size 720x1560 with no override")
        now = self.shell("date +%s")
        if not re.fullmatch(r"\d{10}", now):
            raise RuntimeError("Cannot establish the emulator log start time")
        self.since = now + ".000"
        pid = self.shell(f"pidof {PACKAGE}")
        if not pid.isdecimal():
            raise RuntimeError(f"Open {PACKAGE} at the plaza before starting")
        self.pid = pid
        self.check()

    def check(self):
        # Keep diagnostics scoped to this process and test interval. Never clear logcat.
        lines = self.shell(
            f"pidof {PACKAGE}; dumpsys window | grep mCurrentFocus; "
            f"logcat -d -v brief --pid={self.pid} -T {self.since} -s Unity:E AndroidRuntime:E"
        ).splitlines()
        self.error_lines = sum(line.startswith(("E/Unity ", "F/Unity ")) for line in lines)
        if not lines or lines[0] != self.pid:
            raise RuntimeError("Playtest exited or changed PID")
        if len(lines) < 2 or "mCurrentFocus=Window{" not in lines[1] or f" {PACKAGE}/" not in lines[1]:
            raise RuntimeError("Playtest lost window focus")
        if self.error_lines or any(line.startswith(("E/AndroidRuntime", "F/AndroidRuntime")) for line in lines):
            raise RuntimeError("New Unity or Android runtime errors in the playtest log")
        if any(line.startswith("logcat:") for line in lines):
            raise RuntimeError("Could not read the playtest log")

    def observe(self):
        png = self.adb("exec-out", "screencap", "-p")
        result = recognize(png)
        self.last_png = png
        return result


def visit(device, source, target, titles, step):
    """Send one footer tap. Slow loads only trigger further observations."""
    start = time.monotonic()
    device.shell(f"input tap {CENTERS[target]} 1480")
    candidate = None
    next_note = 5
    while time.monotonic() - start < TIMEOUT:
        # The normal wipe takes at least 0.62 s. Require two observations for new titles.
        time.sleep(.72 if not step["polls"] else .18)
        frame = device.observe()
        step["polls"] += 1
        elapsed = time.monotonic() - start
        step["seconds"] = round(elapsed, 3)
        step["observed"] = TABS[frame[0]] if frame else "unrecognized"
        if elapsed >= TIMEOUT:
            break
        if elapsed >= next_note:
            device.check()
            print(f"Waiting {elapsed:.1f}s for {TABS[target]}, saw {step['observed']}, "
                  f"Unity error lines {device.error_lines}", flush=True)
            next_note += 5
        if not frame or frame[0] == source:
            candidate = None
            continue
        if frame[0] != target:
            raise RuntimeError(f"Unexpected selected tab {step['observed']}")
        title = frame[1]
        reference = titles.get(target, candidate)
        if reference is None:
            candidate = title
            continue
        step["title_similarity"] = round(similarity(reference, title), 4)
        if step["title_similarity"] < .94:
            if candidate is not None and similarity(candidate, title) >= .94:
                raise RuntimeError("Stationary title differs from the tab baseline")
            candidate = title
            continue
        if target not in titles:
            if any(similarity(other, title) >= .94 for other in titles.values()):
                raise RuntimeError("The title matches a different tab")
            titles[target] = title
        device.check()
        return
    raise RuntimeError(f"Timed out waiting for {TABS[target]} after one tap")


def run(serial, out, cycles):
    device = Emulator(serial)
    if cycles < 1:
        raise ValueError("Use at least one cycle")
    out.mkdir(parents=True, exist_ok=True)
    if any(out.iterdir()):
        raise ValueError("Use a new or empty output directory")
    total = cycles * len(TABS)
    summary = {"serial": serial, "planned": total, "passed": 0, "status": "stopped"}
    started = time.monotonic()
    step = {}
    try:
        device.verify()
        summary["pid"] = device.pid
        first = device.observe()
        time.sleep(.2)
        second = device.observe()
        if (not first or not second or first[0] != PLAZA or second[0] != PLAZA
                or len(first[1]) < 700 or similarity(first[1], second[1]) < .94):
            raise RuntimeError("Start on the unobstructed, stationary Korean plaza")
        titles = {PLAZA: second[1]}
        (out / "start.png").write_bytes(device.last_png)
        device.check()
        print("First cycle saves tab baselines for manual review.", flush=True)
        source = PLAZA
        with (out / "steps.jsonl").open("x", encoding="utf-8") as steps:
            for cycle in range(cycles):
                for target in route(cycle):
                    step = {"step": summary["passed"] + 1, "cycle": cycle + 1, "from": TABS[source],
                            "to": TABS[target], "baseline": target not in titles, "polls": 0}
                    visit(device, source, target, titles, step)
                    if cycle == 0:
                        (out / f"{TABS[target]}.png").write_bytes(device.last_png)
                    print(json.dumps(step), file=steps, flush=True)
                    summary["passed"] += 1
                    print(f"{summary['passed']}/{total} {TABS[source]} -> {TABS[target]} "
                          f"{step['seconds']:.2f}s", flush=True)
                    source = target
        summary["status"] = "passed"
    except (OSError, RuntimeError, subprocess.TimeoutExpired, KeyboardInterrupt) as error:
        summary.update(error=str(error) or "Interrupted", failed_step=step)
        if device.pid:
            try:
                device.check()
            except (OSError, RuntimeError, subprocess.TimeoutExpired) as diagnostic:
                summary["diagnostic"] = str(diagnostic)
            else:
                if device.last_png:
                    (out / "stopped.png").write_bytes(device.last_png)
    finally:
        summary.update(seconds=round(time.monotonic() - started, 3), unity_error_lines=device.error_lines)
        (out / "summary.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
        print(json.dumps(summary), flush=True)
    return 0 if summary["status"] == "passed" else 1


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serial", required=True)
    parser.add_argument("--out", type=Path, required=True, help="New or empty results folder")
    parser.add_argument("--cycles", type=int, default=30, help="Seven different tab transitions per cycle")
    args = parser.parse_args()
    try:
        sys.exit(run(args.serial, args.out, args.cycles))
    except (OSError, ValueError) as error:
        sys.exit(str(error))
