using Soenneker.Extensions.FieldInfo;
using Soenneker.Reflection.Cache.Constructors;
using Soenneker.Reflection.Cache.Fields;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Parameters;
using Soenneker.Reflection.Cache.Properties;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Abstract;
using Soenneker.Utils.AutoBogus.Attributes;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Services;
using Soenneker.Utils.AutoBogus.Utils;
using System;
using Soenneker.Gen.Reflection;
using System.Reflection;
using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Soenneker.Utils.AutoBogus;

///<inheritdoc cref="IAutoFakerBinder"/>
public class AutoFakerBinder : IAutoFakerBinder
{
    internal readonly GeneratorService GeneratorService;

    private readonly ConcurrentDictionary<(int TypeKey, bool IncludeInherited), List<AutoMember>> _autoMembersCache = [];
    private readonly ConcurrentDictionary<CachedType, (GeneratedCall? Generated, CachedConstructor? Cached, CachedType[]? Parameters)> _constructorsCache = [];

    private const string _backingSuffix = "k__BackingField";

    public AutoFakerBinder()
    {
        GeneratorService = new GeneratorService();
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public TType? CreateInstanceWithRecursionGuard<TType>(AutoFakerContext context, CachedType cachedType)
    {
        var recursionGuard = new RecursionGuard(context, cachedType.CacheKey.Value);

        if (recursionGuard.IsRecursive)
        {
            return default;
        }

        return CreateInstance<TType>(context, cachedType);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public virtual TType? CreateInstance<TType>(AutoFakerContext context, CachedType cachedType)
    {
        if (cachedType.IsAbstract || cachedType.IsInterface)
            return default;

        var (generated, constructor, parameterTypes) = GetConstructor(context.CachedType, context.CacheService);
        if (generated != null)
        {
            if (generated.ParameterTypes.Count == 0)
                return (TType?)generated.Invoke(null);
            return (TType?)InvokeGenerated(generated, parameterTypes!, cachedType, context);
        }

        if (constructor == null)
            return default;

        CachedParameter[] cachedParameters = constructor.GetCachedParameters();

        if (cachedParameters.Length == 0)
        {
            return (TType?)constructor.Invoke();
        }

        // Avoid params object[] allocations for common arities (1..4).
        switch (cachedParameters.Length)
        {
            case 1:
            {
                object? p0 = GetParameterGenerator(cachedType, cachedParameters[0], context).Generate(context);
                return (TType?)constructor.Invoke(p0);
            }
            case 2:
            {
                object? p0 = GetParameterGenerator(cachedType, cachedParameters[0], context).Generate(context);
                object? p1 = GetParameterGenerator(cachedType, cachedParameters[1], context).Generate(context);
                return (TType?)constructor.Invoke(p0, p1);
            }
            case 3:
            {
                object? p0 = GetParameterGenerator(cachedType, cachedParameters[0], context).Generate(context);
                object? p1 = GetParameterGenerator(cachedType, cachedParameters[1], context).Generate(context);
                object? p2 = GetParameterGenerator(cachedType, cachedParameters[2], context).Generate(context);
                return (TType?)constructor.Invoke(p0, p1, p2);
            }
            case 4:
            {
                object? p0 = GetParameterGenerator(cachedType, cachedParameters[0], context).Generate(context);
                object? p1 = GetParameterGenerator(cachedType, cachedParameters[1], context).Generate(context);
                object? p2 = GetParameterGenerator(cachedType, cachedParameters[2], context).Generate(context);
                object? p3 = GetParameterGenerator(cachedType, cachedParameters[3], context).Generate(context);
                return (TType?)constructor.Invoke(p0, p1, p2, p3);
            }
            default:
            {
                var parameters = new object[cachedParameters.Length];

                for (var i = 0; i < parameters.Length; i++)
                {
                    parameters[i] = GetParameterGenerator(cachedType, cachedParameters[i], context).Generate(context);
                }

                return (TType?)constructor.Invoke(parameters);
            }
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public void PopulateInstance<TType>(object instance, AutoFakerContext context, CachedType cachedType)
    {
        // Iterate the members and bind a generated value
        List<AutoMember>? autoMembers = GetMembersToPopulate(cachedType, context.CacheService, context.Config);
        context.RecursiveConstructorStack.Clear();

        PopulateMembers(instance, context, cachedType, autoMembers);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static void PopulateMembers(object instance, AutoFakerContext context, CachedType cachedType, List<AutoMember>? autoMembers,
        HashSet<string>? excludedMemberNames = null)
    {
        if (autoMembers == null)
            return;

        // Iterate the members and bind a generated value
        for (var i = 0; i < autoMembers.Count; i++)
        {
            AutoMember member = autoMembers[i];

            if (excludedMemberNames?.Contains(member.Name) == true)
                continue;

            // Check if the member has a skip config or the type has already been generated as a parent
            // If so skip this generation otherwise track it for use later in the object tree
            if (ShouldSkip(member, context))
            {
                continue;
            }

            context.Setup(cachedType, member.CachedType, member.Name);

            context.TypesStack.Push(member.CachedType.CacheKey.Value);

            // Generate a random value and bind it to the instance
            IAutoFakerGenerator generator = AutoFakerGeneratorFactory.GetGenerator(context);

            object? value = generator.Generate(context);

            if (value != null)
            {
                if (!member.IsReadOnly)
                {
                    // Only set if the value type is assignable to the member type
                    Type? memberType = member.CachedType.Type;

                    if (memberType != null && memberType.IsInstanceOfType(value))
                    {
                        member.Setter.Invoke(instance, value);
                    }
                }
                else
                {
                    if (member.IsDictionary)
                    {
                        PopulateDictionary(value, instance, member);
                    }
                    else if (member.IsCollection)
                    {
                        PopulateCollection(value, instance, member);
                    }
                }
            }

            // Remove the current type from the type stack so siblings can be created
            context.TypesStack.Pop();
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static bool ShouldSkip(AutoMember autoMember, AutoFakerContext context)
    {
        // Check if the member explicitly indicates it should be skipped.
        if (autoMember.ShouldSkip)
            return true;

        // Cache configuration values for better readability and efficiency.
        AutoFakerConfig config = context.Config;
        Stack<int> typesStack = context.TypesStack;
        int stackCount = typesStack.Count;

        // If ShallowGenerate is enabled, skip complex reference types (but keep primitives, value types, strings, collections, etc.)
        if (config.ShallowGenerate)
        {
            if (IsComplexReferenceType(autoMember.CachedType, autoMember))
            {
                return true;
            }
        }

        // Handle special case: If TreeDepth is 0, all elements should be skipped.
        if (config.TreeDepth == 0)
            return true;

        // Check if the tree depth is reached.
        if (config.TreeDepth != null && stackCount >= config.TreeDepth)
            return true;

        // Handle special case: If RecursiveDepth is 0, skip recursive types (same as parent) and nested children.
        // When RecursiveDepth is 0:
        // - stackCount = 0: We're generating first-level properties - skip if member type is same as parent (recursive)
        // - stackCount > 0: We're generating nested children (skip them)
        if (config.RecursiveDepth == 0)
        {
            if (stackCount > 0)
                return true; // Skip nested children
            
            // Skip recursive types (member type same as parent type) at first level
            if (autoMember.CachedType.CacheKey is { } memberCacheKey &&
                autoMember.ParentType.CacheKey is { } parentCacheKey &&
                memberCacheKey == parentCacheKey)
            {
                // Check if this is a complex type (not a collection/dictionary, which are handled separately)
                if (!autoMember.IsCollection && !autoMember.IsDictionary)
                {
                    // Check if it has members to populate (making it a complex type)
                    List<AutoMember>? membersToPopulate = context.Binder.GetMembersToPopulate(autoMember.CachedType, context.CacheService, config);
                    if (membersToPopulate != null && membersToPopulate.Count > 0)
                        return true; // Skip recursive complex types
                }
            }
        }

        // Check if the stack count is below the recursive depth threshold.
        if (stackCount < config.RecursiveDepth)
            return false;

        // Inline logic to count matching types in the stack.
        if (autoMember.CachedType.CacheKey is { } cacheKeyValue)
        {
            var typeCount = 0;
            foreach (int type in typesStack)
            {
                if (type == cacheKeyValue)
                {
                    typeCount++;

                    if (typeCount >= config.RecursiveDepth)
                        return true; // Exit early if recursive depth is reached.
                }
            }
        }

        return false;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static bool IsComplexReferenceType(CachedType cachedType, AutoMember autoMember)
    {
        // For dictionaries, skip them entirely when ShallowGenerate is enabled
        // Check dictionaries first because they might also be considered collections
        if (autoMember.IsDictionary)
        {
            return true;
        }

        // For collections, check if the element type is a complex reference type
        if (autoMember.IsCollection)
        {
            // Try to get generic arguments directly from the type first (most common case)
            if (cachedType.IsGenericType)
            {
                CachedType[]? generics = cachedType.GetCachedGenericArguments();
                if (generics != null && generics.Length > 0)
                {
                    // If the element type is a complex reference type, skip the collection
                    if (IsElementTypeComplex(generics[0]))
                        return true;
                }
            }

            // Fallback to checking via GenericTypeUtil (handles interfaces and edge cases)
            (CachedType? collectionType, _) = GenericTypeUtil.GetGenericCollectionType(cachedType);
            if (collectionType != null)
            {
                CachedType[]? generics = collectionType.GetCachedGenericArguments();
                if (generics != null && generics.Length > 0)
                {
                    // If the element type is a complex reference type, skip the collection
                    if (IsElementTypeComplex(generics[0]))
                        return true;
                }
            }
            
            // If we can't determine the element type, don't skip (allow generation)
            return false;
        }

        // For arrays, check if the element type is a complex reference type
        if (cachedType.IsArray)
        {
            CachedType? elementCachedType = cachedType.GetCachedElementType();
            if (elementCachedType != null)
            {
                // If the element type is a complex reference type, skip the array
                return IsElementTypeComplex(elementCachedType);
            }
            return false;
        }

        // Value types (structs) are not complex reference types
        if (cachedType.IsValueType)
            return false;

        // Primitives are not complex
        if (cachedType.Type != null && cachedType.Type.IsPrimitive)
            return false;

        // String is not a complex reference type (it's a special case)
        if (cachedType.Type == typeof(string))
            return false;

        // Enums are not complex
        if (cachedType.IsEnum)
            return false;

        // Delegates are not complex
        if (cachedType.IsDelegate)
            return false;

        // For nullable types, check the underlying type
        if (cachedType.IsNullable)
        {
            CachedType[]? generics = cachedType.GetCachedGenericArguments();
            if (generics != null && generics.Length > 0)
            {
                // Recursively check the underlying type
                return IsElementTypeComplex(generics[0]);
            }
            // If we can't determine the underlying type, don't skip (allow generation)
            return false;
        }

        // Everything else is a complex reference type (class)
        return true;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Generating parameter values may need runtime generic instantiations.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Generating parameter values may require runtime metadata.")]
    private static object? InvokeGenerated(GeneratedCall call, CachedType[] parameterTypes, CachedType owner, AutoFakerContext context)
    {
        object? Argument(int index)
        {
            context.Setup(owner, parameterTypes[index], call.ParameterNames[index]);
            return AutoFakerGeneratorFactory.GetGenerator(context).Generate(context);
        }

        switch (call.ParameterTypes.Count)
        {
            case 1: return call.Invoke(null, Argument(0));
            case 2: return call.Invoke(null, Argument(0), Argument(1));
            case 3: return call.Invoke(null, Argument(0), Argument(1), Argument(2));
            case 4: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3));
            default:
                var arguments = new object?[call.ParameterTypes.Count];
                for (int i = 0; i < arguments.Length; i++)
                    arguments[i] = Argument(i);
                return call.Invoke(null, arguments);
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static bool IsElementTypeComplex(CachedType elementCachedType)
    {
        // Value types (structs) are not complex
        if (elementCachedType.IsValueType)
            return false;

        // Primitives are not complex
        if (elementCachedType.Type != null && elementCachedType.Type.IsPrimitive)
            return false;

        // String is not a complex reference type
        if (elementCachedType.Type == typeof(string))
            return false;

        // Enums are not complex
        if (elementCachedType.IsEnum)
            return false;

        // Delegates are not complex
        if (elementCachedType.IsDelegate)
            return false;

        // For nullable types, check the underlying type
        if (elementCachedType.IsNullable)
        {
            CachedType[]? generics = elementCachedType.GetCachedGenericArguments();
            if (generics != null && generics.Length > 0)
            {
                // Recursively check the underlying type
                return IsElementTypeComplex(generics[0]);
            }
            // If we can't determine the underlying type, don't skip (allow generation)
            return false;
        }

        // Arrays of arrays - check the inner element type recursively
        if (elementCachedType.IsArray)
        {
            CachedType? innerElementCachedType = elementCachedType.GetCachedElementType();
            if (innerElementCachedType != null)
                return IsElementTypeComplex(innerElementCachedType);
        }

        // Everything else is a complex reference type (class)
        return true;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal (GeneratedCall? Generated, CachedConstructor? Cached, CachedType[]? Parameters) GetConstructor(CachedType cachedType, CacheService cacheService)
    {
        // Fast path: check the cache first.
        if (_constructorsCache.TryGetValue(cachedType, out var cached))
            return cached;

        if (cacheService.UsesDefaultOptions && cachedType.Type is { IsClass: true } type && !cachedType.IsEnumerable &&
            GeneratedReflection.GetPlan(type) is { } plan)
        {
            var generated = plan.GetConstructor();
            if (generated == null && plan.HasCompletePublicConstructors)
            {
                foreach (var candidate in plan.Constructors)
                {
                    bool viable = true;
                    bool byRef = false;
                    for (int i = 0; i < candidate.ParameterTypes.Count; i++)
                    {
                        var parameter = candidate.GetParameter(i);
                        byRef |= parameter.ParameterType.IsByRef;
                        if (parameter.GenericTypeDefinition == typeof(Func<>))
                        {
                            viable = false;
                            break;
                        }
                    }
                    if (!viable)
                        continue;
                    // Preserve the existing binder behavior for by-reference constructor parameters.
                    if (!byRef)
                        generated = candidate;
                    break;
                }
            }
            if (generated != null)
            {
                var types = generated.ParameterTypes;
                var parameterTypes = types.Count == 0 ? Array.Empty<CachedType>() : new CachedType[types.Count];
                for (int i = 0; i < parameterTypes.Length; i++)
                    parameterTypes[i] = cacheService.Cache.GetCachedType(types[i]);
                _constructorsCache.TryAdd(cachedType, (generated, null, parameterTypes));
                return (generated, null, parameterTypes);
            }
        }

        CachedConstructor? cachedConstructor;
        ReadOnlySpan<CachedConstructor> constructors = cachedType.GetCachedConstructors().AsSpan();

        if (constructors.IsEmpty)
            return default;

        // Handle specific type scenarios first for early exits.
        if (cachedType.IsDictionary)
        {
            cachedConstructor = ResolveTypedConstructor(CachedTypeService.IDictionary.Value, constructors);
            if (cachedConstructor != null)
            {
                _constructorsCache.TryAdd(cachedType, (null, cachedConstructor, null));
                return (null, cachedConstructor, null);
            }
        }

        if (cachedType.IsEnumerable)
        {
            cachedConstructor = ResolveTypedConstructor(CachedTypeService.IEnumerable.Value, constructors);
            if (cachedConstructor != null)
            {
                _constructorsCache.TryAdd(cachedType, (null, cachedConstructor, null));
                return (null, cachedConstructor, null);
            }
        }

        CachedConstructor? constructorWithParameters = null;

        foreach (ref readonly CachedConstructor constructor in constructors)
        {
            // Skip private or static constructors.
            if (!constructor.IsPublic || constructor.IsStatic)
                continue;

            ReadOnlySpan<CachedParameter> parameters = constructor.GetCachedParameters().AsSpan();

            // If parameterless, cache and return immediately.
            if (parameters.IsEmpty)
            {
                _constructorsCache.TryAdd(cachedType, (null, constructor, null));
                return (null, constructor, null);
            }

            // Check if all parameters are valid.
            var constructorIsViable = true;
            foreach (ref readonly CachedParameter parameter in parameters)
            {
                if (parameter.CachedParameterType.IsFunc)
                {
                    constructorIsViable = false;
                    break;
                }
            }

            if (!constructorIsViable)
                continue;

            constructorWithParameters ??= constructor;
        }

        // Cache and return the constructor with parameters, if found.
        if (constructorWithParameters != null)
        {
            _constructorsCache.TryAdd(cachedType, (null, constructorWithParameters, null));
            return (null, constructorWithParameters, null);
        }

        return default;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedConstructor? ResolveTypedConstructor(CachedType type, ReadOnlySpan<CachedConstructor> constructors)
    {
        for (var i = 0; i < constructors.Length; i++)
        {
            CachedConstructor c = constructors[i];

            CachedParameter[] parameters = c.GetCachedParameters();

            if (parameters.Length != 1)
                continue;

            CachedParameter parameter = parameters[0];
            CachedType parameterType = parameter.CachedParameterType;

            if (!parameterType.IsGenericType)
                continue;

            CachedType? genericTypeDefinition = parameterType.GetCachedGenericTypeDefinition();

            if (genericTypeDefinition == type)
            {
                return c;
            }
        }

        return null;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static IAutoFakerGenerator GetParameterGenerator(CachedType type, CachedParameter parameter, AutoFakerContext context)
    {
        context.Setup(type, parameter.CachedParameterType, parameter.Name);

        return AutoFakerGeneratorFactory.GetGenerator(context);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.AggressiveInlining)]
    internal List<AutoMember>? GetMembersToPopulate(CachedType cachedType, CacheService cacheService, AutoFakerConfig autoFakerConfig)
    {
        bool rootClass = cachedType.Type?.BaseType == typeof(object);
        bool includeInherited = !rootClass && GetEffectiveIncludeInheritedProperties(cachedType, autoFakerConfig);
        int typeKey = cachedType.CacheKey!.Value;

        if (_autoMembersCache.TryGetValue((typeKey, includeInherited), out List<AutoMember>? cachedMembers))
            return cachedMembers;

        if (rootClass && cacheService.UsesDefaultOptions && cachedType.Type is { } type &&
            GeneratedReflection.GetPlan(type) is { HasCompleteInstanceAccessors: true } plan)
        {
            var generatedMembers = new List<AutoMember>(plan.Members.Count);
            AddGeneratedMembers(MemberTypes.Property);
            AddGeneratedMembers(MemberTypes.Field);
            _autoMembersCache.TryAdd((typeKey, includeInherited), generatedMembers);
            return generatedMembers;

            void AddGeneratedMembers(MemberTypes kind)
            {
                foreach (var member in plan.Members)
                {
                    if (member.Kind != kind || member.IsStatic || typeof(Delegate).IsAssignableFrom(member.ValueType) ||
                        (kind == MemberTypes.Property && member.Name == "EqualityContract"))
                        continue;
                    generatedMembers.Add(new AutoMember(member, cachedType, cacheService, autoFakerConfig));
                }
            }
        }
        List<CachedProperty>? inheritedProperties = includeInherited
            ? CollectInheritedProperties(cachedType, cacheService)
            : CollectDeclaredPropertiesOnly(cachedType);
        CachedField[]? cachedFields = cachedType.GetCachedFields();

        int propsLen = inheritedProperties?.Count ?? 0;
        int fieldsLen = cachedFields?.Length ?? 0;
        int totalCapacity = propsLen + fieldsLen;

        if (totalCapacity == 0)
            return null;

        // Build into a pooled buffer, then bulk-copy into List<T> once.
        AutoMember[] buffer = ArrayPool<AutoMember>.Shared.Rent(totalCapacity);
        var w = 0;

        // ----- Properties (declared on this type and inherited; derived shadows base by name) -----
        if (propsLen != 0)
        {
            List<CachedProperty> props = inheritedProperties!;

            for (var i = 0; i < props.Count; i++)
            {
                CachedProperty p = props[i];

                buffer[w++] = new AutoMember(p, cachedType, cacheService, autoFakerConfig);
            }
        }

        // ----- Fields -----
        if (fieldsLen != 0)
        {
            CachedField[] fields = cachedFields!;
            Type? fieldDeclaringType = cachedType.Type;
            for (var i = 0; i < fields.Length; i++)
            {
                ref readonly CachedField f = ref fields[i];

                if (!includeInherited && fieldDeclaringType != null && f.FieldInfo.DeclaringType != fieldDeclaringType)
                    continue;

                // Fast reject constants, static fields & delegates first (static/initonly fields cannot be set after type init)
                if (f.FieldInfo.IsConstant() || f.FieldInfo.IsStatic || f.IsDelegate)
                    continue;

                string name = f.FieldInfo.Name;
                if (name.Length >= _backingSuffix.Length && name.EndsWith(_backingSuffix, StringComparison.Ordinal))
                    continue;

                buffer[w++] = new AutoMember(f, cachedType, cacheService, autoFakerConfig);
            }
        }

        // Materialize result list
        List<AutoMember> result;
        if (w == 0)
        {
            result = [];
        }
        else
        {
            result = new List<AutoMember>(w);
            result.AddRange(buffer.AsSpan(0, w)); // bulk add (no per-item Add overhead)
        }

        // Return buffer
        Array.Clear(buffer, 0, w); // ensure references are cleared before returning to pool
        ArrayPool<AutoMember>.Shared.Return(buffer, clearArray: false);

        // Cache result (even if empty list)
        _autoMembersCache.TryAdd((typeKey, includeInherited), result);

        return result;
    }

    private static bool GetEffectiveIncludeInheritedProperties(CachedType cachedType, AutoFakerConfig config)
    {
        if (cachedType.Type == null)
            return config.IncludeInheritedProperties;

        AutoFakerIncludeInheritedPropertiesAttribute? attr =
            cachedType.GetCachedCustomAttribute<AutoFakerIncludeInheritedPropertiesAttribute>(inherit: true);
        if (attr != null)
            return attr.Include;

        return config.IncludeInheritedProperties;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static List<CachedProperty>? CollectDeclaredPropertiesOnly(CachedType cachedType)
    {
        CachedProperty[]? levelProps = cachedType.GetCachedProperties();
        if (levelProps == null || levelProps.Length == 0)
            return null;

        Type? declaringType = cachedType.Type;
        if (declaringType == null)
            return null;

        List<CachedProperty>? merged = null;

        for (var i = 0; i < levelProps.Length; i++)
        {
            ref readonly CachedProperty p = ref levelProps[i];

            // GetCachedProperties reflects all visible properties; inherited members must be excluded here.
            if (p.PropertyInfo.DeclaringType != declaringType)
                continue;

            if (p.IsIndexer || p.IsDelegate || p.IsEqualityContract || p.IsStatic)
                continue;

            merged ??= [];
            merged.Add(p);
        }

        return merged;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static List<CachedProperty>? CollectInheritedProperties(CachedType cachedType, CacheService cacheService)
    {
        List<CachedProperty>? merged = null;
        HashSet<string>? seenPropertyNames = null;

        for (CachedType? t = cachedType; t != null && t.Type != typeof(object); t = GetBaseCachedType(cacheService, t))
        {
            CachedProperty[]? levelProps = t.GetCachedProperties();
            if (levelProps == null || levelProps.Length == 0)
                continue;

            merged ??= [];
            seenPropertyNames ??= new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < levelProps.Length; i++)
            {
                ref readonly CachedProperty p = ref levelProps[i];

                if (p.IsIndexer || p.IsDelegate || p.IsEqualityContract || p.IsStatic)
                    continue;

                if (!seenPropertyNames.Add(p.PropertyInfo.Name))
                    continue;

                merged.Add(p);
            }
        }

        return merged;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedType? GetBaseCachedType(CacheService cacheService, CachedType cachedType)
    {
        Type? baseType = cachedType.Type.BaseType;
        if (baseType == null || baseType == typeof(object))
            return null;

        return cacheService.Cache.GetCachedType(baseType);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static void PopulateDictionary(object value, object parent, AutoMember member)
    {
        if (value is not IDictionary dictionary)
            return;

        object? instance = member.Getter(parent);

        if (instance is IDictionary { IsReadOnly: true })
            return;

        CachedType[] argTypes = member.CachedType.GetAddMethodArgumentTypes();
        CachedMethod? addMethod = GetAddMethod(member.CachedType, argTypes);

        if (instance == null || addMethod == null)
            return;

        foreach (object? key in dictionary.Keys)
        {
            object? dictValue = dictionary[key];
            addMethod.Invoke(instance, key, dictValue);
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static void PopulateCollection(object value, object parent, AutoMember member)
    {
        if (value is not ICollection collection)
            return;

        object? instance = member.Getter(parent);

        switch (instance)
        {
            case null:
                return;
            case Array destArray:
            {
                int itemsToCopy = Math.Min(destArray.Length, collection.Count);
                var i = 0;


                foreach (object? item in collection)
                {
                    if (i >= itemsToCopy)
                        break;

                    // Handles boxing/unboxing and element-type conversion internally
                    destArray.SetValue(item, i++);
                }

                return;
            }
            case IList { IsReadOnly: true }:
                return;
        }

        CachedType[] argTypes = member.CachedType.GetAddMethodArgumentTypes();
        CachedMethod? addMethod = GetAddMethod(member.CachedType, argTypes);

        if (addMethod == null)
            return;

        foreach (object? item in collection)
        {
            addMethod.Invoke(instance, item);
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedMethod? GetAddMethod(CachedType cachedType, CachedType[] argTypes)
    {
        // Prefer CachedType[] overload to avoid allocating Type[].
        CachedMethod? method = cachedType.GetCachedMethod("Add", argTypes);

        if (method != null)
            return method;

        CachedType[]? interfaces = cachedType.GetCachedInterfaces();

        if (interfaces == null)
            return method;

        for (var i = 0; i < interfaces.Length; i++)
        {
            CachedMethod? interfaceMethod = GetAddMethod(interfaces[i], argTypes);

            if (interfaceMethod != null)
            {
                return interfaceMethod;
            }
        }

        return method;
    }
}
