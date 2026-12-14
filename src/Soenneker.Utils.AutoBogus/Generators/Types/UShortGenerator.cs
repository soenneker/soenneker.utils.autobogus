using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class UShortGenerator : IValueGenerator<ushort>
{
    public ushort GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.UShort();
    }
}