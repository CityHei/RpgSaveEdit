using System.Collections.Generic;

namespace RpgMakerSaveEdit;

internal static class CollectionExtensions
{
	public static bool TryGetValueOfType<T>(this IReadOnlyDictionary<string, object> dict, string key, out T value)
	{
		if (dict.TryGetValue(key, out var value2) && value2 is T)
		{
			value = (T)value2;
			return true;
		}
		value = default(T);
		return false;
	}
}
