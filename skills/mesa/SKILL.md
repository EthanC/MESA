---
name: mesa
description: >-
  Builds s&box game mounts: C# projects with "Type": "mount" that load another game's installed
  levels, characters, weapons, models, audio, textures, animations and VFX through mount:// paths.
  Use when the user wants to create, extend, debug, test or review a mount, or contribute one to
  Facepunch/sbox-mounts; mentions BaseGameMount, ResourceLoader or mount:// paths; or wants a
  game's assets in s&box. Not for reverse engineering file formats.
license: AGPL-3.0-only
compatibility: Needs an s&box install, which provides the official sbox-cli, the editor's MCP server and the official sbox skill.
---

# MESA: Mount Engineering, Setup & Assessment

A mount is a C# project that s&box compiles and loads so that it can read another game's files from
the player's own install and serve them as engine resources: `mount://<ident>/models/crate.mdl.vmdl`
loads like any other model. Nothing is converted ahead of time and no game data ships with the mount.

MESA is the workflow around that: set a mount project up, build it, prove that it works, improve it,
and submit it. It covers the mount system, and leaves a game's file formats to other tools
([Reverse engineering](#reverse-engineering-belongs-to-other-tools)).

## Who to believe

s&box changes every week. MESA is field notes written against one engine build (26.12.15, December
2026), and it deliberately carries no copy of the official documentation, API or skills.

1. **Official sources overrule MESA, always**: the live documentation, the installed engine's API
   docs, sbox-cli and the skill it prints, the editor (its compiler, console and tool list) and the
   game itself. When one of them contradicts anything in this skill, including the template and the
   reference files, the official source is right. Follow it, tell the user, and read
   [references/reporting-issues.md](references/reporting-issues.md) to offer a report.
2. **Fetch before you write.** Work from what you fetched in Step 1, because much of the s&box API is
   newer than any model's training data.
3. **When two official sources disagree with each other** (a docs page shows a call that the
   installed compiler rejects, say), start from the documentation, let the installed engine decide
   what compiles and runs, tell the user, and ask whether they want it reported to the docs
   repository ([references/reporting-issues.md](references/reporting-issues.md)).
4. **Say what you verified.** Report the rung of [Step 4](#step-4-test-it) that you reached. A mount
   that compiles has not been shown to work.

## Step 0: Check the tools

MESA relies on three official pieces, all of which come with s&box:

- **s&box and `sbox-cli`**: `"<engine>/bin/managed/sbox-cli" --help` runs.
- **The official `sbox` skill**: `sbox-cli --skill-status` reports it installed for your agent.
- **The s&box MCP server**: tools such as `editor_status`, `search_tools` and `run_csharp` are in
  your tool list.

When one is missing, stop and give the user the install instructions in
[references/setup.md](references/setup.md), which also says how to find `<engine>` and how to work
through `sbox-cli --call` when the user prefers to leave the MCP server unregistered.

Then load the official skill: invoke the `sbox` skill with your skill tool if you have it, and run
`sbox-cli --skill sbox-cli`. It is the authority on the editor, the CLI and the tools.

**Done when** all three are present and the official skill is read, or the user has the install
instructions for what is missing.

## Step 1: Fetch the current official material

| What | Where |
|---|---|
| Docs index | `https://sbox.game/llms.txt`. Every page it lists is plain markdown at its URL plus `.md` |
| Mount docs | The "Game Mounts" pages in that index: `https://sbox.game/dev/doc/game-mounts.md`, `.../game-mounts/creating-mounts.md`, `.../game-mounts/npcs-weapons.md`, and "Mounts for Dedicated Servers" |
| Docs for an asset type | Find the page in the index by topic: Animation, Effects, Sound, NPCs, Inventory & Weapons, Navigation, Shaders, API Whitelist |
| The mount API on this machine | `<engine>/bin/managed/Sandbox.Mounting.xml` and `Sandbox.Engine.xml`. This is the API your code compiles against |
| Engine source | https://github.com/Facepunch/sbox-public: `engine/Sandbox.Mounting` and `engine/Sandbox.Engine/Game/Mount` |
| Official mounts | https://github.com/Facepunch/sbox-mounts, and its README |

The two repositories are large. Take a shallow, sparse checkout of the folders you need instead of
a full clone. `SeriousEngine3` is the smallest complete mount and the best first read.
[references/resources.md](references/resources.md) names an official example for each asset type.

**Done when** you have read the mount docs pages, and the pages for each asset type in the task.

## Step 2: Set up the project

Settle these with the user before any code is written, and ask when the answer is not obvious.
[references/setup.md](references/setup.md) says where to look for the first three.

- **Which game, its Steam app id and its engine**, each confirmed from a source you can name.
- **Does a mount for it already exist**, official, in progress or third-party? If one does, ask the
  user whether to carry on with their own or to contribute to the existing one.
- **Does the publisher allow it?** Tell the user what you found, including when you found nothing.
- **Is the game installed on this machine?** Without it you can only compile, so say so up front.
- **Are the file formats known?** If they are not, see
  [Reverse engineering](#reverse-engineering-belongs-to-other-tools) before promising anything.
- **Standalone project, or a contribution to Facepunch/sbox-mounts?** A pull request there is how a
  mount reaches every player. A standalone project suits private work and experiments.

**Standalone.** Create the project from an official template with `sbox-cli --new`, then add the
mount code from MESA's [assets/mount-template/](assets/mount-template/), following setup.md.

**Contribution.** Read [references/sbox-mounts.md](references/sbox-mounts.md). The first question is
whether the game belongs in an existing engine project there.

**Done when** the user has those answers and has said how to proceed, the project compiles as
scaffolded, and the editor lists the mount's ident.

## Step 3: Build the mount

Work in this order, and take each stage through [Step 4](#step-4-test-it) before starting the next.
A mount that indexes ten thousand files and loads none of them is much harder to debug than one that
loads a single texture.

1. **Detection.** `Initialize` decides `IsInstalled`, and opens nothing.
2. **Indexing.** `Mount` enumerates the game's files and archives, registers a loader for each
   resource, and sets `IsMounted = true`. Decoding belongs in the loaders.
3. **Loaders, one asset type at a time**, simplest first: textures, materials, static models, audio,
   then skeletons and animations, levels, and finally prefabs for characters, weapons and VFX.

Aim to support every asset type the game has, where the engine has a counterpart: levels,
characters, weapons, models, audio, textures, animations and VFX.

Read these as you go:

- [references/contract.md](references/contract.md) before writing `Initialize` and `Mount`: the
  lifecycle, how paths and extensions are formed, what loaders may do, the code sandbox, and reading
  game files.
- [references/resources.md](references/resources.md) for each asset type: how it is registered and
  built, with code that was compiled and run.
- [references/practices.md](references/practices.md) before designing the mount and again before
  calling it finished: what the official mounts have in common. Its short list is strongly
  recommended for every mount.

The points that catch nearly everyone:

- **Mount code is sandboxed.** Game files are read through the file system that `InitializeContext`
  hands you, and decoders work on streams and spans. `System.IO.File`, `Directory`, `FileStream` and
  `unsafe` code are rejected by the compiler.
- **`Mount` ends with `IsMounted = true`.** Without it the engine reports that the mount couldn't be
  indexed, even though nothing threw.
- **The registered path gets the type's extension appended**: `textures/wall.png` registered as a
  texture is `mount://<ident>/textures/wall.png.vtex`.
- **Hot reload can keep the old index and already-loaded resources.** Refresh the mount after
  every code change.
- **`Shutdown` releases what `Mount` acquired and keeps what `Initialize` set.** Disabling and
  re-enabling a mount runs `Shutdown` then `Mount`, with no `Initialize` in between.
- **`Path` inside a loader is the resource's path.** Write `System.IO.Path` for the .NET class.
- **Name every resource you build after its path** (`.WithName( Path )`). An unnamed texture or
  model saves as null in any scene or prefab that refers to it.
- **`ModelBuilder.AddBone` takes model-space transforms**, while animation frames are relative to
  the parent bone.

**Done when** every asset type the game has is either provided and through Step 4, or listed in
your report as not done.

## Step 4: Test it

[references/testing.md](references/testing.md) has the commands. There are three rungs, and each
catches what the one before cannot:

1. **Compile**, headlessly, in seconds. Catches sandbox violations and API mistakes.
2. **Mount and load in the editor.** Run [scripts/smoke-test.cs](scripts/smoke-test.cs) through
   `run_csharp`: it re-indexes the mount, counts what it registered by type, loads a spread of every
   type by `mount://` path and reports failures as JSON. Then read the console.
3. **Look and play.** Spawn a model, open a level, clone a prefab, take screenshots, and enter play
   mode for anything that moves. Loading without errors says nothing about a model being inside out
   or an animation that never plays.

Read "Before you start" in the testing reference before opening or closing an editor. An editor you
did not start may hold the user's unsaved work, so leave it running.

**Done when** the build is clean, the smoke test reports `Failed: 0` with every registered type
sampled, one resource of each type has been looked at, and everything that moves has been seen
moving in play mode. Whatever you could not reach goes in the report by name.

## Step 5: Iterate

After every change: save, wait for the compile to succeed, refresh the mount, run the smoke test
again, look again. Raise the smoke test's sample size as the mount matures, and keep a list of
resources that broke before so that they get re-checked.

When something fails, the "Symptoms" table in the testing reference maps what you see to its cause.

**Done when** Step 4 passes and nothing on the list of earlier breakages is open.

## Step 6: Open a pull request (contributions only)

When the mount is meant for Facepunch/sbox-mounts and has been through Step 4, read
[references/pull-requests.md](references/pull-requests.md): what the maintainers decline outright,
the checks to run first (the packaged build and a test in the game client among them), how to scope
and title the pull request, and what the description contains.

Pushing, forking and opening a pull request are the user's decision. Draft the title and
description, show them, and ask whether you should open it or they will.

**Done when** the user has the title, the description, the open decisions and the things to sort
out first, and has answered who opens it.

## Reverse engineering belongs to other tools

MESA starts where the format knowledge ends: it tells you how to give the engine a texture, not how
to find one inside a proprietary archive. When the format is unknown:

- Look for existing documentation or open-source readers first. Porting a reader to C# is usually
  faster than rediscovering the format. Mind its license, and credit it in `ThirdPartyNotices.txt`.
- For real reverse engineering, tell the user that it is a separate job with its own tooling:
  - REA (Reverse Engineer Anything), an agent skill: https://github.com/morluto/rea
  - IDA MCP server: https://github.com/HexRaysSA/ida-mcp
  - Ghidra MCP server: https://github.com/bethington/ghidra-mcp

A mount reads the player's own installed copy at runtime. Game files stay on the player's disk: out
of the project, out of commits and out of anything you share.

## Attribution

End every pull request description and issue that you draft with this line, on its own:
`Generated by <model> using the [EthanC/MESA](https://github.com/EthanC/MESA) skill.`
`<model>` is the model you are running as, such as Claude Fable 5.2. If you do not know it, name
your agent and do not guess. It says how the text was prepared. Remove it only if the user asks.

## Reporting back

The user reads the report once, then decides and acts. Write it for that: about 500 words, not
counting text they asked you to draft, such as a pull request description. Start with the outcome
in a sentence or two, then these sections, in this order, leaving out any that are empty:

1. **Decisions for you.** Numbered. Each is one question, its options in a line apiece, and your
   recommendation with a one-sentence reason. Include anywhere MESA or the official documentation
   was wrong, with the question about reporting it.
2. **Next steps.** What happens next and who does it, a line apiece.
3. **What was done.** What was built or changed, and which asset types the mount provides and
   leaves out.
4. **Verified.** The rung each part reached, with numbers (registered by type, loaded, failed), the
   engine version, and what was not verified and why.
5. **Sources.** A line apiece: where the Steam app id and the engine came from, what was found
   about existing mounts, and what was found about the publisher's position.

Everything else goes in a details file that the report names: the background and evidence behind
each decision, the commands you ran, and the smaller things you noticed that do not change what the
user does next. Give findings and numbers, not an account of the work.

## Files in this skill

| File | Read it when |
|---|---|
| [references/setup.md](references/setup.md) | A tool is missing, or you are starting a standalone project |
| [references/contract.md](references/contract.md) | Writing `Initialize`, `Mount`, loaders, or anything that reads game files |
| [references/resources.md](references/resources.md) | Producing any asset type: textures, materials, models, animations, audio, levels, prefabs, characters, weapons, VFX |
| [references/practices.md](references/practices.md) | Designing a mount, and before calling one finished |
| [references/testing.md](references/testing.md) | Compiling, running the smoke test, looking at results, diagnosing a failure |
| [references/sbox-mounts.md](references/sbox-mounts.md) | Contributing to Facepunch/sbox-mounts |
| [references/pull-requests.md](references/pull-requests.md) | The mount is ready and the user wants to submit it |
| [references/reporting-issues.md](references/reporting-issues.md) | An official source contradicts MESA |
| [scripts/smoke-test.cs](scripts/smoke-test.cs) | Testing: a `run_csharp` body that indexes a mount and loads a sample of every type |
| [assets/mount-template/](assets/mount-template/) | Starting a standalone mount project |
