# Contributing to Facepunch/sbox-mounts

The mounts that ship with s&box live in https://github.com/Facepunch/sbox-mounts, and a pull request
there is how a mount reaches players. Mount projects can't be published through the usual package
publisher.

The repo's README is the authority on how to develop, build and contribute, and on which games are
already supported. Fetch it first:
`https://raw.githubusercontent.com/Facepunch/sbox-mounts/main/README.md`

What follows is what the repo looked like in December 2026. Treat it as a guide to what to look for,
and follow what you find in the repo where the two differ.

## Does the game belong in an existing project?

Projects are grouped by engine: `SourceEngine/`, `GoldSrc/`, `IdTech3/`, `Quake/`, `UnrealEngine2/`
and so on. Each is one `.sbproj` holding many mounts.

- **Same engine, new game.** Add a small sealed class deriving from that project's shared mount base,
  with the ident, title, Steam app id and whatever per-game settings the base exposes. Read how the
  existing games in that project are declared (`IdTech3/Code/Games.cs` is a compact example) and how
  much the base already handles. Often a new game is twenty lines plus fixes for its quirks.
- **New engine.** Add a top-level folder named after the engine, laid out like its neighbors.

Check the README's support table before starting. The game or its ident may already exist.

## Layout of a project

```
<Engine>/
  .sbproj                 Type "mount", Org "local"
  .editorconfig
  Code/
    Assembly.cs           global usings
    ...                   one namespace per engine
  Assets/
    shaders/<engine>/     custom shaders, when the stock ones don't fit
  Mounts/<ident>/thumbs/  scene thumbnails, PNG
  ThirdPartyNotices.txt   only if the code derives from third-party work
```

- Most projects set `"Metadata": { "ParentPackage": "facepunch.sandbox", "StartupScene": "scenes/sandbox.scene" }`.
  The editor then loads the Sandbox game as the project's parent, so play mode runs Sandbox with your
  mount available in its spawn menu. Copy this from a neighboring project when you add an engine.
- `"Mounts"` in `.sbproj` lists idents the editor enables when the project opens. The editor rewrites
  it whenever you toggle a mount in the asset browser, so check `git diff` and commit only what you
  mean to.
- Compiled assets (`*_c`), `.sbox/`, generated `.csproj` and `.slnx` files are ignored. Leave them out.
- `ThirdPartyNotices.txt` at the project root is shown by the engine as the mount's notices. Add or
  extend it when you port code or formats documentation that carries a license.

## Conventions

- Style comes from each project's `.editorconfig`: tabs, CRLF line endings, spaces inside
  parentheses. Match the file you are editing.
- The s&box contribution guidelines apply. Fetch them:
  `https://raw.githubusercontent.com/Facepunch/sbox-public/master/CONTRIBUTING.md`. In short: keep
  the pull request in scope, group related changes into clean commits, say what was wrong and how you
  fixed it, and review your own diff first.
- Add the game to the README's support table with its ident and an honest status per column. Partial
  support is a status, not something to hide.
- Commit scene thumbnails for new maps (`mount_generatethumbs <ident>`, see [testing.md](testing.md)).
- Don't commit game data. A mount reads the player's own install at runtime. No extracted assets,
  no sample files from the game.

## Working in the repo

- The repo is large, with thousands of files and many binary assets. To read examples, take a shallow,
  sparse checkout of the folders you need. To contribute, fork and clone normally.
- Open the engine's `.sbproj` in the s&box editor and use the same test loop as any mount project.
  The README says which s&box branch to develop against.
- When the mount is ready to submit, [pull-requests.md](pull-requests.md) covers the pull request.
- `BuildMounts.bat` packages every project into an s&box install's `mounts/` folder, to test the real
  player flow in the game client. Run it before a pull request:
  [testing.md](testing.md#before-a-pull-request-the-packaged-build-and-the-game-client) says what it
  needs.
