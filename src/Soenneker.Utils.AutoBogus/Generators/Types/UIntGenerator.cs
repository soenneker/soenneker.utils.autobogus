using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class UIntGenerator : IValueGenerator<uint>
{
    public uint GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.UInt();
    }
}