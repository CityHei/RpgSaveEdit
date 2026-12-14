using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RpgMakerSaveEdit.Mv;

public class MvSystem
{
	public IDirectory DataDirectory { get; }

	internal TextTable Text { get; }

	public MvSystem(IDirectory dataDirectory)
	{
		DataDirectory = dataDirectory;
		FileSystem.DirectoryAdapter physical = dataDirectory as FileSystem.DirectoryAdapter;
		if (physical != null)
		{
			string folder = physical.Path;
			string parent = System.IO.Path.GetDirectoryName(folder);
			Text = new TextTable(folder, parent);
		}
		else
		{
			Text = new TextTable();
		}
	}

	/// <summary>Resolves \T[...] and {key} placeholders through the game's text table.</summary>
	public string ResolveText(string text)
	{
		return Text == null ? text : Text.Resolve(text);
	}

	public string[] GetClassNames()
	{
		if (ReadGameFile("data\\Classes.json") is object[] source)
		{
			string[] result = new string[source.Length];
			for (int i = 0; i < source.Length; i++)
			{
				if (source[i] is Dictionary<string, object> dictionary && dictionary.TryGetValue("name", out var value) && value is string text)
				{
					result[i] = Text.Resolve(text);
				}
			}
			return result;
		}
		return new string[0];
	}

	public sealed class ItemInfo
	{
		public string[] Names = new string[0];

		public string[] Descriptions = new string[0];
	}

	public ItemInfo GetItemInfo(string path, IList<string> errorMessagesOut)
	{
		if (ReadGameFile(path) is object[] source)
		{
			string[] names = new string[source.Length];
			string[] descriptions = new string[source.Length];
			for (int i = 0; i < source.Length; i++)
			{
				if (!(source[i] is Dictionary<string, object> dict))
				{
					continue;
				}
				if (dict.TryGetValueOfType<string>("name", out var name))
				{
					names[i] = Text.Resolve(name);
				}
				if (dict.TryGetValueOfType<string>("description", out var description))
				{
					descriptions[i] = Flatten(Text.Resolve(description));
				}
			}
			return new ItemInfo { Names = names, Descriptions = descriptions };
		}
		errorMessagesOut.Add("Failed to read " + path + ".");
		return new ItemInfo();
	}

	private static string Flatten(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}
		string flat = text.Replace("\\r\\n", " ").Replace("\\n", " ").Replace("\\r", " ").Replace("\\t", " ").Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
		while (flat.Contains("  "))
		{
			flat = flat.Replace("  ", " ");
		}
		return flat.Trim();
	}

	public string[] GetItemNames(IList<string> errorMessagesOut)
	{
		return GetItemInfo("data\\Items.json", errorMessagesOut).Names;
	}

	public string[] GetWeaponNames(IList<string> errorMessagesOut)
	{
		return GetItemInfo("data\\Weapons.json", errorMessagesOut).Names;
	}

	public string[] GetArmorNames(IList<string> errorMessagesOut)
	{
		return GetItemInfo("data\\Armors.json", errorMessagesOut).Names;
	}

	public void GetVariableNames(out string[] variableNames, out string[] switchNames)
	{
		variableNames = new string[0];
		switchNames = new string[0];
		if (ReadGameFile("data\\System.json") is Dictionary<string, object> dict)
		{
			if (dict.TryGetValueOfType<object[]>("variables", out var value))
			{
				variableNames = value.Cast<string>().ToArray();
			}
			if (dict.TryGetValueOfType<object[]>("switches", out var value2))
			{
				switchNames = value2.Cast<string>().ToArray();
			}
		}
	}

	private object ReadGameFile(string path)
	{
		return ReadGameFile(DataDirectory.GetFile(path));
		static object ReadGameFile(IFile file)
		{
			if (file == null)
			{
				return null;
			}
			using Stream stream = file.OpenRead();
			using StreamReader streamReader = new StreamReader(stream, Encoding.Utf8, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
			string input = streamReader.ReadToEnd();
			return JsonUtil.DeserializePlain(input);
		}
	}
}





