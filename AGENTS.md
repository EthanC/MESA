# Working on MESA

MESA is one Agent Skill, [`skills/mesa`](skills/mesa), for building s&box game mounts. `README.md`
is the overview for people. This file is for agents changing the repository.

## Rules for the skill's content

- **Official s&box sources overrule MESA.** Keep the official documentation, API reference and
  skills out of the repository, and tell the agent where to fetch the current ones instead.
- **Write what was verified.** Every claim is either compiled and run in the s&box editor, or read
  in official source. Say which, and put the engine version beside anything tied to one build.
- **File formats belong to other tools.** For reverse engineering, MESA points to REA, the IDA MCP
  server and the Ghidra MCP server, and says nothing more.
- **Game files stay out.** Test fixtures use synthetic placeholders.
- **Relative wording for the official mounts**: "every project", "most", "a few". A count of
  projects or games goes stale as the official repository grows.
- **American English**, except official identifiers and verbatim quotes.
- **Vendor-neutral.** `SKILL.md` follows the [Agent Skills](https://agentskills.io) standard and says
  "your skill tool", never one agent's command. The vendor-specific pieces are
  `.claude-plugin/` (a plugin manifest that several agents read) and `skills/mesa/agents/openai.yaml`.

## Rules for the writing

- **One source of truth.** Each fact lives in one file. `SKILL.md` holds the steps and the pointers;
  detail that only some tasks need lives in `references/`, behind a pointer that says when to read it.
- **Every step in `SKILL.md` ends with "Done when"**: a condition the agent can check.
- **Say what to do.** Phrase guidance as the target behavior, with the reason. Keep "never" for
  hard guardrails, and pair it with what to do instead.
- **Leave out what the environment answers**: tool arguments, CLI flags, anything `--help` or
  `search_tools` prints. Keep the gotchas that nothing prints.
- **No Git or GitHub how-to.** MESA says what to do (search the issues, rebase, open the pull
  request) and the agent uses its own tools. For a person, link GitHub's documentation.
- **The agent asks, the user decides.** Anything visible to other people or hard to undo (an issue,
  a pull request, a fork, an install) is put to the user as a question with options.
- **Reports are short and ordered**: outcome, decisions for the user, next steps, then detail.
- Keep `SKILL.md` under 250 lines. A reference file over 300 lines starts with a table of contents.

## Layout

```
skills/mesa/
  SKILL.md               the workflow: steps, completion criteria, pointers
  references/            detail, one topic per file
  scripts/smoke-test.cs  run_csharp body used in testing
  assets/mount-template/ mount code for a project made from an official template
  agents/openai.yaml     Codex picker metadata
  evals/                 test cases (prompt.md, case.yaml, graders/, files/)
.claude-plugin/          plugin and marketplace manifests
scripts/check-skill.py   the check that CI runs
scripts/package-skill.py builds mesa.skill and the release notes
.github/workflows/       check.yml on every push, release.yml on a version bump
```

`skills/mesa-workspace/` holds evaluation runs and is ignored by git.

## Before you finish a change

```bash
python scripts/check-skill.py     # frontmatter, links, manifests, test cases
claude plugin validate .          # when a manifest changed
```

If the template or a code snippet changed, compile it against an s&box install
(`ProjectBuild --project <.sbproj> --out <dir> --runtime-only`) and run it in the editor.

Then update `CHANGELOG.md` and ask about the version, as
[Changelog and releases](#changelog-and-releases) describes. When the user asks for a commit, write
its message as [Commits](#commits) describes.

## Commits

Every commit message follows [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):
`<type>: <description>`, or `<type>(<scope>): <description>` when naming the part helps. The
description is imperative, starts in lowercase and has no final period: `fix: correct the material
example`. It makes the history readable at a glance and matches the version options in
[Changelog and releases](#changelog-and-releases).

- `feat`: new guidance in the skill, or a new install route.
- `fix`: a correction to what the skill says or does.
- `docs`: `README.md`, `AGENTS.md`, `CONTRIBUTING.md` and `CHANGELOG.md`.
- `test`: test cases. `ci`: workflows. `build`: the packager and the manifests.
- `chore`: anything else, a version bump among them.

A change that people already using MESA have to act on takes `!` after the type and a
`BREAKING CHANGE:` footer that says what they have to do.

## Install routes

`README.md` is the one place that holds install commands. State of each route on December 16, 2026:

| Route | State |
|---|---|
| Plugin manifests | `claude plugin validate .` passes on Claude Code 2.1.348 |
| `claude plugin install mesa --marketplace EthanC/MESA` | From the Claude Code docs (shell form needs 2.1.292 or later). Not run |
| `copilot plugin marketplace add` and `install` | From the GitHub Copilot CLI docs, which say it reads `.claude-plugin/`. Not run |
| Linked folder | Junctions were created on Windows 11 without administrator rights. Which folders each agent reads comes from that agent's docs |
| `npx skills`, `gemini skills install`, `pi install` | From each tool's docs. Not run |

Codex stays on the linked folder: its docs describe `codex plugin marketplace add`, but not whether
the CLI reads `.claude-plugin/plugin.json`. Symlinks inside the repository are not a distribution
mechanism, because plugin installers copy the tree and drop them.

When you run a route, update its row with the date and the tool's version.

## Changelog and releases

- **Keep `CHANGELOG.md` current without being asked.** A change to what the skill tells an agent, or
  to how MESA installs, gets a line under `## Unreleased` at the top of the file, in the same
  change. Write it for someone who uses the skill: what is different for them, and not which files
  moved. Changes that a user of MESA would never notice (a typo, a test case, CI) get no line.
- **Ask about the version whenever you make such a change.** Put it to the user as a question with
  the options and your recommendation: no bump, so the line stays under `## Unreleased`; patch, for
  a correction; minor, for new guidance; major, for a change that people already using MESA have to
  act on. Bump only on a yes.
- **A bump changes three places together**: `version` in `.claude-plugin/plugin.json`, the same
  field in `.claude-plugin/marketplace.json`, and the `## Unreleased` heading in `CHANGELOG.md`,
  which becomes `## <version>`. The version in `plugin.json` is what tells installed plugins to
  update, so an unreleased change reaches nobody until the bump.
- **A bump that reaches `main` is published.** `.github/workflows/release.yml` packages the skill
  as `mesa.skill` and creates the GitHub release `v<version>`, with that version's changelog entry
  as its notes. It stops when the changelog has no entry for the version, and does nothing when
  the release already exists. To try the package first, run `python scripts/package-skill.py`.
