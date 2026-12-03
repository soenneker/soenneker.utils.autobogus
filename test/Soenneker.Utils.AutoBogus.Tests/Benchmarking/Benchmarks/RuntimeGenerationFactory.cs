namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

internal static class RuntimeGenerationFactory<T>
{
    internal static object Generate(AutoFaker faker) => faker.Generate(typeof(T));
}
