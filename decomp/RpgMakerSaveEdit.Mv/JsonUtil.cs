using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace RpgMakerSaveEdit.Mv;

public static class JsonUtil
{
	public static JavaScriptSerializer CreateSerializer()
	{
		return new JavaScriptSerializer
		{
			MaxJsonLength = 33554432
		};
	}

	public static object DeserializeMutable(string json)
	{
		return MakeMutable(CreateSerializer().DeserializeObject(json));
		static object MakeMutable(object value)
		{
			if (value is IDictionary<string, object> source)
			{
				return source.ToDictionary((KeyValuePair<string, object> kv) => kv.Key, (KeyValuePair<string, object> kv) => MakeMutable(kv.Value));
			}
			if (value is IList<object> source2)
			{
				return source2.Select(MakeMutable).ToList();
			}
			return value;
		}
	}
}
