using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Fields;
using Soenneker.Reflection.Cache.Properties;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Services;

namespace Soenneker.Utils.AutoBogus;

internal sealed class AutoMember
{
    internal readonly string Name;

    internal readonly CachedType CachedType;

    internal readonly CachedType ParentType;

    internal readonly bool IsReadOnly;

    internal readonly Func<object, object?> Getter;

    internal readonly Action<object, object?>? Setter;

    internal readonly Func<object?, object?, bool>? CheckedSetter;

    internal readonly Func<object, ICollection, bool>? PopulateCollection;

    internal bool ShouldSkip;

    internal readonly bool IsDictionary;

    internal readonly bool IsCollection;

    internal readonly bool? SkipDuringShallowGeneration;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Member types may need runtime collection metadata.")]
    internal AutoMember(GeneratedDataMember member, CachedType parentType, CacheService cacheService, AutoFakerConfig config)
    {
        Name = member.Name;
        CachedType = cacheService.Cache.GetCachedType(member.ValueType);
        ParentType = parentType;
        Getter = member.Getter!;
        Setter = member.Setter;
        CheckedSetter = member.CheckedSetter;
        IsReadOnly = Setter == null;
        if (IsReadOnly && member.GenericTypeDefinition == typeof(List<>))
            member.TryVisitGenericArguments((IGeneratedTypeVisitor<Func<object, ICollection, bool>>)CollectionPopulationVisitor.Instance, out PopulateCollection);
        else if (IsReadOnly && member.GenericTypeDefinition == typeof(Dictionary<,>))
            member.TryVisitGenericArguments((IGeneratedTypePairVisitor<Func<object, ICollection, bool>>)CollectionPopulationVisitor.Instance, out PopulateCollection);
        // CLR primitives and string have neither collection contract. The generator emits the primitive flag.
        var traits = member.ValueTypeTraits;
        if (member is GeneratedArrayDataMember array)
        {
            IsCollection = array.IsSZArray;
            SkipDuringShallowGeneration = IsComplex(array.InnermostElementType, array.InnermostElementTraits);
        }
        else if ((traits & GeneratedTypeTraits.Primitive) == 0 && member.ValueType != typeof(string))
        {
            var valuePlan = GeneratedReflection.GetPlan(member.ValueType);
            IsDictionary = member.GenericTypeDefinition == typeof(IDictionary<,>) || member.ValueType == typeof(IDictionary) ||
                (valuePlan?.ImplementsInterface(typeof(IDictionary)) ?? typeof(IDictionary).IsAssignableFrom(member.ValueType)) ||
                (member.GenericTypeDefinition == null && member.ValueType.IsInterface && member.ValueType.IsConstructedGenericType && CachedType.IsDictionary);
            bool? collectionInterface = valuePlan?.ImplementsInterfaceNamed("ICollection`1");
            IsCollection = collectionInterface == true || (collectionInterface == false
                ? member.ValueType.Name == "ICollection`1"
                : CachedType.IsCollection);
            if (valuePlan?.TryGetInnermostArrayElement(out var leaf, out var leafTraits) == true)
                SkipDuringShallowGeneration = IsComplex(leaf!, leafTraits);
        }
        if (IsDictionary)
            SkipDuringShallowGeneration = true;
        else if (!IsCollection && (traits & GeneratedTypeTraits.Array) == 0)
            SkipDuringShallowGeneration = IsComplex(member.ValueType, traits);
        SetShouldSkip(config);
    }
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal AutoMember(CachedField cachedField, CachedType parentType, CacheService cacheService, AutoFakerConfig config)
    {
        Name = cachedField.FieldInfo.Name;

        CachedType = cacheService.Cache.GetCachedType(cachedField.FieldInfo.FieldType);
        ParentType = parentType;
        IsReadOnly = !cachedField.FieldInfo.IsPrivate && cachedField.FieldInfo.IsInitOnly;
        var accessors = GeneratedMemberAccessors.ResolveWithCheckedSetter(cachedField.FieldInfo, includeNonPublic: true);
        Getter = accessors.Getter ?? cachedField.GetGetter() ?? cachedField.FieldInfo.GetValue;

        if (!IsReadOnly)
        {
            Setter = accessors.Setter ?? cachedField.GetSetter() ?? cachedField.FieldInfo.SetValue;
            CheckedSetter = accessors.CheckedSetter;
        }

        IsDictionary = CachedType.IsDictionary;
        IsCollection = CachedType.IsCollection;

        SetShouldSkip(config);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal AutoMember(CachedProperty cachedProperty, CachedType parentType, CacheService cacheService, AutoFakerConfig config)
    {
        PropertyInfo pi = cachedProperty.PropertyInfo;
        PropertyInfo effective = ResolvePropertyForAccessors(pi);

        Name = pi.Name;

        CachedType = cacheService.Cache.GetCachedType(pi.PropertyType);
        ParentType = parentType;
        IsReadOnly = effective.GetSetMethod(nonPublic: true) is null;
        var accessors = GeneratedMemberAccessors.ResolveWithCheckedSetter(effective, includeNonPublic: true);
        Getter = accessors.Getter ?? cachedProperty.GetGetter() ?? (obj => effective.GetValue(obj, []));

        if (!IsReadOnly)
        {
            Setter = accessors.Setter ?? cachedProperty.GetSetter() ?? ((obj, value) => effective.SetValue(obj, value, []));
            CheckedSetter = accessors.CheckedSetter;
        }

        IsDictionary = CachedType.IsDictionary;
        IsCollection = CachedType.IsCollection;

        SetShouldSkip(config);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static PropertyInfo ResolvePropertyForAccessors(PropertyInfo pi)
    {
        if (pi.GetSetMethod(nonPublic: true) != null)
            return pi;

        Type? declaring = pi.DeclaringType;
        if (declaring == null)
            return pi;

        PropertyInfo? declared = declaring.GetProperty(pi.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        return declared?.GetSetMethod(nonPublic: true) != null ? declared : pi;
    }

    private static bool IsComplex(Type type, GeneratedTypeTraits traits) =>
        type != typeof(string) && (traits & (GeneratedTypeTraits.ValueType | GeneratedTypeTraits.Delegate)) == 0;

    private void SetShouldSkip(AutoFakerConfig config)
    {
        if (config.SkipTypes != null && CachedType.Type is { } type && config.SkipTypes.Contains(type))
        {
            ShouldSkip = true;
            return;
        }

        // Skip if the path is found
        if (config.SkipPaths != null && config.SkipPaths.Contains($"{ParentType.Type?.FullName}.{Name}"))
        {
            ShouldSkip = true;
        }
    }
}
