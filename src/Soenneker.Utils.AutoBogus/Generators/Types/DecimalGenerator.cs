using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class DecimalGenerator
    : IValueGenerator<decimal>
{
    public decimal GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Decimal();
    }
}