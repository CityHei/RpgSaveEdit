namespace RpgMakerSaveEdit;

public interface IDirectory
{
	string Name { get; }

	IDirectory Directory { get; }

	IFile GetFile(string path);

	IDirectory GetDirectory(string path);
}
