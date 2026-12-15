using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

/// <inheritdoc cref="IAutoFakerGenerator" />
internal sealed class WeakReferenceGenerator<TType> : IAutoFakerGenerator where TType : class
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Automatic test data generation discovers arbitrary constructors and members at runtime.")]
    [global::System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Automatic test data generation constructs generic generators at runtime.")]
    object? IAutoFakerGenerator.Generate(AutoFakerContext context)
    {
        var generated = context.Generate<TType>();

        if (generated is null)
            return null;

        try
        {
            var obj = new WeakReference<TType>(generated);
            return obj;
        }
        catch (Exception)
        {
            return null;
        }
    }
}