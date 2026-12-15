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
        if (context.CurrentType.IsInterface || (context.CacheService.UsesDefaultOptions && context.CurrentType.Type == typeof(List<TType>)))
            return context.GenerateMany<TType>();

        List<TType> list;
        try
        {
            list = context.CurrentType.CreateInstance<List<TType>>() ?? throw new System.InvalidOperationException("Could not construct the requested type.");
        }
        catch (Exception)
        {
            return context.GenerateMany<TType>();
        }

        list.AddRange(context.GenerateMany<TType>());

        return list;
    }
}