using System.IO;
using System.Threading.Tasks;
using Sandbox;
using Sandbox.Mounting;

/// <summary>
/// Registers Rust's loose item icons (Bundles/items) as textures.
/// </summary>
public class RustIconsMount : BaseGameMount
{
	/// <summary>
	/// Unique identifier used in mount paths.
	/// </summary>
	public override string Ident => "rusticons";

	/// <summary>
	/// Display name shown in the editor.
	/// </summary>
	public override string Title => "Rust Item Icons";

	/// <summary>
	/// Absolute path to the game's install folder.
	/// </summary>
	public string InstallDirectory { get; private set; }

	protected override void Initialize( InitializeContext context )
	{
		// Check if the game is installed via Steam
		if ( !context.IsAppInstalled( 252490 ) )
		{
			return;
		}

		InstallDirectory = context.GetAppDirectory( 252490 );
		IsInstalled = Directory.Exists( InstallDirectory );
	}

	protected override Task Mount( MountContext context )
	{
		var items = Path.Combine( InstallDirectory, "Bundles", "items" );

		// Scan game files and register each icon
		foreach ( var fullPath in Directory.EnumerateFiles( items, "*.*", SearchOption.AllDirectories ) )
		{
			var extension = Path.GetExtension( fullPath ).ToLower();
			if ( extension != "png" && extension != "jpg" )
				continue;

			var path = Path.GetRelativePath( InstallDirectory, fullPath ).Replace( '\\', '/' );
			context.Add( ResourceType.Texture, path, new IconLoader( path ) );
		}

		return Task.CompletedTask;
	}
}

/// <summary>
/// Reads one icon from the mounted game and turns it into a texture.
/// </summary>
public class IconLoader : ResourceLoader<RustIconsMount>
{
	private readonly string filePath;

	/// <summary>
	/// Stores a file path relative to the game's install directory.
	/// </summary>
	public IconLoader( string path )
	{
		filePath = path;
	}

	protected override object Load()
	{
		var fullPath = System.IO.Path.Combine( Host.InstallDirectory, filePath );
		var data = System.IO.File.ReadAllBytes( fullPath );

		using var bitmap = Bitmap.CreateFromBytes( data );
		return bitmap.ToTexture();
	}
}
