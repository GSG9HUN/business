"""Convert a backed-up guildFiles/localization directory to the existing Identity import format."""

import argparse
import csv
import json
from pathlib import Path


def export(source, destination):
    if not source.is_dir():
        raise ValueError("Expected a backed-up localization directory")
    preferences = {}
    for path in sorted(source.glob("*.json")):
        if path.is_symlink() or not path.stem.isascii() or not path.stem.isdecimal():
            raise ValueError(f"Unexpected preference filename: {path.name}")
        guild_id = int(path.stem)
        if not 0 < guild_id < 2**64 or guild_id in preferences:
            raise ValueError(f"Invalid or duplicate guild ID: {path.name}")
        language = json.loads(path.read_text(encoding="utf-8-sig"))
        if not isinstance(language, str) or language.strip().lower() not in ("en", "hu"):
            raise ValueError(f"Unsupported preference: {path.name}")
        preferences[guild_id] = language.strip().lower()

    if not preferences:
        raise ValueError("No guild preferences found. Review the backup before importing.")
    with destination.open("x", encoding="utf-8", newline="") as output:
        writer = csv.writer(output)
        writer.writerow(["guild_id", "language_code"])
        writer.writerows(sorted(preferences.items()))
    print(f"Exported {len(preferences)} guild preferences.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    export(args.source, args.destination)
