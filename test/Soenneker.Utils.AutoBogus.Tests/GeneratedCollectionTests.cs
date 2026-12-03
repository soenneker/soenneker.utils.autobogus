using System.Collections.Generic;
using AwesomeAssertions;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;

namespace Soenneker.Utils.AutoBogus.Tests;

public class GeneratedCollectionTests
{
    [Test]
    public void Custom_dictionary_dispatches_only_its_implemented_closed_interfaces()
    {
        var plan = GeneratedReflection.GetPlan<ConstructorDictionaryModel>()!;
        var visitor = Generators.CollectionGeneratorVisitor.Instance;
        plan.TryVisitInterfaceArguments(typeof(IDictionary<int, string>), visitor, out var generator).Should().BeTrue();
        generator.Should().BeOfType<Generators.Types.DictionaryGenerator<int, string>>();
        plan.TryVisitInterfaceArguments(typeof(IEnumerable<KeyValuePair<int, string>>), visitor, out var enumerable).Should().BeTrue();
        enumerable.Should().BeOfType<Generators.Types.EnumerableGenerator<KeyValuePair<int, string>>>();
        plan.TryVisitInterfaceArguments(typeof(IDictionary<string, int>), visitor, out var missing).Should().BeFalse();
        missing.Should().BeNull();
    }

    [Test]
    public void Generated_member_collection_flags_match_the_configured_reflection_cache()
    {
        var cache = new Services.CacheService();
        var parent = cache.Cache.GetCachedType(typeof(GetterCollectionModel));
        var config = new AutoFakerConfig();
        var properties = GeneratedReflection.GetPlan<GetterCollectionModel>()!.Members;
        foreach (var property in properties)
        {
            var cached = cache.Cache.GetCachedType(property.ValueType);
            var member = new AutoMember(property, parent, cache, config);
            member.IsCollection.Should().Be(cached.IsCollection);
            member.IsDictionary.Should().Be(cached.IsDictionary);
        }

        // A provider written against an older runtime can omit the generated generic definition.
        var descriptor = new GeneratedDataMember("Map", typeof(IDictionary<int, string>),
            System.Reflection.MemberTypes.Property, false, null, null);
        new AutoMember(descriptor, parent, cache, config).IsDictionary.Should().BeTrue();
    }

    [Test]
    public void Collection_constructor_selection_preserves_runtime_precedence()
    {
        GeneratedReflection.GetPlan<ConstructorDictionaryModel>()!.HasCompleteInstanceConstructors.Should().BeTrue();
        var cache = new Services.CacheService();
        var configured = new Services.CacheService(new ReflectionCacheOptions());
        var competing = new AutoFakerBinder().GetConstructor(cache.Cache.GetCachedType(typeof(ConstructorDictionaryModel)), cache);
        var fallback = new AutoFakerBinder().GetConstructor(configured.Cache.GetCachedType(typeof(ConstructorDictionaryModel)), configured);
        competing.Cached.Should().BeNull();
        competing.Generated.Should().NotBeNull().And.BeSameAs(GeneratedReflection.ResolveCall(fallback.Cached!.ConstructorInfo!));
        var descriptor = fallback.Cached!.ConstructorInfo!;
        var signature = descriptor.GetParameterTypes();
        competing.Generated!.HasParameterTypes(signature).Should().BeTrue();
        object[] arguments = signature.Length == 0 ? [] : [new Dictionary<int, string> { [7] = "selected" }];
        var dictionary = (ConstructorDictionaryModel)competing.Generated.Invoke(null, arguments)!;
        dictionary.Should().BeEquivalentTo((ConstructorDictionaryModel)descriptor.Invoke(arguments));

        var plan = GeneratedReflection.GetPlan<CopyOnlyCollectionModel>()!;
        var selected = new AutoFakerBinder().GetConstructor(cache.Cache.GetCachedType(typeof(CopyOnlyCollectionModel)), cache);
        selected.Generated.Should().BeSameAs(plan.GetConstructor(typeof(IEnumerable<int>)));
        selected.Cached.Should().BeNull();
        var copy = (CopyOnlyCollectionModel)selected.Generated!.Invoke(null, new List<int> { 7 })!;
        copy.Should().Equal(7);
    }

    [Test]
    public void Getter_only_lists_and_dictionaries_use_compiled_population_and_preserve_seeded_values()
    {
        var generated = new AutoFaker();
        var cached = new AutoFaker(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() });
        generated.UseSeed(169);
        cached.UseSeed(169);

        var result = generated.Generate<GetterCollectionModel>();
        var expected = cached.Generate<GetterCollectionModel>();
        result.Items.Should().NotBeEmpty().And.Equal(expected.Items);
        result.Labels.Should().NotBeEmpty().And.BeEquivalentTo(expected.Labels);

        var cache = generated.CacheService!;
        var members = generated.Binder!.GetMembersToPopulate(cache.Cache.GetCachedType(typeof(GetterCollectionModel)), cache, generated.Config)!;
        members.Count.Should().Be(2);
        foreach (var member in members)
            member.PopulateCollection.Should().NotBeNull();
    }

    [Test]
    public void Generated_collection_factories_preserve_seeded_contents()
    {
        GeneratedReflection.GetPlan<int[]>().Should().NotBeNull();
        GeneratedReflection.GetPlan<List<int>>().Should().NotBeNull();
        GeneratedReflection.GetPlan<Dictionary<int, string>>().Should().NotBeNull();

        GeneratedReflection.GetPlan<HashSet<int>>().Should().NotBeNull();
        var generated = new AutoFaker();
        var cached = new AutoFaker(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() });
        generated.UseSeed(169);
        cached.UseSeed(169);

        generated.Generate<int[]>().Should().Equal(cached.Generate<int[]>());
        generated.Generate<List<int>>().Should().Equal(cached.Generate<List<int>>());
        generated.Generate<HashSet<int>>().Should().BeEquivalentTo(cached.Generate<HashSet<int>>());
        generated.Generate<Dictionary<int, string>>().Should().BeEquivalentTo(cached.Generate<Dictionary<int, string>>());
    }
}
