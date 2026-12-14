using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public class MvItems
{
	private class Proxy : IGameValue<int>, IDescribedValue
	{
		public string Name { get; }

		public string Description { get; }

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

		public Proxy(string name, string key, Dictionary<string, object> wrapped, string description)
		{
			Name = name;
			Key = key;
			Wrapped = wrapped;
			Description = description;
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
		return GetItems(names, null, groupName);
	}

	public IEnumerable<IGameValue<int>> GetItems(string[] names, string[] descriptions, string groupName)
	{
		GameValueGrouping grouping = new GameValueGrouping(groupName);
		for (int i = 0; i < names.Length; i++)
		{
			string text = names[i];
			if (!string.IsNullOrEmpty(text))
			{
				string description = descriptions != null && i < descriptions.Length ? descriptions[i] : null;
				yield return new Proxy($"{i}: {text}", i.ToString(), Wrapped, description)
				{
					Group = grouping
				};
			}
		}
	}
}

