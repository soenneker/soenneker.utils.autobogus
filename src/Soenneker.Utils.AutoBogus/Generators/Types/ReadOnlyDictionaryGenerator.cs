using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class ReadOnlyDictionaryGenerator<TKey, TValue> : IAutoFakerGenerator where TKey : notnull
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        Type generateType = context.CurrentType.Type!;

        if (context.CurrentType.IsInterface)
            generateType = typeof(Dictionary<TKey, TValue>);

        // Create an instance of a dictionary (public and non-public)
        IDictionary<TKey, TValue> items;

        if (context.CurrentType.IsInterface || generateType == typeof(Dictionary<TKey, TValue>) || generateType == typeof(ReadOnlyDictionary<TKey, TValue>))
        {
            items = new Dictionary<TKey, TValue>();
        }
        else
        {
            try
            {
                items = (IDictionary<TKey, TValue>?) context.CurrentType.CreateInstance() ?? throw new System.InvalidOperationException("Could not construct the requested type.");

                if (items == null)
                    items = new Dictionary<TKey, TValue>();
            }
            catch //(Exception e)
            {
                items = new Dictionary<TKey, TValue>();
            }
        }

        // Get a list of keys
        List<TKey> keys = context.GenerateUniqueMany<TKey>();

        int length = keys.Count;
        if (items is Dictionary<TKey, TValue> dictionary)
            dictionary.EnsureCapacity(length);

        for (var i = 0; i < length; i++)
        {
            TKey key = keys[i];

            // Get a matching value for the current key and add to the dictionary
            var value = context.Generate<TValue>();

            if (value != null)
            {
                items.Add(key, value);
            }
        }

        // Avoid Activator.CreateInstance(params object[]) allocation where possible.
        if (generateType == typeof(Dictionary<TKey, TValue>))
        {
            return items is Dictionary<TKey, TValue> d ? d : new Dictionary<TKey, TValue>(items);
        }

        if (generateType == typeof(ReadOnlyDictionary<TKey, TValue>))
        {
            return new ReadOnlyDictionary<TKey, TValue>(items);
        }

        var cachedGenType = context.CacheService.Cache.GetCachedType(generateType);

        // Prefer IDictionary<TKey,TValue> ctor; fall back to reflection if needed.
        var ctor = cachedGenType.GetCachedConstructor(typeof(IDictionary<TKey, TValue>));
        if (ctor != null)
            return ctor.Invoke(items) ?? throw new System.InvalidOperationException("Dictionary construction failed.");

        return Activator.CreateInstance(generateType, items) ?? throw new System.InvalidOperationException("Could not construct the requested type.");
    }
}