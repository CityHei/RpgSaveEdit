using System.ComponentModel;
using System.Windows.Data;

namespace RpgMakerSaveEdit;

internal class Filterer<T>
{
	private readonly ICollectionView collectionView;

	private T filterValue;

	public T FilterValue
	{
		get
		{
			return filterValue;
		}
		set
		{
			filterValue = value;
			collectionView.Refresh();
		}
	}

	public Filterer(ICollectionView collectionView, T initialValue)
	{
		this.collectionView = collectionView;
		filterValue = initialValue;
	}

	public Binding CreateBinding()
	{
		return new Binding("FilterValue")
		{
			Delay = 200,
			Mode = BindingMode.TwoWay,
			UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
			Source = this
		};
	}
}
