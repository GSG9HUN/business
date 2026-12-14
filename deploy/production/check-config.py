"""Validate resolved production settings without printing the Compose environment."""
import json
import re
import sys


def require(condition, message):
    if not condition:
        raise SystemExit(message)


services = json.load(sys.stdin)["services"]
host = services["caddy"]["environment"]["MS_PUBLIC_HOST"]
label = r"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?"
require(len(host) <= 253 and re.fullmatch(rf"(?:{label}\.)+[a-z]{{2,63}}", host),
        "Use a public DNS name for MS_PUBLIC_HOST, without scheme, path or port.")
identity = services["identity"]["environment"]
require(identity["DiscordOAuth__RedirectUri"] == f"https://{host}/api/auth/discord/callback",
        "MS_DISCORD_OAUTH_REDIRECT_URI must match the public HTTPS callback.")
for name, service in services.items():
    require(service.get("restart") == "unless-stopped", f"Missing restart policy for {name}")
    require(float(service.get("cpus", 0)) > 0 and service.get("mem_limit"), f"Missing limits for {name}")
    logging = service.get("logging", {})
    require(logging.get("driver") == "json-file" and logging.get("options", {}).get("max-size") == "10m"
            and logging.get("options", {}).get("max-file") == "5", f"Missing log rotation for {name}")
    if name != "caddy":
        require(not service.get("ports"), f"Unexpected published port for {name}")
require({int(p["published"]) for p in services["caddy"]["ports"]} == {80, 443},
        "Only HTTP and HTTPS should be published")
print(host)
