using System.Collections.Generic;
using System.Collections.Immutable;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types.Immutables;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class ImmutableDictionaryGenerator<TKey, TValue> : IAutoFakerGenerator where TKey : notnull
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        ImmutableDictionary<TKey, TValue>.Builder builder = ImmutableDictionary.CreateBuilder<TKey, TValue>();

        List<TKey> keys = context.GenerateUniqueMany<TKey>();
        int length = keys.Count;

        for (var i = 0; i < length; i++)
        {
            TKey key = keys[i];
            var value = context.Generate<TValue>();

            if (value != null)
            {
                builder[key] = value;
            }
        }

        return builder.ToImmutable();
    }
}