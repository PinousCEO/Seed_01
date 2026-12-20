"""Inspect the Android handoff from a fresh checkout. No builds or publishing."""
import argparse
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile


ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Codex_01"
SETTINGS = PROJECT / "ProjectSettings"


def content_mode(settings):
    """Read only the active profile. Unity's ContentDelivery.Check is authoritative."""
    if re.search(r"(?m)^  m_BuildRemoteCatalog: 0$", settings):
        return "Local (bundled)"
    active = re.search(r"(?m)^  m_ActiveProfileId: (\w+)$", settings)
    key = re.search(r"    - m_Id: (\w+)\n      m_Name: Remote\.LoadPath\n", settings)
    if active and key:
        profiles = settings.partition("    m_ProfileEntryNames:")[0]
        for profile in profiles.split("    - m_InheritedParent:")[1:]:
            if f"\n      m_Id: {active[1]}\n" not in profile:
                continue
            line = profile.partition(f"      - m_Id: {key[1]}\n        m_Value: ")[2]
            url = line.partition("\n")[0].strip(" '\"")
            if url.startswith("http://127.0.0.1:18719/"):
                return "Preview (player build and publish blocked)"
            if url.startswith("https://"):
                return "Remote HTTPS (delivery not verified)"
    return "Unknown (inspect the active Unity profile)"


def run_tests(data):
    jobs = [
        ("Startup/test_delivery.py",),
        ("Business/test_model.py",),
        ("League/test_service.py",),
        ("Balance/run.py", "effects"),
        ("Balance/run.py", "rewards"),
        ("Balance/run.py", "rotation", "2026-12-20"),
    ]
    with tempfile.TemporaryDirectory(prefix="SevenBells-check-") as work:
        env = dict(os.environ, UNITY_DATA=str(data), SEVENBELLS_RULES=work,
                   PYTHONDONTWRITEBYTECODE="1", PYTHONUTF8="1")
        for script, *args in jobs:
            print("Running", script, *args, flush=True)
            result = subprocess.run([sys.executable, "-B", ROOT / "Tools" / script, *args],
                                    cwd=ROOT, env=env)
            if result.returncode:
                return result.returncode
    print("Local checks passed. Unity validation and device testing are separate.")
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="Also run local regression suites")
    args = parser.parse_args()
    version = (SETTINGS / "ProjectVersion.txt").read_text(encoding="utf-8-sig").splitlines()[0].split()[1]
    hub = Path(os.getenv("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor"
    data = Path(os.getenv("UNITY_DATA") or hub / version / "Editor/Data").resolve()
    modules = data / "PlaybackEngines/AndroidPlayer"
    address = PROJECT / "Assets/AddressableAssetsData/AddressableAssetSettings.asset"
    print("Project Unity version:", version)
    print("Unity compiler:", "found" if (data / "DotNetSdkRoslyn/csc.dll").is_file() else "set UNITY_DATA")
    print("Bundled Android tools:", ", ".join(
        f"{name} {'found' if (modules / name).is_dir() else 'missing'}"
        for name in ("SDK", "NDK", "OpenJDK")))
    print("Addressables:", content_mode(address.read_text(encoding="utf-8-sig")))
    for key in ("SB_CONTENT_ORIGIN", "SB_WEBROOT"):
        print(key, "set" if os.getenv(key, "").strip() else "not set")
    print("Next steps: Tools/Startup/RELEASE.md")
    return run_tests(data) if args.test else 0


if __name__ == "__main__":
    sys.exit(main())
