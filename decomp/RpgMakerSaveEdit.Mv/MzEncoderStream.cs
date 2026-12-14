using System;
using System.IO;

namespace RpgMakerSaveEdit.Mv;

public class MzEncoderStream : Stream
{
	private readonly byte[] internalBuffer;

	private int bufferedCount;

	public Stream InnerStream { get; }

	public override bool CanWrite => true;

	public override bool CanRead => false;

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

	public MzEncoderStream(Stream stream, int bufferSize = 8192)
	{
		InnerStream = stream;
		internalBuffer = new byte[bufferSize];
	}

	public override void Flush()
	{
		if (bufferedCount > 0)
		{
			InnerStream.Write(internalBuffer, 0, bufferedCount);
			bufferedCount = 0;
		}
	}

	public override void Close()
	{
		Flush();
		base.Close();
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		Stream localStream = InnerStream;
		byte[] localBuffer = internalBuffer;
		int bufferedCount = this.bufferedCount;
		for (int i = 0; i < count; i++)
		{
			byte b = buffer[offset + i];
			if (b < 128)
			{
				WriteByte(b);
				continue;
			}
			WriteByte((byte)(0xC0 | ((b >> 6) & 3)));
			WriteByte((byte)(0x80 | (b & 0x3F)));
		}
		this.bufferedCount = bufferedCount;
		void WriteByte(byte b2)
		{
			localBuffer[bufferedCount++] = b2;
			if (bufferedCount == localBuffer.Length)
			{
				localStream.Write(localBuffer, 0, bufferedCount);
				bufferedCount = 0;
			}
		}
	}

	public override int Read(byte[] buffer, int offset, int count)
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
