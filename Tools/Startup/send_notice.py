"""Preview a SevenBells notice offline. Use remote modes only on a trusted server with ADC."""
import argparse
from datetime import timedelta
import json
import re
import sys
import unicodedata

import check_firebase as checker


TOPIC = "sevenbells_notices"
TTL = timedelta(hours=12)
LINK = re.compile(r"//|(?:https?|mailto|tel|intent|javascript|data):|www\.|"
                  r"(?:[\w-]+\.)+[^\W\d_]{2,}|(?:\d{1,3}\.){3}\d{1,3}", re.IGNORECASE)


def notice(title, body, notice_id):
    if not re.fullmatch(r"[a-zA-Z0-9_-]{1,64}", notice_id):
        raise checker.ConfigError("Use 1-64 letters, digits, underscores or hyphens for the notice ID.")
    data = {"title": title.strip(), "body": body.strip(), "notice_id": notice_id}
    for text in (data["title"], data["body"]):
        if not text or not text.isprintable() or LINK.search(unicodedata.normalize("NFKC", text)):
            raise checker.ConfigError("Use plain, nonempty notice text without URLs or control characters.")
    if len(json.dumps(data, ensure_ascii=False).encode("utf-8")) > 2048:
        raise checker.ConfigError("The UTF-8 topic data exceeds 2048 bytes.")
    return data


def verify_project(project):
    config = checker.FIREBASE / checker.RELEASE_PACKAGE / "google-services.json"
    try:
        text = config.read_text(encoding="utf-8-sig")
        if "PRIVATE KEY-----" in text:
            raise checker.ConfigError("Expected an Android client configuration.")
        data = json.loads(text, object_pairs_hook=checker.client_object)
        checker.validate(data, checker.RELEASE_PACKAGE)
    except checker.ConfigError:
        raise
    except (ValueError, OSError, RecursionError):
        raise checker.ConfigError("A readable release google-services.json is required.") from None
    if data["project_info"]["project_id"] != project:
        raise checker.ConfigError("Project does not match the release Android app.")


def submit(project, data, *, dry_run):
    verify_project(project)
    try:
        import firebase_admin
        from firebase_admin import messaging
    except ImportError:
        raise checker.ConfigError("Remote modes require firebase-admin on the trusted server.") from None

    try:
        app = firebase_admin.initialize_app(options={"projectId": project}, name="sevenbells-notice")
        try:
            # No notification payload. Only the app can check the stored opt-in before displaying it.
            message = messaging.Message(topic=TOPIC, data=data, android=messaging.AndroidConfig(
                priority="normal", ttl=TTL, restricted_package_name=checker.RELEASE_PACKAGE))
            messaging.send(message, dry_run=dry_run, app=app)
        finally:
            firebase_admin.delete_app(app)
    except Exception:
        # SDK exception text can include service identity information. Never retry a broadcast here.
        raise checker.ConfigError("FCM result unconfirmed. Check server ADC and permissions before retrying.") from None


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--project", required=True, help="Firebase project ID")
    parser.add_argument("--notice-id", required=True, help="Stable ID for this notice, including retries")
    parser.add_argument("--title", required=True)
    parser.add_argument("--body", required=True)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--validate", action="store_true", help="Validate with FCM without sending to devices")
    mode.add_argument("--send", action="store_true", help="Broadcast to subscribers, requires --confirm-project")
    parser.add_argument("--confirm-project", help="Repeat the exact project ID to authorize --send")
    args = parser.parse_args(argv)
    if not re.fullmatch(r"[a-z][a-z0-9-]{4,28}[a-z0-9]", args.project):
        parser.error("Expected a Firebase project ID.")
    if args.send and args.confirm_project != args.project:
        parser.error("--send requires --confirm-project matching --project exactly.")
    if not args.send and args.confirm_project is not None:
        parser.error("--confirm-project is only allowed with --send.")
    try:
        data = notice(args.title, args.body, args.notice_id)
        if not args.validate and not args.send:
            print("Offline preview:", args.project, TOPIC, "Android normal priority, TTL 12h")
            print(json.dumps(data, ensure_ascii=False))
            return 0
        submit(args.project, data, dry_run=args.validate)
    except checker.ConfigError as error:
        print("Notice:", error, file=sys.stderr)
        return 1
    print("FCM validation passed. No broadcast." if args.validate else "FCM accepted the broadcast request.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
