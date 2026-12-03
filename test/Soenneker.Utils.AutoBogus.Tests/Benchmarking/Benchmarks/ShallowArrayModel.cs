namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

public sealed class ShallowArrayModel
{
    public int Id { get; set; }
    public int[] Values { get; set; } = [];
    public ShallowArrayModel[][]? Children { get; set; }
}
