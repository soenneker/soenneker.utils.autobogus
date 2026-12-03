using System;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class IndexedAccessorModel : AccessorTestModel
{
    public string? Description { get; set; }

    public int this[int index]
    {
        get => throw new InvalidOperationException("An index must be supplied by the caller.");
        set => throw new InvalidOperationException("An index must be supplied by the caller.");
    }
}
