"""Generate the default Compose environment without replacing existing credentials."""
import base64
import os
from pathlib import Path
import secrets


def main():
    root = Path(__file__).resolve().parents[2]
    template = (root / ".env.example").read_text(encoding="utf-8")
    target = root / ".env"
    if (root / ".env.microservices").exists():
        raise SystemExit("Keep your existing keys. Use docker compose --env-file .env.microservices or rename that file to .env.")

    try:
        fd = os.open(target, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
    except FileExistsError:
        raise SystemExit("Keeping existing .env. Edit it directly.")

    with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as output:
        for line in template.splitlines():
            name, _, value = line.partition("=")
            if value == "GENERATE_HEX":
                line = name + "=" + secrets.token_hex(32)
            elif value == "GENERATE_BASE64":
                line = name + "=" + base64.b64encode(secrets.token_bytes(48)).decode("ascii")
            output.write(line + "\n")
    print("Created .env. Set the test bot and Discord OAuth values.")


if __name__ == "__main__":
    main()
