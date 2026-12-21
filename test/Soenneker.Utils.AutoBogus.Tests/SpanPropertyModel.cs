using System;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class SpanPropertyModel
{
    public string? Name { get; set; }
    public ReadOnlySpan<byte> Bytes => "test"u8;
}
