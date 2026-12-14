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

	public string ReplaceContents(byte[] data, bool takeBackup)
	{
		string path = base.Path;
		string temp = path + ".new";
		string backup = null;
		bool swapped = false;
		try
		{
			File.WriteAllBytes(temp, data);
			if (!File.Exists(path))
			{
				File.Move(temp, path);
				swapped = true;
				return null;
			}
			if (takeBackup)
			{
				backup = path + ".bak";
				try
				{
					File.Copy(path, backup, overwrite: true);
				}
				catch (IOException)
				{
					// A backup left behind by an earlier run can be read-only or held by a scanner.
					File.SetAttributes(backup, FileAttributes.Normal);
					File.Copy(path, backup, overwrite: true);
				}
			}
			// Same-volume replace: until this line returns, the save on disk is still the old one.
			File.Replace(temp, path, null, ignoreMetadataErrors: true);
			swapped = true;
			return backup;
		}
		finally
		{
			if (!swapped)
			{
				// The real file was never modified, so do not leave a confusing .new beside it.
				try
				{
					File.Delete(temp);
				}
				catch (IOException)
				{
					// Cleanup only: the write already failed for a reason the user is being told about.
				}
			}
		}
	}
}
