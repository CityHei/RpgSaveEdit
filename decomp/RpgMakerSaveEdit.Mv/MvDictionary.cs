using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public class MvDictionary : MvObject
{
	private class Proxy : IGameValue<int>
	{
		public string Name { get; }

		public GameValueGrouping Group { get; set; }

		public int Value
		{
			get
			{
				return (int)Wrapped[Key];
			}
			set
			{
				Wrapped[Key] = value;
			}
		}

		private string Key { get; }

		private Dictionary<string, object> Wrapped { get; }

		public Proxy(string name, string key, Dictionary<string, object> wrapped)
		{
			Name = name;
			Key = key;
			Wrapped = wrapped;
		}
	}

	public Dictionary<string, object> Wrapped { get; set; }

	public int Count => Wrapped.Count;

	public IEnumerable<string> Keys => Wrapped.Keys;

	public MvObject this[string key] => MvObject.Create(Wrapped[key]);

	public MvDictionary(Dictionary<string, object> dict)
	{
		Wrapped = dict;
	}

	public bool ContainsKey(string key)
	{
		return Wrapped.ContainsKey(key);
	}

	public bool TryGetValue(string key, out MvObject value)
	{
		if (Wrapped.TryGetValue(key, out var value2))
		{
			value = MvObject.Create(value2);
			return true;
		}
		value = null;
		return false;
	}

	public bool TryGetValueOfType<TResult>(string key, out TResult value) where TResult : MvObject
	{
		if (TryGetValue(key, out var value2) && value2 is TResult val)
		{
			value = val;
			return true;
		}
		value = null;
		return false;
	}

	public bool TryGetEditableValue(string name, string key, GameValueGrouping grouping, out IGameValue<int> value)
	{
		if (Wrapped.TryGetValueOfType<int>(key, out var _))
		{
			value = new Proxy(name, key, Wrapped)
			{
				Group = grouping
			};
			return true;
		}
		value = null;
		return false;
	}
}
