# MESA

MESA (Mount Engineering, Setup & Assessment) is an AI agent skill for working with s&box mounts. It walks agents through setting up a project, building a mount, and testing it. It focuses on the mount system itself, not mounting specific games or reverse engineering.

## What it does

MESA takes an agent through a mount project from start to finish:

- **Setup.** Checks that the official s&box tools are present and fetches the current official
  documentation. Before any code is written, it confirms the game's Steam app id and engine, looks
  for a mount that already exists, and looks for the publisher's position. Then it scaffolds a
  standalone mount project or prepares a contribution to
  [Facepunch/sbox-mounts](https://github.com/Facepunch/sbox-mounts).
- **Engineering.** Detection, indexing and loaders for every asset type s&box has a counterpart
  for: levels, characters, weapons, models, audio, textures, animations and VFX. It carries the
  practices that the official mounts share, drawn from a review of every project in the
  official repository.
- **Assessment.** Compiles the mount, loads a sample of every resource it registers in a running
  editor, and looks at the results, then reports what was verified and what was not.
- **Contribution.** When a mount is ready for the official repository, prepares the pull request:
  what to check first, how to scope and title it, and what the description should contain. Opening
  it is your decision.

MESA does not copy the official documentation, API reference or skills. It tells the agent where to
fetch the current versions, and **official sources always overrule MESA** when they disagree.

## Requirements

MESA builds on three official pieces, all of which come with s&box. It checks for each one and tells
you how to install whatever is missing.

| Needed | Where it comes from |
|---|---|
| s&box and `sbox-cli` | [Install s&box](https://sbox.game/dev/doc/getting-started/installation) through Steam |
| The official `sbox` skill | `sbox-cli --skill-install`, from the s&box install's `bin/managed` folder |
| The s&box MCP server | [MCP Server](https://sbox.game/dev/doc/editor/mcp-server) in the s&box documentation |

Your agent also needs to support [Agent Skills](https://agentskills.io).

## Install

MESA is a standard Agent Skill: the folder [`skills/mesa`](skills/mesa). It is not tied to one
vendor. Open your agent below and pick **one** route, because a plugin and a linked folder together
give that agent the skill twice. Then restart the agent, or start a new session, and check that
`mesa` is in its list of skills.

<details>
<summary><strong>Claude Code</strong></summary>

The repository is its own plugin marketplace, named `mesa`.

```bash
claude plugin install mesa --marketplace EthanC/MESA
```

Inside a session the same thing is `/plugin install mesa --marketplace EthanC/MESA`.

Marketplaces other than Anthropic's own do not update themselves by default. Run
`claude plugin update mesa@mesa`, or turn auto-update on for `mesa` under `/plugin`, Marketplaces.

</details>

<details>
<summary><strong>GitHub Copilot CLI</strong></summary>

```bash
copilot plugin marketplace add EthanC/MESA
copilot plugin install mesa@mesa
```

Update with `copilot plugin update mesa`.

</details>

<details>
<summary><strong>OpenAI Codex, Gemini CLI, OpenCode, Pi</strong></summary>

These agents read the shared `~/.agents/skills` folder. Clone the repository somewhere it can stay, and link the skill into that folder.

macOS and Linux:

```bash
git clone https://github.com/EthanC/MESA ~/MESA
mkdir -p ~/.agents/skills
ln -s ~/MESA/skills/mesa ~/.agents/skills/mesa
```

Windows (PowerShell). A junction needs no administrator rights:

```powershell
git clone https://github.com/EthanC/MESA "$HOME\MESA"
New-Item -ItemType Directory -Force "$HOME\.agents\skills" | Out-Null
New-Item -ItemType Junction -Path "$HOME\.agents\skills\mesa" -Target "$HOME\MESA\skills\mesa"
```

Update with `git pull` in the cloned folder. The link means there is nothing else to do.

</details>

<details>
<summary><strong>Google Antigravity</strong></summary>

Antigravity reads `~/.gemini/config/skills` in every workspace. Clone the repository somewhere it can stay, and link the skill into that folder.

macOS and Linux:

```bash
git clone https://github.com/EthanC/MESA ~/MESA
mkdir -p ~/.gemini/config/skills
ln -s ~/MESA/skills/mesa ~/.gemini/config/skills/mesa
```

Windows (PowerShell). A junction needs no administrator rights:

```powershell
git clone https://github.com/EthanC/MESA "$HOME\MESA"
New-Item -ItemType Directory -Force "$HOME\.gemini\config\skills" | Out-Null
New-Item -ItemType Junction -Path "$HOME\.gemini\config\skills\mesa" -Target "$HOME\MESA\skills\mesa"
```

Update with `git pull` in the cloned folder. The link means there is nothing else to do.

</details>

<details>
<summary><strong>Claude Code, as a linked folder instead of the plugin</strong></summary>

Claude Code reads `~/.claude/skills`. Clone the repository somewhere it can stay, and link the skill into that folder.

macOS and Linux:

```bash
git clone https://github.com/EthanC/MESA ~/MESA
mkdir -p ~/.claude/skills
ln -s ~/MESA/skills/mesa ~/.claude/skills/mesa
```

Windows (PowerShell). A junction needs no administrator rights:

```powershell
git clone https://github.com/EthanC/MESA "$HOME\MESA"
New-Item -ItemType Directory -Force "$HOME\.claude\skills" | Out-Null
New-Item -ItemType Junction -Path "$HOME\.claude\skills\mesa" -Target "$HOME\MESA\skills\mesa"
```

Update with `git pull` in the cloned folder. The link means there is nothing else to do.

</details>

<details>
<summary><strong>Any other agent that supports Agent Skills</strong></summary>

Most agents read `~/.agents/skills`, so the steps under "OpenAI Codex, Gemini CLI, OpenCode, Pi"
usually work as they are. If yours reads a folder of its own, link `skills/mesa` into that folder in
the same way. Your agent's documentation on skills names the folder.

</details>

<details>
<summary><strong>One project only</strong></summary>

Make the link inside the mount project instead of your home folder, from a clone as above:

- `.agents/skills/mesa` for Codex, Gemini CLI, OpenCode, Pi and Antigravity
- `.claude/skills/mesa` for Claude Code

</details>

<details>
<summary><strong>With an installer (skills.sh, Gemini CLI, Pi)</strong></summary>

Some tools install a skill straight from a repository. These copy the files, so update with the
tool's own command:

```bash
npx skills@latest add EthanC/MESA --skill mesa -g                         # skills.sh: any agent
gemini skills install https://github.com/EthanC/MESA --path skills/mesa   # Gemini CLI
pi install git:github.com/EthanC/MESA                                     # Pi
```

</details>

## Use

Open your agent in the folder where the mount lives, or should live, and ask for what you want:

- "Set up a new s&box mount for a game I have installed."
- "My mount compiles but nothing shows up in the asset browser. Find out why."
- "Add audio and animation support to this mount."
- "Review this mount before I open a pull request to sbox-mounts."

Most agents load the skill on their own when a request is about a mount. You can also name it: "use
the MESA skill."

## What MESA does not do

- **Reverse engineering.** MESA starts where knowledge of the file format ends. For working out a
  game's formats, use tools built for that job:
  [REA (Reverse Engineer Anything)](https://github.com/morluto/rea),
  the [IDA MCP server](https://github.com/HexRaysSA/ida-mcp) or
  the [Ghidra MCP server](https://github.com/bethington/ghidra-mcp).
- **Specific games.** It teaches the mount system, not any one game's formats.
- **Game files.** A mount reads the player's own installed copy at runtime. MESA never asks you to
  extract, commit or share game data.

## When MESA is wrong

s&box changes every week, and MESA was written against one engine build. When the live official
documentation, `sbox-cli`, the editor or the game contradicts MESA, the agent follows the official
source, tells you, and asks for your permission to open an
[outdated guidance issue](https://github.com/EthanC/MESA/issues/new?template=outdated-guidance.yml)
that quotes the guidance and cites the source. You can also open one yourself:
[CONTRIBUTING.md](CONTRIBUTING.md) says what makes a report easy to act on.
