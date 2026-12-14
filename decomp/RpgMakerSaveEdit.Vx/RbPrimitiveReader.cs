using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class RbPrimitiveReader
{
	public bool AtEof => Stream.Position == Stream.Length;

	public long Position => Stream.Position;

	private Stream Stream { get; }

	public RbPrimitiveReader(Stream stream)
	{
		Stream = stream;
	}

	public int ReadInteger()
	{
		sbyte b = (sbyte)ReadByte();
		if (b == 0)
		{
			return 0;
		}
		if (b > 4)
		{
			return b - 5;
		}
		if (b < -4)
		{
			return b + 5;
		}
		int num = ((b > 0) ? b : (-b));
		int num2 = ((b <= 0) ? (-1 << 8 * num) : 0);
		for (int i = 0; i < num; i++)
		{
			num2 |= ReadByte() << 8 * i;
		}
		return num2;
	}

	public byte ReadByte()
	{
		byte[] array = new byte[1];
		if (Stream.Read(array, 0, 1) == 0)
		{
			throw new EndOfStreamException("Unexpected end of stream.");
		}
		return array[0];
	}

	public byte[] ReadBytes(int count)
	{
		return Stream.ReadBytes(count);
	}

	public void Skip(int count)
	{
		Stream.Position += count;
	}
}
