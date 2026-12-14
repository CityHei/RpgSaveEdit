using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RpgMakerSaveEdit.Mv;

public class LZString
{
	private const string KeyStrBase64 = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=";

	private const string KeyStrUriSafe = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-$";

	private static readonly IDictionary<char, char> KeyStrBase64Dict = CreateBaseDict("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=");

	private static readonly IDictionary<char, char> KeyStrUriSafeDict = CreateBaseDict("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-$");

	private static IDictionary<char, char> CreateBaseDict(string alphabet)
	{
		Dictionary<char, char> dictionary = new Dictionary<char, char>();
		for (int i = 0; i < alphabet.Length; i++)
		{
			dictionary[alphabet[i]] = (char)i;
		}
		return dictionary;
	}

	public static string CompressToBase64(string input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		string text = Compress(input, 6, (int code) => "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/="[code]);
		return (text.Length % 4) switch
		{
			0 => text, 
			1 => text + "===", 
			2 => text + "==", 
			3 => text + "=", 
			_ => throw new InvalidOperationException("When could this happen ?"), 
		};
	}

	public static string DecompressFromBase64(string input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		return Decompress(input.Length, 32, (int index) => KeyStrBase64Dict[input[index]]);
	}

	public static string CompressToUTF16(string input)
	{
		return Compress(input, 15, (int code) => (char)(code + 32));
	}

	public static string DecompressFromUTF16(string input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		return Decompress(input.Length, 16384, (int index) => (char)(input[index] - 32));
	}

	public static string CompressToEncodedURIComponent(string input)
	{
		if (input == null)
		{
			return "";
		}
		return Compress(input, 6, (int code) => "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-$"[code]);
	}

	public static string DecompressFromEncodedURIComponent(string input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		input = input.Replace(" ", "+");
		return Decompress(input.Length, 32, (int index) => KeyStrUriSafeDict[input[index]]);
	}

	public static string Compress(string uncompressed)
	{
		return Compress(uncompressed, 16, (int code) => (char)code);
	}

	private static string Compress(string uncompressed, int bitsPerChar, Func<int, char> getCharFromInt)
	{
		if (uncompressed == null)
		{
			throw new ArgumentNullException("uncompressed");
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		Dictionary<string, bool> dictionary2 = new Dictionary<string, bool>();
		string text = "";
		string text2 = "";
		int num = 2;
		int num2 = 3;
		int num3 = 2;
		StringBuilder stringBuilder = new StringBuilder();
		int num4 = 0;
		int num5 = 0;
		int num6;
		for (int i = 0; i < uncompressed.Length; i++)
		{
			char c = uncompressed[i];
			if (!dictionary.ContainsKey(c.ToString()))
			{
				dictionary[c.ToString()] = num2++;
				dictionary2[c.ToString()] = true;
			}
			text = text2 + c;
			if (dictionary.ContainsKey(text))
			{
				text2 = text;
				continue;
			}
			if (dictionary2.ContainsKey(text2))
			{
				if (text2.FirstOrDefault() < 'Ā')
				{
					for (int j = 0; j < num3; j++)
					{
						num4 <<= 1;
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
					}
					num6 = text2.FirstOrDefault();
					for (int j = 0; j < 8; j++)
					{
						num4 = (num4 << 1) | (num6 & 1);
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 >>= 1;
					}
				}
				else
				{
					num6 = 1;
					for (int j = 0; j < num3; j++)
					{
						num4 = (num4 << 1) | num6;
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 = 0;
					}
					num6 = text2.FirstOrDefault();
					for (int j = 0; j < 16; j++)
					{
						num4 = (num4 << 1) | (num6 & 1);
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 >>= 1;
					}
				}
				num--;
				if (num == 0)
				{
					num = (int)Math.Pow(2.0, num3);
					num3++;
				}
				dictionary2.Remove(text2);
			}
			else
			{
				num6 = dictionary[text2];
				for (int j = 0; j < num3; j++)
				{
					num4 = (num4 << 1) | (num6 & 1);
					if (num5 == bitsPerChar - 1)
					{
						num5 = 0;
						stringBuilder.Append(getCharFromInt(num4));
						num4 = 0;
					}
					else
					{
						num5++;
					}
					num6 >>= 1;
				}
			}
			num--;
			if (num == 0)
			{
				num = (int)Math.Pow(2.0, num3);
				num3++;
			}
			dictionary[text] = num2++;
			text2 = c.ToString();
		}
		if (text2 != "")
		{
			if (dictionary2.ContainsKey(text2))
			{
				if (text2.FirstOrDefault() < 'Ā')
				{
					for (int j = 0; j < num3; j++)
					{
						num4 <<= 1;
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
					}
					num6 = text2.FirstOrDefault();
					for (int j = 0; j < 8; j++)
					{
						num4 = (num4 << 1) | (num6 & 1);
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 >>= 1;
					}
				}
				else
				{
					num6 = 1;
					for (int j = 0; j < num3; j++)
					{
						num4 = (num4 << 1) | num6;
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 = 0;
					}
					num6 = text2.FirstOrDefault();
					for (int j = 0; j < 16; j++)
					{
						num4 = (num4 << 1) | (num6 & 1);
						if (num5 == bitsPerChar - 1)
						{
							num5 = 0;
							stringBuilder.Append(getCharFromInt(num4));
							num4 = 0;
						}
						else
						{
							num5++;
						}
						num6 >>= 1;
					}
				}
				num--;
				if (num == 0)
				{
					num = (int)Math.Pow(2.0, num3);
					num3++;
				}
				dictionary2.Remove(text2);
			}
			else
			{
				num6 = dictionary[text2];
				for (int j = 0; j < num3; j++)
				{
					num4 = (num4 << 1) | (num6 & 1);
					if (num5 == bitsPerChar - 1)
					{
						num5 = 0;
						stringBuilder.Append(getCharFromInt(num4));
						num4 = 0;
					}
					else
					{
						num5++;
					}
					num6 >>= 1;
				}
			}
			if (num - 1 == 0)
			{
				num = (int)Math.Pow(2.0, num3);
				num3++;
			}
		}
		num6 = 2;
		for (int j = 0; j < num3; j++)
		{
			num4 = (num4 << 1) | (num6 & 1);
			if (num5 == bitsPerChar - 1)
			{
				num5 = 0;
				stringBuilder.Append(getCharFromInt(num4));
				num4 = 0;
			}
			else
			{
				num5++;
			}
			num6 >>= 1;
		}
		while (true)
		{
			num4 <<= 1;
			if (num5 == bitsPerChar - 1)
			{
				break;
			}
			num5++;
		}
		stringBuilder.Append(getCharFromInt(num4));
		return stringBuilder.ToString();
	}

	public static string Decompress(string compressed)
	{
		if (compressed == null)
		{
			throw new ArgumentNullException("compressed");
		}
		return Decompress(compressed.Length, 32768, (int index) => compressed[index]);
	}

	private static string Decompress(int length, int resetValue, Func<int, char> getNextValue)
	{
		List<string> list = new List<string>();
		int num = 4;
		int num2 = 3;
		StringBuilder stringBuilder = new StringBuilder();
		int num3 = 0;
		char value = '\0';
		char c = getNextValue(0);
		int num4 = resetValue;
		int num5 = 1;
		for (int i = 0; i < 3; i++)
		{
			list.Add(((char)i).ToString());
		}
		int num6 = (int)Math.Pow(2.0, 2.0);
		for (int num7 = 1; num7 != num6; num7 <<= 1)
		{
			int num8 = c & num4;
			num4 >>= 1;
			if (num4 == 0)
			{
				num4 = resetValue;
				c = getNextValue(num5++);
			}
			num3 |= ((num8 > 0) ? 1 : 0) * num7;
		}
		switch (num3)
		{
		case 0:
		{
			num3 = 0;
			num6 = (int)Math.Pow(2.0, 8.0);
			for (int num7 = 1; num7 != num6; num7 <<= 1)
			{
				int num8 = c & num4;
				num4 >>= 1;
				if (num4 == 0)
				{
					num4 = resetValue;
					c = getNextValue(num5++);
				}
				num3 |= ((num8 > 0) ? 1 : 0) * num7;
			}
			value = (char)num3;
			break;
		}
		case 1:
		{
			num3 = 0;
			num6 = (int)Math.Pow(2.0, 16.0);
			for (int num7 = 1; num7 != num6; num7 <<= 1)
			{
				int num8 = c & num4;
				num4 >>= 1;
				if (num4 == 0)
				{
					num4 = resetValue;
					c = getNextValue(num5++);
				}
				num3 |= ((num8 > 0) ? 1 : 0) * num7;
			}
			value = (char)num3;
			break;
		}
		case 2:
			return "";
		}
		string text = value.ToString();
		list.Add(text);
		stringBuilder.Append(value);
		while (true)
		{
			if (num5 > length)
			{
				return "";
			}
			num3 = 0;
			num6 = (int)Math.Pow(2.0, num2);
			for (int num7 = 1; num7 != num6; num7 <<= 1)
			{
				int num8 = c & num4;
				num4 >>= 1;
				if (num4 == 0)
				{
					num4 = resetValue;
					c = getNextValue(num5++);
				}
				num3 |= ((num8 > 0) ? 1 : 0) * num7;
			}
			int num9;
			switch (num9 = num3)
			{
			case 0:
			{
				num3 = 0;
				num6 = (int)Math.Pow(2.0, 8.0);
				for (int num7 = 1; num7 != num6; num7 <<= 1)
				{
					int num8 = c & num4;
					num4 >>= 1;
					if (num4 == 0)
					{
						num4 = resetValue;
						c = getNextValue(num5++);
					}
					num3 |= ((num8 > 0) ? 1 : 0) * num7;
				}
				num9 = list.Count;
				list.Add(((char)num3).ToString());
				num--;
				break;
			}
			case 1:
			{
				num3 = 0;
				num6 = (int)Math.Pow(2.0, 16.0);
				for (int num7 = 1; num7 != num6; num7 <<= 1)
				{
					int num8 = c & num4;
					num4 >>= 1;
					if (num4 == 0)
					{
						num4 = resetValue;
						c = getNextValue(num5++);
					}
					num3 |= ((num8 > 0) ? 1 : 0) * num7;
				}
				num9 = list.Count;
				list.Add(((char)num3).ToString());
				num--;
				break;
			}
			case 2:
				return stringBuilder.ToString();
			}
			if (num == 0)
			{
				num = (int)Math.Pow(2.0, num2);
				num2++;
			}
			string text2;
			if (list.Count - 1 >= num9)
			{
				text2 = list[num9];
			}
			else
			{
				if (num9 != list.Count)
				{
					break;
				}
				text2 = text + text[0];
			}
			stringBuilder.Append(text2);
			list.Add(text + text2[0]);
			num--;
			text = text2;
			if (num == 0)
			{
				num = (int)Math.Pow(2.0, num2);
				num2++;
			}
		}
		return null;
	}
}
