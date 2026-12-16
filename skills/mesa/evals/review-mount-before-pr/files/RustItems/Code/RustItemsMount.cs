namespace RustItems;

public class RustItemsMount : BaseGameMount
{
	public override string Ident => "rustitems";
	public override string Title => "Rust Items";

	internal BaseFileSystem Files;

	// Everything we have read, so loaders never touch the disk twice.
	internal static Dictionary<string, byte[]> Cache = new Dictionary<string, byte[]>();

	protected override void Initialize( InitializeContext context )
	{
		Files = context.GetFileSystem( 252490 );
		IsInstalled = true;
	}

	protected override Task Mount( MountContext context )
	{
		foreach ( var file in Files.FindFile( "Bundles/items", "*", true ) )
		{
			try
			{
				if ( !file.EndsWith( ".png" ) )
					continue;

				var name = "items/" + file.Substring( 0, file.LastIndexOf( '.' ) );

				Cache[name] = Files.ReadAllBytes( "Bundles/items/" + file ).ToArray();

				context.Add( ResourceType.Texture, name, new IconLoader( name ) );
				context.Add( ResourceType.Material, name, new IconMaterialLoader( name ) );
			}
			catch
			{
			}
		}

		IsMounted = true;
		return Task.CompletedTask;
	}
}

public class IconLoader( string name ) : ResourceLoader<RustItemsMount>
{
	protected override object Load()
	{
		var bitmap = Bitmap.CreateFromBytes( RustItemsMount.Cache[name] );
		return bitmap.ToTexture();
	}
}

public class IconMaterialLoader( string name ) : ResourceLoader<RustItemsMount>
{
	protected override object Load()
	{
		var material = Material.Create( Path, "shaders/standard.shader" );
		material.Set( "Color", Texture.Load( "mount://rustitems/" + name + ".vtex" ) );
		return material;
	}
}
