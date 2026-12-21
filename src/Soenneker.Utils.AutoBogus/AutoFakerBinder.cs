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

    private static int GetCacheKey(CachedType type) =>
        type.CacheKey ?? throw new ArgumentException("A runtime type is required.", nameof(type));

    public AutoFakerBinder()
    {
        GeneratorService = new GeneratorService();
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public TType? CreateInstanceWithRecursionGuard<TType>(AutoFakerContext context, CachedType cachedType)
    {
        var recursionGuard = new RecursionGuard(context, GetCacheKey(cachedType));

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

        // Constructor selection follows the active request, which may differ from the generator type.
        var (generated, constructor, parameterTypes) = GetConstructor(context.CurrentType, context.CacheService);
        if (generated != null)
        {
            if (parameterTypes!.Length == 0)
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
                var parameters = new object?[cachedParameters.Length];

                for (var i = 0; i < parameters.Length; i++)
                {
                    parameters[i] = GetParameterGenerator(cachedType, cachedParameters[i], context).Generate(context);
                }

                return (TType?)constructor.ConstructorInfo?.Invoke(parameters);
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

            context.TypesStack.Push(GetCacheKey(member.CachedType));

            // Generate a random value and bind it to the instance
            IAutoFakerGenerator generator = AutoFakerGeneratorFactory.GetGenerator(context);

            object? value = generator.Generate(context);

            if (value != null)
            {
                if (!member.IsReadOnly)
                {
                    if (member.CheckedSetter is { } assign)
                        assign(instance, value);
                    else if (member.CachedType.Type?.IsInstanceOfType(value) == true)
                        member.Setter!.Invoke(instance, value);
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
            if (autoMember.SkipDuringShallowGeneration ?? IsComplexReferenceType(autoMember.CachedType, autoMember))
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

        return IsElementTypeComplex(cachedType);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Generating parameter values may need runtime generic instantiations.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Generating parameter values may require runtime metadata.")]
    private static object? InvokeGenerated(GeneratedCall call, CachedType[] parameterTypes, CachedType owner, AutoFakerContext context)
    {
        object? Argument(int index)
        {
            context.Setup(owner, parameterTypes[index], call.GetParameterName(index));
            return AutoFakerGeneratorFactory.GetGenerator(context).Generate(context);
        }

        switch (parameterTypes.Length)
        {
            case 1: return call.Invoke(null, Argument(0));
            case 2: return call.Invoke(null, Argument(0), Argument(1));
            case 3: return call.Invoke(null, Argument(0), Argument(1), Argument(2));
            case 4: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3));
            case 5: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3), Argument(4));
            case 6: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3), Argument(4), Argument(5));
            case 7: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3), Argument(4), Argument(5), Argument(6));
            case 8: return call.Invoke(null, Argument(0), Argument(1), Argument(2), Argument(3), Argument(4), Argument(5), Argument(6), Argument(7));
            default:
                var arguments = new object?[parameterTypes.Length];
                for (int i = 0; i < arguments.Length; i++)
                    arguments[i] = Argument(i);
                return call.Invoke(null, arguments);
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static bool IsElementTypeComplex(CachedType elementCachedType)
    {
        while (elementCachedType.IsArray && elementCachedType.GetCachedElementType() is { } inner)
            elementCachedType = inner;
        return !elementCachedType.IsValueType && elementCachedType.Type != typeof(string) && !elementCachedType.IsDelegate;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal (GeneratedCall? Generated, CachedConstructor? Cached, CachedType[]? Parameters) GetConstructor(CachedType cachedType, CacheService cacheService)
    {
        // Fast path: check the cache first.
        if (_constructorsCache.TryGetValue(cachedType, out var cached))
            return cached;

        var plan = cacheService.UsesDefaultOptions && cachedType.Type is { } type ? GeneratedReflection.GetPlan(type) : null;
        if (plan != null && (plan.Traits & GeneratedTypeTraits.Class) != 0 &&
            SelectGeneratedConstructor(plan, cachedType) is { HasByRefParameters: false } generated)
            return BindConstructor(generated, null);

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
                return BindConstructor(null, cachedConstructor);
            }
        }

        if (cachedType.IsEnumerable)
        {
            cachedConstructor = ResolveTypedConstructor(CachedTypeService.IEnumerable.Value, constructors);
            if (cachedConstructor != null)
            {
                return BindConstructor(null, cachedConstructor);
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
                return BindConstructor(null, constructor);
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
            return BindConstructor(null, constructorWithParameters);
        }

        return default;

        (GeneratedCall?, CachedConstructor?, CachedType[]?) BindConstructor(GeneratedCall? call, CachedConstructor? selected)
        {
            if (selected?.ConstructorInfo is { } descriptor)
                call = plan?.ResolveCall(descriptor);
            CachedType[]? parameterTypes = null;
            if (call is { HasByRefParameters: false })
            {
                parameterTypes = call.ParameterCount == 0 ? Array.Empty<CachedType>() : new CachedType[call.ParameterCount];
                for (int i = 0; i < parameterTypes.Length; i++)
                    parameterTypes[i] = cacheService.Cache.GetCachedType(call.GetParameterType(i));
                selected = null;
            }
            else call = null;
            var binding = (call, selected, parameterTypes);
            _constructorsCache.TryAdd(cachedType, binding);
            return binding;
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Incomplete interface metadata uses the configured reflection cache.")]
    private static GeneratedCall? SelectGeneratedConstructor(GeneratedTypePlan plan, CachedType cachedType)
    {
        bool enumerable = plan.ImplementsInterface(typeof(IEnumerable)) ?? cachedType.IsEnumerable;
        if (enumerable && !plan.HasCompleteInstanceConstructors)
            return null;

        var selected = plan.GetConstructor();
        if (selected == null && plan.HasCompletePublicConstructors)
            selected = plan.GetFirstConstructorWithoutGenericParameter(typeof(Func<>));
        if (!enumerable || selected == null)
            return selected;

        bool dictionary = plan.ImplementsInterface(typeof(IDictionary)) ?? cachedType.IsDictionary;
        var dictionaryConstructor = dictionary ? plan.GetConstructorByGenericParameter(typeof(IDictionary<,>)) : null;
        var enumerableConstructor = plan.GetConstructorByGenericParameter(typeof(IEnumerable<>));
        if ((dictionaryConstructor != null && !ReferenceEquals(dictionaryConstructor, selected)) ||
            (enumerableConstructor != null && !ReferenceEquals(enumerableConstructor, selected)))
            return null;
        return selected;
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
        int typeKey = GetCacheKey(cachedType);
        bool requestedInherited = autoFakerConfig.IncludeInheritedProperties;
        var cacheKey = (typeKey, requestedInherited);
        if (_autoMembersCache.TryGetValue(cacheKey, out List<AutoMember>? cachedMembers))
            return cachedMembers;

        var plan = cacheService.UsesDefaultOptions && cachedType.Type != null ? GeneratedReflection.GetPlan(cachedType.Type) : null;
        bool rootClass = (plan != null ? plan.BaseType : cachedType.Type?.BaseType) == typeof(object);
        if (rootClass && _autoMembersCache.TryGetValue((typeKey, !requestedInherited), out cachedMembers))
            return cachedMembers;
        bool includeInherited = !rootClass && GetEffectiveIncludeInheritedProperties(cachedType, autoFakerConfig, plan);
        if (rootClass && plan is { HasCompleteInstanceAccessors: true })
        {
            var generatedMembers = new List<AutoMember>(plan.Members.Count);
            AddGeneratedMembers(MemberTypes.Property);
            AddGeneratedMembers(MemberTypes.Field);
            _autoMembersCache.TryAdd(cacheKey, generatedMembers);
            return generatedMembers;

            void AddGeneratedMembers(MemberTypes kind)
            {
                foreach (var member in plan.Members)
                {
                    if (member.Kind != kind || member.IsStatic || member.ValueType.IsByRefLike || (member.ValueTypeTraits & GeneratedTypeTraits.Delegate) != 0 ||
                        (kind == MemberTypes.Property && member.Name == "EqualityContract"))
                        continue;
                    generatedMembers.Add(new AutoMember(member, cachedType, cacheService, autoFakerConfig));
                }
            }
        }
        if (!rootClass && plan is { HasCompleteInstanceAccessors: true } && (plan.Traits & GeneratedTypeTraits.Class) != 0 && (!includeInherited || plan.HasCompleteInstanceHierarchy))
        {
            var flags = BindingFlags.Instance | BindingFlags.Public;
            if (!includeInherited)
                flags |= BindingFlags.DeclaredOnly;
            if (plan.TryGetProperties(flags, out var properties) && plan.TryGetFields(flags, out var fields) &&
                properties.Count + fields.Count > 0)
            {
                var selected = new List<AutoMember>(properties.Count + fields.Count);
                var names = includeInherited ? new HashSet<string>(StringComparer.Ordinal) : null;
                foreach (var property in properties)
                {
                    if (property.Member is { } member && !member.ValueType.IsByRefLike && member.Name != "EqualityContract" &&
                        (member.ValueTypeTraits & GeneratedTypeTraits.Delegate) == 0 && (names == null || names.Add(member.Name)))
                        selected.Add(new AutoMember(member, cachedType, cacheService, autoFakerConfig));
                }
                foreach (var field in fields)
                    if ((field.ValueTypeTraits & GeneratedTypeTraits.Delegate) == 0 && !field.Name.EndsWith(_backingSuffix, StringComparison.Ordinal))
                        selected.Add(new AutoMember(field, cachedType, cacheService, autoFakerConfig));
                _autoMembersCache.TryAdd(cacheKey, selected);
                return selected;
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

        // Backing fields often outnumber writable fields. Retain only the slots
        // needed by the cached list, without constructing members twice.
        Span<int> selectedFields = fieldsLen <= 256 ? stackalloc int[fieldsLen] : new int[fieldsLen];
        var fieldCount = 0;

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

                selectedFields[fieldCount++] = i;
            }
        }

        var result = new List<AutoMember>(propsLen + fieldCount);

        // ----- Properties (declared on this type and inherited; derived shadows base by name) -----
        if (propsLen != 0)
        {
            List<CachedProperty> props = inheritedProperties!;

            for (var i = 0; i < props.Count; i++)
            {
                CachedProperty p = props[i];

                if (!p.PropertyInfo.PropertyType.IsByRefLike)
                    result.Add(new AutoMember(p, cachedType, cacheService, autoFakerConfig));
            }
        }

        for (var i = 0; i < fieldCount; i++)
            result.Add(new AutoMember(cachedFields![selectedFields[i]], cachedType, cacheService, autoFakerConfig));

        // Cache result (even if empty list)
        _autoMembersCache.TryAdd(cacheKey, result);

        return result;
    }

    private static bool GetEffectiveIncludeInheritedProperties(CachedType cachedType, AutoFakerConfig config, GeneratedTypePlan? plan)
    {
        if (cachedType.Type == null)
            return config.IncludeInheritedProperties;

        if (plan is { HasCompleteInstanceHierarchy: true })
        {
            foreach (var attribute in plan.InheritedAttributes)
                if (attribute.AttributeType == typeof(AutoFakerIncludeInheritedPropertiesAttribute) &&
                    attribute.ConstructorArguments.Count == 1 && attribute.ConstructorArguments[0] is bool include)
                    return include;
            return config.IncludeInheritedProperties;
        }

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
        Type? baseType = cachedType.Type?.BaseType;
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

        if (instance == null || instance is IDictionary { IsReadOnly: true } || member.PopulateCollection?.Invoke(instance, dictionary) == true)
            return;

        CachedType[] argTypes = member.CachedType.GetAddMethodArgumentTypes();
        CachedMethod? addMethod = GetAddMethod(member.CachedType, argTypes);

        if (addMethod == null)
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
                if (value is Array source && source.GetType() == destArray.GetType() && source.GetType().IsSZArray)
                {
                    Array.Copy(source, destArray, itemsToCopy);
                    return;
                }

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

        if (member.PopulateCollection?.Invoke(instance, collection) == true)
            return;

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
