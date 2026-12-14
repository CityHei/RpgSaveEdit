using System;
using System.Collections.Generic;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class RbReader
{
	public RbPrimitiveReader Reader { get; }

	private List<string> Symbols { get; } = new List<string>();

	public RbReader(Stream stream)
	{
		Reader = new RbPrimitiveReader(stream);
	}

	public object[] ReadFile()
	{
		List<object> list = new List<object>();
		while (!Reader.AtEof)
		{
			list.Add(ReadRoot());
			Symbols.Clear();
		}
		return list.ToArray();
	}

	private object ReadRoot()
	{
		byte[] array = Reader.ReadBytes(2);
		if (array[0] != 4 || array[1] != 8)
		{
			throw new Exception("Unsupported file format.");
		}
		return ReadEntry();
	}

	private object ReadEntry()
	{
		char c = (char)Reader.ReadByte();
		switch (c)
		{
		case 'o':
			return ReadObject();
		case 'C':
		case 'e':
			return ReadExtendedObject();
		case 'u':
			return ReadDumpedObject();
		case 'U':
			return ReadCustomSerializedObject();
		case 'I':
			return ReadIVar();
		case 'c':
		case 'm':
			return ReadClassReference();
		case '[':
			return ReadArray();
		case '{':
			return ReadHash();
		case '}':
			return ReadHashDef();
		case 'S':
			return ReadStruct();
		case ':':
			return ReadSymbol();
		case ';':
			return ReadRecycledSymbol();
		case '"':
			return ReadString();
		case 'i':
			return ReadInteger();
		case 'l':
			return ReadBigNum();
		case 'f':
			return ReadFloat();
		case '@':
			return ReadPointer();
		case 'T':
			return true;
		case 'F':
			return false;
		case '0':
			return null;
		default:
			throw new NotSupportedException($"Can not handle {c} type.");
		}
	}

	private object ReadInteger()
	{
		long startPosition = Reader.Position - 1;
		int value = Reader.ReadInteger();
		long position = Reader.Position;
		return new RbInteger(value, startPosition, position);
	}

	private object ReadBigNum()
	{
		Reader.ReadByte();
		int num = Reader.ReadInteger();
		Reader.Skip(num * 2);
		return null;
	}

	private object ReadFloat()
	{
		int count = Reader.ReadInteger();
		Reader.Skip(count);
		return 0;
	}

	private byte[] ReadString()
	{
		int count = Reader.ReadInteger();
		return Reader.ReadBytes(count);
	}

	private RbObject ReadObject()
	{
		RbObject rbObject = new RbObject(ReadFullSymbol());
		int num = Reader.ReadInteger();
		for (int i = 0; i < num; i++)
		{
			string key = ReadFullSymbol();
			long position = Reader.Position;
			object value = ReadEntry();
			long position2 = Reader.Position;
			rbObject.Add(key, value, new Offset(position, position2));
		}
		return rbObject;
	}

	private object ReadExtendedObject()
	{
		ReadFullSymbol();
		return ReadEntry();
	}

	private object ReadIVar()
	{
		object result = ReadEntry();
		int num = Reader.ReadInteger();
		for (int i = 0; i < num; i++)
		{
			ReadEntry();
			ReadEntry();
		}
		return result;
	}

	private object ReadDumpedObject()
	{
		ReadFullSymbol();
		int count = Reader.ReadInteger();
		Reader.Skip(count);
		return null;
	}

	private object ReadUClass()
	{
		ReadFullSymbol();
		return ReadEntry();
	}

	private object ReadCustomSerializedObject()
	{
		ReadFullSymbol();
		ReadEntry();
		return null;
	}

	private RbArray ReadArray()
	{
		long startPosition = Reader.Position - 1;
		int num = Reader.ReadInteger();
		object[] array = new object[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = ReadEntry();
		}
		long position = Reader.Position;
		return new RbArray(array, startPosition, position);
	}

	private RbHash ReadHash()
	{
		int num = Reader.ReadInteger();
		KeyValuePair<object, object>[] array = new KeyValuePair<object, object>[num];
		for (int i = 0; i < num; i++)
		{
			object key = ReadEntry();
			object value = ReadEntry();
			array[i] = new KeyValuePair<object, object>(key, value);
		}
		return new RbHash(array);
	}

	private RbHash ReadHashDef()
	{
		RbHash result = ReadHash();
		ReadEntry();
		return result;
	}

	private RbObject ReadStruct()
	{
		RbObject rbObject = new RbObject(ReadFullSymbol());
		int num = Reader.ReadInteger();
		for (int i = 0; i < num; i++)
		{
			string key = ReadFullSymbol();
			long position = Reader.Position;
			object value = ReadEntry();
			long position2 = Reader.Position;
			rbObject.Add(key, value, new Offset(position, position2));
		}
		return rbObject;
	}

	private string ReadFullSymbol()
	{
		return (char)Reader.ReadByte() switch
		{
			':' => ReadSymbol(), 
			';' => ReadRecycledSymbol(), 
			_ => throw new Exception("Expected a symbol."), 
		};
	}

	private string ReadSymbol()
	{
		int count = Reader.ReadInteger();
		byte[] bytes = Reader.ReadBytes(count);
		string text = Encoding.Utf8.GetString(bytes);
		Symbols.Add(text);
		return text;
	}

	private string ReadRecycledSymbol()
	{
		int index = Reader.ReadInteger();
		return Symbols[index];
	}

	private string ReadClassReference()
	{
		int count = Reader.ReadInteger();
		Reader.Skip(count);
		return null;
	}

	private object ReadPointer()
	{
		Reader.ReadInteger();
		return null;
	}
}
