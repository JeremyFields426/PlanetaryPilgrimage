using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class ListUtils
{
    public static List<V2> Map<V1, V2>(this IEnumerable<V1> aList, Func<V1, V2> fnConversion)
    {
        List<V2> aConvertedList = new();

        foreach (V1 value in aList)
        {
            aConvertedList.Add(fnConversion(value));
        }

        return aConvertedList;
    }

    public static List<V> Filter<V>(this IEnumerable<V> aList, Func<V, bool> fnPredicate)
    {
        List<V> aFilteredList = new();

        foreach (V value in aList)
        {
            if (fnPredicate(value))
            {
                aFilteredList.Add(value);
            }
        }

        return aFilteredList;
    }

    public static List<V2> FilterMap<V1, V2>(this IEnumerable<V1> aList, Func<V1, V2> fnConversion, Func<V2, bool> fnPredicate)
    {
        List<V2> aFilteredList = new();

        foreach (V1 value in aList)
        {
            V2 convertedValue = fnConversion(value);

            if (fnPredicate(convertedValue))
            {
                aFilteredList.Add(convertedValue);
            }
        }

        return aFilteredList;
    }

    public static void AddOrCreate<K, V>(this Dictionary<K, List<V>> aDictionary, K key, V value)
    {
        if (aDictionary.TryGetValue(key, out List<V> aValues))
        {
            aValues.Add(value);
        }
        else
        {
            aDictionary.Add(key, new List<V>() { value });
        }
    }

    public static void Remove<K, V>(this Dictionary<K, List<V>> aDictionary, K key, V value)
    {
        if (aDictionary.TryGetValue(key, out List<V> aValues))
        {
            aValues.Remove(value);
        }
    }

    public static List<V> GetOrCreate<K, V>(this Dictionary<K, List<V>> aDictionary, K key)
    {
        if (!aDictionary.TryGetValue(key, out List<V> aValues))
        {
            aValues = new();
            aDictionary.Add(key, aValues);
        }

        return aValues;
    }

    public static void RemoveRange<T>(this ICollection<T> collection, IEnumerable<T> aItems)
    {
        foreach (var item in aItems)
        {
            collection.Remove(item);
        }
    }

    public static V GetRandomItem<K, V>(Dictionary<K, V> aDict)
    {
        return GetRandomItem(aDict.Values.ToList());
    }

    public static T GetRandomItem<T>(List<T> aList)
    {
        if (aList.Count == 0) { return default; }

        return aList[UnityEngine.Random.Range(0, aList.Count)];
    }
}

public class WeightedItem<T>
{
    public readonly T Item;
    public readonly float Weight;
    public float CumulativeWeight;
    public float HitChance;

    public WeightedItem(T item, float weight)
    {
        Item = item;
        Weight = weight;
    }
}

public class WeightedList<T>
{
    float TotalWeight = 0;
    readonly List<WeightedItem<T>> WeightedItems = new();
    readonly Func<T, float> GetWeightFn;
    readonly Action<T, float> SetHitChanceFn;

    public WeightedList(List<T> aItems, Func<T, float> fnGetWeight, Action<T, float> fnSetHitChance)
    {
        GetWeightFn = fnGetWeight;
        SetHitChanceFn = fnSetHitChance;

        foreach (T item in aItems)
        {
            Add(item);
        }
    }

    public void Add(T item)
    {
        WeightedItems.Add(new(item, GetWeightFn(item)));

        RecomputeCumaltiveWeight();
    }

    public void Remove(T item)
    {
        WeightedItems.RemoveAll((other) => other.Item.Equals(item));

        RecomputeCumaltiveWeight();
    }

    void RecomputeCumaltiveWeight()
    {
        TotalWeight = 0f;

        WeightedItems.OrderBy((item) => item.Weight);
        foreach (WeightedItem<T> item in WeightedItems)
        {
            item.CumulativeWeight = item.Weight + TotalWeight;
            TotalWeight += item.Weight;
        }

        foreach (WeightedItem<T> weightedItem in WeightedItems)
        {
            weightedItem.HitChance = MathUtils.Round(weightedItem.Weight / TotalWeight * 100f, 2);
            SetHitChanceFn(weightedItem.Item, weightedItem.HitChance);
        }
    }

    public T GetRandomItem()
    {
        if (WeightedItems.Count == 0) { return default; }

        float fRandomWeight = UnityEngine.Random.Range(1, TotalWeight);
        foreach (WeightedItem<T> weightedItem in WeightedItems)
        {
            if (fRandomWeight <= weightedItem.CumulativeWeight)
            {
                return weightedItem.Item;
            }
        }

        return default;
    }

    public float GetHitChance(T item)
    {
        foreach (WeightedItem<T> weightedItem in WeightedItems)
        {
            if (weightedItem.Item.Equals(item))
            {
                return weightedItem.HitChance;
            }
        }

        return 0f;
    }

    public float GetTotalHitChance()
    {
        return WeightedItems.Sum((item) => item.HitChance);
    }

    public int Count => WeightedItems.Count;
}