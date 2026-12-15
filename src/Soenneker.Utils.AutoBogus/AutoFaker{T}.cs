using System;
using System.Collections.Generic;
using Bogus;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Abstract;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Services;

namespace Soenneker.Utils.AutoBogus;

/// <summary>
/// A class used to invoke generation requests of type <typeparamref name="TType"/>.
/// </summary>
/// <typeparam name="TType">The type of instance to generate.</typeparam>
/// <inheritdoc cref="IAutoFaker{TType}" />
public class AutoFaker<[global::Soenneker.Gen.Reflection.GenerateMemberAccessors] TType> : Faker<TType>, IAutoFaker<TType> where TType : class
{
    public AutoFakerConfig Config { get; set; }

    public AutoFakerBinder? Binder { get; set; }

    private readonly Action<AutoFakerContext> _prepareCreate;
    private readonly Action<AutoFakerContext> _prepareFinish;
    private bool _createInitialized;

    private bool _finishInitialized;

    private readonly Func<Faker, TType> _defaultCreateAction;

    private CacheService? _cacheService;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    public AutoFaker(AutoFakerConfig? autoFakerConfig = null)
    {
        if (autoFakerConfig == null)
            Config = new AutoFakerConfig();
        else
            Config = autoFakerConfig;

        _prepareCreate = PrepareCreate;
        _prepareFinish = PrepareFinish;
        Locale = Config.Locale;
        binder = new Binder();

        // Ensure the default create action is cleared
        // This is so we can check whether it has been set externally
        _defaultCreateAction = CreateActions[currentRuleSet];
        CreateActions[currentRuleSet] = null;
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(Binder), nameof(_cacheService))]
    public void Initialize()
    {
        _cacheService ??= new CacheService(Config.ReflectionCacheOptions);
        Binder ??= new AutoFakerBinder();
    }

    public override TType Generate(string? ruleSets = null)
    {
        Initialize();

        AutoFakerContext context = CreateContext(ruleSets);

        _prepareCreate(context);
        _prepareFinish(context);

        return base.Generate(ruleSets);
    }

    public override List<TType> Generate(int count, string? ruleSets = null)
    {
        Initialize();

        AutoFakerContext context = CreateContext(ruleSets);

        _prepareCreate(context);
        _prepareFinish(context);

        return base.Generate(count, ruleSets);
    }

    public override void Populate(TType instance, string? ruleSets = null)
    {
        AutoFakerContext context = CreateContext(ruleSets);
        _prepareFinish(context);

        base.Populate(instance, ruleSets);
    }

    private AutoFakerContext CreateContext(string? ruleSets)
    {
        return new AutoFakerContext(Config, Binder ?? throw new InvalidOperationException("Initialize the faker first."), FakerHub, _cacheService ?? throw new InvalidOperationException("Initialize the faker first."))
        {
            RuleSets = ParseRuleSets(ruleSets)
        };
    }

    /// <summary>
    /// Parse and clean the rule set list
    /// If the rule set list is empty it defaults to a list containing only 'default'
    /// By this point the currentRuleSet should be 'default'
    /// </summary>
    /// <param name="ruleSets"></param>
    /// <returns></returns>
    private HashSet<string> ParseRuleSets(string? ruleSets)
    {
        if (string.IsNullOrWhiteSpace(ruleSets))
        {
            return [currentRuleSet];
        }

        var validRuleSets = new HashSet<string>();

        ReadOnlySpan<char> span = ruleSets.AsSpan();
        var start = 0;

        while (start < span.Length)
        {
            int comma = span.Slice(start)
                            .IndexOf(',');

            ReadOnlySpan<char> token = comma < 0 ? span.Slice(start) : span.Slice(start, comma);

            token = token.Trim();

            if (!token.IsEmpty)
            {
                validRuleSets.Add(token.ToString());
            }

            if (comma < 0)
                break;

            start += comma + 1;
        }

        return validRuleSets;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private void PrepareCreate(AutoFakerContext context)
    {
        // Check a create handler hasn't previously been set or configured externally
        if (_createInitialized || CreateActions[currentRuleSet] != null)
            return;

        CreateActions[currentRuleSet] = faker =>
        {
            // Only auto create if the 'default' rule set is defined for generation
            // This is because any specific rule sets are expected to handle the full creation
            if (context.RuleSets != null && context.RuleSets.Contains(currentRuleSet))
            {
                Type type = typeof(TType);

                CachedType cachedType = context.CacheService.Cache.GetCachedType(type);

                // Set the current type being generated
                context.ParentType = null;
                context.CachedType = cachedType;
                context.GenerateName = null;

                // Get the members that should not be set during construction
                HashSet<string> memberNames = GetRuleSetsMemberNames(context);

                foreach (string? memberName in TypeProperties.Keys)
                {
                    if (!memberNames.Contains(memberName))
                        continue;

                    var path = $"{type.FullName}.{memberName}";

                    if (context.Config.SkipPaths == null)
                    {
                        context.Config.SkipPaths = [path];
                        continue;
                    }

                    bool existing = context.Config.SkipPaths.Contains(path);

                    if (!existing)
                    {
                        context.Config.SkipPaths.Add(path);
                    }
                }

                // Create a blank instance. It will be populated in the FinalizeAction registered
                // by PrepareFinish (context.Binder.PopulateInstance<TType>).

                return context.Binder.CreateInstanceWithRecursionGuard<TType>(context, cachedType)!;
            }

            return _defaultCreateAction.Invoke(faker);
        };

        _createInitialized = true;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Runtime reflection can require generic instantiations unavailable with Native AOT. Use statically registered types and delegates instead.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private void PrepareFinish(AutoFakerContext context)
    {
        if (_finishInitialized)
            return;

        FinalizeActions.TryGetValue(currentRuleSet, out FinalizeAction<TType>? finishWith);

        FinishWith((faker, instance) =>
        {
            if (instance == null)
                return;

            CachedType runtimeCachedType = context.CacheService.Cache.GetCachedType(instance.GetType());

            if (runtimeCachedType.IsExpandoObject)
            {
                context.ParentType = null;
                context.CachedType = runtimeCachedType;

                context.GenerateName = null;
                context.Instance = instance;

                IAutoFakerGenerator generator = AutoFakerGeneratorFactory.GetGenerator(context);
                generator.Generate(context);

                context.Instance = null;
                return;
            }

            CachedType parameterCachedType = context.CacheService.Cache.GetCachedType(typeof(TType));

            CachedType cachedType;

            if (parameterCachedType.IsInterface || parameterCachedType.IsAbstract)
                cachedType = parameterCachedType;
            else
                cachedType = runtimeCachedType;

            List<AutoMember>? autoMembers = context.Binder.GetMembersToPopulate(cachedType, context.CacheService, Config);

            if (autoMembers != null)
            {
                HashSet<string> memberNames = GetRuleSetsMemberNames(context);

                context.RecursiveConstructorStack.Clear();
                AutoFakerBinder.PopulateMembers(instance, context, cachedType, autoMembers, memberNames);
            }

            // Ensure the default finish with is invoke
            finishWith?.Action(faker, instance);
        });

        _finishInitialized = true;
    }

    private HashSet<string> GetRuleSetsMemberNames(AutoFakerContext context)
    {
        if (context.RuleSets == null)
            return [];

        var members = new HashSet<string>(context.RuleSets.Count);

        foreach (string ruleSetName in context.RuleSets)
        {
            if (!Actions.TryGetValue(ruleSetName, out Dictionary<string, PopulateAction<TType>>? ruleSet))
            {
                continue;
            }

            foreach (KeyValuePair<string, PopulateAction<TType>> keyValuePair in ruleSet)
            {
                members.Add(keyValuePair.Key);
            }
        }

        return members;
    }
}
