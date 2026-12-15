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

        if (context.CurrentType.IsInterface || context.CurrentType.Type == typeof(HashSet<TType>))
        {
            int count = context.Config.RecursiveDepth == 0 && context.TypesStack.Count > 0 ? 0 : Math.Max(0, context.Config.RepeatCount);
            var result = new HashSet<TType>(count);
            for (int i = 0; i < count; i++)
            {
                TType? item = context.Generate<TType>();
                if (item is not null)
                    result.Add(item);
            }
            return result;
        }
        else
        {
            try
            {
                var type = context.CurrentType.Type!;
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