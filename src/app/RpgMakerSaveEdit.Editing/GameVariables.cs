using System.Collections.Generic;

namespace RpgMakerSaveEdit.Editing;

public struct GameVariables
{
	public IReadOnlyList<IGameValue<bool>> Switches;

	public IReadOnlyList<IGameValue<int>> Variables;

	public GameVariables(IReadOnlyList<IGameValue<bool>> switches, IReadOnlyList<IGameValue<int>> variables)
	{
		Switches = switches;
		Variables = variables;
	}
}
