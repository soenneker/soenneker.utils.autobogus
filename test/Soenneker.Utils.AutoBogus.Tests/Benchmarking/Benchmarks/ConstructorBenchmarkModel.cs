namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

public sealed class ConstructorBenchmarkModel<TMarker>
{
    public string Name { get; }
    public int Count { get; }

    public ConstructorBenchmarkModel(string name, int count) => (Name, Count) = (name, count);
}
