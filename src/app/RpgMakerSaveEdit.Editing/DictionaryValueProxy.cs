using System.Collections.Generic;

namespace RpgMakerSaveEdit.Editing;

public abstract class DictionaryValueProxy
{
	public static bool TryCreate<TKey, TValue, TDictionaryValue>(string name, TKey key, IDictionary<TKey, TDictionaryValue> dict, out DictionaryValueProxy<TValue> proxy) where TValue : TDictionaryValue
	{
		if (dict.TryGetValue(key, out var value) && value is TValue)
		{
			proxy = new DictionaryValueProxy<TKey, TValue, TDictionaryValue>(name, key, dict);
			return true;
		}
		proxy = null;
		return false;
	}
}
public abstract class DictionaryValueProxy<TValue> : IGameValue<TValue>
{
	public string Name { get; }

	public GameValueGrouping Group { get; set; }

	public abstract TValue Value { get; set; }

	protected DictionaryValueProxy(string name)
	{
		Name = name;
	}
}
public class DictionaryValueProxy<TKey, TValue, TDictionaryValue> : DictionaryValueProxy<TValue> where TValue : TDictionaryValue
{
	public override TValue Value
	{
		get
		{
			return (TValue)(object)Dict[Key];
		}
		set
		{
			Dict[Key] = (TDictionaryValue)(object)value;
		}
	}

	private TKey Key { get; }

	private IDictionary<TKey, TDictionaryValue> Dict { get; }

	public DictionaryValueProxy(string name, TKey key, IDictionary<TKey, TDictionaryValue> dict)
		: base(name)
	{
		Key = key;
		Dict = dict;
	}
}
