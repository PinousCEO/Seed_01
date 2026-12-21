"""Check the Android Firebase client file for SevenBells without contacting Google."""
import argparse
import json
from pathlib import Path
import re
import sys


RELEASE_PACKAGE = "com.pinous.sevenbells"
TEST_PACKAGE = "com.sevenbells.playtest"
FIREBASE = Path(__file__).resolve().parents[2] / "Codex_01" / "Firebase"
MISSING = "not configured (guest only)"
VALID = "configuration valid (console and device checks pending)"


class ConfigError(ValueError):
    """Only fixed, non-sensitive diagnostics are safe to show to the builder."""


def client_object(pairs):
    result = {}
    for key, value in pairs:
        if (key in ("private_key", "private_key_id", "client_secret", "service_account")
                or (key == "type" and value == "service_account")):
            raise ConfigError("server credentials detected, use Android google-services.json")
        if key in result:
            raise ConfigError("duplicate JSON field")
        result[key] = value
    return result


def objects(value):
    if not isinstance(value, list) or not all(isinstance(v, dict) for v in value):
        raise ConfigError("expected a list of Android client settings")
    return value


def field(obj, name, pattern):
    value = obj.get(name) if isinstance(obj, dict) else None
    if not isinstance(value, str) or not re.fullmatch(pattern, value):
        raise ConfigError(f"missing or malformed {name}")
    return value


def validate(data, package, sha1=None):
    """Check the selected client only. Debug, upload and Play certificates can coexist."""
    if not isinstance(data, dict):
        raise ConfigError("expected Android google-services.json")
    project = data.get("project_info")
    number = field(project, "project_number", r"[1-9][0-9]{0,18}")
    field(project, "project_id", r"[a-z][a-z0-9-]{4,28}[a-z0-9]")

    clients = []
    for entry in objects(data.get("client")):
        info = entry.get("client_info")
        android = info.get("android_client_info") if isinstance(info, dict) else None
        if isinstance(android, dict) and android.get("package_name") == package:
            clients.append(entry)
    if len(clients) != 1:
        raise ConfigError("expected exactly one matching Android package")
    client = clients[0]
    field(client["client_info"], "mobilesdk_app_id", "1:" + number + r":android:[0-9a-fA-F]{16,32}")
    keys = objects(client.get("api_key"))
    field(keys[0] if keys else None, "current_key", r"AIza[A-Za-z0-9_-]{35}")

    # The Google services plugin reads oauth_client from the matching client,
    # not the nested invitations list or a different app in the same project.
    ids = objects(client.get("oauth_client"))
    web = False
    certificates = set()
    for oauth in ids:
        kind = oauth.get("client_type")
        if type(kind) is not int or kind not in (1, 3):
            continue
        if kind == 1:
            android = oauth.get("android_info")
            if not isinstance(android, dict) or android.get("package_name") != package:
                continue
            certificates.add(field(android, "certificate_hash", r"[a-fA-F0-9]{40}").lower())
        else:
            web = True
        field(oauth, "client_id", number + r"-[a-zA-Z0-9_-]+\.apps\.googleusercontent\.com")
    if not web:
        raise ConfigError("missing web OAuth client, enable Google sign-in and download the updated file")
    if not certificates:
        raise ConfigError("missing Android OAuth client for the selected package and signing certificate")
    if sha1 is not None:
        if not re.fullmatch(r"(?:[0-9A-Fa-f]{40}|(?:[0-9A-Fa-f]{2}:){19}[0-9A-Fa-f]{2})", sha1):
            raise ConfigError("expected a SHA-1 fingerprint in hexadecimal")
        if sha1.replace(":", "").lower() not in certificates:
            raise ConfigError("no matching Android signing certificate")


def config_status(path=None, package=RELEASE_PACKAGE, sha1=None):
    """Report optional setup for check_mobile without printing paths or config values."""
    if package not in (RELEASE_PACKAGE, TEST_PACKAGE):
        return "invalid configuration (unknown Android package)"
    config = Path(path) if path is not None else FIREBASE / package / "google-services.json"
    try:
        text = config.read_text(encoding="utf-8-sig")
        if "PRIVATE KEY-----" in text:
            raise ConfigError("private key detected, use Android google-services.json")
        validate(json.loads(text, object_pairs_hook=client_object), package, sha1)
    except FileNotFoundError:
        return MISSING
    except ConfigError as exc:
        return f"invalid configuration ({exc})"
    except (ValueError, OSError, RecursionError):
        return "invalid configuration (unreadable file or malformed JSON)"
    return VALID


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--config", type=Path, help="Override Codex_01/Firebase/<package>/google-services.json")
    parser.add_argument("--package", choices=(RELEASE_PACKAGE, TEST_PACKAGE), default=RELEASE_PACKAGE)
    parser.add_argument("--sha1", help="Expected signing certificate SHA-1 with or without colons")
    args = parser.parse_args(argv)
    status = config_status(args.config, args.package, args.sha1)
    print("Firebase:", status)
    return 0 if status == VALID else 1


if __name__ == "__main__":
    sys.exit(main())
