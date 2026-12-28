using System;
using System.IO;

namespace RpgMakerSaveEdit.Mv;

public class MvSavedGame : JsonSavedGame
{
	// True when the save used the @c/@a/@r reference format of the patched JsonEx.
	// The editor works on the decoded graph; Save encodes it back into that format.
	private bool _tagged;

	public MvSavedGame(IFile file, MvGraph graph, MvSystem system)
		: base(file, graph, system)
	{
	}

	public static MvSavedGame Create(IFile file)
	{
		using (Stream file2 = file.OpenReadWrite())
		{
			MvSystem system = new MvSystem(GetGameDirectory(file.Directory));
			object root = ReadSaveFile(file2, out bool tagged);
			MvGraph graph = new MvGraph(root, system.ResolveText);
			MvSavedGame game = new MvSavedGame(file, graph, system);
			game._tagged = tagged;
			return game;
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
		object root = _tagged ? CircularJson.Encode(base.Graph.Root) : base.Graph.Root;
		Write(buffer, root);
		WriteContents(buffer.ToArray());
	}

	private static object ReadSaveFile(Stream file, out bool tagged)
	{
		file.Position = 0L;
		using StreamReader streamReader = new StreamReader(file, Encoding.Ascii, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
		string text = streamReader.ReadToEnd();
		string json = ((!text.StartsWith("@@__FMOO_PROSAVE__@@")) ? LZString.DecompressFromBase64(text) : DeflateUtil.DecompressDeflated(text.Substring("@@__FMOO_PROSAVE__@@".Length)));
		object root = JsonUtil.DeserializeMutable(json);
		tagged = CircularJson.IsTagged(root);
		return tagged ? CircularJson.Decode(root) : root;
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


