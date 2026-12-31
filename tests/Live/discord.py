"""Validate the dedicated Discord application before starting any bot process."""
import json
import os
from urllib.request import Request, urlopen


def discord_get(path):
    request = Request("https://discord.com/api/v10" + path, headers={
        "Authorization": "Bot " + os.environ["E2E_DISCORD_TOKEN"],
        "User-Agent": "DiscordBot (https://github.com/GSG9HUN, 1.0)",
    })
    with urlopen(request, timeout=15) as response:
        return json.load(response)


guild_id = os.environ["DISCORD_TEST_GUILD_ID"]
if not guild_id.isascii() or not guild_id.isdecimal():
    raise SystemExit("Invalid test guild ID.")
if [guild["id"] for guild in discord_get("/users/@me/guilds?limit=2")] != [guild_id]:
    raise SystemExit("Use a dedicated bot installed exclusively in the test guild.")

application = discord_get("/users/@me")
guild = discord_get("/guilds/" + guild_id)
if not application.get("bot") or guild["id"] != guild_id:
    raise SystemExit("Test identity mismatch.")
print(int(application["id"]), int(guild["owner_id"]))
