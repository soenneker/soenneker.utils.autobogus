using System.Linq;
using AwesomeAssertions;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Abstract;

namespace Soenneker.Utils.AutoBogus.Tests;

public class GeneratedAccessorTests
{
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
