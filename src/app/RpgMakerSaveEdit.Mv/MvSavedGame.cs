using System;
using System.IO;

namespace RpgMakerSaveEdit.Mv;

public class MvSavedGame : JsonSavedGame
{
	public MvSavedGame(IFile file, MvGraph graph, MvSystem system)
		: base(file, graph, system)
	{
	}

	public static MvSavedGame Create(IFile file)
	{
		using (Stream file2 = file.OpenReadWrite())
		{
			MvSystem system = new MvSystem(GetGameDirectory(file.Directory));
			MvGraph graph = new MvGraph(ReadSaveFile(file2), system.ResolveText);
			return new MvSavedGame(file, graph, system);
		}
		static IDirectory GetGameDirectory(IDirectory current)
		{
			if ("save".Equals(current.Name, StringComparison.OrdinalIgnoreCase))
			{
				return GetGameDirectory(current.Directory);
			}
			return current.GetDirectory("www") ?? current;
		}
	}

	public override void Save()
	{
		// Built in memory first: nothing touches the save until the whole payload is valid.
		using MemoryStream buffer = new MemoryStream();
		Write(buffer, base.Graph.Root);
		WriteContents(buffer.ToArray());
	}

	private static object ReadSaveFile(Stream file)
	{
		file.Position = 0L;
		using StreamReader streamReader = new StreamReader(file, Encoding.Ascii, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
		string text = streamReader.ReadToEnd();
		string json = ((!text.StartsWith("@@__FMOO_PROSAVE__@@")) ? LZString.DecompressFromBase64(text) : DeflateUtil.DecompressDeflated(text.Substring("@@__FMOO_PROSAVE__@@".Length)));
		return JsonUtil.DeserializeMutable(json);
	}

	private static void Write(Stream file, object graph)
	{
		string text = JsonUtil.Serialize(graph);
		string text2 = LZString.CompressToBase64(text);
		if (text != LZString.DecompressFromBase64(text2))
		{
			throw new Exception("Compression generated invalid data.");
		}
		file.Position = 0L;
		file.SetLength(0L);
		using StreamWriter streamWriter = new StreamWriter(file, Encoding.Ascii, 4096, leaveOpen: true);
		streamWriter.Write(text2);
	}
}


