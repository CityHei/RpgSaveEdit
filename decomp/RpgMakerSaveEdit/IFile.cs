using System.IO;

namespace RpgMakerSaveEdit;

public interface IFile
{
	string Name { get; }

	string Extension { get; }

	IDirectory Directory { get; }

	Stream OpenRead();

	Stream OpenReadWrite();

	string[] ReadAllLines();
}
