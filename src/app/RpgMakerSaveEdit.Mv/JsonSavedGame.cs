using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public abstract class JsonSavedGame : SavedGame
{
	private List<IReadOnlyList<IGameValue<int>>> _itemCache;

	private IReadOnlyList<IGameValue<int>> _partyCache;

	private GameVariables? _variablesCache;

	public override bool CanEditVariables
	{
		get
		{
			if (Graph.Variables == null && Graph.Switches == null)
			{
				return false;
			}
			System.GetVariableNames(out var variableNames, out var switchNames);
			if (variableNames.Length == 0)
			{
				return switchNames.Length != 0;
			}
			return true;
		}
	}

	protected MvGraph Graph { get; }

	protected MvSystem System { get; }

	protected JsonSavedGame(IFile file, MvGraph graph, MvSystem system)
		: base(file)
	{
		Graph = graph;
		System = system;
	}

	public override IEnumerable<IReadOnlyList<IGameValue<int>>> GetItems(IList<string> errorMessagesOut)
	{
		if (_itemCache == null)
		{
			_itemCache = BuildItems(errorMessagesOut);
		}
		return _itemCache;
	}

	private List<IReadOnlyList<IGameValue<int>>> BuildItems(IList<string> errorMessagesOut)
	{
		MvSystem.ItemInfo items = System.GetItemInfo("data\\Items.json", errorMessagesOut);
		MvSystem.ItemInfo weapons = System.GetItemInfo("data\\Weapons.json", errorMessagesOut);
		MvSystem.ItemInfo armors = System.GetItemInfo("data\\Armors.json", errorMessagesOut);
		List<IReadOnlyList<IGameValue<int>>> result = new List<IReadOnlyList<IGameValue<int>>>();
		foreach (MvInventory item in Graph.Items)
		{
			List<IGameValue<int>> list = new List<IGameValue<int>>();
			if (item.Items != null)
			{
				list.AddRange(item.Items.GetItems(items.Names, items.Descriptions, "Items"));
			}
			if (item.Weapons != null)
			{
				list.AddRange(item.Weapons.GetItems(weapons.Names, weapons.Descriptions, "Weapons"));
			}
			if (item.Armors != null)
			{
				list.AddRange(item.Armors.GetItems(armors.Names, armors.Descriptions, "Armors"));
			}
			result.Add(list);
		}
		return result;
	}

	public override IReadOnlyList<IGameValue<int>> GetParty()
	{
		if (_partyCache == null)
		{
			string[] classNames = System.GetClassNames();
			_partyCache = Graph.GetParty(classNames);
		}
		return _partyCache;
	}

	public override GameVariables GetVariables()
	{
		if (!_variablesCache.HasValue)
		{
			System.GetVariableNames(out var variableNames, out var switchNames);
			IReadOnlyList<IGameValue<int>> variables = Graph.GetVariables(variableNames);
			_variablesCache = new GameVariables(Graph.GetSwitches(switchNames), variables);
		}
		return _variablesCache.Value;
	}
}




