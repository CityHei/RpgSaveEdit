using System.Windows.Controls;

namespace RpgMakerSaveEdit;

internal static class WpfExtensions
{
	public static void ForceCommitEdit(this DataGrid dataGrid)
	{
		dataGrid.CommitEdit();
		dataGrid.CommitEdit();
	}
}
