"""Inspect the Android handoff from a fresh checkout. No builds or publishing."""
import argparse
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile

from check_firebase import config_status, MISSING, VALID, RELEASE_PACKAGE

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Codex_01"
SETTINGS = PROJECT / "ProjectSettings"
ANDROID_ID = RELEASE_PACKAGE


def android_identifier(settings):
    """Read the Android override, ignoring Standalone and the separate test project."""
    ids = re.search(r"(?m)^  applicationIdentifier:\n((?:    [^\n]*\n)+)", settings)
    if not ids or not re.search(r"(?m)^  overrideDefaultApplicationIdentifier: 1$", settings):
        return None
    android = re.search(r"(?m)^    Android: (\S+)$", ids[1])
    return android[1] if android else None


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
        ("Startup/test_apk.py",),
        ("Startup/test_firebase.py",),
        ("Startup/test_connect_firebase.py",),
        ("Startup/test_send_notice.py",),
        ("Business/test_model.py",),
        ("League/test_service.py",),
        ("Balance/run.py", "effects"),
        ("Balance/run.py", "rewards"),
        ("Balance/run.py", "tempo", "12", "5200", "1"),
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
    package = android_identifier((SETTINGS / "ProjectSettings.asset").read_text(encoding="utf-8-sig"))
    firebase = config_status()
    print("Project Unity version:", version)
    print("Android project ID:", package or "no explicit override")
    print("Firebase:", firebase)
    print("Unity compiler:", "found" if (data / "DotNetSdkRoslyn/csc.dll").is_file() else "set UNITY_DATA")
    print("Bundled Android tools:", ", ".join(
        f"{name} {'found' if (modules / name).is_dir() else 'missing'}"
        for name in ("SDK", "NDK", "OpenJDK")))
    print("Addressables:", content_mode(address.read_text(encoding="utf-8-sig")))
    for key in ("SB_CONTENT_ORIGIN", "SB_WEBROOT"):
        print(key, "set" if os.getenv(key, "").strip() else "not set")
    print("Next steps: Tools/Startup/RELEASE.md")
    if package != ANDROID_ID:
        print("Expected Android package:", ANDROID_ID, file=sys.stderr)
        return 1
    if firebase not in (MISSING, VALID):
        return 1
    return run_tests(data) if args.test else 0


if __name__ == "__main__":
    sys.exit(main())
