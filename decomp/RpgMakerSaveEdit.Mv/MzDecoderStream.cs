using System;
using System.IO;

namespace RpgMakerSaveEdit.Mv;

public class MzDecoderStream : Stream
{
	private readonly byte[] internalBuffer;

	private int bufferStartIndex;

	private int bufferEndIndex;

	public Stream InnerStream { get; }

	public override bool CanRead => true;

	public override bool CanWrite => false;

	public override bool CanSeek => false;

	public override long Length
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override long Position
	{
		get
		{
			throw new NotSupportedException();
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	public MzDecoderStream(Stream innerStream, int bufferSize = 8192)
	{
		InnerStream = innerStream;
		internalBuffer = new byte[bufferSize];
	}

	public override void Flush()
	{
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		byte[] localBuffer = internalBuffer;
		int localStartIndex = bufferStartIndex;
		int localEndIndex = bufferEndIndex;
		int i;
		for (i = 0; i < count; i++)
		{
			if (!TryReadByte(out var b))
			{
				break;
			}
			byte b2;
			if ((b & 0x80) == 0)
			{
				b2 = b;
			}
			else
			{
				if ((b & 0xE0) != 192 || !TryReadByte(out var b3) || (b3 & 0xC0) != 128)
				{
					throw new Exception("Unable to decode data.");
				}
				b2 = (byte)(((b & 3) << 6) | (b3 & 0x3F));
			}
			buffer[offset + i] = b2;
		}
		bufferStartIndex = localStartIndex;
		bufferEndIndex = localEndIndex;
		return i;
		bool TryReadByte(out byte reference)
		{
			if (localStartIndex == localEndIndex)
			{
				localStartIndex = 0;
				localEndIndex = InnerStream.Read(localBuffer, 0, localBuffer.Length);
				if (localEndIndex == 0)
				{
					reference = 0;
					return false;
				}
			}
			reference = localBuffer[localStartIndex++];
			return true;
		}
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		throw new NotSupportedException();
	}

	public override long Seek(long offset, SeekOrigin origin)
	{
		throw new NotSupportedException();
	}

	public override void SetLength(long value)
	{
		throw new NotSupportedException();
	}
}
