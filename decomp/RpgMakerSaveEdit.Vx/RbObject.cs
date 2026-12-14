using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace RpgMakerSaveEdit.Vx;

public class RbObject : IEnumerable
{
	public string ClassName { get; }

	private Dictionary<string, object> Members { get; } = new Dictionary<string, object>(StringComparer.Ordinal);

	private Dictionary<string, Offset> Offsets { get; } = new Dictionary<string, Offset>(StringComparer.Ordinal);

	public object this[string key] => Members[key];

	public RbObject(string className)
	{
		ClassName = className;
	}

	[ExcludeFromCodeCoverage]
	public override string ToString()
	{
		return ClassName;
	}

	public IEnumerator GetEnumerator()
	{
		return ((IEnumerable)Members.Values).GetEnumerator();
	}

	public bool TryGetMember<T>(string key, out T value)
	{
		return Members.TryGetValueOfType<T>(key, out value);
	}

	public bool TryGetString(string member, out string str)
	{
		if (!TryGetMember<byte[]>(member, out var value))
		{
			str = null;
			return false;
		}
		str = Encoding.Utf8.GetString(value);
		return !string.IsNullOrEmpty(str);
	}

	public Offset GetMemberOffset(string key)
	{
		return Offsets[key];
	}

	public void Add(string key, object value, Offset offset)
	{
		Members.Add(key, value);
		Offsets.Add(key, offset);
	}
}
