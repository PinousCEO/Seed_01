import io
import json
import struct
import unittest
from pathlib import Path
from unittest.mock import patch
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile

from build_android_test import GIB, SOURCE, build, check_space
from check_apk import RUNTIME, check_contents, check_manifest, check_zip_alignment


def arm64_library(alignment=16384, address=0):
    header = bytearray(64)
    header[:6] = b"\x7fELF\x02\x01"
    struct.pack_into("<H", header, 18, 183)
    struct.pack_into("<Q", header, 32, 64)
    struct.pack_into("<HH", header, 54, 56, 2)
    first = struct.pack("<II6Q", 1, 0, 0, 0, 0, 0, 0, 16384)
    second = struct.pack("<II6Q", 1, 0, 0, address, 0, 0, 0, alignment)
    return header + first + second


class WorkspaceTests(unittest.TestCase):
    @patch("build_android_test.shutil.disk_usage")
    def test_low_space(self, usage):
        path = Path(__file__).resolve().parent / "work" / "new"
        usage.return_value.free = 24 * GIB - 1
        with self.assertRaisesRegex(RuntimeError, "Low disk space"):
            check_space(path)
        usage.return_value.free = 24 * GIB
        check_space(path)

    @patch("build_android_test.shutil.copytree")
    def test_existing_or_in_project(self, copy):
        with patch.object(Path, "is_file", return_value=True), patch.object(Path, "is_dir", return_value=True):
            for path in (SOURCE / "NewBuild", SOURCE.parent.parent):
                with self.assertRaises(ValueError):
                    build(path)
        copy.assert_not_called()


class ApkTests(unittest.TestCase):
    def test_manifest(self):
        manifest = ("package: name='org.example.game' versionCode='1'\n"
                    "targetSdkVersion:'36'\nlaunchable-activity: name='test.Play' label='Game'\n")
        self.assertIn("test.Play", check_manifest(manifest, "org.example.game"))
        for broken in (manifest.replace("36", "35"), manifest.replace("org.", "com."),
                       manifest.replace("launchable-activity", "activity")):
            with self.subTest(broken), self.assertRaises(ValueError):
                check_manifest(broken, "org.example.game")

    def setUp(self):
        self.locations = [{"m_InternalId": RUNTIME + "/catalog.bin"}]
        self.cast = "sevenbellscast_assets_all_" + "a" * 32 + ".bundle"
        self.other = "sevenbellscombat_assets_all_" + "b" * 32 + ".bundle"
        names = [RUNTIME + "/Android", self.cast, self.other, "pack/Cast", "Watermill/Atelier",
                 "Armory", "PetRetreat", "JewelerLight", "c" * 32 + ".bundle"]
        library = arm64_library()
        self.files = {
            "assets/aa/catalog.bin": b"".join(len(n).to_bytes(4, "little") + n.encode() for n in names),
            "assets/aa/catalog.hash": b"0" * 32,
            "assets/aa/Android/" + self.cast: b"UnityFS\0cast",
            "assets/aa/Android/" + self.other: b"UnityFS\0combat",
            "lib/arm64-v8a/libunity.so": library,
            "lib/arm64-v8a/libil2cpp.so": library,
        }

    def check(self, compression=ZIP_STORED):
        settings = {"m_buildTarget": "Android", "m_CatalogLocations": self.locations}
        with ZipFile(io.BytesIO(), "w", compression=compression) as apk:
            apk.writestr("assets/aa/settings.json", json.dumps(settings))
            for path, value in self.files.items():
                apk.writestr(path, value)
            return check_contents(apk)

    def test_local(self):
        self.assertIn("2 bundles", self.check())

    def test_legacy_summon_video_size(self):
        self.files["assets/Summons/Smithy.png"] = b"current"
        self.files["assets/Other/Forge.mp4"] = b"unrelated"
        self.assertIn("Legacy summon videos: 0 files, 0 bytes", self.check())
        for name in ("Forge", "Grove", "Harbor"):
            self.files[f"assets/Summons/{name}.mp4"] = b"clip"
        self.assertIn("Legacy summon videos: 3 files, 12 bytes", self.check())

    def test_catalog_key_segments(self):
        catalog = self.files["assets/aa/catalog.bin"]
        for key in (b"Atelier/Armory", b"Watermill/Atelier/Armory", b"Armory.png"):
            self.files["assets/aa/catalog.bin"] = catalog.replace(
                len(b"Armory").to_bytes(4, "little") + b"Armory", len(key).to_bytes(4, "little") + key)
            if key.endswith(b".png"):
                with self.assertRaisesRegex(ValueError, "Armory"):
                    self.check()
            else:
                self.assertIn("2 bundles", self.check())

    def test_remote(self):
        self.locations.append({"m_InternalId": "http://127.0.0.1/test.hash"})
        with self.assertRaisesRegex(ValueError, "local Android catalog"):
            self.check()

    def test_missing_bundle(self):
        del self.files["assets/aa/Android/" + self.other]
        with self.assertRaisesRegex(ValueError, "1 missing"):
            self.check()

    def test_stale_catalog(self):
        self.files["assets/aa/catalog.bin"] = self.files["assets/aa/catalog.bin"].replace(b"Armory", b"Old")
        with self.assertRaisesRegex(ValueError, "Armory"):
            self.check()

    def test_wrong_architecture(self):
        self.files["lib/arm64-v8a/libunity.so"] = b"invalid"
        with self.assertRaisesRegex(ValueError, "ARM64"):
            self.check()

    def test_all_arm64_segments(self):
        for library in (arm64_library(4096), arm64_library(address=4096)):
            self.files["lib/arm64-v8a/libplugin.so"] = library
            with self.assertRaisesRegex(ValueError, "ELF PT_LOAD.*libplugin"):
                self.check()

    def test_compressed_libraries(self):
        self.assertIn("0 uncompressed, 2 compressed", self.check(ZIP_DEFLATED))
        self.files["lib/arm64-v8a/libil2cpp.so"] = arm64_library(4096)
        with self.assertRaisesRegex(ValueError, "ELF PT_LOAD"):
            self.check(ZIP_DEFLATED)

    def test_truncated_program_header(self):
        self.files["lib/arm64-v8a/libunity.so"] = arm64_library()[:-1]
        with self.assertRaisesRegex(ValueError, "Truncated ELF"):
            self.check()

    @patch("check_apk.subprocess.run")
    def test_zip_alignment(self, run):
        run.return_value.returncode = 0
        check_zip_alignment("zipalign", "test.apk")
        run.assert_called_once_with(["zipalign", "-c", "-P", "16", "4", "test.apk"], capture_output=True)
        run.return_value.returncode = 1
        with self.assertRaisesRegex(ValueError, "ZIP alignment failed"):
            check_zip_alignment("zipalign", "test.apk")


if __name__ == "__main__":
    unittest.main()
