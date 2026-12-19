"""Verify, serve on loopback, or publish a single SevenBells Addressables build."""
import argparse
import hashlib
import os
import re
import shutil
import tempfile
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import unquote, urlsplit
from urllib.request import urlopen


PROJECT = Path(__file__).resolve().parents[2] / "Codex_01"
PREVIEW = "http://127.0.0.1:18719"
PREFIX = "sevenbells/v1/"
NAME = re.compile(r"(?:[A-Za-z0-9_.-]+\.bundle|catalog_[A-Za-z0-9_.-]+\.(?:bin|hash))")


def digest(stream):
    value = hashlib.sha256()
    for block in iter(lambda: stream.read(1024 * 1024), b""):
        value.update(block)
    return value.hexdigest()


def checksum(path):
    with path.open("rb") as stream:
        return digest(stream)


class Release:
    def __init__(self, project, target):
        self.relative = PREFIX + target
        self.folder = project / "ServerData" / self.relative
        manifest = project / "Library" / "SevenBells" / (target + ".sha256")
        self.url, *rows = manifest.read_text(encoding="utf-8-sig").splitlines()
        root = self.url.removesuffix("/" + self.relative)
        address = urlsplit(root)
        self.preview = root == PREVIEW
        if root == self.url or (not self.preview and
                (address.scheme != "https" or not address.hostname or address.username is not None
                 or address.query or address.fragment)):
            raise ValueError("Invalid build origin or target")
        self.files = {}
        for row in rows:
            expected, name = row.split("  ", 1)
            if not NAME.fullmatch(name) or not re.fullmatch("[0-9a-f]{64}", expected) or name in self.files:
                raise ValueError("Invalid manifest row")
            path = self.folder / name
            if path.is_symlink() or checksum(path) != expected:
                raise ValueError(f"Build file missing or corrupt: {name}")
            if name.endswith(".bundle"):
                with path.open("rb") as stream:
                    if stream.read(8) != b"UnityFS\0":
                        raise ValueError(f"Not a UnityFS bundle: {name}")
            self.files[name] = expected
        catalogs = [n for n in self.files if n.endswith(".bin")]
        hashes = [n for n in self.files if n.endswith(".hash")]
        if len(catalogs) != 1 or hashes != [catalogs[0][:-4] + ".hash"] or len(self.files) < 3:
            raise ValueError("Incomplete catalog pair or no bundles")
        self.catalog = catalogs[0]
        self.marker = hashes[0]
        self.bundles = sorted(n for n in self.files if n.endswith(".bundle"))
        self.order = self.bundles + [self.catalog, self.marker]
        self.bytes = sum((self.folder / n).stat().st_size for n in self.files)

    def breakdown(self):
        """Account for each file once, including any groups added after this release."""
        phases = {
            "entry": {"guild", "plaza", "combat", "guide", "inventory", "menuaudio", "transitions"},
            "gear and companions": {"cast"},
            "battle base": {"battlefield", "spellaudio", "battleaudio", "augmentaudio"},
            "weapons (all)": {"weapons"},
            "terrain (all)": {"terrain"},
        }
        lookup = {group: phase for phase, groups in phases.items() for group in groups}
        buckets = {phase: [] for phase in [*phases, "other bundles"]}
        for name in self.bundles:
            group = name.partition("_assets_")[0].removeprefix("sevenbells")
            buckets[lookup.get(group, "other bundles")].append(name)
        buckets["catalog and hash"] = [self.catalog, self.marker]
        for phase, names in buckets.items():
            if names:
                yield phase, len(names), sum((self.folder / n).stat().st_size for n in names)

    def publish(self, webroot):
        # The URL prefix before /sevenbells/v1 must map to webroot. Existing hashed
        # files remain untouched, so clients running the prior catalog can finish.
        if self.preview:
            raise ValueError("Loopback content cannot be published. Rebuild with -Mode Remote.")
        destination = (webroot / self.relative).resolve()
        if not destination.is_relative_to(webroot.resolve()) or destination == self.folder.resolve():
            raise ValueError("Choose a separate web root")
        destination.mkdir(parents=True, exist_ok=True)
        for name in self.order:
            target = destination / name
            if target.is_symlink():
                raise ValueError(f"Refusing a link: {name}")
            if target.exists():
                if checksum(target) == self.files[name]:
                    continue
                if name.endswith(".bundle"):
                    raise ValueError(f"Existing bundle differs: {name}")
            with tempfile.NamedTemporaryFile(dir=destination, delete=False) as stream:
                temp = Path(stream.name)
            try:
                shutil.copyfile(self.folder / name, temp)
                if checksum(temp) != self.files[name]:
                    raise ValueError(f"Copy failed: {name}")
                temp.chmod(0o644)
                os.replace(temp, target)
            finally:
                temp.unlink(missing_ok=True)

    def verify_http(self):
        for name in self.order:
            with urlopen(self.url + "/" + name, timeout=40) as response:
                if response.status != 200 or digest(response) != self.files[name]:
                    raise ValueError(f"HTTP verification failed: {name}")
        print(f"HTTP verified {len(self.files)} files")


def handler(release):
    class Content(BaseHTTPRequestHandler):
        def do_HEAD(self):
            self.send_asset(False)

        def do_GET(self):
            self.send_asset(True)

        def send_asset(self, body):
            path = unquote(urlsplit(self.path).path)
            name = path.rsplit("/", 1)[-1]
            if path != "/" + release.relative + "/" + name or name not in release.files:
                self.send_error(404)
                return
            file = release.folder / name
            if not file.is_file() or file.is_symlink():
                self.send_error(404)
                return
            self.send_response(200)
            self.send_header("Content-Length", str(file.stat().st_size))
            self.send_header("Content-Type", "text/plain" if name.endswith(".hash") else "application/octet-stream")
            self.send_header("Cache-Control", "public,max-age=31536000,immutable" if name.endswith(".bundle") else "no-cache")
            self.end_headers()
            if body:
                with file.open("rb") as src:
                    shutil.copyfileobj(src, self.wfile)
    return Content


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["check", "serve", "publish", "verify-http"])
    parser.add_argument("--target", default="Android", choices=["Android", "StandaloneWindows64", "iOS"])
    parser.add_argument("--project", type=Path, default=PROJECT)
    parser.add_argument("--webroot", type=Path, help="Directory mapped to SB_CONTENT_ORIGIN")
    args = parser.parse_args()
    release = Release(args.project, args.target)
    print(f"{release.url}   {len(release.bundles)} bundles + catalog   {release.bytes/1e6:.2f} MB", flush=True)
    if args.action == "check":
        for phase, count, size in release.breakdown():
            print(f"{phase:22}  {count:3} files   {size / 1e6:7.2f} MB   {size:10} bytes")
    elif args.action == "serve":
        if not release.preview:
            parser.error("The catalog uses HTTPS. Use a Preview build for loopback.")
        with ThreadingHTTPServer(("127.0.0.1", 18719), handler(release)) as server:
            server.serve_forever()
    elif args.action == "verify-http":
        release.verify_http()
    elif args.action == "publish":
        if not args.webroot or not args.webroot.is_dir():
            parser.error("Supply an existing --webroot")
        release.publish(args.webroot)
        print("Published bundles, catalog and hash. Check the public endpoint with verify-http.")


if __name__ == "__main__":
    main()
