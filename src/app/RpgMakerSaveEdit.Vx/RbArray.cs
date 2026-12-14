namespace RpgMakerSaveEdit.Vx;

public class RbArray : RbValue<object[]>
{
	public object this[int index] => base.Value[index];

	public int Length => base.Value.Length;

	public RbArray(object[] value, long startPosition, long endPosition)
		: base(startPosition, endPosition)
	{
		base.Value = value;
	}
}
