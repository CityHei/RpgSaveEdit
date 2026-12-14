using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RpgMakerSaveEdit.FileSystem;

[ExcludeFromCodeCoverage]
public class FileAdapter : FileSystemItemAdapter, IFile
{
	public string Extension => System.IO.Path.GetExtension(base.Path);

	public FileAdapter(string path)
		: base(path)
	{
	}

	public Stream OpenRead()
	{
		return File.OpenRead(base.Path);
	}

	public Stream OpenReadWrite()
	{
		return File.Open(base.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
	}

	public string[] ReadAllLines()
	{
		return File.ReadAllLines(base.Path, Encoding.Utf8);
	}
}
