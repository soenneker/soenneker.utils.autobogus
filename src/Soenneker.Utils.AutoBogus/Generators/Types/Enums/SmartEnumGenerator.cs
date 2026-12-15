using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Properties;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using System;
using System.Collections;
using Soenneker.Reflection.Cache.Constructors;

namespace Soenneker.Utils.AutoBogus.Generators.Types.Enums;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class SmartEnumGenerator : IAutoFakerGenerator
{
    private readonly CachedType? _boundType;
    private readonly GeneratedTypePlan? _boundPlan;
    private readonly Lazy<(GeneratedCall? Compiled, CachedConstructor? Cached)>? _configuredBinding;

    private readonly Type? _listOwner;
    private readonly Func<object?>? _listGetter;

    internal SmartEnumGenerator() { }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Configured lookup selects the runtime constructor.")]
    internal SmartEnumGenerator(CachedType type, GeneratedTypePlan plan, bool configuredConstructor, Type? listOwner, Func<object?>? listGetter)
    {
        _boundType = type;
        _boundPlan = plan;
        _listOwner = listOwner;
        _listGetter = listGetter;
        if (!configuredConstructor) return;
        _configuredBinding = new(() =>
        {
            var selected = type.GetCachedConstructor(typeof(string), typeof(int));
            var compiled = selected?.ConstructorInfo is { } descriptor ? plan.ResolveCall(descriptor, includeNonPublic: true) : null;
            return (compiled, selected);
        }, System.Threading.LazyThreadSafetyMode.PublicationOnly);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        Type? modelType = context.CurrentType.Type;
        Type? declaringType = modelType;
        if (modelType == null)
            return null;

        bool bound = ReferenceEquals(_boundType, context.CurrentType);
        var plan = bound ? _boundPlan : GeneratedReflection.GetPlan(modelType);
        if (plan?.TryFindGenericBaseByNamePrefix("SmartEnum`2", StringComparison.CurrentCulture, out var compiledBase) == true)
            declaringType = compiledBase;
        else
        {
            while (declaringType != null && declaringType != typeof(object))
            {
                if (declaringType.IsGenericType && declaringType.Name.StartsWith("SmartEnum`2"))
                    break;

                declaringType = declaringType.BaseType;
            }
        }

        if (declaringType == null || declaringType == typeof(object))
            return null;

        var listValue = bound && _listGetter != null && ReferenceEquals(declaringType, _listOwner)
            ? _listGetter()
            : context.CacheService.Cache.GetCachedType(declaringType).GetCachedProperty("List")?.PropertyInfo?.GetValue(null);
        if (listValue is not IEnumerable values)
            return null;

        object? selectedValue = null;

        // Fast-path: indexed access without allocations
        if (values is IList list)
        {
            if (list.Count == 0)
                return null;

            selectedValue = list[Random.Shared.Next(list.Count)];
        }
        else
        {
            // Reservoir sampling: choose a random element in one pass without buffering
            var seen = 0;

            foreach (object? v in values)
            {
                if (v is null)
                    continue;

                seen++;

                if (Random.Shared.Next(seen) == 0)
                    selectedValue = v;
            }

            if (selectedValue is null)
                return null;
        }

        if (selectedValue == null) throw new NullReferenceException();
        if (plan?.IsInstanceOfType(selectedValue) ?? modelType.IsInstanceOfType(selectedValue))
            return selectedValue;

        // Attempt to create an instance of the derived type
        GeneratedCall? compiledConstructor = null;
        CachedConstructor? cachedConstructor = null;
        if (bound && _configuredBinding != null)
            (compiledConstructor, cachedConstructor) = _configuredBinding.Value;
        else
        {
            if (context.CacheService.UsesDefaultOptions && plan != null && (plan.Traits & GeneratedTypeTraits.ConstructedGenericType) == 0)
                compiledConstructor = plan.GetConstructor(typeof(string), typeof(int)) ?? plan.NonPublic.GetConstructor(typeof(string), typeof(int));
            if (compiledConstructor == null)
                cachedConstructor = context.CurrentType.GetCachedConstructor(typeof(string), typeof(int));
        }
        if (compiledConstructor == null && cachedConstructor == null)
            return null;

        // Retrieve Name and Value properties via reflection cache
        CachedType selectedCachedType = context.CacheService.Cache.GetCachedType(selectedValue.GetType());
        CachedProperty? nameProperty = selectedCachedType.GetCachedProperty("Name");
        CachedProperty? valueProperty = selectedCachedType.GetCachedProperty("Value");

        if (nameProperty?.TryGetValue(selectedValue, out object? nameObj) == true && nameObj is string name &&
            valueProperty?.TryGetValue(selectedValue, out object? valueObj) == true && valueObj is int value)
        {
            return compiledConstructor != null ? compiledConstructor.Invoke(null, name, value) : cachedConstructor!.Invoke(name, value);
        }

        return null;
    }


}
