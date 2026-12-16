# Setup: the tools, the game and the project

The detail behind Steps 0 and 2 of [SKILL.md](../SKILL.md): what to check, what to tell the user
when something is missing, what to find out about the game before any code is written, and how to
start a standalone project.

## Contents

- [The three official pieces](#the-three-official-pieces)
- [Reading the official skill](#reading-the-official-skill)
- [Working without the MCP server](#working-without-the-mcp-server)
- [The game: app id and engine](#the-game-app-id-and-engine)
- [Mounts that already exist](#mounts-that-already-exist)
- [The publisher's position](#the-publishers-position)
- [Starting a standalone project](#starting-a-standalone-project)

## The three official pieces

`<engine>` below is the s&box install folder: the `FACEPUNCH_ENGINE` environment variable if set,
otherwise `steamapps/common/sbox` in a Steam library (`steamapps/libraryfolders.vdf` lists the
libraries). If you can't find it, ask the user.

| Needed | How to check | If it is missing, tell the user |
|---|---|---|
| **s&box and sbox-cli** | `"<engine>/bin/managed/sbox-cli" --help` runs (`sbox-cli.exe` on Windows) | Install s&box through Steam (app 590830), following the official "Download & Install" page: `https://sbox.game/dev/doc/getting-started/installation.md`. If s&box is installed but has no `sbox-cli`, it needs updating |
| **The official sbox skill** | `sbox-cli --skill-status` reports it installed for your agent, or a skill named `sbox` is in your skill list | Ask them to run `"<engine>/bin/managed/sbox-cli" --skill-install`, or ask for permission to run it yourself. It writes a small bootstrap skill into the agent's skills folder that defers to the engine's own, always current, instructions |
| **The s&box MCP server** | s&box tools such as `editor_status`, `search_tools` and `run_csharp` are in your tool list | Register it using the official page `https://sbox.game/dev/doc/editor/mcp-server.md`: a stdio server whose command is the full path to `sbox-cli` with the argument `--connect`, started from the project folder. The page gives the exact command for each client. The editor must have the project open, with Project Settings → AI → Enable MCP Communication on |

When one is missing, stop and tell the user how to install it. Everything after Step 0 assumes all
three, so working around a missing one produces advice that does not match their machine.

## Reading the official skill

If your skill list has a skill named `sbox`, invoke it with your skill tool. Then print the engine's
own instructions, which are always current for the installed build:

```bash
"<engine>/bin/managed/sbox-cli" --skill            # lists the skills this install ships
"<engine>/bin/managed/sbox-cli" --skill sbox-cli   # prints the main one; follow what it says
```

It is the authority on the editor, the CLI and the tools. MESA only adds what is specific to mounts.
The copy on the engine's main branch, which may be ahead of the installed build, is at
`https://raw.githubusercontent.com/Facepunch/sbox-public/master/engine/Launcher/SboxCli/skills/sbox-cli/SKILL.md`.

## Working without the MCP server

If the user would rather not register the MCP server right now and you have a shell,
`sbox-cli --call <tool> '<json>'` reaches the same tools from inside the project folder. Say that you
are using it. The examples in MESA are written that way so that they work under either route.

## The game: app id and engine

Confirm both, and name the source of each in your report. A wrong app id gives a mount that never
reports as installed, and the engine decides which official project the game belongs in.

**The Steam app id**, in order of preference:

- The install on this machine: `appmanifest_<appid>.acf` in a Steam library's `steamapps` folder
  holds `"appid"`, `"name"`, `"installdir"` and `"buildid"`. `libraryfolders.vdf` there lists the
  other libraries.
- The game's Steam store page: the number in `store.steampowered.com/app/<appid>/`.
- Steam's store lookups, which answered without a key on December 16, 2026 and are not a documented
  API: `https://store.steampowered.com/api/storesearch/?term=<name>&cc=us&l=en` finds ids by name,
  and `https://store.steampowered.com/api/appdetails?appids=<appid>` returns the name, type,
  developers, publishers and website for an id.

A game often has several ids (demos, dedicated servers, remasters, DLC). Check that the id's name
and type are the edition the user means, and ask when more than one fits.

**The engine**:

- The install folder usually names it. Rust, for example, has `UnityPlayer.dll` and a
  `RustClient_Data` folder beside its executable.
- When it does not, the store page, the developer's site and the game's credits do.
- Then compare with the engine projects in Facepunch/sbox-mounts, which are its top-level folders.
  A game on an engine that already has a project usually belongs in that project
  ([sbox-mounts.md](sbox-mounts.md)).

Naming the engine is as far as this goes. Working out its file formats is a separate job
([SKILL.md](../SKILL.md#reverse-engineering-belongs-to-other-tools)).

## Mounts that already exist

Look before any code is written, so that nobody builds what is already there:

- **Official.** The support table in the sbox-mounts README lists every supported game with its
  ident. In a running editor, `Sandbox.Mounting.Directory.GetAll()` lists every mount in the install.
- **In progress.** Open pull requests and issues in Facepunch/sbox-mounts that name the game or its
  engine, and recently closed ones, which say why.
- **Third-party.** Search GitHub and the web for the game's name with "s&box mount", and look
  through forks of sbox-mounts.

If something exists, stop and tell the user what you found, with links, and ask how they want to
proceed:

1. carry on with their own mount; or
2. contribute to the existing one, with a fork and a pull request that adds, improves or fixes
   something.

If nothing exists, say so and say where you looked.

## The publisher's position

Mounts read the player's own install, and that does not settle whether a publisher is happy to see
its game mounted. One official mount was closed because the game's publisher forbade it. Check as
far as you can:

- The publisher's own words: a mod or fan-content policy, the EULA, the store page, the developer's
  site. `appdetails` above gives the developer, the publisher and the website to start from.
- What the sbox-mounts maintainers have already decided: closed pull requests and issues for the
  same game or publisher.

Report what you found with its source, or that you found nothing, and leave the decision to the
user. This is a courtesy check and not legal advice. For a contribution, the maintainers have the
last word.

## Starting a standalone project

The official sbox-cli skill says to create projects from a template and not to write a `.sbproj` by
hand, and the "Creating Mounts" docs page says to start from an addon project. So let the CLI make
the project, then turn it into a mount.

1. **Create the project.** Look at `sbox-cli --templates`. If it lists a template for mounts, use
   that one and skip step 2. On 26.12.15 it did not, so use the addon template:

   ```bash
   sbox-cli --new "<Title>" --template addon.minimal --in "<parent folder>"
   ```

   It creates a subfolder named after the project's ident, holding `<ident>.sbproj`, the
   `.editorconfig` that the official mounts share, a `.gitignore` and a starter scene.
2. **Make it a mount.** In the generated `.sbproj`, set `"Type"` to `"mount"` and add
   `"Mounts": [ "<the mount's ident>" ]`, so that the editor enables the mount whenever the project
   opens. Leave the other fields to the editor, which rewrites the file when it opens the project.
3. **Add the mount code.** Copy `Code/Assembly.cs` (global usings) and `Code/GameMount.cs` from
   [assets/mount-template/](../assets/mount-template/) into the project's `Code` folder. In
   `GameMount.cs`, rename the namespace and set `AppId`, `Ident` and `Title`.

The mount's `Ident` has to be short, lowercase and unique across every mount in the install, shipped
ones included. Check before choosing: the sbox-mounts README lists the shipped idents, and in a
running editor `Sandbox.Mounting.Directory.GetAll()` lists them all. It is separate from the
project's ident in `.sbproj`.

As copied, the template indexes loose image and WAV files, which proves the project is wired up end
to end before any format work starts. Narrow its folder and pattern to what the game ships, then
replace that body with the game's real formats.

Run on 26.12.15b: a project made this way compiled, mounted, and passed the smoke test.
