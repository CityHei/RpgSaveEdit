namespace RpgMakerSaveEdit.Mv;

public class MvString : MvObject
{
	public string Value { get; }

	public MvString(string value)
	{
		Value = value;
	}

	public static implicit operator string(MvString str)
	{
		return str.Value;
	}
}
