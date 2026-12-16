// MESA mount smoke test: a run_csharp method body for the s&box editor.
//
// 1. Copy this file somewhere writable (the session exchange directory is ideal).
// 2. Set Ident below to the mount's Ident (BaseGameMount.Ident, not the project ident).
// 3. Run it:  sbox-cli --call run_csharp '{"path":"<absolute path to the copy>"}'
//
// It re-indexes the mount, counts what it registered and loads a spread of resources of
// every type by their mount:// path, the way game code would. Read the JSON it returns,
// then read_console for the warnings behind each failure.

const string Ident = "__IDENT__";
const int PerType = 12;      // resources loaded per type, spread evenly through the list
const int HeavyPerType = 2;  // the same, for scenes and prefabs (these can take seconds each)
const bool Refresh = true;   // unmount, re-run Initialize and Mount first, so edits are picked up

var mount = Sandbox.Mounting.Directory.Get( Ident );
if ( mount is null )
{
	return new
	{
		Ok = false,
		Problem = $"No mount with ident '{Ident}' is registered. Did the project compile, and is Ident the mount's ident?",
		Registered = Sandbox.Mounting.Directory.GetAll().Select( x => x.Ident ).OrderBy( x => x ).ToArray()
	};
}

if ( Refresh )
	await Editor.EditorUtility.Mounting.Refresh( Ident );

if ( !mount.IsInstalled )
{
	return new
	{
		Ok = false,
		Problem = "IsInstalled is false: Initialize didn't find the game. Is it installed through Steam on this machine, and is the app id right?",
		mount.Ident, mount.Title, mount.SteamAppId
	};
}

var mounted = await Sandbox.Mounting.Directory.Mount( Ident );
if ( mounted is null || !mount.IsIndexed )
{
	return new
	{
		Ok = false,
		Problem = "Indexing failed: Mount threw, or returned without setting IsMounted = true. The console has the warning.",
		mount.Ident, mount.IsMounted, mount.IsIndexed
	};
}

var all = mount.Resources.OrderBy( x => x.Path, StringComparer.OrdinalIgnoreCase ).ToArray();
var counts = all.GroupBy( x => x.Type ).OrderBy( x => x.Key.ToString() ).ToDictionary( x => x.Key.ToString(), x => x.Count() );
var failures = new List<object>();
var timings = new List<(string Path, double Ms)>();
int loaded = 0;

foreach ( var group in all.GroupBy( x => x.Type ) )
{
	var list = group.ToArray();
	bool heavy = group.Key is Sandbox.Mounting.ResourceType.Scene or Sandbox.Mounting.ResourceType.PrefabFile;
	int take = Math.Min( list.Length, heavy ? HeavyPerType : PerType );

	for ( int i = 0; i < take; i++ )
	{
		cancellationToken.ThrowIfCancellationRequested();

		var loader = list[(int)((long)i * list.Length / take)];
		var path = loader.Path;
		var timer = System.Diagnostics.Stopwatch.StartNew();
		string problem = null;

		try
		{
			switch ( loader.Type )
			{
				case Sandbox.Mounting.ResourceType.Texture:
					var texture = await Texture.LoadAsync( path );
					if ( texture is null ) problem = "loaded as null";
					else if ( texture.IsError ) problem = "loaded as the error texture";
					else if ( texture.Width <= 0 || texture.Height <= 0 ) problem = $"size {texture.Width}x{texture.Height}";
					break;

				case Sandbox.Mounting.ResourceType.Model:
					var model = await Model.LoadAsync( path );
					if ( model is null ) problem = "loaded as null";
					else if ( model.IsError ) problem = "loaded as the error model";
					else if ( model.MeshCount == 0 ) problem = "no meshes (fine only for a collision-only model)";
					else if ( model.Bounds.Size.Length <= 0 ) problem = "empty bounds, set Mesh.Bounds";
					break;

				case Sandbox.Mounting.ResourceType.Material:
					var material = await Material.LoadAsync( path );
					if ( material is null ) problem = "loaded as null";
					break;

				case Sandbox.Mounting.ResourceType.Sound:
					var sound = SoundFile.Load( path );
					if ( sound is null ) problem = "loaded as null";
					else if ( !sound.IsValid ) problem = "invalid sound";
					break;

				case Sandbox.Mounting.ResourceType.PrefabFile:
					if ( PrefabFile.Load( path ) is null ) problem = "loaded as null";
					break;

				case Sandbox.Mounting.ResourceType.Scene:
					if ( await ResourceLibrary.LoadAsync<SceneFile>( path ) is null ) problem = "loaded as null";
					break;

				case Sandbox.Mounting.ResourceType.AnimationSkeleton:
					var skeleton = Sandbox.Animation.Skeleton.Load( path );
					if ( skeleton is null || skeleton.IsError ) problem = "loaded as null or error";
					else if ( skeleton.BoneCount == 0 ) problem = "no bones";
					break;

				case Sandbox.Mounting.ResourceType.AnimationClip:
					var clip = Sandbox.Animation.Clip.Load( path );
					if ( clip is null || clip.IsError ) problem = "loaded as null or error";
					else if ( clip.FrameCount == 0 ) problem = "no frames";
					else if ( !clip.IsBound ) problem = "its skeleton didn't load";
					break;

				case Sandbox.Mounting.ResourceType.AnimationGraph:
					var graph = Sandbox.Animation.Graph.Load( path );
					if ( graph is null || graph.IsError ) problem = "loaded as null or error";
					break;

				case Sandbox.Mounting.ResourceType.GameResource:
					if ( GameResource.Load<GameResource>( path ) is null ) problem = "loaded as null";
					break;

				default:
					if ( await loader.GetOrCreate() is null ) problem = "loader returned null";
					break;
			}
		}
		catch ( Exception e )
		{
			problem = $"{e.GetType().Name}: {e.Message}";
		}

		timer.Stop();
		loaded++;
		timings.Add( (path, timer.Elapsed.TotalMilliseconds) );
		if ( problem is not null ) failures.Add( new { Path = path, Type = loader.Type.ToString(), Problem = problem } );

		await Task.Yield();
	}
}

return new
{
	Ok = failures.Count == 0,
	mount.Ident,
	mount.Title,
	Registered = all.Length,
	ByType = counts,
	Loaded = loaded,
	Failed = failures.Count,
	Failures = failures.Take( 40 ).ToArray(),
	Slowest = timings.OrderByDescending( x => x.Ms ).Take( 5 ).Select( x => new { x.Path, Ms = Math.Round( x.Ms, 1 ) } ).ToArray(),
	Samples = all.GroupBy( x => x.Type ).ToDictionary( x => x.Key.ToString(), x => x.First().Path ),
	Flagged = all.Where( x => x.Flags != 0 ).GroupBy( x => x.Flags.ToString() ).ToDictionary( x => x.Key, x => x.Count() ),
	Note = all.Length == 0
		? "Mount indexed but registered nothing: check the folder, pattern and extensions Mount enumerates."
		: "Only a sample was loaded. Raise PerType to cover more. Loading proves nothing about looks, motion or sound: view a model and a map, and test animation in play mode."
};
