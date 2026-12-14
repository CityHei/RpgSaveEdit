using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public class MvItems
{
	private class Proxy : IGameValue<int>
	{
		public string Name { get; }

		public GameValueGrouping Group { get; set; }

		public int Value
		{
			get
			{
				if (!Wrapped.TryGetValueOfType<int>(Key, out var value))
				{
					return 0;
				}
				return value;
			}
			set
			{
				if (value <= 0)
				{
					Wrapped.Remove(Key);
				}
				else
				{
					Wrapped[Key] = value;
				}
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

	public Dictionary<string, object> Wrapped { get; }

	public MvItems()
	{
		Wrapped = new Dictionary<string, object>();
	}

	public MvItems(Dictionary<string, object> wrapped)
	{
		Wrapped = wrapped;
	}

	public IEnumerable<IGameValue<int>> GetItems(string[] names, string groupName)
	{
		GameValueGrouping grouping = new GameValueGrouping(groupName);
		for (int i = 0; i < names.Length; i++)
		{
			string text = names[i];
			if (!string.IsNullOrEmpty(text))
			{
				yield return new Proxy($"{i}: {text}", i.ToString(), Wrapped)
				{
					Group = grouping
				};
			}
		}
	}
}
