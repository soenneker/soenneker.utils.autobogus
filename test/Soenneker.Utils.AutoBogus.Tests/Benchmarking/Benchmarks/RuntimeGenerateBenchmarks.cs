using System;
using System.Linq;
using System.Reflection;
using BenchmarkDotNet.Attributes;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class RuntimeGenerateBenchmarks
{
    private readonly AutoFaker _faker = new();
    private readonly Type _type = typeof(int);
    private MethodInfo _definition = null!;

    private MethodInfo _closedMethod = null!;

    [GlobalSetup]
    public void Setup()
    {
        _definition = typeof(AutoFaker).GetMethods().Single(m => m.Name == nameof(AutoFaker.Generate) &&
            m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
        _closedMethod = _definition.MakeGenericMethod(_type);
        if (GeneratedReflection.GetPlan<int>() == null || _faker.Generate(_type) is not int)
            throw new InvalidOperationException("Expected a registered integer model.");
    }

    [Benchmark(Baseline = true)]
    public object Reflection() => _definition.MakeGenericMethod(_type).Invoke(_faker, null)!;

    [Benchmark]
    public object CachedReflection() => _closedMethod.Invoke(_faker, null)!;

    [Benchmark]
    public object Generated() => _faker.Generate(_type);

    [Benchmark]
    public object Forwarded() => GenerateFor<int>(_faker);

    [Benchmark]
    public object ForwardedByClass() => RuntimeGenerationFactory<int>.Generate(_faker);

    private static object GenerateFor<T>(AutoFaker faker) => GenerateByType(faker, typeof(T));
    private static object GenerateByType(AutoFaker faker, Type type) => faker.Generate(type);

    [Benchmark]
    public object TypePlan() =>
        GeneratedReflection.GetPlan(_type)!.TryVisit<AutoFaker, object?>(GenerateValueVisitor.Instance, _faker, out var value)
            ? value! : throw new InvalidOperationException("Expected a generated type plan for the integer model.");

    [Benchmark]
    public object Typed() => _faker.Generate<int>();
}
