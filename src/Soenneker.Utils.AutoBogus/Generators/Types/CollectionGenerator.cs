using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class CollectionGenerator<TType> : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        Collection<TType> collection;

        if (context.CachedType.IsInterface || (context.CacheService.UsesDefaultOptions && context.CachedType.Type == typeof(Collection<TType>)))
        {
            return new Collection<TType>(context.GenerateMany<TType>());
        }
        else
        {
            try
            {
                collection = context.CachedType.CreateInstance<Collection<TType>>();
            }
            catch (Exception)
            {
                return new Collection<TType>(context.GenerateMany<TType>());
            }
        }

        List<TType> items = context.GenerateMany<TType>();

        for (var i = 0; i < items.Count; i++)
        {
            TType item = items[i];
            collection.Add(item);
        }

        return collection;
    }
}