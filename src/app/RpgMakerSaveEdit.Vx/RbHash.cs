using System.Collections.Generic;

namespace RpgMakerSaveEdit.Vx;

public class RbHash
{
	public KeyValuePair<object, object>[] KeyValuePairs { get; }

	public KeyValuePair<object, object> this[int index] => KeyValuePairs[index];

	public RbHash(params KeyValuePair<object, object>[] keyValuePairs)
	{
		KeyValuePairs = keyValuePairs;
	}
}
