# What the official mounts have in common

Strongly recommended for every mount, whatever the game. These come from reading every project in
Facepunch/sbox-mounts at commit `b916d87`, December 15, 2026. The repository grows, so "all," "most"
and "a few" below describe the projects as they were then. File references are examples to read,
and may have moved: search by the symbol when one is missing.

Treat these as defaults. Depart from one when the game gives you a reason, and say why. As everywhere
in MESA, a current official source that says otherwise wins, and the repo itself is the authority on
what its mounts do today.

## Contents

- [The short list](#the-short-list)
- [Project shape](#project-shape)
- [Detection](#detection)
- [Indexing](#indexing)
- [Loaders](#loaders)
- [Failure handling and logging](#failure-handling-and-logging)
- [Lifetimes](#lifetimes)
- [Converting data](#converting-data)
- [Levels](#levels)
- [Prefabs and components](#prefabs-and-components)
- [Reading binary data in the sandbox](#reading-binary-data-in-the-sandbox)
- [Engine notes found in the official code](#engine-notes-found-in-the-official-code)
- [Lessons from the repository's pull requests and issues](#lessons-from-the-repositorys-pull-requests-and-issues)
- [Where the official mounts disagree](#where-the-official-mounts-disagree)
- [What not to copy](#what-not-to-copy)

## The short list

Strongly recommended for every mount, whatever the game or engine. Follow each one unless the game
gives you a reason to depart, and say so when you do. The sections below give the reasons and the
official examples.

1. `Initialize` detects and nothing more. `Mount` indexes without decoding. Loaders decode, on demand.
2. Register each resource under the game's own path and extension, and let the engine add its own.
3. Resolve every name through one case-insensitive lookup with an explicit override order.
4. Reference other resources by `mount://` path through the engine's loaders, check the result, and
   fall back to a stock asset instead of failing the parent.
5. One bad file must never take down the mount, the level or the model that referenced it.
6. Whatever `Mount` or a loader creates, something releases: archives and caches in `Shutdown`,
   prefabs in the loader's `Shutdown`, a level's generated resources in `OnSceneUnloaded`.
7. Nothing is keyed on a hard-coded ident, a static field or `string.GetHashCode`.
8. Unit scale and axis conversion live in exactly one place.
9. Decoders are plain C# with no engine calls. They validate and throw. Loaders turn their output
   into engine objects.
10. Guard graphics and audio work for headless hosts. Mounts also run on dedicated servers.
11. What is specific to the game (ident, title, app id, folders) lives in one place, so that a second
    game on the same engine is a small subclass.

## Project shape

- **One project per engine, one mount class per game.** An abstract mount holds everything the games
  share, and each game is a small sealed subclass that overrides its ident, title, Steam app id and
  content folders, with virtual hooks for quirks. This is how one project serves dozens of games
  (`SourceEngine/Code/Mounts/Valve/Mounts.cs`, `GoldSrc/Code/GameMount.cs`, `IdTech3/Code/Games.cs`,
  and `SourceEngine2/Code/Base/Registration/GameMount.cs` with subclasses of 10 to 20 lines). Even
  with one game, keep what is specific to it (ident, title, app id, folders) in one place, and a
  second game costs twenty lines.
- **Expansions, mods and DLC of the same Steam app belong to the same mount.** Find them by scanning
  the install in `Mount`, and give each its own top-level folder in the mount's paths so that an
  override never collides with the original (`id1/...` and `hipnotic/...` in Quake, one folder per
  WAD in Doom: `Doom/Code/Registration/GameMount.Resources.cs`).
- **Layer the code.** `Formats/` for decoders, `Resource/` or `Loaders/` for the engine side, a
  folder per game, `Components/` for runtime components (IdTech3, SourceEngine, SourceEngine2,
  UnrealEngine2, GoldSrc and Quake all do some version of this).
- **Split big classes into partials named `Type.Concern.cs`**: `GameMount.Surfaces.cs`,
  `MapLoader.Entities.cs`, `Model.Physics.cs`.
- **`Code/Assembly.cs` holds the global usings** (most projects): `Sandbox`, `Sandbox.Mounting`,
  `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Threading.Tasks`.
- **Loaders are small `sealed` classes with primary constructors**, named `<Thing>Loader`, that hold
  a path or a handle rather than decoded data:
  `sealed class TextureLoader( GameData game, string path ) : ResourceLoader<IdTech3Mount>`.
- **Build every mount path in one helper** that uses the mount's `Ident`
  (`Doom/Code/Registration/GameMount.Resources.cs`, `Url`). A literal `"mount://mygame/"` in shared
  code breaks the second game that reuses it.

## Detection

- **Keep `Initialize` cheap**: the app is installed, the file system is not null, and then one
  existence check on real content, such as a marker file or the content folder (IdTech3, Overgrowth,
  SourceEngine, SourceEngine2). The app being installed is not proof that the content is there.
- **Open nothing.** SourceEngine says why at `Mounts/Source/SourceGameMount.cs`: "Finding the
  installation must not open every archive and map in it."
- **Return quietly when the game isn't there.** Most players don't own most games, so this is the
  normal path, not an error.
- Content sometimes lives under another app id (a shared base game, a required install). IdTech3
  (`RequiredAppId`) and SourceEngine (`SharedInstall`) check the second app as well.

## Indexing

- **`Mount` is synchronous in every project** and returns `Task.CompletedTask`: one recursive
  `FindFile`, then a switch or table from extension to loader. Read archive directories and name
  tables, and nothing else.
- **Register the game's own path**: forward slashes, original case, the game's extension kept. The
  engine appends its extension (`models/crate.mdl` becomes `.../models/crate.mdl.vmdl`). Most
  do this. The ones that invent paths (Doom, UnrealEngine2) do so because their containers hold named
  objects rather than files.
- **Resources you synthesize** carry the engine extension themselves (`sounds/door.sound`,
  `surfaces/metal.surface`, `entities/npcs/grunt.prefab`). Escape names that are not path-safe
  (`Uri.EscapeDataString`, Doom and SourceEngine).
- **Make the override order explicit**, in one place, with a comment that says which source wins.
  IdTech3: "later archives override earlier ones (pak8 > pak0, zz_mod > pak0)". Quake: paks by
  descending number, first one in wins. GoldSrc: HD content before the base game.
- **Every name-keyed dictionary is `StringComparer.OrdinalIgnoreCase`** (every project). Game data is
  careless about case, and Linux is not.
- **Register only what can load.** A weapon prefab is registered only if its model was indexed
  (GoldSrc, Quake, Overgrowth). Skip files that are not assets. A broken entry in a menu is worse
  than a missing one.
- **Keep helper resources out of sight.** Two tools, and most projects use both:
  - `ResourceFlags.DeveloperOnly` for things that must be registered but are not for players: a
    map's sky scene, lookup textures, models that are really map pieces (over half the projects).
  - `ResolveChild` for resources derived from another one, served on demand at
    `<parent path>/<name>`: a model's skeleton, clips and graphs, a sound's sound event, a level's
    variants (most projects). The child forces its parent to load first
    (`if ( Model.Load( parent.Path ) is not { IsError: false } model ) return null;`).
- **Tag prefab loaders** `npc`, `weapon` or `item` so that spawn menus can sort them, and tag each
  path once so that expansions don't duplicate the base game's entries (Quake, Doom).
- **Make `Mount` safe to run twice.** Release the previous state first (Quake calls `Shutdown()` at
  the top of `Mount`, Doom `ReleaseWads()`).
- **Let `IsMounted` tell the truth.** Quake sets `IsMounted = content.Games.Count > 0`, and
  SourceEngine leaves it false when nothing was registered. A mount that "succeeds" with zero
  resources hides the real problem.
- **Isolate each archive.** Wrap the opening of each archive in its own try/catch with a narrow
  filter (`when ( e is IOException or InvalidDataException )`), report it and carry on. Players have
  modded and half-downloaded installs.
- `context.AddError( message )` exists and a few projects call it. On 26.12.15 its body in the
  engine was an empty stub, and a call left no trace in the console or the log. Log as well.

## Loaders

- **`Load()` is the norm**: synchronous overrides outnumber `LoadAsync` about fifty to one. The
  async form is used to await another loader (`await Host.GetByPath( path ).GetOrCreate()`) or to
  wait for an archive.
- **Reference other resources by mount path through the engine**: `Texture.Load`, `Material.Load`,
  `Model.Load`, `PrefabFile.Load`, `GameResource.Load<T>`. The engine then loads each once and shares
  it. IdTech3 states the rule at `Code/GameData.cs`. Construct directly only what is private to one
  model or level.
- **Check what came back, and fall back**: `IsError` on models, materials and textures, null on the
  rest. The usual stand-ins are `materials/error.vmat`, `materials/default.vmat`, `Texture.White` or
  `Texture.Black`, and `Surface.FindByName( "default" )`. One missing texture should cost a material
  its texture, not the model its material.
- **Ask before loading**: `Host.GetByPath( path ) is ModelLoader` tells you whether something is
  registered, and what kind it is, without loading it.
- **Don't assume `Load()` ran on this loader instance.** The engine can hand out a cached resource,
  and a refreshed mount gives a live object a fresh loader. Overgrowth notes: "A cached vmdl can be
  returned without executing Load on the current loader." Side data kept on a loader has to be
  rebuildable on demand.
- **Inside a loader, write `System.IO.Path` in full.** `Path` there is the loader's own resource
  path, so `Path.GetExtension( ... )` does not compile (most projects, in over a hundred places).
- **Guard shared streams.** Doom: "A Stream has one shared position, so seek + read must be atomic."
  Put a `lock` around the pair (Doom, Quake, IdTech3, NaturalSelection2, SourceEngine).
- **Skip graphics and audio work on headless hosts**: `Application.IsHeadless`,
  `Application.IsDedicatedServer`, `Graphics.IsAvailable` (most projects). Doom's sound event loader starts
  with `if ( Application.IsHeadless ) return new SoundEvent();`.
- **Move slow file reading off the main thread only when you measure a problem.** SourceEngine reads
  a model's files on a worker first because "the engine's own load reads them on the main thread,
  seconds for a model with thousands of animations" (`Resource/Model.cs`). Engine objects are still
  created on the main thread.

## Failure handling and logging

- **Decoders validate, then throw.** Magic, version, counts and offsets are checked before anything
  is allocated, and a failure is an `InvalidDataException` that names the file and where it went
  wrong (nearly every project, at hundreds of throw sites): `$"Expected '{fourcc}' at offset {_pos - 4}"`.
- **Catch at the boundary of one item**, with a filter, where a fallback exists: one archive, one
  level entity, one material. In SourceEngine, filtered catches outnumber bare ones several times over.
- **Log with `Log.Trace`.** That is the house level: `Trace` outnumbers `Warning` about twenty to one, `Info`
  is almost unused and `Error` is not used at all. Importing a game produces thousands of recoverable problems, and anything louder
  buries the user. `read_console` shows trace output by default.
- **Word it as path, problem, consequence**:
  `"{fullPath}: material was not imported: {e.Message} Using the error material."`
- **Log a recurring problem once per kind**, not once per occurrence. GoldSrc and Doom report an
  unsupported entity class or line special the first time only.
- **Follow the original game where it was forgiving.** Doom: "Trailing partial records are ignored,
  as vanilla does." Shipped data is often slightly wrong, and it has to load anyway.
- **Reject paths that escape the install.** Names read from game data can contain `..`, drive
  letters or rooted paths (`Overgrowth/Code/GameMount.cs`, `Normalize`; SourceEngine's archive
  readers).
- **Parse numbers with `CultureInfo.InvariantCulture`** (most projects) and compare text ordinally, or the
  mount breaks on a machine whose decimal separator is a comma.

## Lifetimes

- **The mount's `Shutdown` disposes every archive it opened and clears every cache.** Caches live on
  the mount instance or inside one load. A `static` cache outlives a refresh and is shared by every
  game in the project, so two games with a sky of the same name collide.
- **A prefab loader keeps its `PrefabFile` and calls `PrefabBuilder.Destroy( prefab )` in
  `Shutdown`** (most projects that build prefabs).
- **A level loader keeps what it generated until the level unloads.** Doom: "A mounted scene stores
  paths to generated geometry. Keep the resources alive until it unloads." Hold the models, textures
  and materials in a list and clear it in `OnSceneUnloaded` (most projects).
- **Give generated resources stable, path-like names with the engine extension**, because scenes and
  prefabs refer to resources by name. GoldSrc: "Named (not anonymous) with a material extension,
  otherwise the scene can't resolve it by name again." That means
  `Material.Create( name + ".vmat", shader, false )`, and `.WithName( Path )` on models and textures
  (every project).
- **Names must be the same on every run.** IdTech3 hashes with FNV-1a because "string.GetHashCode
  differs between runs."
- **Background work a loader starts is canceled in its `Shutdown`.** UnrealEngine2's animated
  texture holds a weak reference and stops when the texture is no longer used.

## Converting data

- **Define the unit scale and the axis change once** and send every position, bone, frame and entity
  through them. Doom has one constant and one `World( x, y, z )`. UnrealEngine2 has one constant and
  one `ToEngine`. The projects that didn't do this have the same `40` and the same swizzle in
  several files. Pass the scale to prefabs and components rather than repeating it.
- **Use what the engine and .NET already provide before writing a decoder**: `Bitmap.CreateFromBytes`,
  `TextureLoader.FromDds`, `SoundFile.FromWav`, `FromOgg`, `FromMp3` and `FromPcm`, `ZipArchive`,
  `DeflateStream`, `System.Text.Json`, and for Source 2 games `VpkFile` and the `Compiled*` readers.
- **Pass block-compressed textures through** with their own mip chain instead of decoding them to
  RGBA (SeriousEngine3, IdTech3, UnrealEngine2, SourceEngine, NaturalSelection2), and finish static
  textures with `.WithStaticUsage()` (nearly every project).
- **Try stock materials before writing a shader.** `Material.Load( "materials/..." ).CreateCopy( Path )`
  covers a lot. When the game needs its own look, map its shader names to yours in one table with a
  fallback, as SourceEngine and SourceEngine2 do.
- **Fill in what gameplay needs, not only what is visible**: `Mesh.Bounds`, a trace mesh, collision,
  a physics surface, levels of detail, hitboxes, attachments.
- **Keep decoders free of engine calls.** A parser that creates textures while it parses does it
  again every time something else needs the same file.

## Levels

What the official level loaders build, most to least common:

- A root object, and under it one static world object tagged `world`, with a static collider.
- A `SpawnPoint` for each of the game's player starts (every project), with `Priority` where the game
  ranks them.
- Light the way the game does: a sun, ambient light, light probes, or baked lightmaps through the
  mount's shader.
- A sky. A 3D skybox is a second, `DeveloperOnly` scene that the first one references.
- Fog and post-processing where the game has them.
- The `map_preview` tag on the game's own intermission or overview camera, so that the thumbnail is
  the view the level designer chose (GoldSrc, IdTech3, Quake).
- The engine's tags on special volumes: `water`, `ladder`, `playerclip`, and `passaudio` on sky
  brushes so that outdoor areas do not sound like rooms (IdTech3, Quake, SourceEngine).
- Large worlds split into `AggregateRenderer` chunks on a grid so that they cull (Quake, Doom,
  GoldSrc, NaturalSelection2, SourceEngine, SourceEngine2).
- The game's entities placed by cloning the prefabs the mount registered:
  `GameObject.Clone( prefab, transform, startEnabled: false )`, configure, then enable.
- The NavMesh switched on only when the level has something that walks (Quake, Doom).
- A display `Title` on the loader, and a thumbnail: either `GetThumbnail()` returning the game's own
  level image, or a PNG checked in under `Mounts/<ident>/thumbs/`. Most projects check these in, some of
  them by the hundred.

## Prefabs and components

Every project that builds gameplay prefabs uses the same recipe:

```csharp
var builder = new PrefabBuilder().WithName( Path )
	.WithMetadata( "Title", title )
	.WithMetadata( "Group", Host.Title )
	.WithMetadata( "PreviewModel", modelPath );

using ( builder.Scope() )
{
	Game.ActiveScene.Enabled = false;   // keep gameplay callbacks dormant while assembling
	var go = new GameObject( true, title ) { NetworkMode = NetworkMode.Object };
	// ...
}

return prefab = builder.Create();
```

- **Disable the scope's scene first.** SourceEngine: "Keep gameplay callbacks dormant while
  assembling the prefab." The clone is live as usual.
- **Use the shared paths**: `entities/npcs/`, `entities/weapons/`, `entities/items/`, and
  `particles/` or `effects/`.
- **Build one base prefab loader and derive from it** (`Quake/Code/Prefabs/EntityPrefab.cs`,
  `SourceEngine/Code/Gameplay/Source/Prefabs/PrefabLoader.cs`).
- **Hide components that are plumbing** with `[Hide]` (hundreds across the repo), and give the ones
  a user might add a `[Title]`, a `[Category]` named after the game and an `[Icon]`.
- **Prefix console variables with the ident** (`hl1_skill`, `ns2_ambient_volume`,
  `postal2_weapon_bob`), mark user settings `ConVarFlags.Saved` and give them help text. No official
  mount defines a console command.
- **A component that needs its mount** asks for it:
  `Sandbox.Mounting.Directory.Get( ident )?.GetByPath( path )`, after
  `await Sandbox.Mounting.Directory.Mount( ident )` if it may run first.
- **Keep gameplay small at first.** About 60% of SourceEngine is gameplay code. It is not where a new
  mount starts.

## Reading binary data in the sandbox

No official mount uses `unsafe` code or `MemoryMarshal`. They use:

- `BinaryPrimitives.ReadInt32LittleEndian( span )` and friends on spans (every project).
- `ByteStream.CreateReader( bytes ).Read<T>()` for `[StructLayout( LayoutKind.Sequential, Pack = 1 )]`
  structs (GoldSrc, Quake, SourceEngine).
- `stackalloc` for headers and `ArrayPool<T>` for big temporary buffers.
- `CollectionsMarshal.AsSpan( list )` to hand a list to the engine without copying it.
- `"RIFF"u8` literals to compare magic numbers.
- Hand-written decompressors and image readers where .NET has none (LZMA, BZip2, DXT, TGA).
- `Game.TypeLibrary` in place of reflection.

## Engine notes found in the official code

Comments in the official mounts that record engine behavior. MESA confirmed the first one in a live
editor. The rest are quoted as found and were not re-tested.

- **`ModelBuilder.AddBone` takes model-space transforms.** Several mounts say so ("Runtime mesh skinning
  takes model-space bind transforms," `IdTech3/Code/Resource/Models.cs`), and a three-bone chain in
  the editor on 26.12.15 confirmed it, although the method's own doc comment says "relative to the
  parent bone." `AddAttachment` was relative to its parent bone. Check with a chain of your own.
- Mip data is ordered smallest mip first (`IdTech3/Code/GameData.cs`,
  `UnrealEngine2/Code/Formats/UnrealTexture.cs`).
- "The mixer stores Hz in a ushort": sample rates above 65,535 have to be reduced
  (`GoldSrc/Code/Resource/Sound.cs`).
- "Sandbox doubles hits tagged \"head\"" (`GoldSrc/Code/Resource/Model.cs`).
- A convex hull may have at most 256 half-edges (`NaturalSelection2/Code/Resource/Model.cs`).
- "s&box indexes distinct drawn materials," so material slots are not the game's section indices
  (`UnrealEngine2/Code/Base/Loaders/GameMount.Models.cs`).
- "Aggregates submit in the opaque pass. Blended surfaces must draw after it."
  (`SourceEngine2/Code/Base/Loaders/WorldScene.Geometry.cs`).
- "MapInstance spawns networked roots when it instantiates the mounted scene."
  (`SourceEngine/Code/Resource/Map/Entities/Map.Interactions.cs`).
- A runtime `SoundEvent` stored in a level needs `EmbeddedResource` set, "since it has no asset of
  its own on disk" (`GoldSrc/Code/Resource/Map.Sounds.cs`).
- `EditorOnly` objects are "stripped when the prefab loads into its cache scene"
  (`Doom/Code/Resource/Thing.cs`).
- `FindFile` can fail on a whole tree because of one odd file name: "Retry one directory at a time
  so a bad name cannot discard an entire content tree." (`SourceEngine/Code/Mounts/Source/Files.cs`).
- "Static: a hotloaded instance doesn't run new field initializers."
  (`SourceEngine/Code/Formats/Respawn/RespawnAssets.Rui.cs`).
- "A mounted texture can outlive the scene that first requested it."
  (`UnrealEngine2/Code/Base/Loaders/GameMount.WetBitmap.cs`).

## Lessons from the repository's pull requests and issues

What the fixes merged into Facepunch/sbox-mounts, and the bugs reported against it, keep coming back
to. Read in December 2026.

- **Be as forgiving as the original engine.** Most merged fixes are of one kind: the mount rejected
  data that the game itself loads. A strip with no topology flags, a fourth number on a color, a
  lighting value out of range, a WAV with old padding, a level compiled without lighting. Before
  throwing on a value, ask what the game's own loader does with it, and do that.
- **Clamp, count and log once.** One fix replaced a throw with a clamp, counted the clamped values
  and logged a single trace line for the level, "so the data problem stays visible."
- **One bad entity must not cost the level, and one bad entry must not cost the archive.** Reports
  of whole maps failing over a single malformed entity, and of a whole archive dropped over one
  duplicate entry, were among the first bugs filed. Catch per entity and per entry.
- **An optional input that is missing is not a failure.** A material whose normal map or mask is
  absent should draw without it. Only what the asset cannot exist without is required.
- **A quiet fallback hides the bug from you too.** One material bug survived because the loader
  "quietly swapped in the error material" and the reason was logged only at trace level. When
  something looks wrong, read the trace-level log before assuming the data is at fault.
- **Do the work on demand, not on mount.** Performance fixes there moved work out of `Mount` and
  into the first use ("Build VTF animation frames on demand instead of on mount").
- **Many small textures run the engine out of texture slots.** A level that made a few textures per
  lighting cell created thousands, and three large levels together crashed at the engine's limit of
  32,768. The fix packed them into shared atlases. Pack per-item textures whenever their number
  grows with the content.
- **Keep shader variants few.** One commit there cut the shaders of several engine projects to 64
  variants or fewer each. Every feature switch doubles the count.
- **Games that share an install folder contaminate each other.** One game's packed scripts replaced
  another's sounds because both live in the same Steam folder. Skip folders that belong to another
  game before scanning, and resolve every gameplay asset through the mount that owns it.
- **Names from game data are not unique.** Duplicate bone and sequence names needed stable generated
  suffixes, with every authored name reserved first so that existing references still resolve.
- **Fix engine bugs in the engine.** A mount workaround was dropped when the same problem was fixed
  in s&box itself.
- **Say how far you tested.** Merged descriptions state it plainly, down to "compiles; in-game
  verification is pending."

## Where the official mounts disagree

No single house style exists for these. Pick one, on purpose:

| Question | One answer | The other |
|---|---|---|
| Bad data in a decoder | Throw (UnrealEngine2, Overgrowth, SourceEngine) | Return null or zero and carry on (IdTech3, SourceEngine2) |
| Archive handles | Open for the mount's life, locked reads (SeriousEngine3, Quake, Doom, IdTech3, SourceEngine2) | Reopened for each read (GoldSrc, UnrealEngine2, NaturalSelection2) |
| Derived resources | `ResolveChild` (Quake, SourceEngine2, UnrealEngine2) | Registered and flagged `DeveloperOnly` (IdTech3) |
| Registered paths | The game's own (most) | Synthesized by type (Doom, UnrealEngine2) |
| Content check in `Initialize` | A marker file or folder (under half) | The app id alone (over half) |
| `.sbproj` parent package | `facepunch.sandbox`, so play mode has a spawn menu (most) | None (SourceEngine2, UnrealEngine2) |

MESA's defaults: throw from decoders and catch per item, keep archives open with locked reads and
dispose them in `Shutdown`, use `ResolveChild` for anything derived, register the game's own paths,
and check for real content in `Initialize`.

## What not to copy

Each of these is in the official repo, and each has bitten it:

- **Hard-coded idents** in shared code (`"mount://hl1/"` in a loader other games reuse, dozens of
  literals in one project).
- **`static` caches**, never cleared and shared between games.
- **Silent failure.** Some projects log nothing and return null everywhere, and one swallows
  exceptions in bare `catch` blocks. A missing asset there is close to undiagnosable.
- **Decoding in `Mount`.** Opening every model or sprite at index time makes every user of the mount
  wait, whether or not they use those assets.
- **Unguarded archive opening in `Mount`**, where one corrupt file aborts the whole mount.
- **No `Shutdown` on the mount**, leaving archive streams open.
- **Components that read state off a loader instance** which only exists after `Load()` has run.
- **The same conversion written out in several places.**
- **Culture-sensitive parsing and `StartsWith( "x" )`.** Pass `StringComparison.Ordinal`.
- **`lock ( this )`.** Lock a private object.
- **Mount idents in `.sbproj` `Mounts` that no class defines**, left over from earlier work.
- **Ported code without attribution.** One port in the repo carries a license file and a header on
  every file. Do that every time, and add a `ThirdPartyNotices.txt` to the project root: the engine
  reads that file for each mount (`Sandbox.Mounting.Directory.GetThirdPartyNotices`).
