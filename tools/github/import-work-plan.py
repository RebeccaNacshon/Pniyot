#!/usr/bin/env python3
"""
Creates one GitHub issue per story in the work plan (README.md, section 15), labelled with its epic.
Uses the GitHub CLI.

    python3 tools/github/import-work-plan.py            # dry run: prints what would be created
    python3 tools/github/import-work-plan.py --create   # creates labels and issues in the current repo
"""
import argparse
import pathlib
import re
import subprocess

PLAN = pathlib.Path(__file__).resolve().parents[2] / "README.md"


def rows(table_header: str) -> list[list[str]]:
    text = PLAN.read_text(encoding="utf-8")
    block = text.split(table_header, 1)[1].split("\n\n", 1)[0]
    lines = [l for l in block.splitlines() if l.startswith("|") and not l.startswith("|---")]
    return [[c.strip() for c in l.strip("|").split("|")] for l in lines]


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--create", action="store_true", help="actually create (default is a dry run)")
    args = parser.parse_args()

    epics = {r[0].split()[0]: r[0] for r in rows("| אפיק | מטרה |") if r[0].startswith("E")}
    stories = [r for r in rows("| מזהה | אפיק | סיפור |") if re.match(r"S\d+", r[0])]

    def gh(*command: str) -> None:
        print("gh", " ".join(command))
        if args.create:
            subprocess.run(["gh", *command], check=True)

    for name in epics.values():
        gh("label", "create", name, "--force", "--color", "5319e7")
    for story_id, epic, story, deliverable, estimate, depends in stories:
        body = (f"**Deliverable:** {deliverable}\n\n**Estimate:** {estimate}\n\n"
                f"**Depends on:** {depends or '-'}\n\nFrom README.md, section 15")
        gh("issue", "create", "--title", f"{story_id}: {story}", "--label", epics[epic], "--body", body)


if __name__ == "__main__":
    main()
