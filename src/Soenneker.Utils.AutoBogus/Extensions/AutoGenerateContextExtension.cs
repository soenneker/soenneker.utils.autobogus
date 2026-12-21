using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Soenneker.Utils.AutoBogus.Extensions;

/// <summary>
/// A class extending the <see cref="AutoFakerContext"/> class.
/// </summary>
public static class AutoGenerateContextExtension
{
    /// <summary>
    /// Generates an instance of type <typeparamref name="TType"/>.
    /// </summary>
    /// <typeparam name="TType">The instance type to generate.</typeparam>
    /// <param name="context">The <see cref="AutoFakerContext"/> instance for the current generate request.</param>
    /// <returns>The generated instance.</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static TType? Generate<TType>(this AutoFakerContext context)
    {
        CachedType cachedType = context.CacheService.Cache.GetCachedType(typeof(TType));

        // Set the generate type for the current request
        context.Setup(cachedType);

        // Get the type generator and return a value
        IAutoFakerGenerator generator = AutoFakerGeneratorFactory.GetGenerator(context);
        if (generator is IValueGenerator<TType> typed)
            return typed.GenerateValue(context);

        object? generatedInstance = generator.Generate(context);

        if (generatedInstance == null)
            return default;

        return (TType?)generatedInstance;
    }

    /// <summary>
    /// Generates a collection of instances of type <typeparamref name="TType"/>.
    /// </summary>
    /// <typeparam name="TType">The instance type to generate.</typeparam>
    /// <param name="context">The <see cref="AutoFakerContext"/> instance for the current generate request.</param>
    /// <param name="count">The number of instances to generate.</param>
    /// <returns>The generated collection of instances.</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static List<TType> GenerateMany<TType>(this AutoFakerContext context, int? count = null)
    {
        // When RecursiveDepth is 0 and we're generating nested items (stackCount > 0), return empty list
        if (context.Config.RecursiveDepth == 0 && context.TypesStack.Count > 0)
        {
            return [];
        }

        count ??= context.Config.RepeatCount;

        return GenerateMany<TType>(context, count.Value, false);
    }

    /// <summary>
    /// Generates an array of instances of type <typeparamref name="TType"/>.
    /// Items that generate as <see langword="null"/> are skipped (consistent with <see cref="GenerateMany{TType}(AutoFakerContext, int?)"/>).
    /// </summary>
    /// <returns>Generates an array of instances of type <typeparamref name="TType"/>. Items that generate as <see langword="null"/> are skipped (consistent with <see cref="GenerateMany{TType}(AutoFakerContext, int?)"/>).</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static TType[] GenerateArray<TType>(this AutoFakerContext context, int? count = null)
    {
        // When RecursiveDepth is 0 and we're generating nested items (stackCount > 0), return empty array
        if (context.Config.RecursiveDepth == 0 && context.TypesStack.Count > 0)
        {
            return [];
        }

        count ??= context.Config.RepeatCount;

        return GenerateArray<TType>(context, count.Value);
    }

    /// <summary>
    /// Generates a collection of unique instances of type <typeparamref name="TType"/>.
    /// </summary>
    /// <typeparam name="TType">The instance type to generate.</typeparam>
    /// <param name="context">The <see cref="AutoFakerContext"/> instance for the current generate request.</param>
    /// <param name="count">The number of instances to generate.</param>
    /// <returns>The generated collection of unique instances.</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static List<TType> GenerateUniqueMany<TType>(this AutoFakerContext context, int? count = null)
    {
        count ??= context.Config.RepeatCount;

        return GenerateMany<TType>(context, count.Value, true);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static List<TType> GenerateMany<TType>(AutoFakerContext context, int count, bool unique, int maxAttempts = 1, Func<TType?>? generate = null,
        IEqualityComparer<TType>? comparer = null)
    {
        if (count <= 0)
            return [];

        // Built-in value generators leave the context unchanged. Resolve them once per batch.
        IValueGenerator<TType>? typed = generate is null ? ResolveValueGenerator<TType>(context) : null;
        if (!unique)
        {
            var result = new List<TType>(count);

            for (var i = 0; i < count; i++)
            {
                TType? item = typed is not null ? typed.GenerateValue(context) : generate is null ? context.Generate<TType>() : generate();
                if (item is not null)
                    result.Add(item);
            }

            return result;
        }

        int totalAttempts = count + Math.Max(0, maxAttempts - 1);

        var set = new HashSet<TType>(count, comparer);

        var attempts = 0;
        while (set.Count < count && attempts < totalAttempts)
        {
            TType? item = typed is not null ? typed.GenerateValue(context) : generate is null ? context.Generate<TType>() : generate();
            if (item is not null)
                _ = set.Add(item);

            attempts++;
        }

        return set.Count == 0 ? [] : [..set];
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static TType[] GenerateArray<TType>(AutoFakerContext context, int count, Func<TType?>? generate = null)
    {
        if (count <= 0)
            return [];

        IValueGenerator<TType>? typed = generate is null ? ResolveValueGenerator<TType>(context) : null;
        // Non-nullable values always fill the entire array, including default values.
        if (default(TType) is not null)
        {
            TType[] values = GC.AllocateUninitializedArray<TType>(count);
            for (int i = 0; i < count; i++)
                values[i] = (typed is not null ? typed.GenerateValue(context) : generate is null ? context.Generate<TType>() : generate())!;
            return values;
        }

        TType[] rented = ArrayPool<TType>.Shared.Rent(count);
        var written = 0;

        try
        {
            for (var i = 0; i < count; i++)
            {
                TType? item = typed is not null ? typed.GenerateValue(context) : generate is null ? context.Generate<TType>() : generate();
                if (item is not null)
                    rented[written++] = item;
            }

            if (written == 0)
                return [];

            TType[] result = GC.AllocateUninitializedArray<TType>(written);
            rented.AsSpan(0, written).CopyTo(result);
            return result;
        }
        finally
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<TType>())
            {
                rented.AsSpan(0, written).Clear();
            }

            ArrayPool<TType>.Shared.Return(rented);
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static IValueGenerator<TType>? ResolveValueGenerator<TType>(AutoFakerContext context)
    {
        if (default(TType) is null)
            return null;

        CachedType cachedType = context.CacheService.Cache.GetCachedType(typeof(TType));
        context.Setup(cachedType);
        return AutoFakerGeneratorFactory.GetGenerator(context) as IValueGenerator<TType>;
    }
}
