using Soenneker.Utils.AutoBogus.Context;

namespace Soenneker.Utils.AutoBogus.Generators.Abstract;

internal interface IValueGenerator<T> : IAutoFakerGenerator
{
    T GenerateValue(AutoFakerContext context);

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context) => GenerateValue(context);
}
