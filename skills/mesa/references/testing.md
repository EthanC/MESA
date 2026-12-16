# Testing a mount

Three rungs, cheapest first. Each catches failures the one before it cannot see. When a rung fails,
fix it and start again from rung 1.

Tool names and behavior here were observed on s&box 26.12.15. The official sbox-cli skill and the
editor's own tool list (`search_tools`) are the authority on both, and overrule this file.

## Contents

- [Before you start](#before-you-start)
- [Rung 1: compile without the editor](#rung-1-compile-without-the-editor)
- [Rung 2: mount and load in the editor](#rung-2-mount-and-load-in-the-editor)
- [Rung 3: look at it](#rung-3-look-at-it)
- [After every code change](#after-every-code-change)
- [Before a pull request: the packaged build and the game client](#before-a-pull-request-the-packaged-build-and-the-game-client)
- [Symptoms](#symptoms)
- [Scene thumbnails](#scene-thumbnails)

## Before you start

**Is the game installed?** A mount only reports `IsInstalled` when Steam says the app is installed on
this machine. Look for `appmanifest_<appid>.acf` in a Steam library's `steamapps` folder
(`libraryfolders.vdf` there lists the other libraries). Without the game you can compile, and nothing
more. Say that plainly instead of faking `IsInstalled` to get a green result.

**Is an editor open on the project?** `sbox-cli --list` shows running editors and their projects.

- If the project is open, attach to it. Run `sbox-cli --call ...` from inside the project folder, or
  use the MCP tools if the server is registered.
- If it isn't, ask the user to open the project in the s&box editor. That is the normal way.
- With the user's agreement you can open one yourself: `sbox-cli --project <project folder>`. The CLI
  owns an editor it opens and closes it, discarding unsaved work, when the CLI exits. The CLI stays
  alive only while its standard input stays open, so run it as a background process with stdin held
  open. In bash:

  ```bash
  tail -f /dev/null | "<engine>/bin/managed/sbox-cli" --project "<project folder>" --idle-timeout 86400 &
  ```

  Startup takes around a minute. Poll `sbox-cli --list` until the project appears, then
  `editor_status` until `IsCompiling` is false. Stop that background process to close the editor.
- Never close or restart an editor you didn't start. It may hold the user's unsaved work.

## Rung 1: compile without the editor

```bash
"<engine>/bin/managed/ProjectBuild" --project "<project folder>/.sbproj" --out "<temp folder>" --runtime-only
```

A few seconds, no editor needed, safe to run while one is open. Exit code 0 means the mount code
compiled and passed the sandbox check; 1 means it didn't, with one `Error | ...` line per problem:

```
Error | Prohibited API 'System.Private.CoreLib/System.IO.File.ReadAllBytes( System.String )' used - ...\Code\GameMount.cs:60,14
Error | 'InitializeContext' does not contain a definition for 'GetAppDirectory' ... - ...\Code\GameMount.cs:28,29
```

- Pass `--out` a temporary folder. Without it the DLL is written into the project.
- Sandbox violations are reported first. Ordinary compile errors appear once those are gone, so
  rebuild until it is clean rather than assuming the first list was complete.
- **The line numbers are not the file's line numbers** (a line 15 error was reported as 29, and the
  editor's `compile_status` has the same offset). Find the spot by the message and the symbol it names.
- Ignore the `NullStaticReferences`, `Source2Shutdown` and `Couldn't patch AMSI` lines. They are noise
  from the tool shutting down.
- `ProjectBuild` is the engine's own build tool rather than a documented interface. If its flags stop
  working on a newer build, use `compile_status` in the editor instead.

A clean compile proves nothing about whether the mount registers, indexes or loads.

## Rung 2: mount and load in the editor

1. **Compile state.** `editor_status` must show `IsCompiling: false` and `LastCompileSucceeded: true`.
   If not, `compile_status` lists the diagnostics. While the build is broken the editor keeps running
   the last code that compiled, so anything you observe is the old behavior.
2. **Smoke test.** Copy [scripts/smoke-test.cs](../scripts/smoke-test.cs) to a writable folder (the
   exchange directory `instance_status` reports is the intended place), set `Ident` to the mount's
   ident and run it:

   ```bash
   sbox-cli --call run_csharp '{"path":"<absolute path to your copy>"}'
   ```

   It refreshes the mount, indexes it, counts what was registered per type, loads a spread of
   resources of each type by `mount://` path and returns JSON. Check three things in the result:
   - `Ok` is true and `Failures` is empty.
   - `ByType` matches what the game should have. A mount that registers nothing still indexes
     "successfully."
   - `Loaded` covers enough. The default is a small sample per type, so raise `PerType` before
     calling a mount finished.
3. **Console.** `read_console` with `minimumLevel: "Warn"`. Pass the cursor from each read back as
   `since` to see only what your last action produced. The console prints the headline of a loader
   exception, not its message: the exception text and stack are in `sbox-dev.log` in the `Logs` folder
   that `editor_status` reports.

To probe one thing, write a short `run_csharp` body. This loads a single resource and describes it:

```csharp
var model = await Model.LoadAsync( "mount://mygame/models/crate.mdl.vmdl" );
return new { model.IsError, model.MeshCount, Bounds = model.Bounds.ToString() };
```

## Rung 3: look at it

Counts and null checks can't tell you a model is inside out. Look.

- **Model.** `spawn_model` with the `mount://` path, then, in a separate call, `set_editor_camera`
  and `editor_camera_screenshot`. A screenshot taken in the same `call_tools` batch as the spawn is
  rendered before the object exists and comes back empty. On 26.12.15 the camera tool took two
  strings, `{"position":"-150,70,60","angles":"8,-25,0"}` (pitch, yaw, roll), and had no "look at"
  argument. Ask `search_tools` if that has changed.
- **Map.** `open_scene` accepts a `mount://...scene` path. Move the camera, take a screenshot.
- **Prefab.** `create_game_object` refused a mount prefab path on 26.12.15. Clone it instead:

  ```csharp
  var scene = Editor.SceneEditorSession.Active.Scene;
  using var scope = scene.Push();
  var prefab = PrefabFile.Load( "mount://mygame/prefabs/crate.prefab" );
  return GameObject.Clone( prefab, new Transform( new Vector3( 0, 0, 64 ) ) );
  ```

- **Sound.** `SoundFile.Load( path )` should return a valid file. Hearing it is the user's job, so say
  it was not listened to.
- **Skeleton.** Read a bone that is two or more levels deep and compare it with where the game puts
  it. A chain that comes out collapsed or stretched means the bones were given in the wrong space:

  ```csharp
  var model = await Model.LoadAsync( "mount://mygame/models/soldier.mdl.vmdl" );
  return model.Bones.AllBones.Select( b => $"{b.Name}: {model.GetBoneTransform( b.Name ).Position}" ).ToArray();
  ```

- **Animation.** Bones only move while the scene is ticking, so an animation that looks frozen in
  the editing scene proves nothing. Start play mode (`play_start`), then sample one bone a few times
  and check that it changes. Stop play mode afterward (`play_stop`):

  ```csharp
  using var scope = Game.ActiveScene.Push();
  var go = new GameObject( true, "anim test" );
  var renderer = go.AddComponent<SkinnedModelRenderer>();
  renderer.Model = Model.Load( "mount://mygame/models/soldier.mdl.vmdl" );
  renderer.UseAnimGraph = false;          // an animation embedded in the model
  renderer.Sequence.Name = "walk";        // for a graph: leave UseAnimGraph on and set Animation.Graph

  var samples = new List<string>();
  for ( int i = 0; i < 4; i++ )
  {
  	await Task.Delay( 180 );
  	renderer.TryGetBoneTransformLocal( "spine", out var t );
  	samples.Add( t.Rotation.Angles().ToString() );
  }
  return samples;
  ```

- **Character or weapon.** Clone the prefab and list what it is made of: root name, tags (`npc`,
  `weapon`), components on it and its children, and that the model and graph are set. Then watch it
  in play mode. A component that throws in `OnStart` only shows up there, in `read_console`.
- **Effect.** Clone the prefab, wait a moment (`await Task.Delay( 150 )`) and read
  `GetComponent<ParticleEffect>().ParticleCount`. Zero right after cloning is normal, and zero
  after the delay means nothing is emitting.

What to look for: faces visible only from inside (winding), flat black or pink surfaces (material or
shader parameters), a model lying on its side or far too large or small (axes and units), props
scattered away from the map (inconsistent transform conversion). Sides that are merely dark in an
otherwise empty scene are just the lack of ambient light.

Mount assets show up in `asset_search` and the asset browser only when the mount was enabled through
the project: the `Mounts` list in `.sbproj`, the asset browser toggle, or
`Editor.EditorUtility.Mounting.SetMounted( ident, true )`, which also saves the ident into `.sbproj`.
The `mount` console command enables the mount without doing either.

## After every code change

Hot reload does one of two things and does not say which (run on 26.12.15b):

- **An edit that only changes method bodies** keeps the mount object, its index and every result its
  loaders have cached. An edit to `Mount`, or to a loader whose resource has already loaded, changes
  nothing you can see until the mount is refreshed.
- **An edit that adds a member to the mount class** replaces the mount: `Shutdown` runs on the old
  object, `Initialize` on a new one, and `Mount` the next time a resource is asked for, so resources
  are rebuilt by the new code. Other kinds of structural edit were not tested.

Refresh after every change, so that you never have to work out which of the two happened.

1. Save, then wait for `IsCompiling: false` and `LastCompileSucceeded: true`.
2. Refresh: the smoke test does it for you, or run
   `await Editor.EditorUtility.Mounting.Refresh( "<ident>" );` in `run_csharp`, or `unmount <ident>`
   followed by `mount <ident>`.
3. Run the smoke test again and look again.

## Before a pull request: the packaged build and the game client

For a contribution to Facepunch/sbox-mounts. The editor shows that the mount works. It does not
show what a player gets: the mounting flow in the game, map selection, the spawn menu. The
repository's README gives `BuildMounts.bat` as the way to test that. MESA treats a clean run of it
as the minimum before a pull request, and strongly recommends a look in the game client afterward.

MESA has read the script and the README (December 15, 2026) and has not run it.

**What it does.** Run from the root of the sbox-mounts checkout, it finds every `.sbproj`, builds
and packages them all, and copies the result to `game/mounts/` in the s&box installation.

**What it needs.** The script changes to the folder above `FACEPUNCH_ENGINE` and runs
`engine\Tools\SboxBuild` there with `dotnet run`. So it needs:

- s&box built from source (https://github.com/Facepunch/sbox-public, whose README has the build
  steps), with `FACEPUNCH_ENGINE` pointing at its `game` folder. A Steam install has no `engine`
  folder beside it, so the script fails there;
- the .NET SDK, for `dotnet`.

Check both before running it. If either is missing, tell the user what is missing and where to get
it, and ask before installing anything or changing `FACEPUNCH_ENGINE`, because both change their
machine.

**Then the game client.** Start the game from that install, enable the mount, and do what a player
would: load a level, spawn a model, a character and a weapon, listen to a sound. The user can do
this, or you can if you can drive the game: the official sbox-cli skill covers attaching to a game
started with `-mcp`.

Report which of the two were done. If either was not, say so in the pull request description.

## Symptoms

| What you see | What it means |
|---|---|
| `Prohibited API '...' used` | The sandbox rejected a call. See "The sandbox" in [contract.md](contract.md) |
| One `Prohibited API` error, then different errors once it is fixed | On 26.12.15 the build listed sandbox violations on their own, and ordinary compile errors only when there were none. `'Directory' is an ambiguous reference between 'Sandbox.Mounting.Directory' and 'System.IO.Directory'` is one that turns up this way. Rebuild after each fix until the build is clean |
| `'<Type>' does not contain a definition for '<member>'` on an engine type | The installed engine doesn't have that member, whoever suggested it. List what the type does have from the installed API docs (on 26.12.15, `InitializeContext` offers `GetFileSystem`, not `GetAppDirectory`) |
| The ident is missing from `Directory.GetAll()` | The project didn't compile, isn't `"Type": "mount"`, the class is abstract, or the ident collides (`<ident> already exists` in the console) |
| `<Title> is not installed` when mounting | `IsInstalled` is false: wrong app id, game not installed, or `Initialize` returned early |
| `Couldn't index mount '<ident>'.` | `Mount` threw, or never set `IsMounted = true` |
| Indexed, but zero resources | The folder, pattern or extension check in `Mount` matched nothing. Extension case is a common cause |
| `Exception when loading '<path>'`, error texture or model | The loader threw. The message is in `sbox-dev.log` |
| `Loading "<path>" returned null!` | The loader returned null |
| A checkerboard through a material's texture | A material created bare on `shaders/standard.shader` with only `Color` set. Start from a stock material ([resources.md](resources.md#materials)) |
| Error material or missing texture, and nothing in the console | A fallback hid the failure. Mounts log these at trace level: read the console at its lowest level, or the log file |
| `Couldn't find file "<path>" in <ident>` | Nothing is registered at that path. Remember the appended extension (`wall.png.vtex`) |
| An edit has no effect | The mount wasn't refreshed, or the build is broken and the old code is still running |
| Empty screenshot right after spawning | Captured in the same batch as the spawn. Take it in a later call |

## Scene thumbnails

`mount_generatethumbs <ident>` (through the `console_command` tool) renders every scene the mount
provides to `Mounts/<ident>/thumbs/<relative path>.png` in the project. Each scene needs a
`SpawnPoint` or an object tagged `map_preview`. These PNGs are source files and belong in version
control.
