using System;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class VxAceArchive : IDirectory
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

	public VxAceArchive(IFile file)
	{
		File = file;
	}

	public IDirectory GetDirectory(string path)
	{
		throw new NotImplementedException();
	}

	public IFile GetFile(string path)
	{
		using (Stream stream = File.OpenRead())
		{
			using BinaryReader binaryReader = new BinaryReader(stream);
			stream.Position += 8L;
			Key = binaryReader.ReadInt32();
			Key *= 9;
			Key += 3;
			while (stream.Position < stream.Length)
			{
				int num = XorInt(binaryReader.ReadInt32());
				if (num == 0)
				{
					return null;
				}
				int count = XorInt(binaryReader.ReadInt32());
				int localKey = XorInt(binaryReader.ReadInt32());
				if (string.Equals(ReadName(binaryReader), path, StringComparison.OrdinalIgnoreCase))
				{
					stream.Position = num;
					byte[] array = binaryReader.ReadBytes(count);
					CryptoUtil.XorBytes(array, localKey);
					return new ArchiveFile(array);
				}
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
		byte[] bytes2 = BitConverter.GetBytes(Key);
		for (int i = 0; i < bytes.Length; i++)
		{
			bytes[i] ^= bytes2[i % 4];
		}
	}

	private int XorInt(int value)
	{
		return value ^ Key;
	}
}
