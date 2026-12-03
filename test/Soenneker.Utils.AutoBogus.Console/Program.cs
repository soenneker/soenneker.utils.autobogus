using BenchmarkDotNet.Running;
using Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Complex;

namespace Soenneker.Utils.AutoBogus.Tests.Console;

public class Program
{
#pragma warning disable TUnit0034 // This project is a console runner for the benchmarks in the test assembly.
    public static void Main(string[] args)
#pragma warning restore TUnit0034
    {
        if (args.Length > 0 && args[0] == "--benchmark-accessors")
        {
            BenchmarkSwitcher.FromTypes([typeof(GeneratedAccessorBenchmarks)]).Run(args[1..]);
            return;
        }

        var faker = new AutoFaker();

        for (var i = 0; i < 100000; i++)
        {
            var order = faker.Generate<Order>();
        }
    }
}