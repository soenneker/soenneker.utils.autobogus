namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

public sealed class AccessorBenchmarkModel<TMarker>
{
    public int First { get; set; }
    public int Second { get; set; }
    public bool Enabled { get; set; }
    public long Count;
}
