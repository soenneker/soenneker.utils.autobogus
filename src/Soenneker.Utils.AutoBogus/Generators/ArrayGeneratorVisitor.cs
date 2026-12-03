using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class ArrayGeneratorVisitor : IGeneratedTypeVisitor<IAutoFakerGenerator>
{
    internal static readonly ArrayGeneratorVisitor Instance = new();

    public IAutoFakerGenerator Visit<T>() => new ArrayGenerator<T>();
}
