using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class NullableGeneratorVisitor : IGeneratedStructVisitor<IAutoFakerGenerator>
{
    internal static readonly NullableGeneratorVisitor Instance = new();

    public IAutoFakerGenerator Visit<T>() where T : struct => new NullableGenerator<T>();
}
