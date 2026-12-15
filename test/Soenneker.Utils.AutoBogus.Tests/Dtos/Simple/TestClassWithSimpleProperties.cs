using System;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

internal class TestClassWithSimpleProperties
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
}