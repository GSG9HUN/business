"""Select jobs from the complete Git diff, including deletions and both sides of renames."""
import os
import subprocess
import sys


FULL = {"backend": True, "mobile": True, "contracts": False}


def classify(paths):
    backend = mobile = contracts = False
    for path in paths:
        if path.endswith(".md") or path.startswith((".github/instructions/", "docs/")):
            continue
        if path.startswith("MobileApp/"):
            mobile = True
            if "/realtime/" in path or path.endswith(("/RealtimeNotices.kt", "/realtime.xml")):
                contracts = True
        elif path == ".github/workflows/mobile-ci.yml" or path.startswith(".github/actions/build-android/"):
            mobile = True
        elif path in (".github/workflows/ci.yml", "tools/ci/changes.py", ".gitattributes", ".gitmodules"):
            mobile = backend = True
        else:
            backend = True
    return {"backend": backend, "mobile": mobile, "contracts": contracts and not backend}


def scope(base, head, pull_request):
    if not base or not base.strip("0"):
        return FULL
    if pull_request:
        base = subprocess.check_output(["git", "merge-base", base, head], text=True).strip()
    elif subprocess.run(["git", "cat-file", "-e", base + "^{commit}"], stderr=subprocess.DEVNULL).returncode:
        # A force-push may remove the previous tip from reachable history.
        return FULL
    diff = subprocess.check_output(["git", "diff", "--no-renames", "--name-only", "-z", base, head, "--"])
    return classify(os.fsdecode(path) for path in diff.split(b"\0") if path)


if __name__ == "__main__":
    for key, enabled in scope(sys.argv[1], sys.argv[2], os.getenv("GITHUB_EVENT_NAME") == "pull_request").items():
        print(f"{key}={str(enabled).lower()}")
