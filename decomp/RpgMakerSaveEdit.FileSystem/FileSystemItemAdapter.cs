using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RpgMakerSaveEdit.FileSystem;

[ExcludeFromCodeCoverage]
public abstract class FileSystemItemAdapter
{
	public string Path { get; }

	public IDirectory Directory => new DirectoryAdapter(System.IO.Path.GetDirectoryName(Path));

	public string Name => System.IO.Path.GetFileName(Path);

	protected FileSystemItemAdapter(string path)
	{
		Path = path;
	}
}
