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

	/// <summary>
	/// Swaps the file's contents in one step: the bytes are staged in a sibling temporary file and
	/// only then replace the real one, so an interrupted write can never leave a half-written save.
	/// When <paramref name="takeBackup"/> is set the previous contents are kept beside the file as
	/// <c>name.ext.bak</c> (an extension the game itself never lists). Returns the backup path, or
	/// null when no backup was taken.
	/// </summary>
	string ReplaceContents(byte[] data, bool takeBackup);
}
