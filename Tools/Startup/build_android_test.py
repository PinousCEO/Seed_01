"""Build an offline ARM64 playtest APK from the current working files, without editing the source project."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[1] / "Codex_01"
GIB = 1024 ** 3


def check_space(work):
    # The new project, generated C++ and Gradle intermediates coexist until packaging.
    volume = next((path for path in work.parents if path.exists()), None)
    if volume is None or not volume.is_dir():
        raise ValueError("Choose --work on an available drive under a directory.")
    free = shutil.disk_usage(volume).free / GIB
    print(f"Build volume {volume.anchor} has {free:.1f} GiB free.", flush=True)
    if free < 24:
        raise RuntimeError("Low disk space for a fresh Android build. Choose --work on a volume "
                           "with at least 24 GiB free (30 GiB recommended).")


def build(work):
    version = (SOURCE / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig").split()[1]
    hub = Path(os.getenv("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor"
    data = Path(os.getenv("UNITY_DATA") or hub / version / "Editor/Data").resolve()
    editor = data.parent / "Unity.exe"
    if not editor.is_file() or not (data / "PlaybackEngines/AndroidPlayer").is_dir():
        raise RuntimeError(f"Install Unity {version} with Android support or set UNITY_DATA.")
    if work.is_relative_to(SOURCE.parent):
        raise ValueError("Choose a new work folder outside the repository.")
    if work.exists():
        raise ValueError("Choose a new, unused work folder.")
    check_space(work)
    work.mkdir(parents=True, exist_ok=False)
    project = work / "Codex_01"
    apk = work / "SevenBells-playtest.apk"
    log = work / "Android-playtest.log"
    print("Staging fresh project in", work, flush=True)
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(SOURCE / folder, project / folder)
    shutil.copyfile(HERE / "AndroidPlaytest.cs", project / "Assets/SevenBells/Editor/AndroidPlaytest.cs")
    print("Unity log:", log, flush=True)
    run = subprocess.run([editor, "-batchmode", "-nographics", "-quit", "-projectPath", project,
                          "-buildTarget", "Android", "-executeMethod", "SevenBells.Editor.AndroidPlaytest.Build",
                          "-logFile", log], env=dict(os.environ, SB_PLAYTEST_APK=str(apk)),
                         creationflags=subprocess.CREATE_NO_WINDOW)
    if run.returncode or not apk.is_file() or b"PLAYTEST built " not in log.read_bytes():
        raise RuntimeError(f"Unity did not complete the APK. Inspect {log}")
    print("APK:", apk, flush=True)
    return subprocess.run([sys.executable, "-B", HERE / "check_apk.py", apk]).returncode


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--work", type=Path, required=True, help="New, unused work folder on a local SSD")
    try:
        sys.exit(build(parser.parse_args().work.resolve()))
    except (OSError, ValueError, RuntimeError) as error:
        sys.exit(str(error))
