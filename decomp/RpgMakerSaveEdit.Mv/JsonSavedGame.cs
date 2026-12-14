using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public abstract class JsonSavedGame : SavedGame
{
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
		string[] itemNames = System.GetItemNames(errorMessagesOut);
		string[] weaponNames = System.GetWeaponNames(errorMessagesOut);
		string[] armorNames = System.GetArmorNames(errorMessagesOut);
		foreach (MvInventory item in Graph.Items)
		{
			List<IGameValue<int>> list = new List<IGameValue<int>>();
			if (item.Items != null)
			{
				list.AddRange(item.Items.GetItems(itemNames, "Items"));
			}
			if (item.Weapons != null)
			{
				list.AddRange(item.Weapons.GetItems(weaponNames, "Weapons"));
			}
			if (item.Armors != null)
			{
				list.AddRange(item.Armors.GetItems(armorNames, "Armors"));
			}
			yield return list;
		}
	}

	public override IReadOnlyList<IGameValue<int>> GetParty()
	{
		string[] classNames = System.GetClassNames();
		return Graph.GetParty(classNames);
	}

	public override GameVariables GetVariables()
	{
		System.GetVariableNames(out var variableNames, out var switchNames);
		IReadOnlyList<IGameValue<int>> variables = Graph.GetVariables(variableNames);
		return new GameVariables(Graph.GetSwitches(switchNames), variables);
	}
}
