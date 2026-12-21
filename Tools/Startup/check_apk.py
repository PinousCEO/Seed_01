"""Check a Seven Bells local Android playtest APK without installing it."""
import argparse
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys
from zipfile import BadZipFile, ZIP_STORED, ZipFile


RUNTIME = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}"
BACKGROUNDS = ("Armory", "JewelerLight", "PetRetreat")
OLD_SUMMON_FILMS = {"assets/summons/" + name + ".mp4" for name in ("forge", "grove", "harbor")}
EXE = ".exe" if os.name == "nt" else ""


def android_tools(sdk):
    if sdk is None:
        project = Path(__file__).resolve().parents[2] / "Codex_01"
        version = (project / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig").split()[1]
        hub = Path(os.getenv("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor"
        data = Path(os.getenv("UNITY_DATA") or hub / version / "Editor/Data")
        sdk = data / "PlaybackEngines/AndroidPlayer/SDK"
    folders = [p for p in (sdk / "build-tools").glob("*") if re.fullmatch(r"\d+(\.\d+)*", p.name)]
    for folder in sorted(folders, key=lambda p: tuple(map(int, p.name.split("."))), reverse=True):
        aapt = folder / ("aapt" + EXE)
        signer = folder / "lib/apksigner.jar"
        zipalign = folder / ("zipalign" + EXE)
        if aapt.is_file() and signer.is_file() and zipalign.is_file():
            break
    else:
        raise ValueError("Missing aapt, apksigner.jar or zipalign. Set UNITY_DATA or pass --sdk <Android SDK>.")
    java_home = os.getenv("JAVA_HOME")
    for home in (sdk.parent / "OpenJDK", Path(java_home) if java_home else None):
        if home and (java := home / "bin" / ("java" + EXE)).is_file():
            return aapt, java, signer, zipalign
    if java := shutil.which("java"):
        return aapt, java, signer, zipalign
    raise ValueError("Missing Java. Set JAVA_HOME or add java to PATH.")


def check_manifest(badging, package):
    app = re.search(r"^package: name='([^']+)'", badging, re.M)
    target = re.search(r"^targetSdkVersion:'(\d+)'", badging, re.M)
    launcher = re.search(r"^launchable-activity: name='([^']+)'", badging, re.M)
    if not app or app[1] != package:
        raise ValueError(f"Expected package {package}.")
    if not target or int(target[1]) < 36:
        raise ValueError("Expected target SDK 36 or higher.")
    if not launcher:
        raise ValueError("Missing launcher activity.")
    return f"{package} (target SDK {target[1]}) launches {launcher[1]}"


def check_elf(stream, name):
    # ELF64 little-endian, e_machine = EM_AARCH64. Only read program headers.
    header = stream.read(64)
    if len(header) != 64 or header[:6] != b"\x7fELF\x02\x01" or header[18:20] != b"\xb7\x00":
        raise ValueError(f"Invalid ARM64 library {name}.")
    table, = struct.unpack_from("<Q", header, 32)
    size, count = struct.unpack_from("<HH", header, 54)
    if table < 64 or size != 56:
        raise ValueError(f"Invalid ELF program header table in {name}.")
    stream.seek(table)
    loaded = False
    for _ in range(count):
        entry = stream.read(size)
        if len(entry) != size:
            raise ValueError(f"Truncated ELF program header in {name}.")
        kind, _, offset, address, _, _, _, alignment = struct.unpack("<II6Q", entry)
        if kind != 1:  # PT_LOAD
            continue
        loaded = True
        if alignment < 16384 or alignment & (alignment - 1) or (address - offset) % alignment:
            raise ValueError(f"ELF PT_LOAD fails 16 KiB alignment in {name} (p_align={alignment}).")
    if not loaded:
        raise ValueError(f"Missing ELF PT_LOAD in {name}.")


def check_zip_alignment(zipalign, path):
    result = subprocess.run([zipalign, "-c", "-P", "16", "4", path], capture_output=True)
    if result.returncode:
        raise ValueError("ZIP alignment failed. Check uncompressed .so offsets and zipalign -P 16 support.")


def check_contents(apk):
    libraries = [item for item in apk.infolist() if item.filename.startswith("lib/arm64-v8a/")
                 and item.filename.endswith(".so")]
    for name in ("libunity.so", "libil2cpp.so"):
        apk.getinfo("lib/arm64-v8a/" + name)
    for item in libraries:
        with apk.open(item) as stream:
            check_elf(stream, item.filename)
    stored = sum(item.compress_type == ZIP_STORED for item in libraries)

    settings = json.loads(apk.read("assets/aa/settings.json"))
    locations = [item["m_InternalId"] for item in settings["m_CatalogLocations"]]
    if settings["m_buildTarget"] != "Android" or locations != [RUNTIME + "/catalog.bin"]:
        raise ValueError("Expected one local Android catalog without remote dependencies.")
    catalog = apk.read("assets/aa/catalog.bin")
    if (RUNTIME + "/Android").encode() not in catalog or re.search(rb"https?:/", catalog, re.I):
        raise ValueError("Expected local Android bundle paths.")
    if not re.fullmatch(rb"[0-9a-fA-F]{32}", apk.read("assets/aa/catalog.hash").strip()):
        raise ValueError("Invalid Addressables catalog.hash format.")

    # Addressables 2.x stores path segments separately. Match this project's
    # AppendHash filenames, ignoring internal entries named only <hash>.bundle.
    names = re.findall(rb"[\w.-]+_[0-9a-f]{32}\.bundle", catalog)
    prefix = "assets/aa/Android/"
    expected = {prefix + name.decode("ascii") for name in names}
    bundles = [item for item in apk.infolist() if item.filename.startswith("assets/aa/")
               and item.filename.endswith(".bundle")]
    actual = {item.filename for item in bundles}
    if not expected or expected != actual or len(actual) != len(bundles):
        raise ValueError(f"Bundle mismatch ({len(expected)} listed, {len(bundles)} packaged, "
                         f"{len(expected - actual)} missing, {len(actual - expected)} extra).")
    for item in bundles:
        with apk.open(item) as stream:
            if stream.read(8) != b"UnityFS\0":
                raise ValueError(f"Invalid Unity bundle header in {item.filename}.")
    cast = [item for item in bundles if item.filename.startswith(prefix + "sevenbellscast_assets_all_")]
    if len(cast) != 1 or b"pack/Cast" not in catalog or b"Watermill/Atelier" not in catalog:
        raise ValueError("Missing Cast bundle or catalog entries.")
    # The catalog splits common prefixes at different slashes. Check complete
    # length-prefixed keys so an asset filename alone cannot satisfy this check.
    for name in BACKGROUNDS:
        keys = (prefix + name for prefix in ("", "Atelier/", "Watermill/Atelier/"))
        if not any(len(key).to_bytes(4, "little") + key.encode("ascii") in catalog for key in keys):
            raise ValueError(f"Missing Cast catalog name {name}.")
    # Older, signed playtest builds are still useful for comparison. Report their
    # actual ZIP payload separately from the Addressables bundle total.
    films = [item for item in apk.infolist() if item.filename.lower() in OLD_SUMMON_FILMS]
    return (f"ELF PT_LOAD alignment >= 16 KiB for {len(libraries)} ARM64 libraries "
            f"({stored} uncompressed, {len(libraries) - stored} compressed in ZIP).\n"
            f"ARM64 Unity + IL2CPP, local catalog {len(catalog):,} bytes, "
            f"{len(bundles)} bundles {sum(item.file_size for item in bundles):,} bytes "
            f"including Cast {cast[0].file_size:,} bytes\nCast names in catalog: {', '.join(BACKGROUNDS)}\n"
            f"Legacy summon videos: {len(films)} files, {sum(item.compress_size for item in films):,} bytes in APK.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    parser.add_argument("--package", default="com.sevenbells.playtest")
    parser.add_argument("--sdk", type=Path, help="Android SDK root (default: Unity's bundled SDK)")
    args = parser.parse_args()
    try:
        path = args.apk.resolve(strict=True)
        aapt, java, signer, zipalign = android_tools(args.sdk)
        badging = subprocess.run([aapt, "dump", "badging", path], capture_output=True)
        if badging.returncode:
            raise ValueError("aapt could not read the APK manifest.")
        print(check_manifest(badging.stdout.decode("utf-8", errors="replace"), args.package))
        # Run the SDK JAR directly, avoiding shell scripts and certificate output.
        result = subprocess.run([java, "-jar", signer, "verify", path], capture_output=True)
        if result.returncode:
            raise ValueError("apksigner verify failed. Check the Java runtime and APK signature.")
        print(f"Signature verified. APK {path.stat().st_size:,} bytes.")
        with ZipFile(path) as apk:
            print(check_contents(apk))
        check_zip_alignment(zipalign, path)
        print("ZIP alignment verified (16 KiB for uncompressed .so files, 4 bytes for other stored entries).")
    except (OSError, ValueError, BadZipFile, KeyError, TypeError) as error:
        print(f"APK check failed: {error}", file=sys.stderr)
        return 1
    print("Static checks passed. Device startup and gameplay still require testing.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
