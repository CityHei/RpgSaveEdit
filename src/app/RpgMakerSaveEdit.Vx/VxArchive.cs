using System;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class VxArchive : IDirectory
{
	public string Name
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

	public IFile File { get; }

	private int Key { get; set; }

	public VxArchive(IFile file)
	{
		File = file;
	}

	public IDirectory GetDirectory(string path)
	{
		throw new NotImplementedException();
	}

	public IFile GetFile(string path)
	{
		Key = -559035650;
		using (Stream stream = File.OpenRead())
		{
			using BinaryReader binaryReader = new BinaryReader(stream);
			stream.Position += 8L;
			while (stream.Position < stream.Length)
			{
				string a = ReadName(binaryReader);
				int num = XorInt(binaryReader.ReadInt32());
				int key = Key;
				if (string.Equals(a, path, StringComparison.OrdinalIgnoreCase))
				{
					byte[] array = binaryReader.ReadBytes(num);
					CryptoUtil.XorBytes(array, key);
					return new ArchiveFile(array);
				}
				stream.Position += num;
			}
		}
		return null;
	}

	private string ReadName(BinaryReader binaryReader)
	{
		int count = XorInt(binaryReader.ReadInt32());
		byte[] bytes = binaryReader.ReadBytes(count);
		XorString(bytes);
		return Encoding.Utf8.GetString(bytes);
	}

	private void XorString(byte[] bytes)
	{
		for (int i = 0; i < bytes.Length; i++)
		{
			bytes[i] ^= (byte)Key;
			Key *= 7;
			Key += 3;
		}
	}

	private int XorInt(int value)
	{
		int result = value ^ Key;
		Key *= 7;
		Key += 3;
		return result;
	}
}
