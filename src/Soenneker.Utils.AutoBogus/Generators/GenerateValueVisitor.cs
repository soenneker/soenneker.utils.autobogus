using System.Diagnostics.CodeAnalysis;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Extensions;

namespace Soenneker.Utils.AutoBogus.Generators;

[RequiresUnreferencedCode("Automatic generation can discover constructors and members of nested types at runtime.")]
[RequiresDynamicCode("Automatic generation can construct generators for unregistered nested types.")]
internal sealed class GenerateValueVisitor : IGeneratedTypeVisitor<AutoFaker, object?>, IGeneratedTypeVisitor<AutoFakerContext, object?>
{
    internal static readonly GenerateValueVisitor Instance = new();

    public object? Visit<T>(AutoFaker faker) => faker.Generate<T>();

    public object? Visit<T>(AutoFakerContext context) => context.Generate<T>();
}
