using System;
using System.Collections.Generic;
using System.Windows.Controls;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

/// <summary>A page whose rows can be batch edited.</summary>
internal interface IBatchPage
{
	event Action SelectionChanged;

	int SelectedCount { get; }

	void ApplyValueToSelection(int value);

	void SelectAllVisible();

	void ClearSelection();
}

/// <summary>Base class for the four content pages.</summary>
internal abstract class PageView : Grid
{
	/// <summary>Status line text, plus whether it describes a change that belongs in 「本次改动」.</summary>
	public event Action<string, bool> Message;

	public event Action MetaChanged;

	/// <summary>Raised after the user changed stored values, so the window can mark the save dirty.</summary>
	public event Action Changed;

	public abstract string PageTitle { get; }

	public abstract string PageMeta { get; }

	public abstract int NodeCount { get; }

	public bool IsBuilt { get; protected set; }

	public abstract void Build(SavedGame game);

	/// <summary>Whether this page has a reversible edit waiting.</summary>
	public virtual bool CanUndo
	{
		get
		{
			return false;
		}
	}

	/// <summary>Reverts the most recent reversible edit. One step back per call.</summary>
	public virtual void Undo()
	{
	}

	/// <summary>Whether a step this page reverted can be applied again.</summary>
	public virtual bool CanRedo
	{
		get
		{
			return false;
		}
	}

	public virtual void Redo()
	{
	}

	/// <summary>How many reversible steps are waiting, so the window can name the page instead of shrugging.</summary>
	public virtual int UndoDepth
	{
		get
		{
			return 0;
		}
	}

	/// <summary>Called once the file has been written: what is on screen matches the disk again.</summary>
	public virtual void ClearEditedMarks()
	{
	}

	public virtual void Activate()
	{
	}

	/// <param name="logged">pass true only when the sentence describes values that actually changed.</param>
	protected void Report(string text, bool logged = false)
	{
		Message?.Invoke(text, logged);
	}

	protected void RaiseMeta()
	{
		MetaChanged?.Invoke();
	}

	/// <summary>Call for real edits only: refreshes the counter and flags the save as dirty.</summary>
	protected void RaiseEdited()
	{
		MetaChanged?.Invoke();
		Changed?.Invoke();
	}

	protected static string Sum(IEnumerable<IGameValue<int>> values)
	{
		long total = 0L;
		foreach (IGameValue<int> value in values)
		{
			try
			{
				total += value.Value;
			}
			catch
			{
			}
		}
		return total.ToString("N0");
	}
}


