using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Mv;

public class MvList : MvObject, IEnumerable<MvObject>, IEnumerable
{
	private class Proxy<T> : IGameValue<T>
	{
		public string Name { get; }

		public GameValueGrouping Group { get; set; }

		public T Value
		{
			get
			{
				return (T)Owner.Wrapped[Index];
			}
			set
			{
				Owner.Wrapped[Index] = value;
			}
		}

		private MvList Owner { get; }

		private int Index { get; }

		public Proxy(string name, int index, MvList owner)
		{
			Name = name;
			Index = index;
			Owner = owner;
		}
	}

	public List<object> Wrapped { get; }

	public int Count => Wrapped.Count;

	public MvObject this[int index] => MvObject.Create(Wrapped[index]);

	public MvList(List<object> wrapped)
	{
		Wrapped = wrapped;
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public IEnumerator<MvObject> GetEnumerator()
	{
		return Wrapped.Select(MvObject.Create).GetEnumerator();
	}

	public void GrowToSize(int length, object newValue)
	{
		while (Wrapped.Count < length)
		{
			Wrapped.Add(newValue);
		}
	}

	public IGameValue<T> GetEditableValue<T>(string name, int index, GameValueGrouping grouping = null)
	{
		return new Proxy<T>(name, index, this)
		{
			Group = grouping
		};
	}
}
