"""Local-only lifecycle checks for the dedicated SevenBellsQA AVD. No game taps."""
from argparse import ArgumentParser
from io import BytesIO
import json
from pathlib import Path
import re
import subprocess
import sys
import time

sys.dont_write_bytecode = True
from PIL import Image
import test_navigation as nav


HOLE = "com.android.internal.display.cutout.emulation.hole"
ACTIVITY = nav.PACKAGE + "/com.unity3d.player.UnityPlayerGameActivity"
PHYSICAL = "Physical size: 720x1560"
SMALL = "Override size: 720x1280"
MODES = ("home", "resize", "hole", "combined")
ERRORS = (OSError, RuntimeError, subprocess.SubprocessError, ValueError, KeyboardInterrupt)


class Run:
    def __init__(self, args):
        self.args = args
        self.device = nav.Emulator(args.serial)
        self.out = args.out
        self.started = time.monotonic()
        self.result = {"mode": args.mode, "serial": args.serial, "events": [], "errors": []}

    def event(self, name, **info):
        row = {"seconds": round(time.monotonic() - self.started, 2), "event": name, **info}
        self.result["events"].append(row)
        print(json.dumps(row), flush=True)

    def error(self, phase, exc):
        self.result["errors"].append({"phase": phase, "message": str(exc) or "Interrupted"})
        self.event("failure", **self.result["errors"][-1])

    def identity(self):
        if self.device.adb("emu", "avd", "name").splitlines()[:1] != [nav.AVD.encode()]:
            raise RuntimeError("AVD mismatch. Expected SevenBellsQA")
        if self.device.shell("am get-current-user") != "0":
            raise RuntimeError("Expected the QA emulator's primary Android user 0")

    def overlays(self, expected):
        # A physical cutout on this AVD is present even with all simulated cutouts off.
        listing = self.device.shell("cmd overlay list --user 0")
        states = dict((package, mark.lower()) for mark, package in re.findall(
            r"(?m)^\s*\[([ xX])\]\s+(com\.android\.internal\.display\.cutout\.emulation\.[\w.]+)\s*$",
            listing))
        if HOLE not in states:
            raise RuntimeError("Hole overlay missing or unreadable. Check 'shell cmd overlay list --user 0'")
        active = {package for package, mark in states.items() if mark == "x"}
        if active != ({HOLE} if expected else set()):
            raise RuntimeError(f"Unexpected active cutout overlays: {sorted(active)}")

    def verify_size(self, small=False):
        actual = self.device.shell("wm size").splitlines()
        if actual != ([PHYSICAL, SMALL] if small else [PHYSICAL]):
            raise RuntimeError(f"Unexpected wm size: {actual}")

    def original(self):
        self.identity()
        self.verify_size()
        if "Override" in self.device.shell("wm density"):
            raise RuntimeError("Unexpected pre-existing density override")
        self.overlays(False)

    def focused(self):
        state = self.device.shell(f"pidof {nav.PACKAGE}; dumpsys window | grep mCurrentFocus").splitlines()
        if not state or state[0] != self.device.pid:
            raise RuntimeError("Playtest process exited or changed PID")
        return len(state) >= 2 and f" {ACTIVITY}" in state[1] and "mCurrentFocus=Window{" in state[1]

    def same_tab(self):
        deadline = time.monotonic() + 50
        last = None
        matches = 0
        while time.monotonic() < deadline:
            if self.focused():
                png = self.device.adb("exec-out", "screencap", "-p")
                with Image.open(BytesIO(png)) as frame:
                    size = frame.size
                if size == nav.SIZE:
                    last = png
                    seen = nav.recognize(png)
                    if seen and seen[0] == self.tab and nav.similarity(seen[1], self.title) >= .94:
                        matches += 1
                        if matches == 2:
                            (self.out / "restored.png").write_bytes(png)
                            self.event("same-tab", tab=nav.TABS[self.tab])
                            return
                    else:
                        matches = 0
            else:
                matches = 0
            time.sleep(.45)
        if last is not None:
            (self.out / "unrecognized.png").write_bytes(last)
        raise RuntimeError("Original menu tab not recognized twice after restoration")

    def capture_changed(self, small, hole):
        time.sleep(5)
        self.verify_size(small)
        self.overlays(hole)
        if not self.focused():
            raise RuntimeError("Playtest not focused after configuration change")
        png = self.device.adb("exec-out", "screencap", "-p")
        with Image.open(BytesIO(png)) as image:
            size = image.size
            # A destroyed GameActivity can keep focus and its PID while rendering only black.
            darkest, brightest = nav.game_levels(image)
        (self.out / "changed.png").write_bytes(png)
        self.event("manual-review", file="changed.png", size=size, hole=hole,
                   luminance=[darkest, brightest])
        if size != ((720, 1280) if small else nav.SIZE):
            raise RuntimeError(f"Unexpected screenshot size {size}")
        if brightest < 16:
            raise RuntimeError("Black game screen after configuration change")

    def home(self):
        self.event("home")
        try:
            self.device.shell("input keyevent KEYCODE_HOME")
            time.sleep(2)
            if self.focused():
                raise RuntimeError("App retained focus after HOME")
            self.event("background")
        finally:
            self.identity()
            if self.device.shell(f"pidof {nav.PACKAGE}") != self.device.pid:
                raise RuntimeError("Not relaunching a changed process after HOME")
            self.device.shell("am start --user 0 -f 0x10200000 -a android.intent.action.MAIN "
                              f"-c android.intent.category.LAUNCHER -n {ACTIVITY}")
            self.event("resume-requested")

    def configure(self):
        hole = self.args.mode in ("hole", "combined")
        small = self.args.mode in ("resize", "combined")
        undo = []
        try:
            if hole:
                # Register each inverse before dispatch in case the ADB reply times out.
                undo.append(("hole-off", f"cmd overlay disable --user 0 {HOLE}"))
                self.device.shell(f"cmd overlay enable --user 0 {HOLE}")
                self.event("hole-on-requested")
            if small:
                undo.append(("size-reset", "wm size reset"))
                self.device.shell("wm size 720x1280")
                self.event("resize-requested")
            self.capture_changed(small, hole)
        finally:
            # Never let one failed restore suppress the other. Do not touch a replacement AVD.
            for name, command in reversed(undo):
                try:
                    self.identity()
                    self.device.shell(command)
                    self.event(name)
                except ERRORS as exc:
                    self.error(name, exc)

    def diagnostics(self):
        self.identity()
        dev = self.device
        unity = dev.shell(f"logcat -d -v threadtime --pid={dev.pid} -T {dev.since} -s Unity:I AndroidRuntime:E")
        am = dev.shell(f"logcat -d -v threadtime -T {dev.since} -s ActivityManager:E InputDispatcher:W")
        package_errors = [line for line in am.splitlines() if nav.PACKAGE in line and re.search(
            r"ANR in |not responding|timed out|unresponsive", line, re.I)]
        error_lines = [line for line in unity.splitlines() if re.search(r"\s[EF]\s+(?:Unity|AndroidRuntime)\s*:", line)]
        signals = [line for line in unity.splitlines() if re.search(
            r"APP_CMD_|FireStateChangeNotifications|state change monitor|Exception|AndroidRuntime| [EF] Unity", line)]
        (self.out / "events.log").write_text("\n".join(signals + package_errors), encoding="utf-8")
        self.result.update(unity_runtime_error_lines=len(error_lines), anr_related_lines=len(package_errors),
                           null_ref_lines=unity.count("NullReferenceException"),
                           monitor_lines=unity.count("FireStateChangeNotifications"),
                           pid_unchanged=dev.shell(f"pidof {nav.PACKAGE}") == dev.pid)
        if error_lines or package_errors or "NullReferenceException" in unity:
            raise RuntimeError("Review the playtest errors in events.log")
        dev.check()

    def run(self):
        self.out.mkdir(parents=True, exist_ok=True)
        if any(self.out.iterdir()):
            raise ValueError("Choose an empty output directory")
        authorized = False
        try:
            self.device.verify()
            self.original()
            first = self.device.observe()
            time.sleep(.35)
            second = self.device.observe()
            if (not first or not second or second[0] not in (0, nav.PLAZA) or first[0] != second[0]
                    or nav.similarity(first[1], second[1]) < .94 or not self.focused()):
                raise RuntimeError("Start on a stable, unobstructed gear or plaza tab")
            self.tab, self.title = second
            self.result.update(pid=self.device.pid, tab=nav.TABS[self.tab], since=self.device.since)
            (self.out / "start.png").write_bytes(self.device.last_png)
            self.device.check()
            self.event("ready", tab=nav.TABS[self.tab], pid=self.device.pid)
            authorized = True
            if self.args.mode == "home":
                self.home()
            else:
                self.configure()
        except ERRORS as exc:
            self.error("exercise" if authorized else "preflight", exc)
        finally:
            if authorized:
                try:
                    self.original()
                    self.result["settings_restored"] = True
                    self.event("settings-verified")
                    self.same_tab()
                    time.sleep(1)
                except ERRORS as exc:
                    self.error("restore-check", exc)
                try:
                    self.diagnostics()
                except ERRORS as exc:
                    self.error("diagnostics", exc)
            self.result.update(status="failed" if self.result["errors"] else "passed",
                               seconds=round(time.monotonic() - self.started, 2))
            (self.out / "summary.json").write_text(json.dumps(self.result, indent=2), encoding="utf-8")
            print(json.dumps(self.result), flush=True)
        return int(bool(self.result["errors"]))


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=MODES)
    parser.add_argument("--serial", required=True)
    parser.add_argument("--out", type=Path, required=True, help="New or empty local folder")
    sys.exit(Run(parser.parse_args()).run())
