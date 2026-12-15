namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public sealed class TestConcreteRestrictedSetterDerived : TestAbstractRestrictedSetterBase
{
    public string Derived { get; set; } = default!;
}