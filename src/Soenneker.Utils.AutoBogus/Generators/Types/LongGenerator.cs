using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class LongGenerator : IValueGenerator<long>
{
    public long GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Long();
    }
}