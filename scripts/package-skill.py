#!/usr/bin/env python3
"""Package skills/mesa as a .skill file, with the release notes for its version.

    python scripts/package-skill.py --version    print the version in the plugin manifest
    python scripts/package-skill.py --out dist   write dist/mesa.skill and dist/release-notes.md

A .skill file is a zip archive with the skill's folder at its root. Test cases are left out, and
the repository's license is added. The release workflow runs this. Standard library only.
"""

import argparse
import json
import re
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SKILL = ROOT / "skills" / "mesa"


def version() -> str:
    manifest = json.loads((ROOT / ".claude-plugin" / "plugin.json").read_text(encoding="utf-8"))
    value = str(manifest.get("version", ""))
    if not re.fullmatch(r"\d+\.\d+\.\d+", value):
        sys.exit(f".claude-plugin/plugin.json: version {value!r} is not MAJOR.MINOR.PATCH")
    return value


def release_notes(for_version: str) -> str:
    """The lines under '## <version>' in CHANGELOG.md, up to the next version heading."""
    changelog = (ROOT / "CHANGELOG.md").read_text(encoding="utf-8")
    match = re.search(rf"^## {re.escape(for_version)}[ \t]*\n(.*?)(?=^## |\Z)", changelog, re.S | re.M)
    body = match.group(1).strip() if match else ""
    if not body:
        sys.exit(f"CHANGELOG.md: nothing under '## {for_version}'")
    return body + "\n"


def packaged_files() -> list[Path]:
    files = []
    for path in sorted(SKILL.rglob("*")):
        folders = path.relative_to(SKILL).parts[:-1]
        if not path.is_file() or (folders and folders[0] == "evals") or "__pycache__" in folders:
            continue
        if path.name in {".DS_Store", "Thumbs.db"} or path.suffix == ".pyc":
            continue
        files.append(path)
    return files


def package(out: Path) -> Path:
    out.mkdir(parents=True, exist_ok=True)
    target = out / f"{SKILL.name}.skill"
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in packaged_files():
            archive.write(path, f"{SKILL.name}/{path.relative_to(SKILL).as_posix()}")
        archive.write(ROOT / "LICENSE", f"{SKILL.name}/LICENSE.txt")
    return target


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--version", action="store_true", help="print the version and exit")
    parser.add_argument("--out", default="dist", help="folder to write to (default: dist)")
    args = parser.parse_args()

    current = version()
    if args.version:
        print(current)
        return

    out = Path(args.out)
    notes = release_notes(current)
    target = package(out)
    (out / "release-notes.md").write_text(notes, encoding="utf-8", newline="\n")
    with zipfile.ZipFile(target) as archive:
        count = len(archive.namelist())
    print(f"{target} ({count} files, version {current})")


if __name__ == "__main__":
    main()
