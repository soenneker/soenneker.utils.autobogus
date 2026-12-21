using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class AutoFakerGeneratorOverrideInvoker(
    IAutoFakerGenerator generator,
    AutoFakerGeneratorOverride first,
    AutoFakerGeneratorOverride second,
    List<AutoFakerGeneratorOverride>? remaining) : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        var overrideContext = new AutoFakerOverrideContext(context);

        Apply(first, context, overrideContext);
        Apply(second, context, overrideContext);

        if (remaining != null)
        {
            for (var i = 0; i < remaining.Count; i++)
                Apply(remaining[i], context, overrideContext);
        }

        return overrideContext.Instance;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void Apply(AutoFakerGeneratorOverride item, AutoFakerContext context, AutoFakerOverrideContext overrideContext)
    {
        if (item.Preinitialize && overrideContext.Instance == null)
            overrideContext.Instance = generator.Generate(context);

        item.Generate(overrideContext);
    }
}
