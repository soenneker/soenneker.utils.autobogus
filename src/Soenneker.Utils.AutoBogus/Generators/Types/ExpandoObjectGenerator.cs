using System;
using System.Collections.Generic;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class ExpandoObjectGenerator : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        object instance = context.Instance ?? throw new System.InvalidOperationException("An expando instance is required.");

        // Snapshot before replacing values, which invalidates the original enumerator.
        var target = (IDictionary<string, object?>)instance;
        var properties = new List<KeyValuePair<string, object?>>(target.Count);
        foreach (KeyValuePair<string, object?> pair in target)
        {
            if (pair.Value != null)
                properties.Add(pair);
        }

        foreach (KeyValuePair<string, object?> property in properties)
        {
            if (property.Value is null) continue;
            CachedType cachedType = context.CacheService.Cache.GetCachedType(property.Value.GetType());
            context.Setup(context.CurrentType, cachedType, property.Key);

            if (cachedType.IsExpandoObject)
            {
                context.Instance = property.Value;
            }
            else
            {
                context.Instance = null;
            }

            // Generate the property values
            IAutoFakerGenerator generator = AutoFakerGeneratorFactory.GetGenerator(context);
            target[property.Key] = generator.Generate(context);
        }

        // Reset the instance context
        context.Instance = instance;

        return instance;
    }
}