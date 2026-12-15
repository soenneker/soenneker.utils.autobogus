using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;
using Soenneker.Utils.AutoBogus.Generators.Types.Immutables;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class CollectionGeneratorVisitor : IGeneratedGenericTypeVisitor<IAutoFakerGenerator?>
{
    internal static readonly CollectionGeneratorVisitor Instance = new();

    public IAutoFakerGenerator? Visit<T>(Type definition)
    {
        if (definition == typeof(List<>) || definition == typeof(IList<>)) return new ListGenerator<T>();
        if (definition == typeof(HashSet<>) || definition == typeof(ISet<>) || definition == typeof(IReadOnlySet<>)) return new SetGenerator<T>();
        if (definition == typeof(Collection<>) || definition == typeof(ICollection<>)) return new CollectionGenerator<T>();
        if (definition == typeof(ReadOnlyCollection<>) || definition == typeof(IReadOnlyCollection<>)) return new ReadOnlyCollectionGenerator<T>();
        if (definition == typeof(ImmutableList<>) || definition == typeof(IImmutableList<>)) return new ImmutableListGenerator<T>();
        if (definition == typeof(ImmutableArray<>)) return new ImmutableArrayGenerator<T>();
        if (definition == typeof(IEnumerable<>)) return new EnumerableGenerator<T>();
        return null;
    }

    public IAutoFakerGenerator? Visit<TKey, TValue>(Type definition)
    {
        // The visitor accepts arbitrary type pairs. These factories only insert keys after filtering out nulls.
#pragma warning disable CS8714
        if (definition == typeof(Dictionary<,>) || definition == typeof(IDictionary<,>) || definition == typeof(SortedList<,>))
            return new DictionaryGenerator<TKey, TValue>();
        if (definition == typeof(ReadOnlyDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
            return new ReadOnlyDictionaryGenerator<TKey, TValue>();
        if (definition == typeof(ImmutableDictionary<,>) || definition == typeof(IImmutableDictionary<,>))
            return new ImmutableDictionaryGenerator<TKey, TValue>();
#pragma warning restore CS8714
        return null;
    }
}
