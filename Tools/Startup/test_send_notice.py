"""All remote notice tests use a synthetic Android config and an in-memory Admin SDK."""
from contextlib import redirect_stdout, redirect_stderr
from datetime import timedelta
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

import send_notice as notices
from test_firebase import client, RELEASE, PLAYTEST, NUMBER


PROJECT = "test-sevenbells"
ID = "maintenance-20261221"
TITLE = "점검 안내"
BODY = "정기 점검을 마쳤습니다."
SEND = ["--send", "--confirm-project", PROJECT]


class NoticeTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        self.target = root / RELEASE / "google-services.json"
        self.admin = Mock()
        self.messaging = self.admin.messaging
        for mock in (patch.object(notices.checker, "FIREBASE", root),
                     patch.dict(sys.modules, {"firebase_admin": self.admin})):
            mock.start()
            self.addCleanup(mock.stop)

    def write_config(self, project=PROJECT, package=RELEASE):
        self.target.parent.mkdir(exist_ok=True)
        self.target.write_text(json.dumps({
            "project_info": {"project_id": project, "project_number": NUMBER},
            "client": [client(package)],
        }), encoding="utf-8")

    def invoke(self, *args, title=TITLE, body=BODY, notice_id=ID, project=PROJECT):
        self.output = io.StringIO()
        with redirect_stdout(self.output), redirect_stderr(self.output):
            result = notices.main(["--project", project, "--title", title, "--body", body,
                                   "--notice-id", notice_id, *args])
        for text in (NUMBER, "AIza", "sensitive"):
            self.assertNotIn(text, self.output.getvalue())
        return result

    def test_default_preview_without_sdk_or_config(self):
        with patch.dict(sys.modules, {"firebase_admin": None}):
            self.assertEqual(self.invoke(), 0)
        self.assertIn("Offline preview", self.output.getvalue())
        self.assertIn(TITLE, self.output.getvalue())
        self.assertFalse(self.target.exists())

    def test_preview_with_configuration_stays_offline(self):
        self.write_config()
        self.assertEqual(self.invoke(), 0)
        self.admin.initialize_app.assert_not_called()
        self.messaging.send.assert_not_called()

    def test_dry_run_payload_matches_android_receiver(self):
        self.write_config()
        self.assertEqual(self.invoke("--validate"), 0)
        self.admin.initialize_app.assert_called_once_with(options={"projectId": PROJECT}, name="sevenbells-notice")
        self.messaging.AndroidConfig.assert_called_once_with(
            priority="normal", ttl=timedelta(hours=12), restricted_package_name=RELEASE)
        self.messaging.Message.assert_called_once_with(
            topic="sevenbells_notices", data={"title": TITLE, "body": BODY, "notice_id": ID},
            android=self.messaging.AndroidConfig.return_value)
        app = self.admin.initialize_app.return_value
        self.messaging.send.assert_called_once_with(self.messaging.Message.return_value, dry_run=True, app=app)
        self.admin.delete_app.assert_called_once_with(app)

    def test_only_explicit_confirmed_send_uses_live_flag(self):
        self.write_config()
        self.assertEqual(self.invoke(*SEND), 0)
        self.messaging.send.assert_called_once_with(self.messaging.Message.return_value, dry_run=False,
                                                     app=self.admin.initialize_app.return_value)

    def test_bad_send_flags_never_reach_sdk(self):
        self.write_config()
        for args in (["--send"], ["--send", "--confirm-project", "test-other"],
                     ["--confirm-project", PROJECT], ["--validate", *SEND],
                     ["--se", "--confirm-project", PROJECT]):
            with self.subTest(args=args), self.assertRaises(SystemExit):
                self.invoke(*args)
        self.admin.initialize_app.assert_not_called()

    def test_requires_matching_valid_release_config_in_both_remote_modes(self):
        for mode in (["--validate"], SEND):
            self.target.unlink(missing_ok=True)
            self.assertEqual(self.invoke(*mode), 1)
            self.write_config(project="test-other")
            self.assertEqual(self.invoke(*mode), 1)
            self.write_config(package=PLAYTEST)
            self.assertEqual(self.invoke(*mode), 1)
            self.target.write_text('{"type":"service_account","private_key":"sensitive"}', encoding="utf-8")
            self.assertEqual(self.invoke(*mode), 1)
        self.admin.initialize_app.assert_not_called()

    def test_invalid_or_link_text_is_rejected_locally(self):
        self.write_config()
        for bad in ({"title": " "}, {"notice_id": "bad/id"}, {"body": "밤" * 700},
                    {"body": "앱 점검\n공지"}, {"body": "https://example.org"},
                    {"body": "앱 열기 sevenbells://notice"}, {"title": "pinous.co.kr"},
                    {"body": "ＨＴＴＰＳ：／／example.org"}):
            with self.subTest(field=next(iter(bad))):
                self.assertEqual(self.invoke(*SEND, **bad), 1)
        self.admin.initialize_app.assert_not_called()

    def test_missing_optional_sdk(self):
        self.write_config()
        with patch.dict(sys.modules, {"firebase_admin": None}):
            self.assertEqual(self.invoke("--validate"), 1)
        self.assertIn("firebase-admin", self.output.getvalue())

    def test_no_retry_or_secret_in_sdk_failure_diagnostics(self):
        self.write_config()
        self.messaging.send.side_effect = RuntimeError("sensitive")
        self.assertEqual(self.invoke(*SEND), 1)
        self.messaging.send.assert_called_once()
        self.admin.delete_app.assert_called_once_with(self.admin.initialize_app.return_value)


if __name__ == "__main__":
    unittest.main()
