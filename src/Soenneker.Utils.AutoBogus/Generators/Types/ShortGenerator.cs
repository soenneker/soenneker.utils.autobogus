using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class ShortGenerator : IValueGenerator<short>
{
    public short GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Short();
    }
}