using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

public abstract class SavedGame
{
	public IFile File { get; }

	public abstract bool CanEditVariables { get; }

	protected SavedGame(IFile file)
	{
		File = file;
	}

	public abstract void Save();

	public abstract IReadOnlyList<IGameValue<int>> GetParty();

	public abstract GameVariables GetVariables();

	public abstract IEnumerable<IReadOnlyList<IGameValue<int>>> GetItems(IList<string> errorMessagesOut);

	/// <summary>Warm caches off the UI thread (database JSON, translation tables).</summary>
	public virtual void Prepare()
	{
	}
}

