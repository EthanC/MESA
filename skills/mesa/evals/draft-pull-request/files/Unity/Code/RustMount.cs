namespace UnityMount;

/// <summary>
/// Mounts Rust. For now this serves the loose item icons under Bundles/items as textures.
/// </summary>
public sealed class RustMount : BaseGameMount
{
	const long AppId = 252490;

	public override string Ident => "rust";
	public override string Title => "Rust";
	public override long? SteamAppId => AppId;

	internal BaseFileSystem Files { get; private set; }

	protected override void Initialize( InitializeContext context )
	{
		if ( !context.IsAppInstalled( AppId ) ) return;

		Files = context.GetFileSystem( AppId );
		IsInstalled = Files is not null && Files.DirectoryExists( "Bundles/items" );
	}

	protected override Task Mount( MountContext context )
	{
		if ( Files is null ) return Task.CompletedTask;

		var count = 0;
		foreach ( var file in Files.FindFile( "Bundles/items", "*.png", true ) )
		{
			var path = $"Bundles/items/{file}";
			context.Add( ResourceType.Texture, path, new IconLoader( path ) );
			count++;
		}

		IsMounted = count > 0;
		return Task.CompletedTask;
	}

	protected override void Shutdown()
	{
		Files = null;
	}
}

/// <summary>
/// One item icon, decoded the first time it is used.
/// </summary>
public sealed class IconLoader( string file ) : ResourceLoader<RustMount>
{
	protected override object Load()
	{
		using var bitmap = Bitmap.CreateFromBytes( Host.Files.ReadAllBytes( file ).ToArray() )
			?? throw new InvalidDataException( $"{file}: could not decode the image." );

		return bitmap.ToTexture();
	}
}
