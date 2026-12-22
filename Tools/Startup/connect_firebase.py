"""Read and validate a registered Firebase Android app. Local save requires --save."""
import argparse
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

import check_firebase as checker


def cli_command():
    """Avoid invoking an npm .cmd shim through cmd.exe, even with shell=False."""
    if sys.platform == "win32":
        exe = shutil.which("firebase.exe")
        if exe:
            return [exe]
        shim = shutil.which("firebase.cmd")
        node = shutil.which("node.exe")
        if shim and node:
            script = Path(shim).parent / "node_modules/firebase-tools/lib/bin/firebase.js"
            if script.is_file():
                return [node, str(script)]
    else:
        command = shutil.which("firebase")
        if command:
            return [command]
    raise checker.ConfigError("Firebase CLI not found. Install firebase-tools and sign in separately.")


def read_cli(command, directory, project, action, *args):
    # Keep project aliases and CLI debug logs out of the checkout. Only the CLI's
    # existing user session is used. Disable legacy tokens and service key fallback.
    env = os.environ.copy()
    env.pop("FIREBASE_TOKEN", None)
    env["GOOGLE_APPLICATION_CREDENTIALS"] = str(Path(directory) / "no-application-credentials")
    env["CI"] = "true"
    proc = subprocess.run([*command, action, "ANDROID", *args, "--project", project,
                           "--json", "--non-interactive"], cwd=directory, env=env,
                          stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                          timeout=60, shell=False)
    if proc.returncode:
        raise checker.ConfigError(f"{action} failed. Check Firebase CLI sign-in and project access.")
    response = json.loads(proc.stdout, object_pairs_hook=checker.client_object)
    if not isinstance(response, dict) or response.get("status") != "success":
        raise checker.ConfigError(f"{action} did not return a successful JSON response.")
    return response.get("result")


def fetch(project, package, sha1):
    if not re.fullmatch(r"[a-z][a-z0-9-]{4,28}[a-z0-9]", project):
        raise checker.ConfigError("Use the Firebase project ID, not a URL, display name or project number.")
    command = cli_command()
    with tempfile.TemporaryDirectory(prefix="SevenBells-Firebase-") as directory:
        apps = read_cli(command, directory, project, "apps:list")
        matches = [app for app in checker.objects(apps)
                   if app.get("packageName") == package and app.get("platform") == "ANDROID"
                   and app.get("projectId") == project and app.get("state", "ACTIVE") == "ACTIVE"]
        if len(matches) != 1:
            raise checker.ConfigError("Expected exactly one active Android app for this project and package.")
        app_id = checker.field(matches[0], "appId", r"1:[1-9][0-9]{0,18}:android:[0-9a-fA-F]{16,32}")
        result = read_cli(command, directory, project, "apps:sdkconfig", app_id)
    if not isinstance(result, dict) or result.get("fileName") != "google-services.json":
        raise checker.ConfigError("Unexpected SDK config file.")
    contents = result.get("fileContents")
    if not isinstance(contents, str) or "PRIVATE KEY-----" in contents:
        raise checker.ConfigError("Expected Android client settings only.")
    data = json.loads(contents, object_pairs_hook=checker.client_object)
    checker.validate(data, package, sha1)
    info = [c.get("client_info") for c in data["client"]]
    selected = [i for i in info if isinstance(i, dict) and i.get("mobilesdk_app_id") == app_id]
    if (data["project_info"]["project_id"] != project or len(selected) != 1
            or not isinstance(selected[0].get("android_client_info"), dict)
            or selected[0]["android_client_info"].get("package_name") != package):
        raise checker.ConfigError("Downloaded configuration does not match the selected project and Android app.")
    return contents


def save(path, contents, replace):
    # Stage the complete validated file before making it visible to a build.
    path.parent.mkdir(parents=True, exist_ok=True)
    output = tempfile.NamedTemporaryFile(dir=path.parent, delete=False)
    temporary = Path(output.name)
    try:
        with output:
            output.write(contents.encode("utf-8"))
        if replace:
            temporary.replace(path)
        else:
            # Unlike rename on Unix, link cannot overwrite a concurrent writer.
            os.link(temporary, path)
    finally:
        temporary.unlink(missing_ok=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--project", required=True, help="Explicit Firebase project ID")
    parser.add_argument("--package", choices=(checker.RELEASE_PACKAGE, checker.TEST_PACKAGE),
                        default=checker.RELEASE_PACKAGE)
    parser.add_argument("--sha1", help="Expected Android signing certificate fingerprint")
    parser.add_argument("--save", action="store_true", help="Save the validated client file in Codex_01/Firebase/<package>/")
    parser.add_argument("--replace", action="store_true", help="Allow --save to replace an existing config")
    args = parser.parse_args(argv)
    if args.replace and not args.save:
        parser.error("--replace requires --save")
    target = checker.FIREBASE / args.package / "google-services.json"
    try:
        if args.save and not args.replace and target.exists():
            raise FileExistsError()
        contents = fetch(args.project, args.package, args.sha1)
        if args.save:
            save(target, contents, args.replace)
    except FileExistsError:
        print("Existing config preserved. Use --save --replace to update it.", file=sys.stderr)
        return 1
    except checker.ConfigError as exc:
        print("Firebase:", exc, file=sys.stderr)
        return 1
    except (OSError, subprocess.SubprocessError, ValueError, RecursionError):
        print("Firebase CLI, JSON or local file error. Verify installation, connectivity and file access.", file=sys.stderr)
        return 1
    print("Firebase Android client verified.", "Saved google-services.json." if args.save else "No file saved.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
