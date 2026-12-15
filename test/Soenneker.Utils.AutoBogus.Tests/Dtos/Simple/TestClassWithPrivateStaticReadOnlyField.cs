namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public class TestClassWithPrivateStaticReadOnlyField
{
    private static readonly string DefaultValue = "test";

    public static string GetDefaultValue() => DefaultValue;
}
