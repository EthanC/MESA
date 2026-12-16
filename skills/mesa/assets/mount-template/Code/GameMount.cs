namespace MyGame;

/// <summary>
/// Mounts My Game. One class per game; games that share an engine can share an abstract base.
/// </summary>
public sealed class GameMount : BaseGameMount
{
	/// <summary>The game's Steam app id.</summary>
	const long AppId = 0;

	/// <summary>Lowercase and unique among all mounts. Resources live at mount://mygame/...</summary>
	public override string Ident => "mygame";

	public override string Title => "My Game";

	public override long? SteamAppId => AppId;

	/// <summary>
	/// Read-only and rooted at the game's install folder. Null until Initialize finds the game.
	/// Paths are relative with forward slashes; mount code never sees a real disk path.
	/// </summary>
	internal BaseFileSystem Files { get; private set; }

	/// <summary>
	/// Runs at startup on a worker thread, alongside every other mount. Only detect the game here.
	/// </summary>
	protected override void Initialize( InitializeContext context )
	{
		if ( !context.IsAppInstalled( AppId ) ) return;

		Files = context.GetFileSystem( AppId );
		IsInstalled = Files is not null;
	}

	/// <summary>
	/// Runs when the mount is first used, possibly on a worker thread. Register every resource
	/// cheaply (no decoding), open any archives you need to keep, then report success.
	/// </summary>
	protected override Task Mount( MountContext context )
	{
		if ( Files is null ) return Task.CompletedTask;

		// Narrow the folder and pattern to what the game actually ships.
		foreach ( var path in Files.FindFile( "", "*", true ) )
		{
			switch ( Path.GetExtension( path ).ToLowerInvariant() )
			{
				case ".png":
				case ".jpg":
				case ".tga":
					context.Add( ResourceType.Texture, path, new ImageLoader( path ) );
					break;
				case ".wav":
					context.Add( ResourceType.Sound, path, new WavLoader( path ) );
					break;
			}
		}

		// Without this the engine logs "Couldn't index mount" and the mount is marked failed.
		IsMounted = true;
		return Task.CompletedTask;
	}

	/// <summary>
	/// Release whatever Mount acquired: archives, caches, lookup tables. Keep Files: disabling and
	/// re-enabling the mount runs Shutdown and then Mount again, without Initialize.
	/// </summary>
	protected override void Shutdown()
	{
	}
}

/// <summary>
/// A loose image file as a texture. Load runs lazily, the first time the resource is used.
/// </summary>
public sealed class ImageLoader( string file ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		using var bitmap = Bitmap.CreateFromBytes( Host.Files.ReadAllBytes( file ).ToArray() )
			?? throw new InvalidDataException( $"Couldn't decode image {file}" );

		// Named after the mount path, so that a scene, prefab or material that refers to this texture
		// saves the path. An unnamed texture (bitmap.ToTexture()) saves as null.
		return Texture.Create( bitmap.Width, bitmap.Height, ImageFormat.RGBA8888 )
			.WithName( Path )
			.WithData( bitmap.GetPixels32() )
			.WithMips()
			.WithStaticUsage()
			.Finish();
	}
}

/// <summary>
/// A loose WAV file as a sound.
/// </summary>
public sealed class WavLoader( string file ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		return SoundFile.FromWav( Path, Host.Files.ReadAllBytes( file ).ToArray() );
	}
}
