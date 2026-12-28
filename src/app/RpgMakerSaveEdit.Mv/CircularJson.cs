using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace RpgMakerSaveEdit.Mv;

/// <summary>
/// Some MV/MZ games ship a patched JsonEx that keeps shared object graphs alive
/// (Game_Player referenced from tool data, a Game_Actor stored twice, cycles ...).
/// In the save file every object carries a numeric "@c" id, arrays are wrapped as
/// {"@c": id, "@a": [...]}, and a second occurrence of an object (or a cycle) is
/// written as {"@r": id}.
///
/// The editor wants a plain graph (arrays are lists, objects are dictionaries) and
/// relies on reference identity while editing, so Decode turns the tagged form into
/// that graph (objects referenced more than once become the same instance) and
/// Encode turns it back into the tagged form before the save is written.
/// </summary>
public static class CircularJson
{
	private sealed class RefMarker
	{
		public long Id;
	}

	private sealed class IdentityComparer : IEqualityComparer<object>
	{
		public static readonly IdentityComparer Instance = new IdentityComparer();

		public new bool Equals(object x, object y)
		{
			return object.ReferenceEquals(x, y);
		}

		public int GetHashCode(object obj)
		{
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	/// <summary>True when the parsed save JSON uses the @c/@a/@r tagging.</summary>
	public static bool IsTagged(object root)
	{
		return root is Dictionary<string, object> dictionary && dictionary.ContainsKey("@c");
	}

	public static object Decode(object root)
	{
		if (!IsTagged(root))
		{
			return root;
		}
		Dictionary<long, object> registry = new Dictionary<long, object>();
		object built = Build(root, registry);
		Resolve(built, registry, new HashSet<object>(IdentityComparer.Instance));
		return built;
	}

	private static object Build(object node, Dictionary<long, object> registry)
	{
		if (node is Dictionary<string, object> dictionary)
		{
			if (dictionary.Count == 1 && dictionary.TryGetValue("@r", out object refId))
			{
				return new RefMarker { Id = ToLong(refId) };
			}
			if (dictionary.TryGetValue("@a", out object arrayObject) && arrayObject is List<object> array)
			{
				// Array wrapper: {"@c": id, "@a": [...]}. The id belongs to the array itself.
				if (dictionary.TryGetValue("@c", out object arrayId))
				{
					registry[ToLong(arrayId)] = array;
				}
				for (int i = 0; i < array.Count; i++)
				{
					array[i] = Build(array[i], registry);
				}
				return array;
			}
			Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
			if (dictionary.TryGetValue("@c", out object id))
			{
				registry[ToLong(id)] = result;
			}
			foreach (KeyValuePair<string, object> pair in dictionary)
			{
				if (pair.Key == "@c")
				{
					continue;
				}
				result[pair.Key] = Build(pair.Value, registry);
			}
			return result;
		}
		if (node is List<object> list)
		{
			// A bare array does not occur in tagged output, but tolerate one.
			for (int i = 0; i < list.Count; i++)
			{
				list[i] = Build(list[i], registry);
			}
			return list;
		}
		return node;
	}

	private static void Resolve(object node, Dictionary<long, object> registry, HashSet<object> visited)
	{
		if (node is List<object> list)
		{
			if (!visited.Add(list))
			{
				return;
			}
			for (int i = 0; i < list.Count; i++)
			{
				object item = list[i];
				if (item is RefMarker marker)
				{
					item = Lookup(registry, marker);
					list[i] = item;
				}
				Resolve(item, registry, visited);
			}
			return;
		}
		if (node is Dictionary<string, object> dictionary)
		{
			if (!visited.Add(dictionary))
			{
				return;
			}
			// .NET Framework bumps the dictionary version even when an existing value is replaced,
			// so iterate over a copy of the keys while swapping references in place.
			foreach (string key in new List<string>(dictionary.Keys))
			{
				object item = dictionary[key];
				if (item is RefMarker marker)
				{
					item = Lookup(registry, marker);
					dictionary[key] = item;
				}
				Resolve(item, registry, visited);
			}
		}
	}

	private static object Lookup(Dictionary<long, object> registry, RefMarker marker)
	{
		if (registry.TryGetValue(marker.Id, out object target))
		{
			return target;
		}
		// Dangling reference: keep the marker visible instead of throwing away data.
		return new Dictionary<string, object> { { "@r", marker.Id } };
	}

	private static long ToLong(object value)
	{
		if (value is int num)
		{
			return num;
		}
		if (value is long num2)
		{
			return num2;
		}
		if (value is double num3)
		{
			return (long)num3;
		}
		long.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out long result);
		return result;
	}

	/// <summary>Turns a plain object graph into the @c/@a/@r form the patched JsonEx expects.</summary>
	public static object Encode(object root)
	{
		long nextId = 1;
		Dictionary<object, long> ids = new Dictionary<object, long>(IdentityComparer.Instance);
		return EncodeNode(root, ids, ref nextId);
	}

	private static object EncodeNode(object node, Dictionary<object, long> ids, ref long nextId)
	{
		if (node is Dictionary<string, object> dictionary)
		{
			if (ids.TryGetValue(dictionary, out long known))
			{
				return Reference(known);
			}
			long id = nextId++;
			ids[dictionary] = id;
			Dictionary<string, object> encoded = new Dictionary<string, object>(StringComparer.Ordinal);
			encoded["@c"] = id;
			foreach (KeyValuePair<string, object> pair in dictionary)
			{
				if (pair.Key == "@")
				{
					encoded["@"] = pair.Value;
					continue;
				}
				if (pair.Key.StartsWith("@", StringComparison.Ordinal))
				{
					// Metadata left over from a tagged save: the encoder writes its own.
					continue;
				}
				encoded[pair.Key] = EncodeNode(pair.Value, ids, ref nextId);
			}
			return encoded;
		}
		if (node is List<object> list)
		{
			if (ids.TryGetValue(list, out long known))
			{
				return Reference(known);
			}
			long id = nextId++;
			ids[list] = id;
			List<object> body = new List<object>(list.Count);
			for (int i = 0; i < list.Count; i++)
			{
				body.Add(EncodeNode(list[i], ids, ref nextId));
			}
			return new Dictionary<string, object>(StringComparer.Ordinal) { { "@c", id }, { "@a", body } };
		}
		return node;
	}

	private static Dictionary<string, object> Reference(long id)
	{
		return new Dictionary<string, object>(StringComparer.Ordinal) { { "@r", id } };
	}
}
