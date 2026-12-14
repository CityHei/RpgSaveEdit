using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RpgMakerSaveEdit.FileSystem;

[ExcludeFromCodeCoverage]
public class DirectoryAdapter : FileSystemItemAdapter, IDirectory
{
	public DirectoryAdapter(string path)
		: base(path)
	{
	}

	public IFile GetFile(string path)
	{
		string path2 = System.IO.Path.Combine(base.Path, path);
		if (!File.Exists(path2))
		{
			return null;
		}
		return new FileAdapter(path2);
	}

	public IDirectory GetDirectory(string path)
	{
		string path2 = System.IO.Path.Combine(base.Path, path);
		if (!System.IO.Directory.Exists(path2))
		{
			return null;
		}
		return new DirectoryAdapter(path2);
	}
}
