import tempfile
import unittest
from pathlib import Path
from threading import Thread
from urllib.error import HTTPError
from urllib.request import urlopen

from delivery import Release, ThreadingHTTPServer, checksum, handler, PREVIEW


class DeliveryTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.site = self.root / "www"
        self.site.mkdir()
        self.folder = self.root / "ServerData/sevenbells/v1/Android"
        self.folder.mkdir(parents=True)
        self.manifest = self.root / "Library/SevenBells/Android.sha256"
        self.manifest.parent.mkdir(parents=True)
        self.assets = {"first_abc.bundle": b"UnityFS\0demo", "catalog_1.0.bin": b"catalog", "catalog_1.0.hash": b"v1"}
        for name, raw in self.assets.items():
            (self.folder / name).write_bytes(raw)
        (self.folder / "old.bundle").write_bytes(b"unused")
        self.inventory()

    def inventory(self, origin="https://cdn.example.invalid/game"):
        lines = [origin + "/sevenbells/v1/Android"]
        lines += [checksum(self.folder / name) + "  " + name for name in self.assets]
        self.manifest.write_text("\n".join(lines), encoding="utf-8")

    def load(self):
        return Release(self.root, "Android")

    def test_publish_and_immutable_bundles(self):
        build = self.load()
        totals = list(build.breakdown())
        self.assertEqual(sum(size for _, _, size in totals), build.bytes)
        self.assertEqual([phase for phase, _, _ in totals], ["other bundles", "catalog and hash"])
        self.assertEqual(build.order[-2:], ["catalog_1.0.bin", "catalog_1.0.hash"])
        build.publish(self.site)
        build.publish(self.site)
        dest = self.site / build.relative
        self.assertEqual(set(p.name for p in dest.iterdir()), set(self.assets))
        (dest / "first_abc.bundle").write_bytes(b"mismatch")
        (self.folder / build.marker).write_bytes(b"v2")
        self.inventory()
        with self.assertRaises(ValueError):
            self.load().publish(self.site)
        self.assertEqual((dest / build.marker).read_bytes(), b"v1")

    def test_loopback_blocked_for_publish(self):
        self.inventory(PREVIEW)
        with self.assertRaises(ValueError):
            self.load().publish(self.site)
        self.assertFalse(list(self.site.iterdir()))

    def test_manifest_and_files(self):
        self.inventory("http://example.invalid")
        with self.assertRaises(ValueError):
            self.load()
        self.inventory()
        with self.manifest.open("a") as f:
            f.write("\n" + "0" * 64 + "  ../other.bundle")
        with self.assertRaises(ValueError):
            self.load()
        self.inventory()
        (self.folder / "catalog_1.0.bin").write_bytes(b"changed")
        with self.assertRaises(ValueError):
            self.load()

    def test_http_whitelist(self):
        self.inventory(PREVIEW)
        build = self.load()
        with ThreadingHTTPServer(("127.0.0.1", 0), handler(build)) as server:
            worker = Thread(target=server.serve_forever, daemon=True)
            worker.start()
            try:
                build.url = "http://127.0.0.1:%d/" % server.server_port + build.relative
                build.verify_http()
                for name in ("old.bundle", "%2e%2e/catalog_1.0.hash", "addressables_content_state.bin"):
                    with self.assertRaises(HTTPError) as e:
                        urlopen(build.url + "/" + name, timeout=3)
                    e.exception.close()
                    self.assertEqual(e.exception.code, 404)
            finally:
                server.shutdown()
                worker.join()


if __name__ == "__main__":
    unittest.main()
