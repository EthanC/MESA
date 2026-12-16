# Opening a pull request to Facepunch/sbox-mounts

For when the mount works and has been through [testing.md](testing.md).
[sbox-mounts.md](sbox-mounts.md) covers where a mount goes in the repository and its conventions.
This file covers the pull request itself.

Two official documents are the authority, and both are short. Fetch them first:

- "Contributing" in `https://raw.githubusercontent.com/Facepunch/sbox-mounts/main/README.md`
- "Making Changes" in `https://raw.githubusercontent.com/Facepunch/sbox-public/master/CONTRIBUTING.md`

The rest is what MESA learned by reading the repository's merged, open and closed pull requests,
their discussion threads and its issues in December 2026. Habits there will move on, so read a few
of the most recently merged pull requests before you write yours.

MESA says what to do with Git and GitHub and leaves the how to your own tools. When the user wants
to do a step themselves, link GitHub's documentation instead of writing out commands.

## Contents

- [How pull requests are handled there](#how-pull-requests-are-handled-there)
- [Before you open one](#before-you-open-one)
- [Scope](#scope)
- [Title](#title)
- [Description](#description)
- [Evidence](#evidence)
- [Commits](#commits)
- [Opening it](#opening-it)
- [After it is open](#after-it-is-open)

## How pull requests are handled there

- **Almost nobody comments.** Review threads are rare. A pull request is merged, left open, or closed
  with one line. Nobody will ask what you meant or what you tested, so the description has to answer
  that by itself.
- **Small, focused changes merge quickly.** A fix to an existing mount with a clear problem, fix and
  test was typically merged within hours or a few days. Large pull requests adding a whole game,
  from people outside the regular contributors, sat open for weeks. A first contribution that is
  small and obviously correct is the fastest way in.
- **History is linear**, one commit subject per change, written as the outcome.
- **Some things are declined outright**, whatever the quality of the code. See the first item below.

## Before you open one

1. **Check that it can be accepted at all.**
   - The game is on Steam. Mounts find games through Steam, and support for other stores was an open
     request, not a feature.
   - The rights holder has not objected. One mount was closed because the game's publisher
     forbade it. Report what the check in [setup.md](setup.md#the-publishers-position) found, and
     run it now if it was skipped.
   - It mounts a game, not Workshop or addon content. That was declined in one line.
   - Mods that are not on Steam were unsettled: their author was unsure they belonged in the
     repository rather than in an addon.
2. **Search for the same game and engine** among the repository's pull requests and issues, open
   and closed. More than one person has turned up with work on the same game. If someone else is
   already there, tell the user and ask how they want to proceed
   ([setup.md](setup.md#mounts-that-already-exist)).
3. **Rebase onto the current `main`** and resolve conflicts yourself, so that nobody else has to
   before it can merge.
4. **Test again on that base**: compile, smoke test, look. If you changed code that other games in
   the engine project share, load one of those games too, so that you can write "other games are
   unaffected" and mean it.
5. **Build the packaged mounts and test in the game client.** MESA treats a clean
   `BuildMounts.bat` run as the minimum before a pull request, and strongly recommends trying the
   mount in the game client afterward, by the user or by you if you can drive the game.
   [testing.md](testing.md#before-a-pull-request-the-packaged-build-and-the-game-client) says what
   the script needs. When the user's machine cannot run it, say what is missing and how to get it.
   When it is skipped anyway, the description says so.
6. **Read your own diff from top to bottom.** The README asks for exactly this. Take out:
   - changes to the `Mounts` list in `.sbproj` that the editor made when you toggled a mount;
   - debug logging, commented-out code and unrelated reformatting;
   - generated files (`*_c`, `.sbox/`, `.csproj`, `.slnx`).
7. **Check that nothing proprietary or secret is going in**, in the diff and in every commit on the
   branch:
   - game files, and anything extracted or converted from them (images, models, sounds, maps,
     data tables);
   - the publisher's code, documents or tools;
   - secrets: API keys, tokens, passwords, `.env` files;
   - personal details: local paths that contain a user name, machine names, notes.

   Commit only what the mount needs to build and run. If something of this kind was ever
   committed on the branch, tell the user: removing the file in a later commit leaves it in the
   history.
8. **Format** to the project's `.editorconfig`. The contribution guidelines suggest `dotnet format`.
9. **Bring the things reviewers look for in a new game:**
   - a row in the README's support table, in the same pull request, with an honest status in each
     column. A follow-up pull request that only added a forgotten row was closed unmerged;
   - a decision from the user when the table has no column for what the mount provides (textures
     only, for instance). That is a sign the pull request may not be accepted as it stands. Put
     the options to the user and let them choose: wait until the mount provides something the
     table lists, open it with an honest row, or propose a new column in the same pull request,
     which changes the README for every game and is the maintainers' call;
   - thumbnails for new levels. Loose prefab thumbnails were removed from the repository, so don't
     add those;
   - a license file or notice next to any ported third-party code, as the existing projects do.

## Scope

- **One purpose per pull request.** The contribution guidelines say to keep it in scope and avoid
  unnecessary changes.
- **Changes to shared code go first, in their own pull request.** A refactor that several new games
  depend on was sent ahead and labeled as a prerequisite, and it merged while the games were still
  drafts.
- **Stage a new game.** The merged history adds games in steps: models and materials, then levels,
  then NPCs and weapons. Say in the description what is left for later ("Maps aren't included and
  will get their own PR").
- **Fix engine bugs in the engine.** When the real cause is in s&box, the fix belongs in
  https://github.com/Facepunch/sbox-public, and a workaround in a mount is the wrong pull request.
  One mount workaround was closed when the engine fix landed.
- **Say what it depends on.** A pull request that needed an engine change said `Requires:` with a
  link, and was merged after the engine change was.

## Title

Imperative, in terms of what players get, with the engine project in front when the change is inside
an existing one. Both prefix styles are in use, so match the recent history of the project you are
changing:

```
[GoldSrc] Decode 24-bit PCM in the GoldSrc WAV loader
Source 1: load .ogg sounds
[UnrealEngine2] Killing Floor mount
Add Creation Engine mount with Skyrim Special Edition support
```

A branch name is not a title, and neither is the bare name of the game.

## Description

Short and specific. Most merged descriptions are a few sentences to a few short paragraphs, and many
large ones have no headings at all. Write for someone who will read it once and then decide.

**A new game or engine:**

```markdown
Adds an s&box mount for <Game> (`<ident>`, app <id>)<, as a new <Engine> project | to the <Engine> project>.
Players with <Game> installed can <load its levels, spawn its characters and weapons from the
Sandbox spawn menu, browse its models and sounds>.

## What's supported
- Levels: <what loads, and what is converted: lighting, entities, sky>
- Models, materials, animations: <...>
- Sounds: <...>
- NPCs and weapons: <...>

## Verified
- s&box <version>, <Game> <edition or DLC tested>
- <which levels were loaded and played, which models and NPCs were spawned, with numbers>
- <which existing games in this project were re-tested, when shared code changed>

## Limitations
- <what is missing or known to be wrong, and what is left for a later pull request>

## Notes
- <third-party code and its license>
- Requires: <link to an engine pull request, if any>

<screenshots or a short video>

<MESA's attribution line>
```

**A fix to an existing mount:**

```markdown
## Problem
<What players saw, and where: the map, model or file by name, with the error text.>

## Fix
<What changed, and why it is right. Usually: what the original engine does with the same data.>

## Testing
<What you rebuilt and loaded, and what you saw.>

<MESA's attribution line>
```

Merged fixes are this concrete: the map that failed with a link to it, the model paths, the
exception message, and one sentence on how the original game's renderer treats the same bytes.

**A change to how something looks or plays:** before and after, as images or a short video, and a
list of the changes in the player's terms.

**A performance change:** a table of numbers before and after, on named content.

Link the issue it fixes (`Fixes #123`). The contribution guidelines ask for that.

The last line of every description is MESA's attribution line, which
[SKILL.md](../SKILL.md#attribution) gives. It is part of the draft that the user reads and approves.

## Evidence

- **Show it.** Screenshots or a short clip for anything visible. Pull requests for new games often
  lead with pictures of the game running in Sandbox.
- **Count it.** Descriptions there give numbers: previews for all 110 maps, 77 pickups checked
  across 16 maps, 11,888 textures before and about 15 after. Numbers are what make a claim checkable
  when nobody is going to ask.
- **Say how far verification went, exactly.** Merged pull requests say things like "Verified that
  the mount compiles. In-game verification is pending." That is acceptable there. Claiming more than
  you tested is not, and MESA's reporting rules apply here too: name the rung you reached.
- **Name what you did not do.** Unsupported features, DLC you could not test, content left out on
  purpose.

## Commits

- The subject is the outcome, in the imperative: "Keep Half-Life: Source content out of the
  Half-Life 2 mount". The body, when there is one, is a sentence or two on why, then `Fixes #N`.
- Group related changes, and squash fix-ups and merge commits away before opening. The contribution
  guidelines ask for both.

## Opening it

Pushing and opening a pull request are visible to other people, so they are the user's call. Show
the user the title, the description and a summary of the diff, then ask who opens it:

1. **You do.** Get a clear yes first, and ask the same way before creating a fork or a branch,
   unless they have already told you how they work. Then do it with the Git and GitHub tools you
   have, from a branch in the user's fork, against `main` of Facepunch/sbox-mounts.
2. **They do.** Ask whether they want instructions. If they do, link GitHub's own guide instead of
   writing commands:
   https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/proposing-changes-to-your-work-with-pull-requests/creating-a-pull-request-from-a-fork

Ask whether it should be a draft, for when the user wants it visible before it is finished. Drafts
are common there.

Keep private things out of the description and the commits: local paths that contain a user name,
machine names, anything from the user's other projects.

## After it is open

- **Keep it mergeable.** Rebase when `main` moves under it.
- **Answer questions with specifics.** When maintainers do ask, they ask for a reproduction: which
  model, which map, a screenshot.
- **Close it yourself when it is overtaken.** If `main` gains the same fix or feature, close the pull
  request with a line that links what replaced it. Contributors there do this routinely.
- **Fold forgotten pieces into the open pull request** instead of opening another.
- **Talk elsewhere.** The README points to the s&box Discord and forums for discussion. Silence on a
  pull request is normal and says nothing about its quality.
