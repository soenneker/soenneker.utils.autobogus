using System.Linq;
using AwesomeAssertions;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Abstract;

namespace Soenneker.Utils.AutoBogus.Tests;

public class GeneratedAccessorTests
{
    [Test]
    public void Span_properties_are_skipped_during_member_generation()
    {
        var generated = new AutoFaker();
        var cached = new AutoFaker(new Config.AutoFakerConfig { ReflectionCacheOptions = new Soenneker.Reflection.Cache.Options.ReflectionCacheOptions() });

        generated.Generate<SpanPropertyModel>().Name.Should().NotBeNullOrEmpty();
        cached.Generate<SpanPropertyModel>().Name.Should().NotBeNullOrEmpty();
    }

    [Test]
    public void Generic_application_helper_forwards_a_runtime_model_to_the_interface()
    {
        static object Generate(IAutoFaker faker, System.Type selected) => faker.Generate(selected);
        static object GenerateFor<T>(IAutoFaker faker) => Generate(faker, typeof(ForwardedRuntimeModel<T>));

        var generated = (ForwardedRuntimeModel<int>)GenerateFor<int>(new AutoFaker());
        generated.Name.Should().NotBeNullOrEmpty();
        System.Func<System.Type, GeneratedTypePlan?> lookup = GeneratedReflection.GetPlan;
        lookup(generated.GetType()).Should().NotBeNull();
        GeneratedReflection.GetGenericMethod(typeof(IAutoFaker), nameof(IAutoFaker.Generate), generated.GetType()).Should().NotBeNull();
    }

    [Test]
    public void Eight_argument_constructor_matches_seeded_cached_generation()
    {
        var generated = new AutoFaker();
        var cached = new AutoFaker(new Config.AutoFakerConfig { ReflectionCacheOptions = new Soenneker.Reflection.Cache.Options.ReflectionCacheOptions() });
        generated.UseSeed(713);
        cached.UseSeed(713);
        var actual = generated.Generate<EightParameterModel>();
        actual.Values.Should().Be(cached.Generate<EightParameterModel>().Values);
        var cache = generated.CacheService!;
        var constructor = generated.Binder!.GetConstructor(cache.Cache.GetCachedType(typeof(EightParameterModel)), cache);
        constructor.Generated!.ParameterCount.Should().Be(8);
    }

    [Test]
    [Arguments(2)]
    [Arguments(6)]
    public void Population_copies_only_the_available_readonly_array_elements(int count)
    {
        var faker = new AutoFaker(new Config.AutoFakerConfig { RepeatCount = count });
        faker.UseSeed(100);
        var model = faker.Generate<ReadOnlyArrayModel>();
        model.Values.Count(v => v != null).Should().Be(System.Math.Min(count, model.Values.Length));
        model.Values.Skip(count).Should().OnlyContain(v => v == null);
    }

    [Test]
    public void Consumer_selected_set_subclass_uses_its_compiled_constructor()
    {
        var faker = new AutoFaker();
        var items = faker.Generate<AutoGeneratorsFixture.Factory.Set.NonGeneric>();
        items.Should().NotBeEmpty();
        GeneratedReflection.TryCreateInstance(items.GetType(), out var instance).Should().BeTrue();
        instance.Should().BeOfType<AutoGeneratorsFixture.Factory.Set.NonGeneric>();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Root_model_reuses_its_member_list_when_inheritance_option_changes(bool initial)
    {
        var faker = new AutoFaker(new Config.AutoFakerConfig { IncludeInheritedProperties = initial });
        faker.Generate<RegisteredRuntimeModel>();
        var cache = faker.CacheService!;
        var type = cache.Cache.GetCachedType(typeof(RegisteredRuntimeModel));
        var first = faker.Binder!.GetMembersToPopulate(type, cache, faker.Config)!;
        faker.Config.IncludeInheritedProperties = !initial;
        faker.Binder.GetMembersToPopulate(type, cache, faker.Config).Should().BeSameAs(first);
        first.Single().IsDictionary.Should().BeFalse();
        first.Single().IsCollection.Should().BeFalse();
    }

    [Test]
    public void Generated_inherited_binding_matches_configured_reflection_discovery()
    {
        var plan = GeneratedReflection.GetPlan<CompiledChildModel>()!;
        plan.HasCompleteInstanceHierarchy.Should().BeTrue();
        var generated = new AutoFaker(new Config.AutoFakerConfig { IncludeInheritedProperties = false });
        var runtime = new AutoFaker(new Config.AutoFakerConfig
        {
            IncludeInheritedProperties = false,
            ReflectionCacheOptions = new Soenneker.Reflection.Cache.Options.ReflectionCacheOptions()
        });
        generated.UseSeed(100);
        runtime.UseSeed(100);
        var first = generated.Generate<CompiledChildModel>();
        var second = runtime.Generate<CompiledChildModel>();
        first.Name.Should().Be(second.Name);
        first.ChildCount.Should().Be(second.ChildCount);
        first.BaseCount.Should().Be(second.BaseCount);
        first.BaseField.Should().Be(second.BaseField);
        first.ChildField.Should().Be(second.ChildField);
        ((CompiledParentModel)first).Name.Should().BeNull();
        var cache = generated.CacheService!;
        var members = generated.Binder!.GetMembersToPopulate(cache.Cache.GetCachedType(first.GetType()), cache, generated.Config)!;
        members.Select(m => m.Name).Should().Equal("Name", "ChildCount", "BaseCount", "ChildField", "BaseField");
        members.Single(m => m.Name == "ChildCount").CheckedSetter.Should().BeSameAs(
            plan.GetMember("ChildCount", System.Reflection.MemberTypes.Property)!.CheckedSetter);
        members.Single(m => m.Name == "ChildCount").CheckedSetter.Should().NotBeNull();
    }

    [Test]
    public void Parameterized_model_uses_the_compiled_viable_constructor()
    {
        var faker = new AutoFaker();
        var model = faker.Generate<CompiledConstructorModel>();
        model.Name.Should().NotBeNullOrEmpty();
        var cache = faker.CacheService!;
        var binder = (AutoFakerBinder)faker.Binder!;
        var selected = binder.GetConstructor(cache.Cache.GetCachedType(model.GetType()), cache);
        var expected = GeneratedReflection.GetPlan(model.GetType())!.GetConstructor(typeof(string), typeof(int));
        expected.Should().NotBeNull();
        selected.Generated.Should().BeSameAs(expected);
        selected.Cached.Should().BeNull();
    }

    [Test]
    public void Runtime_type_from_collection_generates_the_consumer_model_without_registration()
    {
        IAutoFaker faker = new AutoFaker();
        System.Type[] types = [typeof(InferredRuntimeModel)];
        foreach (var selected in types)
        {
            var model = (InferredRuntimeModel)faker.Generate(selected);
            model.Value.Should().NotBeNullOrEmpty();
            System.Func<System.Type, GeneratedTypePlan?> findRegistered = GeneratedReflection.GetPlan;
            findRegistered(selected).Should().NotBeNull();
            GeneratedReflection.GetGenericMethod(typeof(IAutoFaker), nameof(IAutoFaker.Generate), selected).Should().NotBeNull();
        }
    }

    [Test]
    public void Runtime_type_variable_generates_the_consumer_registered_model()
    {
        IAutoFaker faker = new AutoFaker();
        System.Type selected = typeof(RegisteredRuntimeModel);
        var result = (RegisteredRuntimeModel)faker.Generate(selected);
        result.Value.Should().NotBeNullOrEmpty();
        GeneratedReflection.TryInvokeGeneric(typeof(IAutoFaker), nameof(IAutoFaker.Generate), selected, faker, out var another).Should().BeTrue();
        another.Should().BeOfType<RegisteredRuntimeModel>();
    }

    [Test]
    public void Type_literal_on_interface_generates_the_closed_call_and_model_plan()
    {
        IAutoFaker faker = new AutoFaker();
        var model = (RuntimeDispatchModel)faker.Generate(typeof(RuntimeDispatchModel));
        var type = model.GetType();
        model.Name.Should().NotBeNullOrEmpty();
        GeneratedReflection.GetPlan(type).Should().NotBeNull();
        var call = GeneratedReflection.GetGenericMethod(typeof(IAutoFaker), nameof(IAutoFaker.Generate), type);
        call.Should().NotBeNull();
        call!.Invoke(faker).Should().BeOfType<RuntimeDispatchModel>();
    }
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Population_skips_indexers(bool includeInherited)
    {
        var faker = new AutoFaker(new Config.AutoFakerConfig { IncludeInheritedProperties = includeInherited });
        var model = faker.Generate<IndexedAccessorModel>();
        model.Description.Should().NotBeNullOrEmpty();
        if (includeInherited)
            model.Name.Should().NotBeNullOrEmpty();
    }
    [Test]
    public void Generated_plan_respects_custom_reflection_options()
    {
        var plan = GeneratedReflection.GetPlan<Dtos.Simple.TestClassWithNullableInt>()!;
        plan.HasCompleteInstanceAccessors.Should().BeTrue();
        var config = new Config.AutoFakerConfig
        {
            ReflectionCacheOptions = new Soenneker.Reflection.Cache.Options.ReflectionCacheOptions
            {
                PropertyFlags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public
            }
        };
        var faker = new AutoFaker(config);
        faker.Generate<Dtos.Simple.TestClassWithNullableInt>().Value.Should().BeNull();
    }

    [Test]
    public void Runtime_member_discovery_binds_the_compiled_value_check()
    {
        var config = new Config.AutoFakerConfig { ReflectionCacheOptions = new Soenneker.Reflection.Cache.Options.ReflectionCacheOptions() };
        var faker = new AutoFaker(config);
        var model = faker.Generate<AccessorTestModel>();
        var cache = faker.CacheService!;
        var members = faker.Binder!.GetMembersToPopulate(cache.Cache.GetCachedType(typeof(AccessorTestModel)), cache, config)!;
        var sequence = members.Single(m => m.Name == nameof(model.Sequence));
        var expected = GeneratedMemberAccessors.ResolveWithCheckedSetter(typeof(AccessorTestModel).GetProperty(nameof(model.Sequence))!, true);
        sequence.CheckedSetter.Should().NotBeNull();
        sequence.CheckedSetter.Should().BeSameAs(expected.CheckedSetter);
        sequence.CheckedSetter!(model, 42).Should().BeTrue();
        sequence.CheckedSetter(model, "invalid").Should().BeFalse();
        model.Sequence.Should().Be(42);
    }

    [Test]
    public void Generate_uses_the_application_accessor_in_the_binder()
    {
        var faker = new AutoFaker();
        IAutoFaker entryPoint = faker;
        var instance = entryPoint.Generate<AccessorTestModel>();
        var property = typeof(AccessorTestModel).GetProperty(nameof(instance.Name))!;
        var generated = GeneratedMemberAccessors.Resolve(property);
        generated.Setter.Should().NotBeNull();
        var cache = faker.CacheService!;
        var members = faker.Binder!.GetMembersToPopulate(cache.Cache.GetCachedType(typeof(AccessorTestModel)), cache, faker.Config)!;
        var bound = members.Single(m => m.Name == property.Name);
        bound.Setter.Should().BeSameAs(generated.Setter);
        bound.Getter.Should().BeSameAs(generated.Getter);
        instance.Name.Should().NotBeNullOrEmpty();
        var privateSetter = typeof(AccessorTestModel).GetProperty(nameof(instance.Sequence))!;
        GeneratedMemberAccessors.Resolve(privateSetter).Setter.Should().BeNull();
        var generatedPrivate = GeneratedMemberAccessors.Resolve(privateSetter, includeNonPublic: true).Setter;
        generatedPrivate.Should().NotBeNull();
        members.Single(m => m.Name == privateSetter.Name).Setter.Should().BeSameAs(generatedPrivate);
    }
}
