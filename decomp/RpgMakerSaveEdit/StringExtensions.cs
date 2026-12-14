using System.Globalization;

namespace RpgMakerSaveEdit;

public static class StringExtensions
{
	public static bool ContainsCaseInsensitive(this string str, string value)
	{
		return CultureInfo.CurrentCulture.CompareInfo.IndexOf(str, value, CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth) > -1;
	}
}
