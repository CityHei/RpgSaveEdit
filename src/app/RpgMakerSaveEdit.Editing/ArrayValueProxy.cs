namespace RpgMakerSaveEdit.Editing;

public class ArrayValueProxy<TValue> : IGameValue<TValue>
{
	public string Name { get; }

	public GameValueGrouping Group { get; set; }

	public TValue Value
	{
		get
		{
			return (TValue)Array[Index];
		}
		set
		{
			Array[Index] = value;
		}
	}

	private int Index { get; }

	private object[] Array { get; }

	public ArrayValueProxy(string name, int index, object[] array)
	{
		Name = name;
		Index = index;
		Array = array;
	}

	public static bool TryCreate(string name, int index, object[] array, out ArrayValueProxy<TValue> proxy)
	{
		if (index < array.Length && array[index] is TValue)
		{
			proxy = new ArrayValueProxy<TValue>(name, index, array);
			return true;
		}
		proxy = null;
		return false;
	}
}
