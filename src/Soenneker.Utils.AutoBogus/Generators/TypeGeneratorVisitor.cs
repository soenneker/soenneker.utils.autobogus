using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class TypeGeneratorVisitor : IGeneratedTypeVisitor<IAutoFakerGenerator>
{
    internal static readonly TypeGeneratorVisitor Instance = new();

    public IAutoFakerGenerator Visit<T>() => new TypeGenerator<T>();
}
