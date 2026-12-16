# Producing resources, by asset type

How to hand the engine each kind of asset once you have decoded the game's data. The snippets show the
engine side only, and each one compiled and ran in a live editor on s&box 26.12.15. They are MESA's
observations: when the current official docs, the installed API docs or the compiler say otherwise,
follow them (see "Who to believe" in [SKILL.md](../SKILL.md)).

Getting the bytes out of a game's formats is your own work, and is out of MESA's scope.

## Contents

- [What a mount can provide](#what-a-mount-can-provide)
- [Conventions](#conventions)
- [Textures](#textures)
- [Materials](#materials)
- [Models](#models)
- [Animations](#animations)
- [Audio](#audio)
- [Levels](#levels)
- [Prefabs](#prefabs)
- [Characters](#characters)
- [Weapons](#weapons)
- [VFX](#vfx)
- [Other game resources](#other-game-resources)

## What a mount can provide

Support whatever the game has. Work down this table and, for each row, either implement it or tell the
user plainly that it is not done. A mount that only lists textures is a start, not a finished mount.

| Asset | Registered as | Game code loads it with | Official example to read |
|---|---|---|---|
| Textures | `Texture` | `Texture.Load` | `SeriousEngine3/Code/Texture.cs` |
| Materials | `Material` | `Material.Load` | `SeriousEngine3/Code/Model.Materials.cs` |
| Models, static and skinned | `Model` | `Model.Load` | `SeriousEngine3/Code/Model*.cs` |
| Animations | `AnimationSkeleton`, `AnimationClip`, `AnimationGraph` | `Skeleton.Load`, `Clip.Load`, `Graph.Load` | `IdTech3/Code/WolfET/MdxBank.cs`, `Soldier.cs` |
| Audio | `Sound`, plus `GameResource` (`.sound`) for sound events | `SoundFile.Load`, `GameResource.Load<SoundEvent>` | `Doom/Code/Resource/Sound.cs` |
| Levels | `Scene` | `open_scene`, a scene load | `SeriousEngine3/Code/Map.cs`, `IdTech3/Code/Resource/MapLoader*.cs` |
| Characters (NPCs) | `PrefabFile` at `entities/npcs/` | `PrefabFile.Load` + `GameObject.Clone` | `IdTech3/Code/WolfET/SoldierPrefab.cs`, `Quake/Code/Prefabs/` |
| Weapons | `PrefabFile` at `entities/weapons/` | the same | `NaturalSelection2/Code/Weapons/WeaponPrefab.cs` |
| VFX | `PrefabFile` at `particles/` or similar, flagged `Effect` | the same | `UnrealEngine2/Code/Base/Prefabs/ParticleEmitterPrefab.cs`, `GoldSrc/Code/HalfLife/Effects/` |
| Surfaces, decals, other data | `GameResource` | `GameResource.Load<T>` | `IdTech3/Code/Resource/Surfaces.cs` |

The example paths are in Facepunch/sbox-mounts as of December 2026. Files move, so search by symbol
when one is missing: `grep -rl "ResourceType.AnimationClip" --include=*.cs .` finds every mount that
registers clips. Check out only the project folders you need.

For the engine side of each type (components, their properties, what the editor expects), fetch the
matching official docs page from `https://sbox.game/llms.txt`. The sections below name the topics.

## Conventions

- Units are inches. +X is forward, +Y is left, +Z is up. Angles are degrees.
- Front faces wind counter-clockwise seen from outside. Many older engines are clockwise: swap two
  indices per triangle when a model renders inside out.
- Convert positions, scale and handedness once, in one helper, and use it for models, bones,
  animation frames, attachments and map entities alike. A model that is right while its skeleton is
  mirrored is the usual result of converting in more than one place.
- Name engine objects after `Path`, the loader's mount path, so that logs and references point back
  to the resource.
- Reference other resources by mount path (`Texture.Load( $"mount://{Host.Ident}/..." )`) so that
  they load on demand, once, and are shared.

## Textures

From an image format the engine already decodes (PNG, JPG, TGA and friends):

```csharp
public sealed class ImageLoader( string file ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		using var bitmap = Bitmap.CreateFromBytes( Host.Files.ReadAllBytes( file ).ToArray() )
			?? throw new InvalidDataException( $"Couldn't decode image {file}" );

		return Texture.Create( bitmap.Width, bitmap.Height, ImageFormat.RGBA8888 )
			.WithName( Path )
			.WithData( bitmap.GetPixels32() )
			.WithMips()
			.WithStaticUsage()
			.Finish();
	}
}
```

From DDS bytes: `TextureLoader.FromDds( bytes )`.

From pixels you decoded yourself:

```csharp
return Texture.Create( width, height, ImageFormat.RGBA8888 )
	.WithName( Path )
	.WithData( rgba )   // width * height * 4 bytes
	.WithMips()
	.Finish();
```

- **Name every texture after its path** with `.WithName( Path )`. The shortcut `bitmap.ToTexture()`
  gives a texture with no `ResourcePath`: on 26.12.15 a reference to one serialized as `null`, so a
  scene, prefab or material that used it lost it on save. Check a texture you did not build
  yourself the same way: `Json.Serialize( texture )` should give its `mount://` path.

- `ImageFormat` also has block-compressed formats (`DXT1`, `DXT3`, `DXT5`, `BC7`, `ATI2N`), so a
  game's compressed data can usually be passed straight through instead of decoded on the CPU.
- There are linear variants (`RGBA8888_LINEAR`) for data that isn't color, such as normal maps,
  masks and lookup tables, and float formats for HDR.
- `Texture.CreateCube`, `CreateVolume` and `CreateArray` exist for skies, 3D lookups and atlases.

## Materials

```csharp
public sealed class WallMaterial( string texture ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		// A copy of a stock material already has every input its shader samples.
		var material = Material.Load( "materials/default.vmat" ).CreateCopy( Path );
		material.Set( "Color", Texture.Load( $"mount://{Host.Ident}/{texture}.vtex" ) );
		return material;
	}
}
```

- **Start from a stock material, or from a shader that needs only what you set.** Run on 26.12.15b
  with one texture on a box: the copy above drew cleanly, and so did
  `Material.Create( Path, "simple_color" )` with `Color` set, which the official Quake and Overgrowth
  mounts use for plainly textured surfaces. `Material.Create( Path, "shaders/standard.shader" )` with
  only `Color` set drew a checkerboard through the texture. All three load, are valid and save as
  their path, so only looking tells them apart.
- **Say how alpha is treated.** A texture's transparent pixels drew black on those materials.
  `material.SetFeature( "F_ALPHA_TEST", 1 )` on the copy cut them out (run on 26.12.15b). The Quake
  mount sets `F_TRANSLUCENT` for blended surfaces (read, not run).
- A game with its own lighting model, lightmaps or blend modes usually gets a custom shader in the
  project's `Assets/shaders/`. Every official mount ships at least one.
- Parameter names belong to the shader. Read the shader source, or an existing mount that uses it,
  rather than guessing them. Docs topic: shaders, materials.
- Load textures through their mount path, not by decoding them again.

## Models

Declare a vertex layout, fill one mesh per material, then build:

```csharp
[StructLayout( LayoutKind.Sequential, Pack = 1 )]   // using System.Runtime.InteropServices;
public struct MountVertex( Vector3 position, Vector3 normal, Vector4 tangent, Vector2 texcoord )
{
	[VertexLayout.Position] public Vector3 position = position;
	[VertexLayout.Normal] public Vector3 normal = normal;
	[VertexLayout.Tangent] public Vector4 tangent = tangent;
	[VertexLayout.TexCoord] public Vector2 texcoord = texcoord;
}
```

```csharp
protected override object Load()
{
	// vertices: List<MountVertex>, indices: List<int>, three per triangle
	var material = Material.Load( $"mount://{Host.Ident}/materials/wall.vmat" );
	var mesh = new Mesh( material ) { Bounds = BBox.FromPoints( vertices.Select( v => v.position ) ) };
	mesh.CreateVertexBuffer( vertices.Count, vertices );
	mesh.CreateIndexBuffer( indices.Count, indices );

	return Model.Builder
		.WithName( Path )
		.AddMesh( mesh )
		.AddCollisionBox( halfExtents )
		.Create();
}
```

- Set `Mesh.Bounds`. A mesh without bounds is culled, or drawn with the wrong extents.
- `AddMesh( mesh, lod )` assigns a level of detail, and `WithLodDistance` sets where it switches.
- Collision: `AddCollisionBox`, `AddCollisionSphere`, `AddCollisionCapsule`, `AddCollisionHull` or
  `AddCollisionMesh`. `AddTraceMesh` lets traces hit the render geometry. `AddSurface` and
  `WithSurface` give collision its physical material.
- `AddMaterialGroup` adds skins. `AddAttachment` adds named points such as a muzzle or a hand.

**Skinned models** add two vertex fields and a skeleton:

```csharp
[VertexLayout.BlendIndices] public Color32 blendIndices = blendIndices;   // up to four bone indices
[VertexLayout.BlendWeight] public Color32 blendWeights = blendWeights;    // their weights, summing to 255
```

```csharp
var builder = Model.Builder.WithName( Path ).AddMesh( mesh );
foreach ( var bone in bones )   // parents before children
	builder.AddBone( bone.Name, bone.ModelPosition, bone.ModelRotation, bone.ParentName );
```

- `ModelBuilder.AddBone` takes the bind pose in **model space**, not relative to the parent. A game
  that stores parent-relative bones needs them accumulated down the chain first
  (`world[i] = world[parent].ToWorld( local[i] )`). The method's doc comment says "relative to the
  parent bone," but a three-bone chain in the editor on 26.12.15 came out in model space, and several
  official mounts say the same in comments. Two places do take parent-relative transforms: animation
  frames, and `Skeleton.Builder.AddBone` below. Check a chain of your own before trusting either.
- `AddAttachment( name, position, rotation, parentBone )` is relative to its parent bone.
- Blend indices refer to bones in the order they were added.
- Ragdolls add `AddBody` and joints (`AddBallJoint`, `AddHingeJoint`, ...). Hit detection adds
  `AddHitboxSet`. `ResourceFlags.NeverRagdoll` exists for models that must not ragdoll.

## Animations

There are two routes. Choose by how the game stores its animation.

**Embedded in the model.** When each model carries its own sequences, add them to the model. A
`SkinnedModelRenderer` with `UseAnimGraph = false` plays one by name (`renderer.Sequence.Name`):

```csharp
var walk = builder.AddAnimation( "walk", frameRate ).WithLooping();
foreach ( var frame in frames )
	walk.AddFrame( frame );   // List<Transform> or Span<Transform>: one parent-relative transform per bone, in bone order
```

**As shared resources.** When many models share one rig, or you need blending, state machines or NPC
locomotion, register three kinds of resource:

```csharp
context.Add( ResourceType.AnimationSkeleton, "animations/soldier", new SoldierSkeleton() );          // .skel
context.Add( ResourceType.AnimationClip, "animations/soldier/walk", new SoldierClip( "walk" ) );     // .anim
context.Add( ResourceType.AnimationGraph, "animations/soldier/locomotion", new SoldierGraph() );     // .ag
```

```csharp
// using Sandbox.Animation;
protected override object Load()   // skeleton
{
	var builder = Skeleton.Builder;
	foreach ( var bone in bones )
		builder.AddBone( bone.Name, bone.LocalTransform, bone.ParentName );   // parent-relative here
	return builder.Create( Path );
}

protected override object Load()   // clip
{
	var skeleton = Skeleton.Load( $"mount://{Host.Ident}/animations/soldier.skel" );
	if ( !skeleton.IsValid() ) return null;

	var builder = Clip.Builder;
	builder.Skeleton = skeleton;
	builder.FrameRate = frameRate;
	foreach ( var frame in frames )
		builder.AddFrame( frame );   // Transform[], in the skeleton's bone order
	return builder.Create( Path );
}

protected override object Load()   // graph
{
	var builder = new GraphBuilder().WithSkeleton( Skeleton.Load( $"mount://{Host.Ident}/animations/soldier.skel" ) );
	var walk = builder.Clip( Clip.Load( $"mount://{Host.Ident}/animations/soldier/walk.anim" ), new() { Looping = true } );
	return builder.Create( walk, Path );
}
```

- The bone names and order of the skeleton, the model and every clip have to agree. Keep the rig in
  one place and build all three from it. Map a clip's tracks to `skeleton.Bones` by name rather than
  trusting the file's order.
- A graph is what a `SkinnedModelRenderer` plays when `UseAnimGraph` is true
  (`renderer.Animation.Graph = Graph.Load( path )`). `GraphBuilder` also has parameters, blend spaces,
  selectors, state machines, layers and IK. Fetch the docs for it rather than guessing: topics
  "runtime graph builder" and "skeletons and clips" under Animation.
- `Graph.Create` asserts it is on the main thread.
- Animation only advances in play mode. In the editing scene a skinned model stays in its bind pose,
  so a still screenshot there says nothing about whether the animation works.
  [testing.md](testing.md) has the check.

## Audio

```csharp
protected override object Load() => SoundFile.FromWav( Path, Host.Files.ReadAllBytes( file ).ToArray() );
```

`SoundFile.FromOgg`, `FromMp3` and `FromPcm` cover the other cases. `FromPcm` takes raw samples with a
`SoundFile.PcmOptions` (rate, bits, channels) for formats you decode yourself. Check the signatures in
the installed API docs.

Components and `Sound.Play` take a **sound event**, not a sound file. Register one beside each sound
that gameplay will use:

```csharp
context.Add( ResourceType.Sound, "sounds/door_open.wav", new WavLoader( file ) );
context.Add( ResourceType.GameResource, "sounds/door_open.sound", new DoorSoundEvent() );

protected override object Load()
{
	var file = SoundFile.Load( $"mount://{Host.Ident}/sounds/door_open.wav.vsnd" );
	return file is null ? null : new SoundEvent { Sounds = [file], Volume = 0.8f };
}
```

A sound event can hold several files and choose between them, and carries volume, pitch and distance
settings. Looping is decided when the sound file is created (`SoundFile.PcmOptions` and
`SoundFile.LoadOptions` both carry loop settings). Docs topic: sound, audio.

## Levels

Derive from `SceneLoader<T>` and create GameObjects. Whatever exists when `BuildScene` returns becomes
the scene file:

```csharp
public sealed class MapLoader( string file ) : SceneLoader<GameMount>
{
	public override string Title => "Hangar";   // optional display name

	protected override void BuildScene()
	{
		var world = new GameObject( true, "World" );
		world.Tags.Add( "world" );
		var model = Model.Load( $"mount://{Host.Ident}/{file}.vmdl" );
		world.AddComponent<ModelRenderer>().Model = model;

		var collider = world.AddComponent<ModelCollider>();
		collider.Model = model;
		collider.Static = true;

		var sun = new GameObject( true, "Sun" );
		sun.WorldRotation = new Angles( 50, 30, 0 );
		sun.AddComponent<DirectionalLight>();

		var spawn = new GameObject( true, "Spawn" );
		spawn.AddComponent<SpawnPoint>();
	}
}
```

- `Load` is sealed on `SceneLoader<T>`. Use `BuildScene`, `OnSceneUnloaded` and `OnShutdown`.
- Add at least one `SpawnPoint`. Players need it, and so does the thumbnail generator. An object
  tagged `map_preview` chooses the thumbnail's viewpoint.
- Register the map's geometry as its own `Model` resource, usually `DeveloperOnly`, and reference it
  from the scene. A large map built inline is rebuilt on every load.
- A level is more than geometry. Work through what the game's maps contain: lights, sky, fog,
  water, props, doors and movers, triggers, ambient sound, spawn points for the game's NPCs and
  items. Place the game's entities by cloning the prefabs you registered for them.
- NPCs that navigate need a NavMesh in the scene. Docs topic: navigation.

## Prefabs

Characters, weapons, items, props with behavior and effects are all prefabs:

```csharp
public sealed class CratePrefab : ResourceLoader<GameMount>
{
	PrefabFile prefab;

	protected override object Load()
	{
		var modelPath = $"mount://{Host.Ident}/models/crate.mdl.vmdl";
		var builder = new PrefabBuilder().WithName( Path )
			.WithMetadata( "Title", "Crate" )
			.WithMetadata( "Group", Host.Title )
			.WithMetadata( "PreviewModel", modelPath );

		using ( builder.Scope() )
		{
			Game.ActiveScene.Enabled = false;   // nothing ticks or fires while the prefab is assembled
			var go = new GameObject( true, "Crate" );
			var model = Model.Load( modelPath );
			go.AddComponent<ModelRenderer>().Model = model;
			go.AddComponent<ModelCollider>().Model = model;
			go.AddComponent<Rigidbody>();
		}

		return prefab = builder.Create();   // after the scope has closed
	}

	protected override void Shutdown() => PrefabBuilder.Destroy( prefab );
}
```

- One root GameObject per prefab. Call `Create()` after the scope is disposed. The root takes its
  name from the file name in the path.
- Disable the scope's scene first, as every official prefab loader does ("Keep gameplay callbacks
  dormant while assembling the prefab"). Clones of the prefab are enabled and run as usual. The
  shorter snippets below leave this line out for space. Keep it in real code.
- Metadata the official mounts set: `Title`, `Group` (the game's title, so spawn menus group by
  game), `PreviewModel` (a model path used for the icon), and sometimes `PreviewSequence` and
  `Description`. Read it back with `prefab.GetMetadata( "Title" )`.
- Game code spawns a prefab with `GameObject.Clone( PrefabFile.Load( path ), transform )`, on the
  host in a networked game, followed by `NetworkSpawn()`. Set `NetworkMode = NetworkMode.Object` on
  roots that should replicate.
- Register a prefab only when the install has the assets it needs. A prefab whose model is missing
  should not appear at all.
- Components you write for prefabs live in the mount project and exist only while the mount is
  mounted.

## Characters

A character is a prefab at `entities/npcs/<name>.prefab` whose root is tagged `npc`:

```csharp
// using Sandbox.Animation; using Sandbox.Npcs;
public sealed class Grunt : BaseNpc { }

using ( builder.Scope() )
{
	var go = new GameObject( true, "Grunt" ) { NetworkMode = NetworkMode.Object };
	go.Tags.Add( "npc" );

	var visual = new GameObject( go, true, "Model" );
	var renderer = visual.AddComponent<SkinnedModelRenderer>();
	renderer.Model = model;
	renderer.UseAnimGraph = true;
	renderer.Animation.Graph = Graph.Load( $"mount://{Host.Ident}/animations/grunt/locomotion.ag" );

	var capsule = go.AddComponent<CapsuleCollider>();
	capsule.Radius = 16;
	capsule.Start = Vector3.Up * 16;
	capsule.End = Vector3.Up * 56;

	var npc = go.AddComponent<Grunt>();
	npc.DisplayName = "Grunt";
	npc.Renderer = renderer;
}
```

That is the skeleton of one. A character that moves, sees and fights also needs the engine's NPC
layers (`NavMeshAgent`, `NavigationLayer`, `SensesLayer`, `AnimationLayer`), a `Rigidbody`, health, a
faction, and a graph whose parameters the layers drive. Don't work those out from memory:

- Fetch the docs: "NPCs & Weapons" under Game Mounts, and NPCs (behavior, movement, senses, combat)
  under Gameplay.
- Read a working one. `IdTech3/Code/WolfET/SoldierPrefab.cs` with `Soldier.cs` is the most compact,
  and `Quake/Code/Prefabs/MonsterPrefab.cs` shows one base prefab shared by many characters.

Player models and other characters that are only looked at are plain skinned `Model` resources.

## Weapons

A weapon is a prefab at `entities/weapons/<name>.prefab` whose root is tagged `weapon`, built on the
engine's `BaseCombatWeapon`:

```csharp
public sealed class Pistol : BaseCombatWeapon { }

using ( builder.Scope() )
{
	var go = new GameObject( true, "Pistol" ) { NetworkMode = NetworkMode.Object };
	go.Tags.Add( "weapon" );

	var world = new GameObject( go, true, "WorldModel" );
	world.AddComponent<ModelRenderer>().Model = Model.Load( modelPath );

	var weapon = go.AddComponent<Pistol>();
	weapon.DisplayName = "Pistol";
	weapon.PrimaryDelay = 0.2f;
}
```

View models, world models, ammo, firing, reloading, tracers, muzzle effects and NPC use are all
configured on the weapon component and its children. Fetch the docs (Weapons, Weapon Models and
Inventory under Gameplay) and read `NaturalSelection2/Code/Weapons/WeaponPrefab.cs` or the weapon
prefabs under `SourceEngine/Code/Gameplay/`. Items and pickups follow the same pattern at
`entities/items/`.

## VFX

An effect is a prefab that game code clones where it wants the effect. Flag its loader
`ResourceFlags.Effect` so tools know it is not solid:

```csharp
context.Add( ResourceType.PrefabFile, "particles/sparks", new SparksPrefab { Flags = ResourceFlags.Effect } );

using ( builder.Scope() )
{
	var go = new GameObject( true, "Sparks" );

	var effect = go.AddComponent<ParticleEffect>();
	effect.MaxParticles = 64;
	effect.Lifetime = new ParticleFloat( 0.3f, 0.8f );
	effect.Force = true;
	effect.ForceDirection = Vector3.Down;
	effect.ForceScale = 400;

	var emitter = go.AddComponent<ParticleSphereEmitter>();
	emitter.Radius = 4;
	emitter.Velocity = 200;
	emitter.Burst = 32;
	emitter.Loop = false;
	emitter.DestroyOnEnd = true;

	var renderer = go.AddComponent<ParticleSpriteRenderer>();
	renderer.Sprite = Sprite.FromTexture( Texture.Load( $"mount://{Host.Ident}/sprites/spark.png.vtex" ) );
	renderer.Additive = true;

	go.AddComponent<TemporaryEffect>();   // removes the object when the particles have finished
}
```

- A game's particle systems rarely map one to one. Translate each into `ParticleEffect` settings plus
  emitters (`ParticleSphereEmitter`, `ParticleBoxEmitter`, `ParticleConeEmitter`, `ParticleRingEmitter`,
  `ParticleModelEmitter`) and renderers (`ParticleSpriteRenderer`, `ParticleModelRenderer`,
  `ParticleTrailRenderer`, `ParticleLightRenderer`), and say what was approximated.
- Other effect building blocks: `SpriteRenderer` for sprites and flipbooks, `DecalRenderer` and
  `DecalDefinition` for decals and impact marks, `BeamEffect` and `TrailRenderer` for beams and
  trails, lights for flashes.
- Docs topics: effects, particle effect, emitters, decals, beams, temporary effect.
- Examples: `UnrealEngine2/Code/Base/Prefabs/ParticleEmitterPrefab.cs` converts a game's emitters,
  `SourceEngine2/Code/Base/Loaders/ParticleLoader.cs` registers one prefab per particle file, and
  `GoldSrc/Code/HalfLife/Effects/` builds effects in code.

## Other game resources

Register with `ResourceType.GameResource` and a path that carries its own extension:

```csharp
context.Add( ResourceType.GameResource, "surfaces/metal.surface", new MetalSurface() );

public sealed class MetalSurface : ResourceLoader<GameMount>
{
	protected override object Load() => new Surface { Friction = 0.8f, Elasticity = 0.2f, Density = 2700f };
}
```

- Loaded by path with `GameResource.Load<Surface>( path )`. A missing one comes back null.
- These load on the main thread and are registered in the resource library by the engine. Return a
  new instance and let the engine own it.
- The official mounts provide surfaces (footsteps, impacts), sound events, decal definitions,
  soundscapes and ammo types this way.
