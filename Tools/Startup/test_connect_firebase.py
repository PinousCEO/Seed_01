"""Offline Firebase CLI tests. Neither a Firebase account nor the CLI is used."""
from contextlib import redirect_stdout, redirect_stderr
import io
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import connect_firebase as connect
from test_firebase import client, CERT, NUMBER, RELEASE, PLAYTEST, WEB_ID


PROJECT = "test-sevenbells"


class CommandTests(unittest.TestCase):
    @patch.object(connect.sys, "platform", "win32")
    def test_windows_npm_launch_uses_node_without_shell(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory) / "folder with spaces"
            script = root / "node_modules/firebase-tools/lib/bin/firebase.js"
            lookup = {"firebase.cmd": str(root / "firebase.cmd"), "node.exe": "node.exe"}
            with patch.object(connect.shutil, "which", side_effect=lookup.get):
                with self.assertRaises(connect.checker.ConfigError):
                    connect.cli_command()
                script.parent.mkdir(parents=True)
                script.touch()
                self.assertEqual(connect.cli_command(), ["node.exe", str(script)])
                lookup["firebase.exe"] = "firebase.exe"
                self.assertEqual(connect.cli_command(), ["firebase.exe"])


def success(result):
    payload = json.dumps({"status": "success", "result": result}).encode("utf-8")
    return subprocess.CompletedProcess([], 0, payload, b"sensitive")


class ConnectTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.target = self.root / RELEASE / "google-services.json"
        for mock in (patch.object(connect.os, "environ", {"FIREBASE_TOKEN": "sensitive"}),
                     patch.object(connect.checker, "FIREBASE", self.root),
                     patch.object(connect, "cli_command", return_value=["node.exe", "firebase.js"])):
            mock.start()
            self.addCleanup(mock.stop)
        runner = patch.object(connect.subprocess, "run")
        self.run_cli = runner.start()
        self.addCleanup(runner.stop)
        self.app = {"projectId": PROJECT, "packageName": RELEASE, "platform": "ANDROID",
                    "appId": client(RELEASE)["client_info"]["mobilesdk_app_id"]}
        self.data = {"project_info": {"project_number": NUMBER, "project_id": PROJECT},
                     "client": [client(RELEASE)]}

    def replies(self, apps=None):
        self.run_cli.reset_mock()
        self.run_cli.side_effect = [
            success([self.app] if apps is None else apps),
            success({"fileName": "google-services.json", "fileContents": json.dumps(self.data)}),
        ]

    def invoke(self, *args, project=PROJECT):
        output = io.StringIO()
        with redirect_stdout(output), redirect_stderr(output):
            result = connect.main(["--project", project, *args])
        for private in ("sensitive", NUMBER, WEB_ID, CERT, "AIza", "fileContents", "project_info"):
            self.assertNotIn(private, output.getvalue())
        return result

    def test_dry_run_performs_only_two_reads(self):
        self.replies([dict(self.app, packageName=PLAYTEST), self.app])
        self.assertEqual(self.invoke("--sha1", CERT), 0)
        self.assertFalse(self.target.parent.exists())
        suffix = ["--project", PROJECT, "--json", "--non-interactive"]
        self.assertEqual([call.args[0] for call in self.run_cli.call_args_list], [
            ["node.exe", "firebase.js", "apps:list", "ANDROID", *suffix],
            ["node.exe", "firebase.js", "apps:sdkconfig", "ANDROID", self.app["appId"], *suffix]])
        for call in self.run_cli.call_args_list:
            self.assertFalse(call.kwargs["shell"])
            self.assertEqual(call.kwargs["stderr"], subprocess.DEVNULL)
            self.assertEqual(call.kwargs["stdin"], subprocess.DEVNULL)
            self.assertNotIn("FIREBASE_TOKEN", call.kwargs["env"])
            self.assertFalse(Path(call.kwargs["cwd"]).exists())

    def test_save_and_explicit_replace(self):
        self.replies()
        self.assertEqual(self.invoke("--save"), 0)
        self.assertEqual(connect.checker.config_status(), connect.checker.VALID)
        original = self.target.read_bytes()
        self.data["configuration_version"] = "1"
        self.replies()
        self.assertEqual(self.invoke("--save"), 1)
        self.run_cli.assert_not_called()
        self.assertEqual(self.target.read_bytes(), original)
        self.assertEqual(self.invoke("--save", "--replace"), 0)
        self.assertEqual(json.loads(self.target.read_bytes()), self.data)
        self.assertEqual(list(self.target.parent.iterdir()), [self.target])

    def test_playtest_is_separate(self):
        self.data["client"] = [client(PLAYTEST)]
        self.app["packageName"] = PLAYTEST
        self.replies()
        self.assertEqual(self.invoke("--save", "--package", PLAYTEST), 0)
        self.assertFalse(self.target.exists())
        self.assertEqual(connect.checker.config_status(package=PLAYTEST), connect.checker.VALID)

    def test_missing_or_ambiguous_app(self):
        for apps in ([], [self.app, self.app], [dict(self.app, packageName=PLAYTEST)],
                     [dict(self.app, state="DELETED")], [dict(self.app, platform="IOS")],
                     [dict(self.app, projectId="another-project")],
                     [dict(self.app, appId="1:1:android:1234 & sensitive")]):
            self.replies(apps)
            self.assertEqual(self.invoke("--save"), 1)
            self.assertEqual(self.run_cli.call_count, 1)
            self.assertFalse(self.target.exists())

    def test_rejects_mismatched_or_invalid_download_before_replace(self):
        self.target.parent.mkdir()
        self.target.write_bytes(b"original")
        for obj, change in (
            (self.app, {"appId": "1:" + NUMBER + ":android:" + "c" * 24}),
            (self.data["project_info"], {"project_id": "another-project"}),
            (self.data, {"type": "service_account", "private_key": "sensitive"}),
            (self.data, {"client": [client(PLAYTEST)]}),
            (self.data["client"][0], {"oauth_client": []}),
        ):
            with patch.dict(obj, change):
                self.replies()
                self.assertEqual(self.invoke("--save", "--replace"), 1)
                self.assertEqual(self.target.read_bytes(), b"original")
        self.replies()
        self.assertEqual(self.invoke("--save", "--replace", "--sha1", "cd" * 20), 1)
        self.assertEqual(self.target.read_bytes(), b"original")

    def test_requires_project_and_save(self):
        for project in ("test & sensitive", "test%PATH%", "123456789012", "project/other"):
            self.assertEqual(self.invoke(project=project), 1)
        for args in ([], ["--project", PROJECT, "--replace"], ["--project", PROJECT, "--sav"]):
            with redirect_stderr(io.StringIO()), self.assertRaises(SystemExit):
                connect.main(args)
        self.run_cli.assert_not_called()

    def test_cli_errors_redacted(self):
        for failure in (FileNotFoundError("sensitive"), subprocess.TimeoutExpired("sensitive", 10),
                        subprocess.CompletedProcess([], 1, b"sensitive", b"sensitive"),
                        subprocess.CompletedProcess([], 0, b"sensitive", b"sensitive"),
                        success({"fileName": "../sensitive", "fileContents": "sensitive"})):
            self.run_cli.side_effect = [success([self.app]), failure]
            self.assertEqual(self.invoke("--save"), 1)
            self.assertFalse(self.target.exists())

    def test_concurrent_writer_is_preserved(self):
        self.target.parent.mkdir()
        self.target.write_bytes(b"winner")
        with self.assertRaises(FileExistsError):
            connect.save(self.target, "new", False)
        self.assertEqual(self.target.read_bytes(), b"winner")
        self.assertEqual(list(self.target.parent.iterdir()), [self.target])


if __name__ == "__main__":
    unittest.main()
