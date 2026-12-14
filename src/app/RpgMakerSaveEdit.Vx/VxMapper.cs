using System;
using System.Collections.Generic;
using System.Linq;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Vx;

public class VxMapper
{
	private static readonly Dictionary<string, string> VxBonusStatMappings;

	public static List<RbIntegerProxy> GetMappings(params object[] graph)
	{
		List<RbIntegerProxy> list = new List<RbIntegerProxy>();
		GetParty(graph, list);
		GetActors(graph, list);
		return list;
	}

	public static string[] GetSwitchNames(object graph)
	{
		return GetVariableNames(graph, "@switches");
	}

	public static string[] GetVariableNames(object graph)
	{
		return GetVariableNames(graph, "@variables");
	}

	public static Tuple<RbArray, IReadOnlyList<IGameValue<bool>>> GetSwitches(object[] graph, params string[] switchNames)
	{
		RbObject rbObject = FindAll("Game_Switches", graph).FirstOrDefault();
		if (rbObject == null || !rbObject.TryGetMember<RbArray>("@data", out var value))
		{
			// A save whose game never touched a switch carries no Game_Switches object at all.
			// The switches page already has an empty state for this case; throwing here used to
			// take the whole editor down the moment the tab was clicked. Item1 stays null and the
			// caller must not register it as a patch target.
			return Tuple.Create<RbArray, IReadOnlyList<IGameValue<bool>>>(null, new List<IGameValue<bool>>());
		}
		object[] switches = value.Value;
		IReadOnlyList<IGameValue<bool>> item = RpgSwitches.Create(ref switches, 0, switchNames);
		value.Value = switches;
		return Tuple.Create(value, item);
	}

	public static IReadOnlyList<RbIntegerProxy> GetVariables(object[] graph, params string[] variableNames)
	{
		List<RbIntegerProxy> list = new List<RbIntegerProxy>();
		RbObject rbObject = FindAll("Game_Variables", graph).FirstOrDefault();
		if (rbObject != null && rbObject.TryGetMember<RbArray>("@data", out var value))
		{
			for (int i = 0; i < variableNames.Length && i < value.Length; i++)
			{
				string text = variableNames[i];
				RbInteger rbInteger = value[i] as RbInteger;
				if (!string.IsNullOrEmpty(text) && rbInteger != null)
				{
					list.Add(new RbIntegerProxy($"{i}: {text}", rbInteger));
				}
			}
		}
		return list;
	}

	public static string[] GetItemNames(object[] graph)
	{
		RbArray rbArray = (RbArray)graph[0];
		string[] array = new string[rbArray.Length];
		for (int i = 0; i < rbArray.Length; i++)
		{
			if (rbArray[i] is RbObject rbObject && rbObject.TryGetString("@name", out var str))
			{
				array[i] = str;
			}
		}
		return array;
	}

	public static Tuple<IReadOnlyList<IGameValue<int>>, ICollection<PatchableItems>> GetItems(object[] graph, string[] itemNames, string[] weaponNames, string[] armorNames)
	{
		RbObject party = FindAll("Game_Party", graph).First();
		Tuple<RpgItems, PatchableItems> items = GetItems(party, new GameValueGrouping("Items"), itemNames, "@items");
		Tuple<RpgItems, PatchableItems> items2 = GetItems(party, new GameValueGrouping("Weapons"), weaponNames, "@weapons");
		Tuple<RpgItems, PatchableItems> items3 = GetItems(party, new GameValueGrouping("Armors"), armorNames, "@armors");
		List<IGameValue<int>> list = new List<IGameValue<int>>();
		list.AddRange(items.Item1.GetModel(0));
		list.AddRange(items2.Item1.GetModel(0));
		list.AddRange(items3.Item1.GetModel(0));
		ICollection<PatchableItems> item = new PatchableItems[3] { items.Item2, items2.Item2, items3.Item2 };
		return Tuple.Create((IReadOnlyList<IGameValue<int>>)list, item);
	}

	private static Tuple<RpgItems, PatchableItems> GetItems(RbObject party, GameValueGrouping group, string[] itemNames, string member)
	{
		if (party.TryGetMember<RbHash>(member, out var value))
		{
			List<KeyValuePair<object, object>> list = new List<KeyValuePair<object, object>>();
			KeyValuePair<object, object>[] keyValuePairs = value.KeyValuePairs;
			for (int i = 0; i < keyValuePairs.Length; i++)
			{
				KeyValuePair<object, object> keyValuePair = keyValuePairs[i];
				if (keyValuePair.Key is RbInteger rbInteger && keyValuePair.Value is RbInteger rbInteger2)
				{
					list.Add(new KeyValuePair<object, object>(rbInteger.Value, rbInteger2.Value));
				}
			}
			RpgItems rpgItems = RpgItems.Create(list, group, itemNames);
			return Tuple.Create(rpgItems, new PatchableItems(party.GetMemberOffset(member), rpgItems));
		}
		throw new InvalidOperationException("Could not find " + member + " in party.");
	}

	private static string[] GetVariableNames(object graph, string key)
	{
		object[] array = (FindAll("RPG::System", graph).FirstOrDefault()?[key] as RbArray)?.Value;
		if (array == null)
		{
			return null;
		}
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] is byte[] array3 && array3.Length != 0)
			{
				array2[i] = Encoding.Utf8.GetString(array3);
			}
		}
		return array2;
	}

	private static void GetParty(object[] graph, List<RbIntegerProxy> mappings)
	{
		GameValueGrouping gameValueGrouping = new GameValueGrouping("Party");
		foreach (RbObject item in FindAll("Game_Party", graph))
		{
			if (item["@gold"] is RbInteger proxiedValue)
			{
				mappings.Add(new RbIntegerProxy("Gold", gameValueGrouping, proxiedValue));
			}
		}
	}

	private static void GetActors(object[] graph, List<RbIntegerProxy> mappings)
	{
		IReadOnlyCollection<RbObject> source = FindAll("Game_Actors", graph);
		IReadOnlyCollection<RbObject> readOnlyCollection = FindAll("Game_Actor", source.ToArray());
		if (readOnlyCollection.Count == 0)
		{
			readOnlyCollection = FindAll("Game_Actor", graph);
		}
		foreach (RbObject item in readOnlyCollection)
		{
			if (!item.TryGetString("@name", out var str) && !item.TryGetString("@nickname", out str))
			{
				continue;
			}
			GameValueGrouping gameValueGrouping = new GameValueGrouping(str);
			if (!item.TryGetMember<object>("@exp", out var value))
			{
				continue;
			}
			RbInteger rbInteger = value as RbInteger;
			RbHash rbHash = value as RbHash;
			if (rbInteger != null)
			{
				mappings.Add(new RbIntegerProxy("XP", gameValueGrouping, rbInteger));
			}
			else if (rbHash != null)
			{
				KeyValuePair<object, object>[] keyValuePairs = rbHash.KeyValuePairs;
				for (int i = 0; i < keyValuePairs.Length; i++)
				{
					KeyValuePair<object, object> keyValuePair = keyValuePairs[i];
					if (keyValuePair.Value is RbInteger proxiedValue)
					{
						mappings.Add(new RbIntegerProxy($"Class {keyValuePair.Key} XP", gameValueGrouping, proxiedValue));
					}
				}
			}
			GetBonusStats(mappings, item, gameValueGrouping);
		}
	}

	private static void GetBonusStats(List<RbIntegerProxy> mappings, RbObject character, GameValueGrouping characterGroup)
	{
		if (character.TryGetMember<RbArray>("@param_plus", out var value) && value.Length == RpgStats.Names.Length)
		{
			for (int i = 0; i < value.Length; i++)
			{
				if (value[i] is RbInteger proxiedValue)
				{
					string text = RpgStats.Names[i];
					mappings.Add(new RbIntegerProxy("Bonus " + text, characterGroup, proxiedValue));
				}
			}
		}
		foreach (KeyValuePair<string, string> vxBonusStatMapping in VxBonusStatMappings)
		{
			if (character.TryGetMember<RbInteger>(vxBonusStatMapping.Key, out var value2))
			{
				mappings.Add(new RbIntegerProxy(vxBonusStatMapping.Value, characterGroup, value2));
			}
		}
	}

	private static IReadOnlyCollection<RbObject> FindAll(string className, object graph)
	{
		List<RbObject> results = new List<RbObject>();
		Search(graph);
		return results;
		void Search(object o)
		{
			if (o is RbObject rbObject)
			{
				if (rbObject.ClassName == className)
				{
					results.Add(rbObject);
				}
				{
					foreach (object item in rbObject)
					{
						Search(item);
					}
					return;
				}
			}
			if (o is RbArray rbArray)
			{
				Search(rbArray.Value);
			}
			else if (o is RbHash { KeyValuePairs: var keyValuePairs })
			{
				foreach (KeyValuePair<object, object> keyValuePair in keyValuePairs)
				{
					Search(keyValuePair.Value);
				}
			}
			else if (o is object[] array)
			{
				object[] array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					Search(array2[i]);
				}
			}
		}
	}

	static VxMapper()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary["@maxhp_plus"] = "Bonus HP";
		dictionary["@maxmp_plus"] = "Bonus MP";
		dictionary["@maxsp_plus"] = "Bonus MP";
		dictionary["@atk_plus"] = "Bonus ATK";
		dictionary["@def_plus"] = "Bonus DEF";
		dictionary["@spi_plus"] = "Bonus SPI";
		dictionary["@agi_plus"] = "Bonus AGI";
		dictionary["@dex_plus"] = "Bonus DEX";
		dictionary["@str_plus"] = "Bonus STR";
		dictionary["@agi_plus"] = "Bonus AGI";
		dictionary["@int_plus"] = "Bonus INT";
		VxBonusStatMappings = dictionary;
	}
}
