namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public class TestClassWithPrivateStaticReadOnlyField
{
    private static readonly string DefaultValue = "test";

    internal static string GetDefaultValue() => DefaultValue;
}
