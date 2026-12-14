using System.Collections.Generic;
using System.Text;

namespace RpgMakerSaveEdit.Mv;

/// <summary>
/// Fast LZString (base64 flavour) decompressor used by MV saves.
/// The reference implementation keeps every dictionary entry as a freshly
/// allocated string and re-reads bits through a delegate, which is both
/// allocation heavy and slow on multi-hundred-kilobyte saves. This version
/// stores each entry as a parent pointer plus one character and writes the
/// result straight into a StringBuilder.
/// </summary>
internal static class LzBase64
{
	private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=";

	private static readonly int[] CharToValue = CreateMap();

	private static int[] CreateMap()
	{
		int[] map = new int[128];
		for (int i = 0; i < Alphabet.Length; i++)
		{
			map[Alphabet[i]] = i;
		}
		return map;
	}

	public static string Decompress(string input)
	{
		int length = input.Length;
		if (length == 0)
		{
			return string.Empty;
		}

		int value = CharToValue[input[0] & 0x7F];
		int mask = 32;
		int index = 1;

		int ReadBits(int count)
		{
			int bits = 0;
			int power = 1;
			int maxPower = 1 << count;
			while (power != maxPower)
			{
				int hit = value & mask;
				mask >>= 1;
				if (mask == 0)
				{
					mask = 32;
					value = index < length ? CharToValue[input[index] & 0x7F] : 0;
					index++;
				}
				if (hit != 0)
				{
					bits |= power;
				}
				power <<= 1;
			}
			return bits;
		}

		StringBuilder output = new StringBuilder(1 << 12);
		List<int> parents = new List<int>(512) { -1, -1, -1 };
		List<char> chars = new List<char>(512) { '\0', '\u0001', '\u0002' };
		List<char> firsts = new List<char>(512) { '\0', '\u0001', '\u0002' };
		List<char> stack = new List<char>(64);

		int AddEntry(int parent, char c)
		{
			parents.Add(parent);
			chars.Add(c);
			firsts.Add(parent < 0 ? c : firsts[parent]);
			return parents.Count - 1;
		}

		void Emit(int entry)
		{
			stack.Clear();
			int e = entry;
			while (e >= 0)
			{
				stack.Add(chars[e]);
				e = parents[e];
			}
			for (int i = stack.Count - 1; i >= 0; i--)
			{
				output.Append(stack[i]);
			}
		}

		int header = ReadBits(2);
		char first;
		if (header == 0)
		{
			first = (char)ReadBits(8);
		}
		else if (header == 1)
		{
			first = (char)ReadBits(16);
		}
		else
		{
			return string.Empty;
		}

		int dictSize = 4;
		int w = AddEntry(-1, first);
		int numBits = 3;
		int enlargeIn = 4;
		output.Append(first);

		while (true)
		{
			if (index > length)
			{
				return string.Empty;
			}
			int code = ReadBits(numBits);
			if (code == 0)
			{
				code = AddEntry(-1, (char)ReadBits(8));
				dictSize++;
				enlargeIn--;
			}
			else if (code == 1)
			{
				code = AddEntry(-1, (char)ReadBits(16));
				dictSize++;
				enlargeIn--;
			}
			else if (code == 2)
			{
				return output.ToString();
			}

			if (enlargeIn == 0)
			{
				enlargeIn = 1 << numBits;
				numBits++;
			}

			char firstChar;
			if (code < dictSize)
			{
				Emit(code);
				firstChar = firsts[code];
			}
			else if (code == dictSize)
			{
				Emit(w);
				firstChar = firsts[w];
				output.Append(firstChar);
			}
			else
			{
				return null;
			}

			AddEntry(w, firstChar);
			dictSize++;
			enlargeIn--;
			w = code;

			if (enlargeIn == 0)
			{
				enlargeIn = 1 << numBits;
				numBits++;
			}
		}
	}
}
