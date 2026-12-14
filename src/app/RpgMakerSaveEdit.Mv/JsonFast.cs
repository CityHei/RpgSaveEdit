using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RpgMakerSaveEdit.Mv;

/// <summary>
/// Small, fast JSON reader/writer used for RPG Maker MV/MZ save data.
/// It replaces <c>System.Web.Script.Serialization.JavaScriptSerializer</c>,
/// which is roughly ten times slower on the same input and pulls a
/// System.Web dependency into the app.
/// </summary>
public static class JsonFast
{
	private const int MaxDepth = 64;

	/// <summary>Parses JSON into dictionaries and <see cref="List{T}"/> of objects
	/// (the shape the save graph needs).</summary>
	public static object ParseMutable(string json)
	{
		return Parse(json, arraysAsLists: true);
	}

	/// <summary>Parses JSON into dictionaries and <c>object[]</c> (the shape the
	/// game data files are read with).</summary>
	public static object ParsePlain(string json)
	{
		return Parse(json, arraysAsLists: false);
	}

	private static object Parse(string json, bool arraysAsLists)
	{
		if (json == null)
		{
			return null;
		}
		int index = 0;
		SkipWhitespace(json, ref index);
		object result = ParseValue(json, ref index, arraysAsLists, 0);
		return result;
	}

	private static void SkipWhitespace(string s, ref int i)
	{
		while (i < s.Length)
		{
			char c = s[i];
			if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
			{
				i++;
				continue;
			}
			break;
		}
	}

	private static object ParseValue(string s, ref int i, bool arraysAsLists, int depth)
	{
		if (depth > MaxDepth)
		{
			throw new FormatException("JSON nesting is too deep.");
		}
		if (i >= s.Length)
		{
			throw new FormatException("Unexpected end of JSON input.");
		}
		switch (s[i])
		{
		case '{':
			return ParseObject(s, ref i, arraysAsLists, depth);
		case '[':
			return ParseArray(s, ref i, arraysAsLists, depth);
		case '"':
			return ParseString(s, ref i);
		case 't':
			Expect(s, ref i, "true");
			return true;
		case 'f':
			Expect(s, ref i, "false");
			return false;
		case 'n':
			Expect(s, ref i, "null");
			return null;
		default:
			return ParseNumber(s, ref i);
		}
	}

	private static void Expect(string s, ref int i, string literal)
	{
		if (i + literal.Length > s.Length)
		{
			throw new FormatException("Invalid JSON literal.");
		}
		for (int k = 0; k < literal.Length; k++)
		{
			if (s[i + k] != literal[k])
			{
				throw new FormatException("Invalid JSON literal.");
			}
		}
		i += literal.Length;
	}

	private static Dictionary<string, object> ParseObject(string s, ref int i, bool arraysAsLists, int depth)
	{
		i++;
		SkipWhitespace(s, ref i);
		Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
		if (i < s.Length && s[i] == '}')
		{
			i++;
			return result;
		}
		while (true)
		{
			SkipWhitespace(s, ref i);
			if (i >= s.Length || s[i] != '"')
			{
				throw new FormatException("Expected a property name in JSON object.");
			}
			string key = ParseString(s, ref i);
			SkipWhitespace(s, ref i);
			if (i >= s.Length || s[i] != ':')
			{
				throw new FormatException("Expected ':' in JSON object.");
			}
			i++;
			SkipWhitespace(s, ref i);
			result[key] = ParseValue(s, ref i, arraysAsLists, depth + 1);
			SkipWhitespace(s, ref i);
			if (i >= s.Length)
			{
				throw new FormatException("Unterminated JSON object.");
			}
			char c = s[i];
			i++;
			if (c == '}')
			{
				return result;
			}
			if (c != ',')
			{
				throw new FormatException("Expected ',' in JSON object.");
			}
		}
	}

	private static object ParseArray(string s, ref int i, bool arraysAsLists, int depth)
	{
		i++;
		SkipWhitespace(s, ref i);
		List<object> items = new List<object>();
		if (i < s.Length && s[i] == ']')
		{
			i++;
			return arraysAsLists ? (object)items : items.ToArray();
		}
		while (true)
		{
			SkipWhitespace(s, ref i);
			items.Add(ParseValue(s, ref i, arraysAsLists, depth + 1));
			SkipWhitespace(s, ref i);
			if (i >= s.Length)
			{
				throw new FormatException("Unterminated JSON array.");
			}
			char c = s[i];
			i++;
			if (c == ']')
			{
				return arraysAsLists ? (object)items : items.ToArray();
			}
			if (c != ',')
			{
				throw new FormatException("Expected ',' in JSON array.");
			}
		}
	}

	private static string ParseString(string s, ref int i)
	{
		i++;
		int start = i;
		int length = s.Length;
		while (i < length)
		{
			char c = s[i];
			if (c == '"')
			{
				string fast = s.Substring(start, i - start);
				i++;
				return fast;
			}
			if (c == '\\')
			{
				break;
			}
			i++;
		}
		StringBuilder sb = new StringBuilder(length - start + 16);
		sb.Append(s, start, i - start);
		while (i < length)
		{
			char c = s[i];
			if (c == '"')
			{
				i++;
				return sb.ToString();
			}
			if (c != '\\')
			{
				sb.Append(c);
				i++;
				continue;
			}
			i++;
			if (i >= length)
			{
				break;
			}
			char esc = s[i++];
			switch (esc)
			{
			case '"':
			case '\\':
			case '/':
				sb.Append(esc);
				break;
			case 'b':
				sb.Append('\b');
				break;
			case 'f':
				sb.Append('\f');
				break;
			case 'n':
				sb.Append('\n');
				break;
			case 'r':
				sb.Append('\r');
				break;
			case 't':
				sb.Append('\t');
				break;
			case 'u':
				if (i + 4 > length)
				{
					throw new FormatException("Invalid \\u escape in JSON string.");
				}
				sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
				i += 4;
				break;
			default:
				throw new FormatException("Invalid escape in JSON string.");
			}
		}
		throw new FormatException("Unterminated JSON string.");
	}

	private static object ParseNumber(string s, ref int i)
	{
		int start = i;
		bool isFloat = false;
		while (i < s.Length)
		{
			char c = s[i];
			if (c == '-' || c == '+' || (c >= '0' && c <= '9'))
			{
				i++;
				continue;
			}
			if (c == '.' || c == 'e' || c == 'E')
			{
				isFloat = true;
				i++;
				continue;
			}
			break;
		}
		if (i == start)
		{
			throw new FormatException("Invalid JSON value.");
		}
		string token = s.Substring(start, i - start);
		if (!isFloat)
		{
			if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
			{
				return intValue;
			}
			if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longValue))
			{
				return longValue;
			}
		}
		if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double doubleValue))
		{
			return doubleValue;
		}
		throw new FormatException("Invalid number in JSON: " + token);
	}

	/// <summary>Writes a parsed graph back to JSON.</summary>
	public static string Serialize(object value)
	{
		StringBuilder sb = new StringBuilder(1 << 16);
		Write(sb, value);
		return sb.ToString();
	}

	public static void Write(StringBuilder sb, object value)
	{
		if (value == null)
		{
			sb.Append("null");
			return;
		}
		if (value is string text)
		{
			WriteString(sb, text);
			return;
		}
		if (value is bool flag)
		{
			sb.Append(flag ? "true" : "false");
			return;
		}
		if (value is int i)
		{
			sb.Append(i.ToString(CultureInfo.InvariantCulture));
			return;
		}
		if (value is long l)
		{
			sb.Append(l.ToString(CultureInfo.InvariantCulture));
			return;
		}
		if (value is double d)
		{
			if (double.IsNaN(d) || double.IsInfinity(d))
			{
				sb.Append('0');
			}
			else if (d == Math.Floor(d) && Math.Abs(d) < 1e15)
			{
				sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
			}
			else
			{
				sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
			}
			return;
		}
		if (value is IDictionary<string, object> dictionary)
		{
			sb.Append('{');
			bool first = true;
			foreach (KeyValuePair<string, object> pair in dictionary)
			{
				if (!first)
				{
					sb.Append(',');
				}
				first = false;
				WriteString(sb, pair.Key);
				sb.Append(':');
				Write(sb, pair.Value);
			}
			sb.Append('}');
			return;
		}
		if (value is IDictionary other)
		{
			sb.Append('{');
			bool first = true;
			foreach (DictionaryEntry entry in other)
			{
				if (!first)
				{
					sb.Append(',');
				}
				first = false;
				WriteString(sb, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
				sb.Append(':');
				Write(sb, entry.Value);
			}
			sb.Append('}');
			return;
		}
		if (value is IEnumerable enumerable)
		{
			sb.Append('[');
			bool first = true;
			foreach (object item in enumerable)
			{
				if (!first)
				{
					sb.Append(',');
				}
				first = false;
				Write(sb, item);
			}
			sb.Append(']');
			return;
		}
		WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
	}

	private static void WriteString(StringBuilder sb, string text)
	{
		sb.Append('"');
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			switch (c)
			{
			case '"':
				sb.Append("\\\"");
				break;
			case '\\':
				sb.Append("\\\\");
				break;
			case '\n':
				sb.Append("\\n");
				break;
			case '\r':
				sb.Append("\\r");
				break;
			case '\t':
				sb.Append("\\t");
				break;
			case '\b':
				sb.Append("\\b");
				break;
			case '\f':
				sb.Append("\\f");
				break;
			default:
				if (c < ' ')
				{
					sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
				}
				else
				{
					sb.Append(c);
				}
				break;
			}
		}
		sb.Append('"');
	}
}
