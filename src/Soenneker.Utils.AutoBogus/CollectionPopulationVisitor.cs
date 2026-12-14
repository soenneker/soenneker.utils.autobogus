using System;
using System.Collections;
using System.Collections.Generic;
using Soenneker.Gen.Reflection;

namespace Soenneker.Utils.AutoBogus;

internal sealed class CollectionPopulationVisitor : IGeneratedTypeVisitor<Func<object, ICollection, bool>>, IGeneratedTypePairVisitor<Func<object, ICollection, bool>>
{
    internal static readonly CollectionPopulationVisitor Instance = new();

    public Func<object, ICollection, bool> Visit<T>() => static (instance, source) =>
    {
        if (source.GetType() != typeof(List<T>)) return false;
        var destination = (List<T>)instance;
        destination.AddRange((List<T>)source);
        return true;
    };

    // Dictionary already imposes its key constraint on the closed member's type.
#pragma warning disable CS8714
    public Func<object, ICollection, bool> Visit<TKey, TValue>() => static (instance, source) =>
    {
        if (source.GetType() != typeof(Dictionary<TKey, TValue>)) return false;
        var dictionary = (Dictionary<TKey, TValue>)source;
        var destination = (Dictionary<TKey, TValue>)instance;
        destination.EnsureCapacity(checked(destination.Count + dictionary.Count));
        foreach (KeyValuePair<TKey, TValue> pair in dictionary)
            destination.Add(pair.Key, pair.Value);
        return true;
    };
#pragma warning restore CS8714
}
