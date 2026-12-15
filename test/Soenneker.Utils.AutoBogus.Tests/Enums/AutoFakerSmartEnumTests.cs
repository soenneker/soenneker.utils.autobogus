using System.Reflection;
using AwesomeAssertions;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Simple.CalendarItem;

namespace Soenneker.Utils.AutoBogus.Tests.Enums;

public class AutoFakerSmartEnumTests
{
    [Test]
    public void Instance_only_property_selection_excludes_the_static_value_list()
    {
        var faker = new AutoFaker(new AutoFakerConfig
        {
            ReflectionCacheOptions = new ReflectionCacheOptions { PropertyFlags = BindingFlags.Public | BindingFlags.Instance }
        });
        faker.Generate<DayOfWeekTypeSmartEnum>().Should().BeNull();
    }

    [Test]
    public void Configured_constructor_scope_controls_private_smart_enum_creation()
    {
        static AutoFaker WithScope(BindingFlags flags) => new(new AutoFakerConfig
        {
            ReflectionCacheOptions = new ReflectionCacheOptions { ConstructorFlags = BindingFlags.Instance | flags }
        });

        var model = WithScope(BindingFlags.NonPublic).Generate<PrivateDayOfWeekTypeSmartEnum>();
        model.Name.Should().Be(((System.DayOfWeek)model.Value).ToString());
        WithScope(BindingFlags.Public).Generate<PrivateDayOfWeekTypeSmartEnum>().Should().BeNull();
    }

    [Test]
    public void Generate_derived_smart_enum_with_private_constructor()
    {
        var plan = Soenneker.Gen.Reflection.GeneratedReflection.GetPlan<PrivateDayOfWeekTypeSmartEnum>();
        plan!.NonPublic.GetConstructor(typeof(string), typeof(int)).Should().NotBeNull();

        var result = new AutoFaker().Generate<PrivateDayOfWeekTypeSmartEnum>();
        result.Name.Should().Be(((System.DayOfWeek)result.Value).ToString());
    }

    [Test]
    public void Generate_CalendarItemSmartEnum_should_generate()
    {
        var faker = new AutoFaker();

        var calendar = faker.Generate<CalendarItemSmartEnum>();
        calendar.Should().NotBeNull();

        (calendar.DayOfWeek?.Name).Should().BeOneOf("Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday");
    }

    [Test]
    public void Generate_CalendarItemDerivedSmartEnum_should_generate()
    {
        var faker = new AutoFaker();

        var calendar = faker.Generate<CalendarItemDerivedSmartEnum>();
        calendar.Should().NotBeNull();



        (calendar.DayOfWeek?.Name).Should().BeOneOf("Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday");
    }
}