using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class SingleOverrideInvoker(IAutoFakerGenerator generator, AutoFakerGeneratorOverride item) : IAutoFakerGenerator
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        var overrideContext = new AutoFakerOverrideContext(context);
        if (item.Preinitialize)
            overrideContext.Instance = generator.Generate(context);

        item.Generate(overrideContext);
        return overrideContext.Instance;
    }
}
