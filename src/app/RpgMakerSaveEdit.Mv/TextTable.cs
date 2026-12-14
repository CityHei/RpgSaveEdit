using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RpgMakerSaveEdit.Mv;

/// <summary>
/// RPG Maker games that ship a translation table store keys like
/// <c>\T[I1021]</c> (VisuStella) or <c>{item_001}</c> (custom i18n) in the
/// database instead of real text. The table is usually a CSV under
/// <c>csv/</c>, <c>locales/</c> or <c>text/</c>; this resolves those keys,
/// preferring a Chinese column. Loading is lazy: games without placeholders
/// never touch the disk.
/// </summary>
internal sealed class TextTable
{
	private static readonly Regex TagPattern = new Regex(@"\\T\[([^\]\r\n]+)\]", RegexOptions.Compiled);

	private static readonly Regex BracePattern = new Regex(@"\{([A-Za-z0-9_]+)\}", RegexOptions.Compiled);

	private readonly string[] _roots;

	private Dictionary<string, string> _map;

	private bool _loaded;

	public TextTable(params string[] roots)
	{
		_roots = roots ?? new string[0];
	}

	public string Resolve(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (text.IndexOf("\\T[", StringComparison.Ordinal) < 0 && text.IndexOf('{') < 0)
		{
			return text;
		}
		EnsureLoaded();
		if (_map == null || _map.Count == 0)
		{
			return text;
		}
		string result = TagPattern.Replace(text, delegate(Match match)
		{
			return _map.TryGetValue(match.Groups[1].Value.Trim(), out string value) ? value : match.Value;
		});
		result = BracePattern.Replace(result, delegate(Match match)
		{
			return _map.TryGetValue(match.Groups[1].Value, out string value) ? value : match.Value;
		});
		return result;
	}

	private void EnsureLoaded()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		_map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string root in _roots)
		{
			if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
			{
				continue;
			}
			foreach (string folder in new[] { "csv", "locales", "text", "lang" })
			{
				string dir = Path.Combine(root, folder);
				if (!Directory.Exists(dir))
				{
					continue;
				}
				string[] files;
				try
				{
					files = Directory.GetFiles(dir, "*.csv");
				}
				catch
				{
					continue;
				}
				int taken = 0;
				foreach (string file in files)
				{
					if (taken >= 8)
					{
						break;
					}
					taken++;
					try
					{
						LoadFile(file);
					}
					catch
					{
					}
				}
			}
		}
	}

	private void LoadFile(string path)
	{
		FileInfo info = new FileInfo(path);
		if (info.Length > 64L * 1024 * 1024)
		{
			return;
		}
		using (StreamReader reader = new StreamReader(path, System.Text.Encoding.UTF8, true))
		{
			string header = reader.ReadLine();
			if (string.IsNullOrEmpty(header))
			{
				return;
			}
			char separator = header.IndexOf(';') > header.IndexOf(',') ? ';' : ',';
			string[] columns = SplitLine(header, separator);
			int valueColumn = PickValueColumn(columns);
			if (valueColumn < 0)
			{
				return;
			}
			string line;
			int guard = 0;
			while ((line = reader.ReadLine()) != null)
			{
				if (++guard > 600000)
				{
					break;
				}
				if (line.Length == 0 || line[0] == '#')
				{
					continue;
				}
				string[] parts = SplitLine(line, separator);
				if (parts.Length <= valueColumn)
				{
					continue;
				}
				string key = parts[0].Trim();
				string value = parts[valueColumn].Trim();
				if (key.Length == 0 || value.Length == 0)
				{
					continue;
				}
				if (!_map.ContainsKey(key))
				{
					_map[key] = value;
				}
			}
		}
	}

	private static int PickValueColumn(string[] columns)
	{
		for (int i = 1; i < columns.Length; i++)
		{
			string name = columns[i].Trim().ToLowerInvariant();
			if (name == "cn" || name == "zh" || name == "zh-cn" || name == "zh_cn" || name == "chs" || name == "chinese")
			{
				return i;
			}
		}
		for (int i = 1; i < columns.Length; i++)
		{
			string name = columns[i].Trim().ToLowerInvariant();
			if (name == "tw" || name == "zh-tw" || name == "zh_tw" || name == "cht")
			{
				return i;
			}
		}
		return columns.Length > 1 ? 1 : -1;
	}

	private static string[] SplitLine(string line, char separator)
	{
		List<string> parts = new List<string>(8);
		StringBuilder current = new StringBuilder();
		bool quoted = false;
		for (int i = 0; i < line.Length; i++)
		{
			char c = line[i];
			if (quoted)
			{
				if (c == '"')
				{
					if (i + 1 < line.Length && line[i + 1] == '"')
					{
						current.Append('"');
						i++;
					}
					else
					{
						quoted = false;
					}
				}
				else
				{
					current.Append(c);
				}
				continue;
			}
			if (c == '"')
			{
				quoted = true;
			}
			else if (c == separator)
			{
				parts.Add(current.ToString());
				current.Length = 0;
			}
			else
			{
				current.Append(c);
			}
		}
		parts.Add(current.ToString());
		return parts.ToArray();
	}
}

