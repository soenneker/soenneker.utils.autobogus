namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class CompiledChildModel : CompiledParentModel
{
    public new int Name { get; set; }
    public int ChildCount { get; set; }
    public int ChildField;
}
