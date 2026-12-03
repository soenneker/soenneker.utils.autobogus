using System;
using BenchmarkDotNet.Attributes;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Services;
using Soenneker.Utils.AutoBogus.Tests.Enums;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class SmartEnumGetterBenchmarks
{
    private AutoFakerContext _context = null!;
    private IAutoFakerGenerator _generated = null!;
    private IAutoFakerGenerator _fallback = null!;

    [GlobalSetup]
    public void Setup()
    {
        var faker = new AutoFaker();
        _ = faker.Generate<DayOfWeekTypeSmartEnum>();
        _context = new AutoFakerContext(faker, faker.CacheService!.Cache.GetCachedType(typeof(DayOfWeekTypeSmartEnum)));
        _generated = AutoFakerGeneratorFactory.CreateGenerator(_context);
        _fallback = GeneratorService.GetSmartEnumGenerator();
        if (ReferenceEquals(_generated, _fallback) || Generated() is not DayOfWeekTypeSmartEnum || Reflection() is not DayOfWeekTypeSmartEnum)
            throw new InvalidOperationException("Expected both the bound and fallback smart enum generators.");
    }

    [Benchmark] public object? Generated() => _generated.Generate(_context);
    [Benchmark(Baseline = true)] public object? Reflection() => _fallback.Generate(_context);
}
