namespace RpgMakerSaveEdit.Vx;

public abstract class RbValue<TValue> : IPatchableRbValue
{
	public long StartPosition { get; }

	public long EndPosition { get; }

	public TValue Value { get; set; }

	protected RbValue(long startPosition, long endPosition)
	{
		StartPosition = startPosition;
		EndPosition = endPosition;
	}
}
