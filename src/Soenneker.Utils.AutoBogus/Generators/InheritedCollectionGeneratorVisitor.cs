using System;
using System.Collections.Generic;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class InheritedCollectionGeneratorVisitor : IGeneratedGenericTypeVisitor<IAutoFakerGenerator?>
{
    internal static readonly InheritedCollectionGeneratorVisitor Instance = new();

    public IAutoFakerGenerator? Visit<T>(Type definition)
    {
        if (definition == typeof(List<>)) return new ListGenerator<T>();
        if (definition == typeof(HashSet<>)) return new SetGenerator<T>();
        return null;
    }

    public IAutoFakerGenerator? Visit<TKey, TValue>(Type definition) =>
        definition == typeof(Dictionary<,>) ? CollectionGeneratorVisitor.Instance.Visit<TKey, TValue>(definition) : null;
}
