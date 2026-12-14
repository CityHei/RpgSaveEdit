using System.Collections.Generic;

namespace RpgMakerSaveEdit.Mv;

public class MvObject
{
	public static MvObject Create(object o)
	{
		if (!(o is string value))
		{
			if (!(o is List<object> wrapped))
			{
				if (o is Dictionary<string, object> dictionary)
				{
					if (dictionary.Count == 2 && dictionary.ContainsKey("@c") && dictionary.TryGetValueOfType<List<object>>("@a", out var value2))
					{
						return new MvList(value2);
					}
					return new MvDictionary(dictionary);
				}
				return null;
			}
			return new MvList(wrapped);
		}
		return new MvString(value);
	}
}
