using System;
using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class SetGenerator<TType> : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        ISet<TType> set;

        if (context.CachedType.IsInterface || context.CachedType.Type == typeof(HashSet<TType>))
        {
            set = new HashSet<TType>();
        }
        else
        {
            try
            {
                var type = context.CachedType.Type!;
                set = (ISet<TType>)Activator.CreateInstance(type)!;
            }
            catch //(Exception e)
            {
                set = new HashSet<TType>();
            }
        }

        List<TType> items = context.GenerateMany<TType>();

        for (var i = 0; i < items.Count; i++)
        {
            TType? item = items[i];
            set.Add(item);
        }

        return set;
    }
}