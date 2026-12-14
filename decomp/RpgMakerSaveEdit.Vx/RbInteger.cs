namespace RpgMakerSaveEdit.Vx;

public class RbInteger : RbValue<int>
{
	public RbInteger(int value, long startPosition, long endPosition)
		: base(startPosition, endPosition)
	{
		base.Value = value;
	}

	public override string ToString()
	{
		return base.Value.ToString();
	}
}
