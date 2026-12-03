using Soenneker.Utils.AutoBogus.Attributes;

namespace Soenneker.Utils.AutoBogus.Tests;

[AutoFakerIncludeInheritedProperties(true)]
public class CompiledParentModel
{
    public int BaseCount { get; set; }
    public string? Name { get; set; }
    public int BaseField;
}
