using System;
using System.Collections.Generic;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Enums;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;
using Soenneker.Utils.AutoBogus.Generators.Types.DataSets.Base;
using Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Base;
using Soenneker.Utils.AutoBogus.Services;
using Soenneker.Utils.AutoBogus.Utils;

namespace Soenneker.Utils.AutoBogus.Generators;

/// <summary>
/// Represents the auto faker generator factory.
/// </summary>
public static class AutoFakerGeneratorFactory
{
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static IAutoFakerGenerator GetGenerator(AutoFakerContext context)
    {
        // Attempt to get a cached generator first
        GeneratorService generatorService = context.Binder.GeneratorService;
        CachedType cachedType = context.CurrentType;

        IAutoFakerGenerator? cachedGenerator = generatorService.GetGenerator(cachedType);

        if (cachedGenerator != null)
            return cachedGenerator;

        IAutoFakerGenerator generator = CreateGenerator(context);

        // Handle overrides
        List<AutoFakerGeneratorOverride>? configOverrides = context.Config.Overrides;

        if (configOverrides != null)
        {
            AutoFakerGeneratorOverride? first = null;
            AutoFakerGeneratorOverride? second = null;
            List<AutoFakerGeneratorOverride>? remaining = null;

            for (var i = 0; i < configOverrides.Count; i++)
            {
                AutoFakerGeneratorOverride overrideCandidate = configOverrides[i];
                if (!overrideCandidate.CanOverride(context))
                    continue;

                if (first == null)
                    first = overrideCandidate;
                else if (second == null)
                    second = overrideCandidate;
                else
                    (remaining ??= new List<AutoFakerGeneratorOverride>(Math.Max(1, configOverrides.Count - 2))).Add(overrideCandidate);
            }

            if (first != null)
            {
                IAutoFakerGenerator newOverrideGenerator = second == null
                    ? new SingleOverrideInvoker(generator, first)
                    : new AutoFakerGeneratorOverrideInvoker(generator, first, second, remaining);
                generatorService.SetGenerator(cachedType, newOverrideGenerator);
                return newOverrideGenerator;
            }
        }

        generatorService.SetGenerator(cachedType, generator);
        return generator;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static IAutoFakerGenerator CreateGenerator(AutoFakerContext context)
    {
        CachedType cachedType = context.CurrentType;

        IAutoFakerGenerator? fundamentalGenerator = context.Binder.GeneratorService.GetFundamentalGenerator(cachedType);

        if (fundamentalGenerator != null)
            return fundamentalGenerator;

        // Need check if the type is an in/out parameter and adjusted accordingly
        if (cachedType.IsByRef)
        {
            cachedType = cachedType.GetCachedElementType() ?? throw new InvalidOperationException("Missing element type.");
        }

        var modelType = context.CacheService.UsesDefaultOptions ? cachedType.Type : null;
        if (modelType != null && cachedType.IsGenericType &&
            GeneratedReflection.TryVisitGenericArguments(modelType, CollectionGeneratorVisitor.Instance, out var collection) && collection != null)
            return collection;

        var plan = modelType != null ? GeneratedReflection.GetPlan(modelType) : null;

        if (plan != null && !cachedType.IsGenericType &&
            plan.TryVisitBaseArguments(true, InheritedCollectionGeneratorVisitor.Instance, out var inherited) && inherited != null)
            return inherited;

        // Do some type -> generator mapping
        if (cachedType.IsArray)
        {
            if (plan?.TryVisitElementType(ArrayGeneratorVisitor.Instance, out var array) == true)
                return array;
            cachedType = cachedType.GetCachedElementType() ?? throw new InvalidOperationException("Missing element type.");
            return CreateGenericGenerator(CachedTypeService.ArrayGenerator.Value, cachedType);
        }

        if (cachedType.IsEnum)
        {
            if (plan?.TryVisitEnum(EnumGeneratorVisitor.Instance, out var enumGenerator) == true)
                return enumGenerator;
            return CreateGenericGenerator(CachedTypeService.EnumGenerator.Value, cachedType);
        }

        if (cachedType.IsNullable)
        {
            if (plan?.TryVisitNullableUnderlyingType(NullableGeneratorVisitor.Instance, out var nullableGenerator) == true)
                return nullableGenerator;
            cachedType = cachedType.GetCachedGenericArguments()![0];
            return CreateGenericGenerator(CachedTypeService.NullableGenerator.Value, cachedType);
        }

        // Check if an expando object needs to generator
        // This actually means an existing dictionary needs to be populated
        if (cachedType.IsExpandoObject)
        {
            return new ExpandoObjectGenerator();
        }

        if (cachedType.IsWeakReference)
        {
            cachedType = cachedType.GetCachedGenericArguments()![0];
            return CreateGenericGenerator(CachedTypeService.WeakReferenceGenerator.Value, cachedType);
        }

        (CachedType? collectionType, GenericCollectionType? genericCollectionType) = GenericTypeUtil.GetGenericCollectionType(cachedType, plan);

        if (collectionType != null)
        {
            if (genericCollectionType != GenericCollectionType.Enumerable && collectionType.Type is { } contract &&
                plan?.TryVisitInterfaceArguments(contract, CollectionGeneratorVisitor.Instance, out var specialized) == true && specialized != null)
                return specialized;

            // For generic types we need to interrogate the inner types
            CachedType[] generics = collectionType.GetCachedGenericArguments()!;

            switch (genericCollectionType)
            {
                case GenericCollectionType.ImmutableList:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.ImmutableListGenerator.Value, elementType);
                }
                case GenericCollectionType.ImmutableArray:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.ImmutableArrayGenerator.Value, elementType);
                }
                case GenericCollectionType.ReadOnlyDictionary:
                {
                    CachedType keyType = generics[0];
                    CachedType valueType = generics[1];

                    return CreateGenericGenerator(CachedTypeService.ReadOnlyDictionaryGenerator.Value, keyType, valueType);
                }
                case GenericCollectionType.ImmutableDictionary:
                {
                    CachedType keyType = generics[0];
                    CachedType valueType = generics[1];

                    return CreateGenericGenerator(CachedTypeService.ImmutableDictionaryGenerator.Value, keyType, valueType);
                }
                case GenericCollectionType.Dictionary:
                case GenericCollectionType.SortedList:
                {
                    CachedType keyType = generics[0];
                    CachedType valueType = generics[1];

                    return CreateGenericGenerator(CachedTypeService.DictionaryGenerator.Value, keyType, valueType);
                }
                case GenericCollectionType.ReadOnlyCollection:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.ReadOnlyCollectionGenerator.Value, elementType);
                }
                case GenericCollectionType.Collection:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.CollectionGenerator.Value, elementType);
                }
                case GenericCollectionType.ReadOnlyList:
                case GenericCollectionType.List:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.ListGenerator.Value, elementType);
                }
                case GenericCollectionType.Set:
                {
                    CachedType elementType = generics[0];
                    return CreateGenericGenerator(CachedTypeService.SetGenerator.Value, elementType);
                }
                case GenericCollectionType.Enumerable:
                {
                    if (collectionType == cachedType)
                    {
                        // Not a full list type, we can't fake it if it's anything other than
                        // the actual IEnumerable<T> interface itself.
                        CachedType elementType = generics[0];
                        return CreateGenericGenerator(CachedTypeService.EnumerableGenerator.Value, elementType);
                    }

                    break;
                }
            }
        }

        // Both DataTable and DataSet derive from MarshalByValueComponent.
        if (plan?.BaseType != typeof(object))
        {
            if (BaseDataTableGenerator.TryCreateGenerator(context, cachedType, out var dataTableGenerator))
                return dataTableGenerator;
            if (BaseDataSetGenerator.TryCreateGenerator(context, cachedType, out var dataSetGenerator))
                return dataSetGenerator;
        }

        if (cachedType.IsEnumValue)
        {
            if (plan?.GetMember("List", System.Reflection.MemberTypes.Property)?.StaticPropertyGetter != null &&
                cachedType.GetCachedProperty("List")?.PropertyInfo is { } property && GeneratedReflection.ResolveStaticGetter(property) is { } getter)
                return new Types.Enums.EnumValuesGenerator(cachedType, getter);
            return GeneratorService.GetEnumValuesGenerator();
        }

        if (cachedType.IsIntellenum)
        {
            return GeneratorService.GetIntellenumGenerator();
        }

        if (cachedType.IsSmartEnum)
        {
            var enumPlan = plan ?? (cachedType.Type is { } type ? GeneratedReflection.GetPlan(type) : null);
            if (enumPlan != null && ReferenceEquals(context.CurrentType, cachedType))
            {
                System.Type? listOwner = null;
                System.Func<object?>? getter = null;
                if (enumPlan.TryFindGenericBaseByNamePrefix("SmartEnum`2", System.StringComparison.CurrentCulture, out listOwner) &&
                    listOwner != null && context.CacheService.Cache.GetCachedType(listOwner).GetCachedProperty("List")?.PropertyInfo is { } selected)
                    getter = GeneratedReflection.ResolveStaticGetter(selected);
                if (getter != null || !context.CacheService.UsesDefaultOptions)
                    return new Types.Enums.SmartEnumGenerator(cachedType, enumPlan, !context.CacheService.UsesDefaultOptions, listOwner, getter);
            }
            return GeneratorService.GetSmartEnumGenerator();
        }

        if (plan?.TryVisit(TypeGeneratorVisitor.Instance, out var generator) == true)
            return generator;

        return CreateGenericGenerator(CachedTypeService.TypeGenerator.Value, cachedType);
    }

    // We run these additional methods to avoid the params array allocation overhead on common cases
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator CreateGenericGenerator(CachedType genericTypeDefinition, CachedType arg1)
    {
        return ActivateGenerator(genericTypeDefinition.MakeCachedGenericType(arg1));
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator CreateGenericGenerator(CachedType genericTypeDefinition, CachedType arg1, CachedType arg2)
    {
        return ActivateGenerator(genericTypeDefinition.MakeCachedGenericType(arg1, arg2));
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator CreateGenericGenerator(CachedType genericTypeDefinition, CachedType arg1, CachedType arg2, CachedType arg3)
    {
        return ActivateGenerator(genericTypeDefinition.MakeCachedGenericType(arg1, arg2, arg3));
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator CreateGenericGenerator(CachedType genericTypeDefinition, CachedType arg1, CachedType arg2, CachedType arg3, CachedType arg4)
    {
        return ActivateGenerator(genericTypeDefinition.MakeCachedGenericType(arg1, arg2, arg3, arg4));
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator CreateGenericGenerator(CachedType genericTypeDefinition, params CachedType[] genericTypes)
    {
        return ActivateGenerator(genericTypeDefinition.MakeCachedGenericType(genericTypes));
    }

    private static IAutoFakerGenerator ActivateGenerator(CachedType? type) =>
        type?.CreateInstance() as IAutoFakerGenerator ?? throw new InvalidOperationException($"Could not create generator for {type?.Type}.");
}
