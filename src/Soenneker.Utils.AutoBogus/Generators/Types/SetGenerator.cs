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
            if (count == 0)
                return result;

            IValueGenerator<TType>? typed = AutoGenerateContextExtension.ResolveValueGenerator<TType>(context);
            for (int i = 0; i < count; i++)
            {
                TType? item = typed is null ? context.Generate<TType>() : typed.GenerateValue(context);
                if (item is not null)
                    result.Add(item);
            }
            return result;
        }
        else
        {
            try
            {
                set = Activator.CreateInstance(context.GenerateType) as ISet<TType> ?? new HashSet<TType>();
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