# The mount contract

What the engine expects from a mount and what it does in return, as observed in the engine source and
a live editor on s&box 26.12.15. This is MESA's reading of the behavior, not a copy of the API docs,
and it ranks below every official source: when the current docs, the installed API docs
(`<engine>/bin/managed/Sandbox.Mounting.xml`), the CLI, the editor or the game disagree with this
file, they are right and this file is out of date (see "Who to believe" in [SKILL.md](../SKILL.md)).

## Contents

- [Lifecycle](#lifecycle)
- [Identity](#identity)
- [Registering resources](#registering-resources)
- [Loaders](#loaders)
- [The sandbox](#the-sandbox)
- [Reading game files](#reading-game-files)
- [Engine helpers](#engine-helpers)
- [Console and config](#console-and-config)

## Lifecycle

```
assembly loads -> Initialize -> IsInstalled?
enabled        -> Pending          (nothing has run yet)
first use      -> Mount -> Ready   (IsMounted = true was set)
                        -> Failed  (exception, or IsMounted never set)
disable        -> Shutdown on the mount, then on every loader
enable again   -> Mount            (Initialize does not run again)
refresh        -> Shutdown -> Initialize -> Mount, on the same mount object
unload         -> Shutdown
```

**Initialize** runs when the mount registers and again on every refresh, on a worker thread, in
parallel with every other mount and before your assembly's static constructors. Detect the game and set `IsInstalled`. Nothing
else belongs here:

- `Shutdown` is only called once mounting has begun, so an archive opened in `Initialize` is never
  closed. Open archives in `Mount`.
- Don't wait for engine frames or hand work to the main thread. Startup isn't pumping them for you
  and the wait never ends.

**Enabling** a mount (the `mount` console command, the asset browser toggle, the project's `Mounts`
list) only marks it pending. `Mount` runs the first time something asks for its resources.

**Mount** builds the index. It can run on a worker thread alongside other mounts. Register every
resource with `context.Add` and finish with `IsMounted = true`. Keep it cheap: registering is a
dictionary insert, decoding belongs in the loader, which runs only for resources that are used. A game
with 50,000 files should still index in a second or two.

If `Mount` throws, or returns without setting `IsMounted = true`, the engine logs
`Couldn't index mount '<ident>'.` and the mount stays failed until it is refreshed.

**Shutdown** releases whatever `Mount` acquired: archives, caches, lookup tables. It runs on disable,
on refresh, when the assembly unloads, and after a failed index. Loaders get their own `Shutdown`
afterward.

Keep what `Initialize` set, such as the file system and any install paths. Disabling a mount and
enabling it again runs `Shutdown` and then `Mount`, with no `Initialize` in between, so a `Shutdown`
that clears the file system leaves the next `Mount` with nothing and the mount fails with
`Couldn't index mount`. A refresh hides the mistake, because it runs `Initialize` again. To test it,
disable the mount, enable it, and load one resource. (Read in the engine source, `MountHost.Mount`
and `Unmount` and `BaseGameMount.RefreshInternal`, and run on 26.12.15b.)

`IsMounted` reads as "enabled." Its setter only means "indexing succeeded" and only matters inside
`Mount`.

## Identity

- `Ident`: short, lowercase, unique across every mount in the install. Two mounts with one ident
  means the second fails with `<Type>: <ident> already exists`. The engine ships dozens of mounts, so
  list the idents in use before choosing (`Sandbox.Mounting.Directory.GetAll()` in the editor, or the
  table in the sbox-mounts README).
- `Title`: the display name.
- `SteamAppId`: optional. Gives the mount its store art and lets the UI say whether the game is owned.
- The project ident in `.sbproj` and the mount ident are different things. One project compiles to one
  assembly, and that assembly can define any number of mounts, usually one per game on a shared engine.
- `InitializeContext` finds games by Steam app id only: `IsAppInstalled`, `IsDlcInstalled`,
  `GetFileSystem`. A mount never receives a disk path.

## Registering resources

`context.Add( ResourceType type, string path, ResourceLoader loader )`

The engine turns `path` into `mount://<ident>/<path>`, with backslashes flipped and outer slashes
trimmed, then appends the extension for the type unless the path already ends with it.

| `ResourceType` | Extension added | `Load` returns |
|---|---|---|
| `Texture` | `.vtex` | `Texture` |
| `Model` | `.vmdl` | `Model` |
| `Material` | `.vmat` | `Material` |
| `Sound` | `.vsnd` | `SoundFile` |
| `Scene` | `.scene` | `SceneFile` (derive from `SceneLoader<T>`) |
| `PrefabFile` | `.prefab` | `PrefabFile` (build with `PrefabBuilder`) |
| `AnimationSkeleton` | `.skel` | `Sandbox.Animation.Skeleton` (from `Skeleton.Builder`) |
| `AnimationClip` | `.anim` | `Sandbox.Animation.Clip` (from `Clip.Builder`) |
| `AnimationGraph` | `.ag` | `Sandbox.Animation.Graph` (from `GraphBuilder`) |
| `GameResource` | none, supply your own (`.surface`, `.sound`) | a `GameResource` such as `Surface` or `SoundEvent` |
| `Text`, `Binary` | none | read the engine source before using these |

- Pass the game's own file name, extension included. `textures/wall.png` becomes
  `mount://mygame/textures/wall.png.vtex`. The official mounts do this: it keeps names unique when a
  game has `wall.png` and `wall.tga`, and it lets you map a path back to its file.
- Lookups ignore case and a trailing `_c`.
- Registering a path twice replaces the first loader, which is shut down.
- `loader.Flags`: `DeveloperOnly` (asset browser only, hidden in game), `NeverRagdoll`, `Effect`
  (not solid, no physics).
- `loader.Tags`: free-form labels on the resource.
- A loader that implements `ITitleProvider` or `IThumbnailProvider` supplies a display title or a
  thumbnail. `SceneLoader<T>` already does both.
- Override `ResolveChild` to serve resources derived from another one (a sky material that belongs to
  a map, the clips inside a model) at `<parent path>/<name>` without registering each up front.

## Loaders

Derive from `ResourceLoader<TMount>`. `Host` is your mount, `Path` is the full `mount://` path,
`RelativePath` and `Name` are cut from it.

- Override `Load()`, or `LoadAsync()` when the work can wait on something.
- The result is cached on the loader (except `GameResource`) until the mount is refreshed or disabled.
  Hot-reloading your code does not clear it. See [testing.md](testing.md).
- Exceptions are caught for you. The console shows only `Exception when loading '<path>'`, the
  resource resolves to the error texture or model, or to null, and the exception itself goes to
  `<engine>/logs/sbox-dev.log`.
- Throw a descriptive exception for data you can't decode. A fabricated placeholder hides the bug from
  the smoke test and from the next person.
- Reference other resources by their mount path
  (`Texture.Load( $"mount://{Host.Ident}/textures/wall.png.vtex" )`). They then load on demand, once,
  and are shared.
- Override `Shutdown()` to destroy what the loader created and still owns, such as a prefab
  (`PrefabBuilder.Destroy`).
- `Load` runs on whichever thread asked for the resource, normally the main thread. `GameResource`
  loads are asserted to be on it, and so is creating most engine objects. For slow decoding, do the
  byte work off-thread in `LoadAsync` and come back before creating engine objects, as the official
  mounts do with `GameTask.RunInThreadAsync`.

## The sandbox

Mount projects compile against the same API allow-list as game code. A violation is a compile error:

```
Error | Prohibited API 'System.Private.CoreLib/System.IO.File.ReadAllBytes( System.String )' used
```

Not available, among others: `System.IO.File`, `System.IO.Directory`, `FileStream`, `FileInfo`,
`SearchOption`, `StreamReader( string path )`, `Path.GetFullPath`, `Path.GetTempPath`, `unsafe` code
and pointers, `System.Runtime.CompilerServices.Unsafe`.

Available, and enough to write any decoder: `Stream`, `MemoryStream`, `BinaryReader`, `BinaryWriter`,
`StreamReader` over a `Stream`, `System.Buffers.Binary.BinaryPrimitives`, `Span<T>`, `ArrayPool<T>`,
most of `System.IO.Path`, `System.IO.Compression` (`ZipArchive`, `DeflateStream`, `GZipStream`),
`System.Text.RegularExpressions`, `System.Numerics`, `StructLayout`, LINQ.

The two lists above are examples seen on 26.12.15, not the rule. The official "API Whitelist" docs
page explains the rule, the lists themselves are in `engine/Sandbox.Compiling/Compiler/Access/Rules/`
in sbox-public, and the fastest way to find out whether one call is allowed is to compile.
Third-party decoders have to be C# source in the project and pass the same check, which is why the
official mounts carry their own format readers.

## Reading game files

`context.GetFileSystem( appId )` returns a read-only `BaseFileSystem` rooted at the game's install
folder, or null. Keep it on the mount, since loaders need it later.

- Paths are relative to the install folder, with forward slashes.
- `FindFile( folder, pattern, recursive )` returns paths relative to `folder`, so prepend the folder
  again before you open a result. `""` is the root. `FindDirectory` works the same way.
- `FileExists`, `DirectoryExists`, `FileSize`, `ReadAllText`, and `ReadAllBytes` (call `.ToArray()`
  on the result when an API wants a `byte[]`).
- `OpenRead( path )` returns a `Stream`. For an archive, open it once in `Mount`, keep it, read
  entries from loaders and dispose it in `Shutdown`. Guard shared streams if loads can overlap.
- Windows ignores case and Linux doesn't. Match directory and file names case-insensitively when the
  game's data is sloppy about it.
- Paths found inside game data can contain `..` or drive letters. Normalize them and reject anything
  that leaves the install root.

## Engine helpers

Look these up in the XML docs or the engine source rather than guessing their members.

| Helper | Use |
|---|---|
| `SceneLoader<T>` | Base loader for a map: override `BuildScene` and create GameObjects |
| `PrefabBuilder` | Builds a `PrefabFile` from GameObjects created inside `Scope()` |
| `MountUtility` | `IsMountPath`, `TryParse`, `FindLoader` |
| `Sandbox.Mounting.Directory` | `Get`, `GetAll`, `Mount`, `GetMetadata`: what game code uses to reach mounts |
| `TextureLoader.FromDds` | DDS bytes to a `Texture` |
| `CompiledModel`, `CompiledTexture`, `CompiledMaterial`, `CompiledSound`, `CompiledAnimation`, `VpkFile` | Readers for Source 2 compiled resources |
| `Source2Mount` | Obsolete and inert. Derive from `BaseGameMount` |

## Console and config

- `mount <ident>` and `unmount <ident>` enable and disable a mount.
- `mount_generatethumbs <ident>` renders a thumbnail for every scene the mount provides into
  `Mounts/<ident>/thumbs/` in the project. `mount_generatethumb <scene path>` does one. A scene needs
  a `SpawnPoint` or an object tagged `map_preview` to be framed.
- Console variables and commands declared in a mount assembly exist only while one of its mounts is
  mounted, and share one namespace with the engine and every game. Prefix them with the ident.
- The game client enables installed mounts unless the player turned them off (`config/mounts.json`).
  Dedicated servers need each mount enabled and pointed at an install path in that file. Fetch the
  "Mounts for Dedicated Servers" docs page for the format.
