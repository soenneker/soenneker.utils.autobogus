using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using AwesomeAssertions;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;

namespace Soenneker.Utils.AutoBogus.Tests;

public class CompiledCollectionFactoryTests
{
    [Test]
    public void Compiled_collection_factories_match_runtime_selection()
    {
        var faker = new AutoFaker(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() });
        faker.Initialize();
        Verify<List<int>>();
        Verify<IList<int>>();
        Verify<HashSet<int>>();
        Verify<ISet<int>>();
        Verify<IReadOnlySet<int>>();
        Verify<Collection<int>>();
        Verify<ICollection<int>>();
        Verify<ReadOnlyCollection<int>>();
        Verify<IReadOnlyCollection<int>>();
        Verify<ImmutableList<int>>();
        Verify<IImmutableList<int>>();
        Verify<ImmutableArray<int>>();
        Verify<IEnumerable<int>>();
        Verify<SortedList<int, string>>();
        Verify<Dictionary<int, string>>();
        Verify<IDictionary<int, string>>();
        Verify<ReadOnlyDictionary<int, string>>();
        Verify<IReadOnlyDictionary<int, string>>();
        Verify<ImmutableDictionary<int, string>>();
        Verify<IImmutableDictionary<int, string>>();

        void Verify<[GenerateMemberAccessors] T>()
        {
            GeneratedReflection.TryVisitGenericArguments(typeof(T), CollectionGeneratorVisitor.Instance, out var factory).Should().BeTrue();
            var context = new AutoFakerContext(faker, faker.CacheService!.Cache.GetCachedType(typeof(T)));
            factory!.GetType().Should().Be(AutoFakerGeneratorFactory.CreateGenerator(context).GetType());
        }
    }
}
