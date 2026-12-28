using System;
using System.IO;
using System.IO.Compression;

namespace RpgMakerSaveEdit.Mv;

public class MzSavedGame : JsonSavedGame
{
	private bool _tagged;

	public MzSavedGame(IFile file, MvGraph graph, MvSystem system)
		: base(file, graph, system)
	{
	}

	public static MzSavedGame Create(IFile file)
	{
		using (Stream stream = file.OpenReadWrite())
		{
			MvSystem system = new MvSystem(GetGameDirectory(file.Directory));
			object root = ReadSaveFile(stream, out bool tagged);
			MvGraph graph = new MvGraph(root, system.ResolveText);
			MzSavedGame game = new MzSavedGame(file, graph, system);
			game._tagged = tagged;
			return game;
		}
		static IDirectory GetGameDirectory(IDirectory current)
		{
			if ("save".Equals(current.Name, StringComparison.OrdinalIgnoreCase))
			{
				return GetGameDirectory(current.Directory);
			}
			return current.GetDirectory("www") ?? current;
		}
	}

	public override void Save()
	{
		// Built in memory first: nothing touches the save until the whole payload is valid.
		using MemoryStream buffer = new MemoryStream();
		object root = _tagged ? CircularJson.Encode(base.Graph.Root) : base.Graph.Root;
		Write(buffer, root);
		WriteContents(buffer.ToArray());
	}

	private static object ReadSaveFile(Stream stream, out bool tagged)
	{
		int header = stream.ReadByte();
		stream.Position = 0L;
		using (MzDecoderStream input = new MzDecoderStream(stream))
		{
			using Stream stream2 = CreateDeflateStream(input);
			using StreamReader streamReader = new StreamReader(stream2, Encoding.Utf8);
			object root = JsonUtil.DeserializeMutable(streamReader.ReadToEnd());
			tagged = CircularJson.IsTagged(root);
			return tagged ? CircularJson.Decode(root) : root;
		}
		Stream CreateDeflateStream(Stream stream3)
		{
			switch (header)
			{
			case 31:
				return new GZipStream(stream3, CompressionMode.Decompress);
			case 120:
				stream3.ReadByte();
				stream3.ReadByte();
				return new DeflateStream(stream3, CompressionMode.Decompress);
			default:
				throw new Exception("File does not appear to contain zlib-compressed data.");
			}
		}
	}

	private static void Write(Stream file, object graph)
	{
		string s = JsonUtil.Serialize(graph);
		byte[] bytes = Encoding.Utf8.GetBytes(s);
		uint num = Adler32(bytes, 0, bytes.Length);
		byte[] array;
		using (MemoryStream memoryStream = new MemoryStream())
		{
			using (DeflateStream deflateStream = new DeflateStream(memoryStream, CompressionMode.Compress))
			{
				deflateStream.Write(bytes, 0, bytes.Length);
			}
			array = memoryStream.ToArray();
		}
		file.Position = 0L;
		file.SetLength(0L);
		using MzEncoderStream mzEncoderStream = new MzEncoderStream(file);
		mzEncoderStream.WriteByte(120);
		mzEncoderStream.WriteByte(156);
		mzEncoderStream.Write(array, 0, array.Length);
		mzEncoderStream.WriteByte((byte)(num >> 24));
		mzEncoderStream.WriteByte((byte)(num >> 16));
		mzEncoderStream.WriteByte((byte)(num >> 8));
		mzEncoderStream.WriteByte((byte)num);
	}

	private static uint Adler32(byte[] data, int index, int length)
	{
		uint num = 1u;
		uint num2 = 0u;
		int num3 = index + length;
		for (int i = index; i < num3; i++)
		{
			num = (num + data[i]) % 65521;
			num2 = (num2 + num) % 65521;
		}
		return (num2 << 16) + num;
	}
}


