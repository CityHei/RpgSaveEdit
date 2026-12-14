using System;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

/// <summary>
/// Reads Ruby Marshal primitives. The whole source stream is buffered once:
/// the old implementation allocated a byte[1] for every single byte read,
/// which dominated load time on multi-megabyte RGSS saves.
/// </summary>
public class RbPrimitiveReader
{
	private readonly byte[] _buffer;

	private readonly long _origin;

	private int _cursor;

	public bool AtEof => _cursor >= _buffer.Length;

	public long Position => _origin + _cursor;

	public RbPrimitiveReader(Stream stream)
	{
		_origin = stream.Position;
		using (MemoryStream memory = new MemoryStream())
		{
			stream.CopyTo(memory);
			_buffer = memory.ToArray();
		}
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
		if (_cursor >= _buffer.Length)
		{
			throw new EndOfStreamException("Unexpected end of stream.");
		}
		return _buffer[_cursor++];
	}

	public byte[] ReadBytes(int count)
	{
		if (count <= 0)
		{
			return new byte[0];
		}
		if (_cursor + count > _buffer.Length)
		{
			throw new EndOfStreamException("Unexpected end of stream.");
		}
		byte[] result = new byte[count];
		Buffer.BlockCopy(_buffer, _cursor, result, 0, count);
		_cursor += count;
		return result;
	}

	public void Skip(int count)
	{
		if (_cursor + count > _buffer.Length)
		{
			throw new EndOfStreamException("Unexpected end of stream.");
		}
		_cursor += count;
	}
}
