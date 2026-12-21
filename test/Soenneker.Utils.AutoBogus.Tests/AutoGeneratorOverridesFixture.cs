using System;
using AwesomeAssertions;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

namespace Soenneker.Utils.AutoBogus.Tests;

public class AutoGeneratorOverridesFixture
{
    private sealed class TestOverride : AutoFakerGeneratorOverride
    {
        public TestOverride(bool preinitialize, Action<AutoFakerOverrideContext> generator)
        {
            Preinitialize = preinitialize;
            Generator = generator;
        }

        public override bool Preinitialize { get; }
        private Action<AutoFakerOverrideContext> Generator { get; }

        public override bool CanOverride(AutoFakerContext context)
        {
            return context.CachedType == context.CacheService.Cache.GetCachedType(typeof(OverrideClass));
        }

        public override void Generate(AutoFakerOverrideContext context)
        {
            Generator.Invoke(context);
        }
    }

    [Test]
    public void Should_Initialize_As_Configured()
    {
        AutoFaker.GenerateStatic<OverrideClass>(builder =>
        {
            builder
                .WithOverride(new TestOverride(false, context => context.Instance.Should().BeNull()))
                .WithOverride(new TestOverride(true, context => context.Instance.Should().NotBeNull()))
                .WithOverride(new TestOverride(false, context => context.Instance.Should().NotBeNull()));
        });
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(14)]
    public void Applies_matching_overrides_in_order_on_every_generation(int count)
    {
        var calls = 0;
        var config = new Config.AutoFakerConfig { Overrides = [] };
        for (var i = 0; i < count; i++)
        {
            int position = i;
            config.Overrides.Add(new TestOverride(position != 0, context =>
            {
                (calls++ % count).Should().Be(position);
                if (position == 0)
                    context.Instance.Should().BeNull();
                else
                    context.Instance.Should().NotBeNull();
                if (position == 0)
                    context.Instance = new OverrideClass();
                else if (position == 1 && count > 2)
                    context.Instance = null;
            }));
        }

        var faker = new AutoFaker(config);
        faker.Generate<OverrideClass>().Should().NotBeNull();
        faker.Generate<OverrideClass>().Should().NotBeNull();
        calls.Should().Be(count * 2);
    }

    // [Test]
    // public void Should_Invoke_Type_Override()
    // {
    //     var value = AutoFaker.Generate<int>();
    //     var result = AutoFaker.Generate<OverrideClass>(builder =>
    //     {
    //         builder.WithOverride(context =>
    //         {
    //             var instance = context.Instance as OverrideClass;
    //             var method = typeof(OverrideId).GetMethod("SetValue");
    //
    //             method.Invoke(instance.Id, new object[] { value });
    //
    //             return instance;
    //         });
    //     });
    //
    //     result.Id.Value.Should().Be(value);
    //     result.Name.Should().NotBeNull();
    //     result.Amounts.Should().NotBeEmpty();
    // }
}