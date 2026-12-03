using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

public sealed class NestedBenchmarkModel<TMarker>
{
    public int Id { get; set; }
    public List<AccessorBenchmarkModel<TMarker>> Items { get; set; } = [];
}
