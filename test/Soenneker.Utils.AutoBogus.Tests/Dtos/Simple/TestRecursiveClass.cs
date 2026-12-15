using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public sealed class TestRecursiveClass
{
    public TestRecursiveClass Child { get; set; } = default!;
    public IEnumerable<TestRecursiveClass> Children { get; set; } = default!;
    public TestRecursiveSubClass Sub { get; set; } = default!;
}