using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RpgMakerSaveEdit.Vx;

public class RbWriter
{
	public static byte[] Patch(Stream sourceStream, params IPatchableRbValue[] values)
	{
		sourceStream.Position = 0L;
		using MemoryStream memoryStream = new MemoryStream();
		foreach (IPatchableRbValue item in values.OrderBy((IPatchableRbValue v) => v.StartPosition))
		{
			if (item.StartPosition < sourceStream.Position || item.EndPosition < sourceStream.Position)
			{
				// A bare InvalidOperationException reached the user as "保存失败：" with nothing after it.
				throw new InvalidOperationException("Patch ranges overlap: a value covering " + item.StartPosition +
					"-" + item.EndPosition + " was registered after the stream already passed " + sourceStream.Position +
					" (the same value is probably registered twice).");
			}
			CopyToPosition(sourceStream, item.StartPosition, memoryStream);
			WriteValue(memoryStream, item);
			sourceStream.Position = item.EndPosition;
		}
		CopyToPosition(sourceStream, sourceStream.Length, memoryStream);
		return memoryStream.ToArray();
	}

	private static void WriteValue(Stream targetStream, IPatchableRbValue value)
	{
		if (value is RbInteger rbInteger)
		{
			WriteInt(rbInteger.Value);
		}
		else if (value is RbArray rbArray)
		{
			WriteArray(rbArray.Value);
		}
		else if (value is PatchableItems items)
		{
			WritePatchable(items);
		}
		void WriteArray(object[] values)
		{
			targetStream.WriteByte(91);
			WriteEncodedInteger(values.Length);
			for (int i = 0; i < values.Length; i++)
			{
				bool? flag = (bool?)values[i];
				if (!flag.HasValue)
				{
					targetStream.WriteByte(48);
				}
				else if (flag == true)
				{
					targetStream.WriteByte(84);
				}
				else if (flag == false)
				{
					targetStream.WriteByte(70);
				}
			}
		}
		void WriteEncodedInteger(int integer)
		{
			if (integer == 0)
			{
				targetStream.WriteByte(0);
			}
			else
			{
				int num = integer;
				byte[] array = new byte[5];
				int i;
				for (i = 1; i <= 4; i++)
				{
					array[i] = (byte)(num & 0xFF);
					num >>= 8;
					switch (num)
					{
					case 0:
						array[0] = (byte)i;
						break;
					case -1:
						array[0] = (byte)(-i);
						break;
					default:
						continue;
					}
					break;
				}
				targetStream.Write(array, 0, i + 1);
			}
		}
		void WriteInt(int i)
		{
			targetStream.WriteByte(105);
			WriteEncodedInteger(i);
		}
		void WritePatchable(PatchableItems patchableItems)
		{
			targetStream.WriteByte(123);
			KeyValuePair<int, int>[] array = patchableItems.Items.Export().ToArray();
			WriteEncodedInteger(array.Length);
			KeyValuePair<int, int>[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				KeyValuePair<int, int> keyValuePair = array2[i];
				WriteInt(keyValuePair.Key);
				WriteInt(keyValuePair.Value);
			}
		}
	}

	private static void CopyToPosition(Stream sourceStream, long position, Stream targetStream)
	{
		int num = (int)(position - sourceStream.Position);
		if (num > 0)
		{
			byte[] buffer = sourceStream.ReadBytes(num);
			targetStream.Write(buffer, 0, num);
		}
	}
}
