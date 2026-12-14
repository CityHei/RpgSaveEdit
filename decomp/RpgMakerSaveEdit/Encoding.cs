using System.Text;

namespace RpgMakerSaveEdit;

public static class Encoding
{
	public static System.Text.Encoding Utf8 { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

	public static System.Text.Encoding Ascii { get; } = new ASCIIEncoding();
}
