using System;
using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class ListGenerator<TType> : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        if (context.CachedType.IsInterface || (context.CacheService.UsesDefaultOptions && context.CachedType.Type == typeof(List<TType>)))
            return context.GenerateMany<TType>();

        List<TType> list;
        try
        {
            list = context.CachedType.CreateInstance<List<TType>>();
        }
        catch (Exception)
        {
            return context.GenerateMany<TType>();
        }

        List<TType> items = context.GenerateMany<TType>();

        foreach (TType item in items)
        {
            list.Add(item);
        }

        return list;
    }
}