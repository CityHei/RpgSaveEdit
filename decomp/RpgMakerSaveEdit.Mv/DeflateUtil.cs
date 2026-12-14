using System;
using System.IO;
using System.IO.Compression;

namespace RpgMakerSaveEdit.Mv;

internal static class DeflateUtil
{
	public static string DecompressDeflated(string data)
	{
		using MemoryStream stream = new MemoryStream(Convert.FromBase64String(data));
		using DeflateStream stream2 = new DeflateStream(stream, CompressionMode.Decompress);
		using StreamReader streamReader = new StreamReader(stream2, Encoding.Utf8);
		return streamReader.ReadToEnd();
	}
}
