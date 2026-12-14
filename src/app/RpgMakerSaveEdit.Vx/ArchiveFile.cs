using System;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class ArchiveFile : IFile
{
	public byte[] Contents { get; }

	public string Name
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public string Extension
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public IDirectory Directory
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public ArchiveFile(byte[] contents)
	{
		Contents = contents;
	}

	public Stream OpenRead()
	{
		return new MemoryStream(Contents, writable: false);
	}

	public Stream OpenReadWrite()
	{
		throw new NotSupportedException();
	}

	public string[] ReadAllLines()
	{
		throw new NotImplementedException();
	}

	public string ReplaceContents(byte[] data, bool takeBackup)
	{
		// Archive entries are game data read out of the archive; saves always go to a real file.
		throw new NotSupportedException();
	}
}
