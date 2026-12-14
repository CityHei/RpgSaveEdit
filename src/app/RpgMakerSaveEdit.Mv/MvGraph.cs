using System;
using System.Collections.Generic;
using System.Linq;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public class MvGraph
{
	private readonly Func<string, string> _resolve;

	public object Root { get; }

	public List<IGameValue<int>> Party { get; } = new List<IGameValue<int>>();

	public MvList Actors { get; private set; }

	public List<MvInventory> Items { get; } = new List<MvInventory>();

	public MvList Switches { get; private set; }

	public MvList Variables { get; private set; }

	public MvGraph(object root, Func<string, string> resolve = null)
	{
		Root = root;
		_resolve = resolve;
		MvObject mvObject = MvObject.Create(root);
		MvDictionary graph = mvObject as MvDictionary;
		if (graph != null)
		{
			MapParty();
			MapActors();
			MapVariables();
		}
		void MapActors()
		{
			if (graph.TryGetValueOfType<MvDictionary>("actors", out var value) && value.TryGetValueOfType<MvList>("_data", out var value2))
			{
				Actors = value2;
			}
		}
		void MapParty()
		{
			if (graph.TryGetValueOfType<MvDictionary>("party", out var value))
			{
				this.MapParty(value);
			}
			if (graph.TryGetValueOfType<MvDictionary>("system", out var value2) && value2.TryGetValueOfType<MvDictionary>("_parties", out var value3) && value3.TryGetValueOfType<MvList>("_data", out var value4))
			{
				foreach (MvDictionary item in value4.OfType<MvDictionary>())
				{
					this.MapParty(item);
				}
			}
		}
		void MapVariables()
		{
			if (graph.TryGetValueOfType<MvDictionary>("switches", out var value) && value.TryGetValueOfType<MvList>("_data", out var value2))
			{
				Switches = value2;
			}
			if (graph.TryGetValueOfType<MvDictionary>("variables", out var value3) && value3.TryGetValueOfType<MvList>("_data", out var value4))
			{
				Variables = value4;
			}
		}
	}

	private void MapParty(MvDictionary party)
	{
		GameValueGrouping grouping = new GameValueGrouping("Party");
		if (party.TryGetEditableValue("Gold", "_gold", grouping, out var value))
		{
			Party.Add(value);
		}
		MvInventory mvInventory = new MvInventory();
		if (party.TryGetValueOfType<MvDictionary>("_items", out var value2))
		{
			mvInventory.Items = new MvItems(value2.Wrapped);
		}
		if (party.TryGetValueOfType<MvDictionary>("_weapons", out var value3))
		{
			mvInventory.Weapons = new MvItems(value3.Wrapped);
		}
		if (party.TryGetValueOfType<MvDictionary>("_armors", out var value4))
		{
			mvInventory.Armors = new MvItems(value4.Wrapped);
		}
		if (mvInventory.Items != null || mvInventory.Weapons != null || mvInventory.Armors != null)
		{
			Items.Add(mvInventory);
		}
	}

	private void MapActors(List<IGameValue<int>> partyMappings, string[] classNames)
	{
		foreach (MvDictionary item in Actors.OfType<MvDictionary>())
		{
			if (!item.TryGetValueOfType<MvString>("_name", out var value) || string.IsNullOrEmpty(value))
			{
				continue;
			}
			GameValueGrouping grouping = new GameValueGrouping(_resolve == null ? value : _resolve(value));
			if (item.TryGetValueOfType<MvDictionary>("_exp", out var value2))
			{
				foreach (string key in value2.Keys)
				{
					if (int.TryParse(key, out var result))
					{
						string text = classNames.ElementAtOrDefault(result);
						if (string.IsNullOrEmpty(text))
						{
							text = key;
						}
						if (value2.TryGetEditableValue("Class " + text + " XP", key, grouping, out var value3))
						{
							partyMappings.Add(value3);
						}
					}
				}
			}
			if (item.TryGetValueOfType<MvList>("_paramPlus", out var value4) && value4.Count == RpgStats.Names.Length)
			{
				for (int i = 0; i < RpgStats.Names.Length; i++)
				{
					string text2 = RpgStats.Names[i];
					IGameValue<int> editableValue = value4.GetEditableValue<int>("Bonus " + text2, i, grouping);
					partyMappings.Add(editableValue);
				}
			}
		}
	}

	public IReadOnlyList<IGameValue<int>> GetParty(string[] classNames)
	{
		List<IGameValue<int>> list = new List<IGameValue<int>>();
		list.AddRange(Party);
		MapActors(list, classNames);
		return list;
	}

	public IReadOnlyList<IGameValue<int>> GetVariables(string[] names)
	{
		List<IGameValue<int>> list = new List<IGameValue<int>>();
		if (Variables == null)
		{
			return list;
		}
		bool flag = !names.All(string.IsNullOrEmpty);
		int num = Math.Min(Variables.Count, names.Length);
		for (int i = 0; i < num; i++)
		{
			string text = names[i];
			if ((!flag || !string.IsNullOrEmpty(text)) && Variables.Wrapped[i] is int)
			{
				list.Add(Variables.GetEditableValue<int>($"{i}: {text}", i));
			}
		}
		return list;
	}

	public IReadOnlyList<IGameValue<bool>> GetSwitches(string[] names)
	{
		List<IGameValue<bool>> list = new List<IGameValue<bool>>();
		if (Switches == null)
		{
			return list;
		}
		bool flag = !names.All(string.IsNullOrEmpty);
		Switches.GrowToSize(names.Length, false);
		for (int i = 0; i < names.Length; i++)
		{
			string text = names[i];
			if (!flag || !string.IsNullOrEmpty(text))
			{
				if (Switches.Wrapped[i] == null)
				{
					Switches.Wrapped[i] = false;
				}
				if (Switches.Wrapped[i] is bool)
				{
					list.Add(Switches.GetEditableValue<bool>($"{i}: {text}", i));
				}
			}
		}
		return list;
	}
}


