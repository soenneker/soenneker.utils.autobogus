using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class AutoFakerGeneratorOverrideInvoker : IAutoFakerGenerator
{
    internal AutoFakerGeneratorOverrideInvoker(IAutoFakerGenerator generator, List<AutoFakerGeneratorOverride> overrides)
    {
        Generator = generator;
        Overrides = overrides;
    }

    private IAutoFakerGenerator Generator { get; }

    private List<AutoFakerGeneratorOverride> Overrides { get; }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        var overrideContext = new AutoFakerOverrideContext(context);

        for (var i = 0; i < Overrides.Count; i++)
        {
            AutoFakerGeneratorOverride generatorOverride = Overrides[i];
            // Check if an initialized instance is needed
            if (generatorOverride.Preinitialize && overrideContext.Instance == null)
            {
                overrideContext.Instance = Generator.Generate(context);
            }

            // Let each override apply updates to the instance
            generatorOverride.Generate(overrideContext);
        }

        return overrideContext.Instance;
    }
}