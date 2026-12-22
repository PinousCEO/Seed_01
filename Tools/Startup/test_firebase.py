"""Synthetic, offline checks for the Android Google sign-in configuration."""
from contextlib import redirect_stdout, redirect_stderr
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import check_firebase as checker


RELEASE = checker.RELEASE_PACKAGE
PLAYTEST = checker.TEST_PACKAGE
NUMBER = "123456789012"
CERT = "a1" * 20
WEB_ID = NUMBER + "-syntheticweb.apps.googleusercontent.com"


def android_oauth(package, fingerprint=CERT):
    return {"client_type": 1, "client_id": NUMBER + "-syntheticandroid.apps.googleusercontent.com",
            "android_info": {"package_name": package, "certificate_hash": fingerprint}}


def client(package):
    return {"client_info": {"mobilesdk_app_id": "1:" + NUMBER + ":android:" + "b" * 24,
                            "android_client_info": {"package_name": package}},
            "api_key": [{"current_key": "AIza" + "t" * 35}],
            "oauth_client": [android_oauth(package), {"client_type": 3, "client_id": WEB_ID}]}


class FirebaseTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        patcher = patch.object(checker, "FIREBASE", self.root)
        patcher.start()
        self.addCleanup(patcher.stop)
        self.path = self.root / RELEASE / "google-services.json"
        self.path.parent.mkdir()
        self.app = client(RELEASE)
        self.data = {"project_info": {"project_number": NUMBER, "project_id": "test-sevenbells"},
                     "client": [self.app]}

    def write(self):
        self.path.write_text(json.dumps(self.data), encoding="utf-8-sig")

    def cli(self, *args):
        output = io.StringIO()
        with redirect_stdout(output), redirect_stderr(output):
            result = checker.main(list(args))
        for value in (NUMBER, WEB_ID, CERT, "AIza", "sensitive", str(self.path)):
            self.assertNotIn(value, output.getvalue())
        return result

    def test_missing_is_optional_for_environment_report(self):
        self.assertEqual(checker.config_status(), checker.MISSING)
        self.assertEqual(self.cli(), 1)

    def test_staged_release(self):
        self.write()
        self.assertEqual(checker.config_status(), checker.VALID)
        self.assertEqual(self.cli("--sha1", CERT), 0)
        self.assertEqual(self.cli("--package", PLAYTEST), 1)

    def test_matching_package_only(self):
        self.data["client"].insert(0, client(PLAYTEST))
        self.write()
        self.assertEqual(self.cli("--config", str(self.path), "--package", PLAYTEST), 0)
        self.app["oauth_client"].clear()
        self.write()
        self.assertEqual(self.cli(), 1)

    def test_playtest_folder(self):
        self.path = self.root / PLAYTEST / "google-services.json"
        self.path.parent.mkdir()
        self.data["client"] = [client(PLAYTEST)]
        self.write()
        self.assertEqual(self.cli("--package", PLAYTEST), 0)
        self.assertEqual(self.cli("--config", str(self.path)), 1)

    def test_duplicate_matching_package(self):
        self.data["client"].append(client(RELEASE))
        self.write()
        self.assertEqual(self.cli(), 1)

    def test_client_field_formats(self):
        for obj, key, invalid in (
            (self.data["project_info"], "project_number", "12a"),
            (self.data["project_info"], "project_id", "Test Project"),
            (self.app["client_info"], "mobilesdk_app_id", "1:987654321098:android:" + "c" * 16),
            (self.app["client_info"], "mobilesdk_app_id", "1:" + NUMBER + ":ios:" + "c" * 16),
            (self.app["api_key"][0], "current_key", "AIza-short"),
            (self.app["oauth_client"][1], "client_id", "sensitive"),
            (self.app["oauth_client"][0], "client_id", "987654321098-web.apps.googleusercontent.com"),
            (self.app["oauth_client"][0]["android_info"], "package_name", PLAYTEST),
            (self.app["oauth_client"][0]["android_info"], "certificate_hash", "z" * 40),
            (self.app["oauth_client"][0], "client_type", True),
            (self.app["oauth_client"][1], "client_type", 2),
        ):
            with self.subTest(field=key), patch.dict(obj, {key: invalid}):
                self.write()
                self.assertEqual(self.cli(), 1)

    def test_multiple_certificates(self):
        self.app["oauth_client"].append(android_oauth(RELEASE, "bc" * 20))
        self.write()
        self.assertEqual(self.cli("--sha1", ":".join(["BC"] * 20)), 0)
        self.assertEqual(self.cli("--sha1", "bc" * 20), 0)
        for bad in ("cd" * 20, "bc" * 32, "BC:" * 20, "sensitive"):
            self.assertEqual(self.cli("--sha1", bad), 1)

    def test_redacts_invalid_files(self):
        for malformed in (b'"sensitive"', b'{"sensitive": ', b'\xff', b'[]',
                          b'{"client":null}', b'{"sensitive": 1, "sensitive": 2}'):
            self.path.write_bytes(malformed)
            self.assertEqual(self.cli(), 1)
        self.assertEqual(self.cli("--config", str(self.path.parent)), 1)

    def test_rejects_private_credentials_even_with_valid_client(self):
        for mistake in ({"type": "service_account"}, {"private_key": "sensitive"},
                        {"client_secret": "sensitive"}, {"note": "-----BEGIN RSA PRIVATE KEY-----"}):
            self.data["other"] = [mistake]
            self.write()
            self.assertIn("detected", checker.config_status())
            self.assertEqual(self.cli(), 1)
        self.path.write_text("-----BEGIN PRIVATE KEY-----\nsensitive", encoding="utf-8")
        self.assertIn("detected", checker.config_status())
        self.assertEqual(self.cli(), 1)


if __name__ == "__main__":
    unittest.main()
