#!/usr/bin/env python3
"""Checks the MESA skill: frontmatter, links, size limits, manifests and test cases.

Standard library only. Run from anywhere: python scripts/check-skill.py
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SKILL = ROOT / "skills" / "mesa"
errors = []


def fail(where, message):
    errors.append(f"{where}: {message}")


def rel(path):
    return path.relative_to(ROOT).as_posix()


def frontmatter(text, where):
    """Parses the small YAML subset SKILL.md uses: 'key: value' and 'key: >-' blocks."""
    match = re.match(r"^---\r?\n(.*?)\r?\n---\r?\n", text, re.S)
    if not match:
        fail(where, "no frontmatter block")
        return {}
    data, key = {}, None
    for line in match.group(1).splitlines():
        if not line.strip():
            continue
        if line[0] in " \t":
            if key is None:
                fail(where, f"indented line outside a block: {line.strip()!r}")
            else:
                data[key] = (data[key] + " " + line.strip()).strip()
            continue
        if ":" not in line:
            fail(where, f"not a 'key: value' line: {line!r}")
            continue
        key, value = line.split(":", 1)
        key, value = key.strip(), value.strip()
        if key in data:
            fail(where, f"duplicate key {key!r}")
        if value in (">-", ">", "|", "|-"):
            data[key] = ""
        else:
            # An unquoted value containing ': ' is a YAML error that installers skip silently.
            if value[:1] not in "\"'" and ": " in value:
                fail(where, f"quote the value of {key!r}: it contains ': '")
            data[key] = value.strip("\"'")
    return data


def slug(heading):
    text = re.sub(r"[`*_]", "", heading.strip().lower())
    text = re.sub(r"[^\w\- ]", "", text)
    return text.replace(" ", "-")


def anchors(path):
    text = re.sub(r"```.*?```", "", path.read_text(encoding="utf-8"), flags=re.S)
    return {slug(m.group(1)) for m in re.finditer(r"^#{1,6} (.+)$", text, re.M)}


def check_links(path):
    text = re.sub(r"```.*?```", "", path.read_text(encoding="utf-8"), flags=re.S)
    text = re.sub(r"`[^`\n]*`", "", text)
    for target in re.findall(r"\]\(([^)\s]+)\)", text):
        if re.match(r"^[a-z][a-z0-9+.-]*:", target):
            continue
        file_part, _, anchor = target.partition("#")
        dest = (path.parent / file_part).resolve() if file_part else path
        if not dest.exists():
            fail(rel(path), f"broken link {target}")
        elif anchor and dest.suffix == ".md" and anchor not in anchors(dest):
            fail(rel(path), f"no heading for {target}")


# --- SKILL.md
skill_md = SKILL / "SKILL.md"
text = skill_md.read_text(encoding="utf-8")
meta = frontmatter(text, rel(skill_md))
name = meta.get("name", "")
if not re.fullmatch(r"[a-z0-9]+(-[a-z0-9]+)*", name) or len(name) > 64:
    fail(rel(skill_md), "name must be lowercase letters, digits and hyphens, at most 64 characters")
if name != SKILL.name:
    fail(rel(skill_md), f"name {name!r} does not match the folder {SKILL.name!r}")
description = meta.get("description", "")
if not description:
    fail(rel(skill_md), "missing description")
if len(description) > 1024:
    fail(rel(skill_md), f"description is {len(description)} characters; the limit is 1024")
if len(meta.get("compatibility", "")) > 500:
    fail(rel(skill_md), "compatibility is over 500 characters")
lines = text.count("\n")
if lines > 250:
    fail(rel(skill_md), f"{lines} lines; keep it under 250 and move detail into references/")
steps = re.split(r"^## (?=Step \d)", text, flags=re.M)[1:]
for step in steps:
    body = re.split(r"^## ", step, flags=re.M)[0]
    if "**Done when**" not in body:
        fail(rel(skill_md), f"'{body.splitlines()[0]}' has no 'Done when'")
if not steps:
    fail(rel(skill_md), "no '## Step N' headings found")

# --- markdown: links, tables of contents, files the skill never points to
documents = [skill_md] + sorted((SKILL / "references").glob("*.md"))
for doc in documents + [ROOT / "README.md", ROOT / "AGENTS.md", ROOT / "CONTRIBUTING.md"]:
    if doc.exists():
        check_links(doc)
for ref in documents[1:]:
    body = ref.read_text(encoding="utf-8")
    if body.count("\n") > 300 and not re.search(r"^## Contents", body, re.M):
        fail(rel(ref), "over 300 lines and has no '## Contents' section")
    if f"references/{ref.name}" not in text:
        fail(rel(ref), "SKILL.md never points to this file")

# --- manifests
plugin = marketplace = None
for manifest in ("plugin.json", "marketplace.json"):
    path = ROOT / ".claude-plugin" / manifest
    try:
        loaded = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as error:
        fail(rel(path), f"cannot read: {error}")
        continue
    if manifest == "plugin.json":
        plugin = loaded
    else:
        marketplace = loaded
if plugin:
    for entry in plugin.get("skills", []):
        if not (ROOT / entry / "SKILL.md").is_file():
            fail(".claude-plugin/plugin.json", f"skills entry {entry} has no SKILL.md")
    if not re.fullmatch(r"\d+\.\d+\.\d+", str(plugin.get("version", ""))):
        fail(".claude-plugin/plugin.json", "version must look like 1.2.3")
if plugin and marketplace:
    for entry in marketplace.get("plugins", []):
        if entry.get("name") == plugin.get("name") and entry.get("version") != plugin.get("version"):
            fail(".claude-plugin/marketplace.json", "version differs from plugin.json")
    changelog = ROOT / "CHANGELOG.md"
    if changelog.exists() and f"## {plugin.get('version')}" not in changelog.read_text(encoding="utf-8"):
        fail("CHANGELOG.md", f"no entry for version {plugin.get('version')}")

# --- test cases
cases = sorted(p for p in (SKILL / "evals").iterdir() if p.is_dir()) if (SKILL / "evals").is_dir() else []
for case in cases:
    for needed in ("prompt.md", "case.yaml"):
        if not (case / needed).is_file():
            fail(rel(case), f"missing {needed}")
    graders = list((case / "graders").glob("*.md")) if (case / "graders").is_dir() else []
    if not graders:
        fail(rel(case), "no graders")
    case_yaml = case / "case.yaml"
    if case_yaml.is_file() and not re.search(rf"^name: {re.escape(case.name)}\s*$", case_yaml.read_text(encoding="utf-8"), re.M):
        fail(rel(case_yaml), "name does not match the folder")

if errors:
    print("\n".join(errors), file=sys.stderr)
    print(f"\n{len(errors)} problem(s).", file=sys.stderr)
    sys.exit(1)
print(f"OK: SKILL.md ({lines} lines), {len(documents) - 1} reference files, {len(cases)} test cases, manifests.")
