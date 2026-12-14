"""Generate the default Compose environment without replacing existing credentials."""
import argparse
import base64
import os
from pathlib import Path
import re
import secrets


def main():
    root = Path(__file__).resolve().parents[2]
    template = (root / ".env.example").read_text(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--production-host", help="Public gateway DNS name, without protocol or port")
    parser.add_argument("--output", type=Path, help="Absolute production service.env path outside this checkout")
    args = parser.parse_args()
    target = root / ".env"
    if args.production_host is not None or args.output is not None:
        host = args.production_host or ""
        label = r"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?"
        if not re.fullmatch(rf"(?:{label}\.)+[a-z]{{2,63}}", host) or len(host) > 253:
            parser.error("Provide a public DNS name with --production-host")
        if not args.output or not args.output.is_absolute() or args.output.name != "service.env":
            parser.error("Provide an absolute --output path ending in service.env")
        target = args.output
        if root in target.resolve().parents:
            parser.error("Keep production credentials outside the checkout")
        template = re.sub(r"^MS_DISCORD_OAUTH_REDIRECT_URI=.*$",
                          f"MS_DISCORD_OAUTH_REDIRECT_URI=https://{host}/api/auth/discord/callback",
                          template, flags=re.MULTILINE)
        template = f"MS_PUBLIC_HOST={host}\n" + template
    elif (root / ".env.microservices").exists():
        raise SystemExit("Keep your existing keys. Use docker compose --env-file .env.microservices or rename that file to .env.")

    try:
        fd = os.open(target, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
    except FileExistsError:
        raise SystemExit("Keeping existing environment file. Edit it directly.")

    with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as output:
        for line in template.splitlines():
            name, _, value = line.partition("=")
            if value == "GENERATE_HEX":
                line = name + "=" + secrets.token_hex(32)
            elif value == "GENERATE_BASE64":
                line = name + "=" + base64.b64encode(secrets.token_bytes(48)).decode("ascii")
            output.write(line + "\n")
    print(f"Created {target.name}. Set the Discord token and OAuth credentials.")


if __name__ == "__main__":
    main()
