using System.IO;

namespace RpgMakerSaveEdit;

internal static class StreamExtensions
{
	public static byte[] ReadBytes(this Stream stream, int count)
	{
		byte[] array = new byte[count];
		int num;
		for (int i = 0; i < count; i += num)
		{
			num = stream.Read(array, i, count - i);
			if (num == 0)
			{
				throw new EndOfStreamException("Unexpected end of stream.");
			}
		}
		return array;
	}
}
