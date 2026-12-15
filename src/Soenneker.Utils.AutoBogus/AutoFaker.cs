using System;
using System.Collections.Generic;
using System.Reflection;
using Bogus;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Utils.AutoBogus.Abstract;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Config.Abstract;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Services;

namespace Soenneker.Utils.AutoBogus;

///<inheritdoc cref="IAutoFaker"/>
public sealed class AutoFaker : IAutoFaker
{
    public AutoFakerConfig Config { get; set; }

    public AutoFakerBinder? Binder { get; set; }

    public Faker Faker { get; set; }

    internal CacheService? CacheService { get; private set; }

    private CachedMethod? _generateMethodDefinition;

    public AutoFaker(AutoFakerConfig? autoFakerConfig = null)
    {
        Faker = new Faker();

        if (autoFakerConfig == null)
            Config = new AutoFakerConfig();
        else
            Config = autoFakerConfig;
    }

    public AutoFaker(Action<IAutoGenerateConfigBuilder>? configure)
    {
        Faker = new Faker();

        Config = new AutoFakerConfig();

        if (configure != null)
        {
            var builder = new AutoFakerConfigBuilder(Config);

            configure.Invoke(builder);
        }
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(Binder), nameof(CacheService))]
    public void Initialize()
    {
        CacheService ??= new CacheService(Config.ReflectionCacheOptions);
        Binder ??= new AutoFakerBinder();
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    [global::Soenneker.Gen.Reflection.GenerateGenericDispatch]
    public TType Generate<[global::Soenneker.Gen.Reflection.GenerateMemberAccessors] TType>()
    {
        Initialize();

        var context = new AutoFakerContext(this);
        return context.Generate<TType>()!;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public List<TType> Generate<[global::Soenneker.Gen.Reflection.GenerateMemberAccessors] TType>(int count)
    {
        Initialize();

        var context = new AutoFakerContext(this);
        return context.GenerateMany<TType>(count);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    [global::Soenneker.Gen.Reflection.GenerateGenericDispatch(AllowDirectCall = true)]
    public object Generate([global::Soenneker.Gen.Reflection.GenerateMemberAccessors] Type type)
    {
        if (global::Soenneker.Gen.Reflection.GeneratedReflection.TryInvokeGeneric(typeof(AutoFaker), nameof(Generate), type, this, out var value) ||
            global::Soenneker.Gen.Reflection.GeneratedReflection.TryInvokeGeneric(typeof(IAutoFaker), nameof(Generate), type, this, out value))
            return value!;
        if (type is { } model && global::Soenneker.Gen.Reflection.GeneratedReflection.GetPlan(model)?.TryVisit<AutoFaker, object?>(GenerateValueVisitor.Instance, this, out var generated) == true)
            return generated!;

        Initialize();

        // Use Reflection.Cache's CachedMethod generic construction + compiled invokers (avoid MakeGenericMethod + reflection Invoke).
        _generateMethodDefinition ??= CacheService!.Cache.GetCachedType(typeof(AutoFaker)).GetCachedMethod("Generate");

        if (_generateMethodDefinition != null)
        {
            CachedMethod? constructed = _generateMethodDefinition.MakeCachedGenericMethod(type);
            if (constructed != null)
                return constructed.Invoke(this)!;
        }

        // Fallback: plain reflection
        MethodInfo method = typeof(AutoFaker).GetMethod("Generate", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null)!;
        method = method.MakeGenericMethod(type);
        return method.Invoke(this, null)!;
    }

    public void Configure(Action<IAutoFakerDefaultConfigBuilder> configure)
    {
        var builder = new AutoFakerConfigBuilder(Config);
        configure.Invoke(builder);
    }

    /// <summary>
    /// Generates an instance of type <typeparamref name="TType"/>. <para/>
    /// ⚠️ This creates a new Bogus.Faker on each call (expensive); use one AutoFaker across your context if possible.
    /// </summary>
    /// <typeparam name="TType">The type of instance to generate.</typeparam>
    /// <param name="configure">A handler to build the generate request configuration.</param>
    /// <returns>The generated instance.</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static TType GenerateStatic<[global::Soenneker.Gen.Reflection.GenerateMemberAccessors] TType>(Action<IAutoGenerateConfigBuilder>? configure = null)
    {
        var faker = new AutoFaker(configure);
        return faker.Generate<TType>()!;
    }

    /// <summary>
    /// Generates a collection of instances of type <typeparamref name="TType"/>. <para/>
    /// ⚠️ This creates a new Bogus.Faker on each call (expensive); use one AutoFaker across your context if possible.
    /// </summary>
    /// <typeparam name="TType">The type of instance to generate.</typeparam>
    /// <param name="count">The number of instances to generate.</param>
    /// <param name="configure">A handler to build the generate request configuration.</param>
    /// <returns>The generated collection of instances.</returns>
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static List<TType> GenerateStatic<[global::Soenneker.Gen.Reflection.GenerateMemberAccessors] TType>(int count, Action<IAutoGenerateConfigBuilder>? configure = null)
    {
        var faker = new AutoFaker(configure);
        return faker.Generate<TType>(count);
    }

    public void UseSeed(int seed)
    {
        Faker.Random = new Randomizer(seed);
    }

    public void UseDateTimeReference(DateTime? refDate)
    {
        Faker.DateTimeReference = refDate;
    }
}