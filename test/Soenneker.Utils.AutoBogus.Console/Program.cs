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
            BenchmarkSwitcher.FromTypes([typeof(GeneratedAccessorBenchmarks), typeof(NestedModelGenerationBenchmarks)]).Run(args[1..]);
            return;
        }

        if (args.Length > 0 && args[0] == "--benchmark-constructors")
        {
            BenchmarkSwitcher.FromTypes([typeof(ParameterizedConstructorBenchmarks)]).Run(args[1..]);
            return;
        }

        if (args.Length > 0 && args[0] == "--benchmark-arrays")
        {
            BenchmarkSwitcher.FromTypes([typeof(ReadOnlyArrayBenchmarks), typeof(ShallowArrayBenchmarks)]).Run(args[1..]);
            return;
        }

        if (args.Length > 0 && args[0] == "--benchmark-collection-factories")
        {
            BenchmarkSwitcher.FromTypes([typeof(CollectionFactoryBenchmarks), typeof(TypedTableFactoryBenchmarks), typeof(GetterCollectionBenchmarks)]).Run(args[1..]);
            return;
        }

        if (args.Length > 0 && args[0] == "--benchmark-runtime-generation")
        {
            BenchmarkSwitcher.FromTypes([typeof(RuntimeGenerateBenchmarks)]).Run(args[1..]);
            return;
        }

        var faker = new AutoFaker();

        for (var i = 0; i < 100000; i++)
        {
            var order = faker.Generate<Order>();
        }
    }
}