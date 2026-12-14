using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

/// <summary>
/// A single editable line in a table. Names come from the save as
/// "12: 名称", so the numeric id is split out and shown in its own quiet
/// column; anything else keeps the whole string as the label.
/// </summary>
internal sealed class ValueRow : INotifyPropertyChanged
{
	private static readonly Regex IdPrefix = new Regex("^(?<id>\\d+):\\s*(?<label>.*)$", RegexOptions.Compiled);

	public ValueRow(IGameValue<int> source)
	{
		Source = source;
		Match match = IdPrefix.Match(source.Name ?? string.Empty);
		if (match.Success)
		{
			Id = match.Groups["id"].Value;
			Label = match.Groups["label"].Value;
		}
		else
		{
			Id = string.Empty;
			Label = source.Name ?? string.Empty;
		}
		Label = Display.ValueLabel(Label);
		GroupName = Display.GroupName(source.Group?.Name);
		IDescribedValue described = source as IDescribedValue;
		Description = described == null ? string.Empty : Display.PlainText(described.Description ?? string.Empty);
	}

	public IGameValue<int> Source { get; }

	public string Id { get; }

	public string Label { get; }

	public string GroupName { get; }

	public bool HasId => Id.Length > 0;

	public string Description { get; }

	public bool HasDescription => Description.Length > 0;

	/// <summary>Called just before a new value lands, with the value it replaces, so the page can journal it.</summary>
	public Action<ValueRow, int> Writing;

	public int Value
	{
		get
		{
			return Source.Value;
		}
		set
		{
			int previous = Source.Value;
			if (previous == value)
			{
				return;
			}
			Writing?.Invoke(this, previous);
			Source.Value = value;
			Raise("Value");
			Raise("ValueText");
		}
	}

	public string ValueText => Value.ToString("N0", CultureInfo.CurrentCulture);

	private bool _edited;

	/// <summary>True once this row's value differs from what the file holds; cleared on save.</summary>
	public bool Edited
	{
		get
		{
			return _edited;
		}
		set
		{
			if (_edited == value)
			{
				return;
			}
			_edited = value;
			Raise("Edited");
			Raise("EditedGlyph");
		}
	}

	/// <summary>Bound directly so the cell needs no value converter.</summary>
	public string EditedGlyph => _edited ? "●  " : string.Empty;

	public event PropertyChangedEventHandler PropertyChanged;

	public void Raise(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}

/// <summary>Save group names translated for the interface.</summary>
internal static class Display
{
	public static string GroupName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "其他";
		}
		switch (name)
		{
		case "Items":
			return "物品";
		case "Weapons":
			return "武器";
		case "Armors":
			return "防具";
		case "Party":
			return "队伍";
		default:
			return name;
		}
	}

	/// <summary>
	/// The exceptions a player can actually hit, said as a sentence plus the next step. The raw text
	/// stays in the log; the window used to print things like "Unable to decode data." at someone who
	/// has no idea what that means or what to do about it.
	/// </summary>
	public static string ErrorText(Exception exception)
	{
		string raw = exception?.Message ?? string.Empty;
		if (exception is FileNotFoundException || exception is DirectoryNotFoundException)
		{
			return "找不到这个存档，或者它旁边的游戏数据目录（Data / www）。存档和游戏数据要放在一起才能改名。";
		}
		if (exception is UnauthorizedAccessException)
		{
			return "这个文件不让写。看看它是不是被设成了只读，或者先关掉游戏。";
		}
		if (raw.Contains("zlib") || raw.Contains("does not appear to contain"))
		{
			return "这个文件不是 MZ 的压缩存档，可能已经损坏，或者被别的工具改过。";
		}
		if (raw.Contains("JSON") || raw.Contains("decode") || raw.Contains("Unexpected end"))
		{
			return "读不出这个存档的内容：文件可能不完整，或者它不是 RPG Maker 的存档。";
		}
		if (raw.Contains("Compression generated invalid data"))
		{
			return "保存时自检没过，存档文件没有被改动，可以再存一次。";
		}
		if (raw.Contains("overlap") || exception is InvalidOperationException)
		{
			return "存档里要改写的位置对不上，这次没有写盘。你的文件没有被改动。";
		}
		if (exception is IOException)
		{
			return "这个文件正被别的程序占用（游戏本体、网盘同步、杀毒软件）。先关掉它们再存一次。";
		}
		return "出错了：" + raw;
	}

	private static readonly Regex MessageCodes = new Regex(@"\\[cifs]\[\d+\]|\\[{}$]", RegexOptions.Compiled);

	private static readonly Regex HardBreak = new Regex(@"\\n|\\_", RegexOptions.Compiled);

	/// <summary>
	/// Game databases keep message codes as literal text: a description arrives as
	/// "…\n（回复HP +200）" with a two-character backslash-n, and MV colours and icons ride along as
	/// \c[1] / \i[2]. None of it belongs in a table cell or a tooltip.
	/// </summary>
	public static string PlainText(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('\\') < 0)
		{
			return text;
		}
		return HardBreak.Replace(MessageCodes.Replace(text, string.Empty), " ").Trim();
	}

	/// <summary>Turns the raw editor labels into words a player recognises.</summary>
	public static string ValueLabel(string label)
	{
		if (string.IsNullOrEmpty(label))
		{
			return label;
		}
		if (label == "Gold")
		{
			return "金钱";
		}
		// A variable literally named "Class XP" satisfies both tests at once; cutting the
		// middle out of it would ask for a negative length and throw on page build.
		const string classPrefix = "Class ";
		const string classSuffix = " XP";
		if (label.Length > classPrefix.Length + classSuffix.Length &&
			label.StartsWith(classPrefix, StringComparison.Ordinal) &&
			label.EndsWith(classSuffix, StringComparison.Ordinal))
		{
			return "经验 · " + label.Substring(classPrefix.Length, label.Length - classPrefix.Length - classSuffix.Length);
		}
		if (label.StartsWith("Bonus ", StringComparison.Ordinal))
		{
			return StatLabel(label.Substring(6)) + " 加成";
		}
		return label;
	}

	private static string StatLabel(string stat)
	{
		switch (stat)
		{
		case "HP":
			return "生命";
		case "MP":
			return "魔力";
		case "ATK":
			return "攻击";
		case "DEF":
			return "防御";
		case "MAT":
			return "魔攻";
		case "MDF":
			return "魔防";
		case "AGI":
			return "敏捷";
		case "LUK":
			return "幸运";
		case "SPI":
			return "精神";
		case "DEX":
			return "灵巧";
		case "STR":
			return "力量";
		case "INT":
			return "智力";
		default:
			return stat;
		}
	}

	public static string FormatKind(string extension)
	{
		switch ((extension ?? string.Empty).ToLowerInvariant())
		{
		case ".rmmzsave":
			return "MZ";
		case ".rpgsave":
			return "MV";
		case ".rvdata":
			return "VX";
		case ".rvdata2":
			return "VX Ace";
		case ".rxdata":
			return "XP";
		default:
			return "存档";
		}
	}
}



