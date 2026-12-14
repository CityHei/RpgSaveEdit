using System;
using System.Collections.Generic;
using System.Linq;

namespace RpgMakerSaveEdit.Editing;

public class RpgItems
{
	private IDictionary<int, int> Dictionary { get; }

	private GameValueGrouping Group { get; }

	private string[] Names { get; }

	private RpgItems(IDictionary<int, int> dictionary, GameValueGrouping group, string[] names)
	{
		Dictionary = dictionary;
		Group = group;
		Names = names;
	}

	public IEnumerable<IGameValue<int>> GetModel(int idOffset)
	{
		for (int i = 0; i < Names.Length; i++)
		{
			string text = Names[i];
			if (!string.IsNullOrEmpty(text) && DictionaryValueProxy.TryCreate($"{i + idOffset}: {text}", i, Dictionary, out DictionaryValueProxy<int> proxy))
			{
				proxy.Group = Group;
				yield return proxy;
			}
		}
	}

	public IEnumerable<KeyValuePair<int, int>> Export()
	{
		return Dictionary.Where((KeyValuePair<int, int> kv) => kv.Value > 0);
	}

	public static RpgItems Create(IEnumerable<KeyValuePair<object, object>> countById, GameValueGrouping group, string[] names)
	{
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		foreach (KeyValuePair<object, object> item in countById)
		{
			int key = Convert.ToInt32(item.Key);
			int value = Convert.ToInt32(item.Value);
			dictionary[key] = value;
		}
		for (int i = 0; i < names.Length; i++)
		{
			if (!dictionary.ContainsKey(i))
			{
				dictionary[i] = 0;
			}
		}
		return new RpgItems(dictionary, group, names);
	}
}
