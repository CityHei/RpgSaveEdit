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
	public event Action<string> Message;

	public event Action MetaChanged;

	public abstract string PageTitle { get; }

	public abstract string PageMeta { get; }

	public abstract int NodeCount { get; }

	public bool IsBuilt { get; protected set; }

	public abstract void Build(SavedGame game);

	public virtual void Activate()
	{
	}

	protected void Report(string text)
	{
		Message?.Invoke(text);
	}

	protected void RaiseMeta()
	{
		MetaChanged?.Invoke();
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


