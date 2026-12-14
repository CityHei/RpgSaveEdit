using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RpgMakerSaveEdit.Mv;

public class MvSystem
{
	public IDirectory DataDirectory { get; }

	public MvSystem(IDirectory dataDirectory)
	{
		DataDirectory = dataDirectory;
	}

	public string[] GetClassNames()
	{
		if (ReadGameFile("data\\Classes.json") is object[] source)
		{
			return source.Select(TryConvert).ToArray();
		}
		return new string[0];
		static string TryConvert(object o)
		{
			if (o is Dictionary<string, object> dictionary && dictionary.TryGetValue("name", out var value))
			{
				return value as string;
			}
			return null;
		}
	}

	public string[] GetItemNames(IList<string> errorMessagesOut)
	{
		return GetItemNames("data\\Items.json", errorMessagesOut);
	}

	public string[] GetWeaponNames(IList<string> errorMessagesOut)
	{
		return GetItemNames("data\\Weapons.json", errorMessagesOut);
	}

	public string[] GetArmorNames(IList<string> errorMessagesOut)
	{
		return GetItemNames("data\\Armors.json", errorMessagesOut);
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

	private string[] GetItemNames(string path, IList<string> errorMessagesOut)
	{
		if (ReadGameFile(path) is object[] source)
		{
			return source.Select(GetItemName).ToArray();
		}
		errorMessagesOut.Add("Failed to read " + path + ".");
		return new string[0];
		static string GetItemName(object o)
		{
			if (!(o is Dictionary<string, object> dict) || !dict.TryGetValueOfType<string>("name", out var value))
			{
				return string.Empty;
			}
			return value;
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
			return JsonUtil.CreateSerializer().DeserializeObject(input);
		}
	}
}
