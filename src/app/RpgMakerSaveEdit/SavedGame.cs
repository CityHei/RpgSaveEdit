using System.Collections.Generic;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

public abstract class SavedGame
{
	private bool _backupTaken;

	public IFile File { get; }

	/// <summary>Set once per session when the first write leaves a .bak beside the save.</summary>
	public string LastBackupPath { get; private set; }

	public abstract bool CanEditVariables { get; }

	protected SavedGame(IFile file)
	{
		File = file;
	}

	public abstract void Save();

	/// <summary>
	/// The one way bytes reach the disk: a sibling temp file swapped in atomically, with a .bak of the
	/// previous contents taken on this instance's first write so a bad edit stays reversible.
	/// </summary>
	protected void WriteContents(byte[] data)
	{
		string backup = File.ReplaceContents(data, !_backupTaken);
		_backupTaken = true;
		if (backup != null)
		{
			LastBackupPath = backup;
		}
	}

	public abstract IReadOnlyList<IGameValue<int>> GetParty();

	public abstract GameVariables GetVariables();

	public abstract IEnumerable<IReadOnlyList<IGameValue<int>>> GetItems(IList<string> errorMessagesOut);

	/// <summary>Warm caches off the UI thread (database JSON, translation tables).</summary>
	public virtual void Prepare()
	{
	}
}

