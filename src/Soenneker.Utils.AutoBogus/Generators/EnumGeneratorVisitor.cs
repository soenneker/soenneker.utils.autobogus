using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Generators.Abstract;
using Soenneker.Utils.AutoBogus.Generators.Types.Enums;

namespace Soenneker.Utils.AutoBogus.Generators;

internal sealed class EnumGeneratorVisitor : IGeneratedEnumVisitor<IAutoFakerGenerator>
{
    internal static readonly EnumGeneratorVisitor Instance = new();

    public IAutoFakerGenerator Visit<T>() where T : struct, global::System.Enum => new EnumGenerator<T>();
}
