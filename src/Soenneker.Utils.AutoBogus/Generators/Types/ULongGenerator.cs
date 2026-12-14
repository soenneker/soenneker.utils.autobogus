using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class ULongGenerator : IValueGenerator<ulong>
{
    public ulong GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.ULong();
    }
}